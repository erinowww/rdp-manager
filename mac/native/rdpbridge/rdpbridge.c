/*
 * rdpbridge: a small C layer between RDP Manager (C#) and FreeRDP 3.
 *
 * The app calls a handful of plain functions (connect, send input, set clipboard text, disconnect)
 * and receives plain callbacks (frame updated, connected, disconnected, remote clipboard text,
 * certificate check). Everything FreeRDP-specific stays in this file.
 *
 * Threading: each session runs FreeRDP's event loop on its own thread. Callbacks are called on
 * that thread; the app must copy what it needs and return quickly. Input and clipboard functions
 * may be called from any thread.
 *
 * SPDX-License-Identifier: MIT
 */

#include <stdlib.h>
#include <string.h>

#include <winpr/crt.h>
#include <winpr/synch.h>
#include <winpr/thread.h>
#include <winpr/string.h>
#include <winpr/user.h>
#include <winpr/interlocked.h>

#include <freerdp/freerdp.h>
#include <freerdp/client.h>
#include <freerdp/client/channels.h>
#include <freerdp/client/cliprdr.h>
#include <freerdp/client/disp.h>
#include <freerdp/channels/channels.h>
#include <freerdp/gdi/gdi.h>
#include <freerdp/gdi/gfx.h>
#include <freerdp/input.h>
#include <freerdp/error.h>
#include <freerdp/log.h>

#if defined(_WIN32)
#define RB_API __declspec(dllexport)
#else
#define RB_API __attribute__((visibility("default")))
#endif

/* Flags for rb_connect */
#define RB_IGNORE_CERTIFICATE 0x01
#define RB_REDIRECT_CLIPBOARD 0x02

/* Certificate decisions returned by the verify callback */
#define RB_CERT_REJECT 0
#define RB_CERT_ACCEPT 1      /* remember */
#define RB_CERT_ACCEPT_ONCE 2 /* this connection only */

typedef struct
{
	/* The whole framebuffer (BGRX, 32 bpp) and the rectangle that changed. */
	void (*frame)(void* user, const uint8_t* data, int stride, int width, int height, int x, int y,
	              int w, int h);
	void (*connected)(void* user, int width, int height);
	void (*disconnected)(void* user, uint32_t error, const char* message);
	void (*clipboard_text)(void* user, const char* utf8);
	int (*verify_certificate)(void* user, const char* host, int port, const char* subject,
	                          const char* issuer, const char* fingerprint, int changed);
	void (*log)(void* user, int level, const char* message);
} rb_callbacks;

typedef struct rb_session rb_session;

typedef struct
{
	rdpClientContext common;
	rb_session* session;
} rb_context;

struct rb_session
{
	rb_callbacks cb;
	void* user;
	rdpContext* context;
	HANDLE thread;
	CliprdrClientContext* cliprdr;
	DispClientContext* disp;
	CRITICAL_SECTION lock; /* protects local_text, cliprdr_ready, disp */
	char* local_text;      /* text copied on this Mac, offered to the server */
	BOOL cliprdr_ready;
	UINT32 requested_format;
	UINT32 scale; /* remote desktop scale in percent (100-500) */
	BOOL ignore_certificate;
	volatile LONG stopping;
};

static rb_session* session_of(rdpContext* context)
{
	return context ? ((rb_context*)context)->session : NULL;
}

static void report(rb_session* s, int level, const char* fmt, ...)
{
	if (!s || !s->cb.log)
		return;
	char buffer[512];
	va_list args;
	va_start(args, fmt);
	vsnprintf(buffer, sizeof(buffer), fmt, args);
	va_end(args);
	s->cb.log(s->user, level, buffer);
}

/* ---------------------------------------------------------------- graphics */

static BOOL rb_begin_paint(rdpContext* context)
{
	rdpGdi* gdi = context->gdi;
	gdi->primary->hdc->hwnd->invalid->null = TRUE;
	gdi->primary->hdc->hwnd->ninvalid = 0;
	return TRUE;
}

static BOOL rb_end_paint(rdpContext* context)
{
	rb_session* s = session_of(context);
	rdpGdi* gdi = context->gdi;
	HGDI_WND hwnd = gdi->primary->hdc->hwnd;
	if (!s || hwnd->invalid->null || !s->cb.frame)
		return TRUE;

	const INT32 x = hwnd->invalid->x;
	const INT32 y = hwnd->invalid->y;
	const INT32 w = hwnd->invalid->w;
	const INT32 h = hwnd->invalid->h;
	s->cb.frame(s->user, gdi->primary_buffer, (int)gdi->stride, (int)gdi->width, (int)gdi->height,
	            x, y, w, h);
	return TRUE;
}

static BOOL rb_desktop_resize(rdpContext* context)
{
	rdpSettings* settings = context->settings;
	if (!gdi_resize(context->gdi, freerdp_settings_get_uint32(settings, FreeRDP_DesktopWidth),
	                freerdp_settings_get_uint32(settings, FreeRDP_DesktopHeight)))
		return FALSE;
	rb_session* s = session_of(context);
	rdpGdi* gdi = context->gdi;
	if (s && s->cb.frame)
		s->cb.frame(s->user, gdi->primary_buffer, (int)gdi->stride, (int)gdi->width,
		            (int)gdi->height, 0, 0, (int)gdi->width, (int)gdi->height);
	return TRUE;
}

static BOOL rb_play_sound(rdpContext* context, const PLAY_SOUND_UPDATE* play_sound)
{
	WINPR_UNUSED(context);
	WINPR_UNUSED(play_sound);
	return TRUE;
}

static BOOL rb_keyboard_set_indicators(rdpContext* context, UINT16 led_flags)
{
	WINPR_UNUSED(context);
	WINPR_UNUSED(led_flags);
	return TRUE;
}

static BOOL rb_keyboard_set_ime_status(rdpContext* context, UINT16 imeId, UINT32 imeState,
                                       UINT32 imeConvMode)
{
	WINPR_UNUSED(context);
	WINPR_UNUSED(imeId);
	WINPR_UNUSED(imeState);
	WINPR_UNUSED(imeConvMode);
	return TRUE;
}

/* ---------------------------------------------------------------- clipboard */

static UINT send_client_format_list(rb_session* s)
{
	CliprdrClientContext* clip = s->cliprdr;
	CLIPRDR_FORMAT formats[1] = { { CF_UNICODETEXT, NULL } };
	CLIPRDR_FORMAT_LIST list = { 0 };
	list.common.msgType = CB_FORMAT_LIST;
	EnterCriticalSection(&s->lock);
	const BOOL have_text = s->local_text != NULL;
	LeaveCriticalSection(&s->lock);
	list.numFormats = have_text ? 1 : 0;
	list.formats = have_text ? formats : NULL;
	const UINT rc = clip->ClientFormatList(clip, &list);
	report(s, 1, "clipboard: announced %u formats to server (rc=%u)", list.numFormats, rc);
	return rc;
}

static UINT rb_cliprdr_monitor_ready(CliprdrClientContext* clip, const CLIPRDR_MONITOR_READY* ready)
{
	WINPR_UNUSED(ready);
	rb_session* s = (rb_session*)clip->custom;
	CLIPRDR_GENERAL_CAPABILITY_SET general = { 0 };
	general.capabilitySetType = CB_CAPSTYPE_GENERAL;
	general.capabilitySetLength = 12;
	general.version = CB_CAPS_VERSION_2;
	general.generalFlags = CB_USE_LONG_FORMAT_NAMES;
	CLIPRDR_CAPABILITIES caps = { 0 };
	caps.cCapabilitiesSets = 1;
	caps.capabilitySets = (CLIPRDR_CAPABILITY_SET*)&general;
	UINT rc = clip->ClientCapabilities(clip, &caps);
	report(s, 1, "clipboard: channel ready (rc=%u)", rc);
	if (rc != CHANNEL_RC_OK)
		return rc;
	EnterCriticalSection(&s->lock);
	s->cliprdr_ready = TRUE;
	LeaveCriticalSection(&s->lock);
	return send_client_format_list(s);
}

static UINT rb_cliprdr_server_capabilities(CliprdrClientContext* clip,
                                           const CLIPRDR_CAPABILITIES* caps)
{
	UINT32 flags = 0;
	if (caps && caps->cCapabilitiesSets > 0 && caps->capabilitySets &&
	    caps->capabilitySets[0].capabilitySetType == CB_CAPSTYPE_GENERAL)
		flags = ((const CLIPRDR_GENERAL_CAPABILITY_SET*)caps->capabilitySets)->generalFlags;
	report((rb_session*)clip->custom, 1, "clipboard: server capabilities (flags 0x%x)", flags);
	return CHANNEL_RC_OK;
}

/* The server copied something: if it is text, ask for it. */
static UINT rb_cliprdr_server_format_list(CliprdrClientContext* clip,
                                          const CLIPRDR_FORMAT_LIST* list)
{
	rb_session* s = (rb_session*)clip->custom;
	CLIPRDR_FORMAT_LIST_RESPONSE response = { 0 };
	response.common.msgType = CB_FORMAT_LIST_RESPONSE;
	response.common.msgFlags = CB_RESPONSE_OK;
	UINT rc = clip->ClientFormatListResponse(clip, &response);
	if (rc != CHANNEL_RC_OK)
		return rc;

	char ids[160] = { 0 };
	for (UINT32 i = 0; i < list->numFormats && strlen(ids) < sizeof(ids) - 16; i++)
		snprintf(ids + strlen(ids), sizeof(ids) - strlen(ids), "%s%u", i ? "," : "",
		         list->formats[i].formatId);
	report(s, 1, "clipboard: server offers %u formats (%s)", list->numFormats, ids);
	for (UINT32 i = 0; i < list->numFormats; i++)
	{
		if (list->formats[i].formatId == CF_UNICODETEXT)
		{
			CLIPRDR_FORMAT_DATA_REQUEST request = { 0 };
			request.common.msgType = CB_FORMAT_DATA_REQUEST;
			request.requestedFormatId = CF_UNICODETEXT;
			s->requested_format = CF_UNICODETEXT;
			const UINT req = clip->ClientFormatDataRequest(clip, &request);
			report(s, 1, "clipboard: asked server for text (rc=%u)", req);
			return req;
		}
	}
	return CHANNEL_RC_OK;
}

static UINT rb_cliprdr_server_format_list_response(CliprdrClientContext* clip,
                                                   const CLIPRDR_FORMAT_LIST_RESPONSE* response)
{
	report((rb_session*)clip->custom, 1, "clipboard: server answered our format list (flags 0x%x)",
	       response->common.msgFlags);
	return CHANNEL_RC_OK;
}

/* Text the server sent (UTF-16LE) -> UTF-8 -> app. */
static UINT rb_cliprdr_server_format_data_response(CliprdrClientContext* clip,
                                                   const CLIPRDR_FORMAT_DATA_RESPONSE* response)
{
	rb_session* s = (rb_session*)clip->custom;
	report(s, 1, "clipboard: server text %u bytes (flags 0x%x)", response->common.dataLen,
	       response->common.msgFlags);
	if (response->common.msgFlags != CB_RESPONSE_OK || s->requested_format != CF_UNICODETEXT)
		return CHANNEL_RC_OK;
	const size_t chars = response->common.dataLen / sizeof(WCHAR);
	if (chars == 0 || !response->requestedFormatData)
		return CHANNEL_RC_OK;

	size_t len = 0;
	char* utf8 = ConvertWCharNToUtf8Alloc((const WCHAR*)response->requestedFormatData, chars, &len);
	if (utf8)
	{
		/* Windows text uses CRLF; the Mac uses LF. */
		char* out = utf8;
		for (const char* in = utf8; *in; in++)
			if (!(in[0] == '\r' && in[1] == '\n'))
				*out++ = *in;
		*out = '\0';
		if (s->cb.clipboard_text)
			s->cb.clipboard_text(s->user, utf8);
		free(utf8);
	}
	return CHANNEL_RC_OK;
}

/* The server pastes: send our text as UTF-16LE with CRLF line ends. */
static UINT rb_cliprdr_server_format_data_request(CliprdrClientContext* clip,
                                                  const CLIPRDR_FORMAT_DATA_REQUEST* request)
{
	rb_session* s = (rb_session*)clip->custom;
	CLIPRDR_FORMAT_DATA_RESPONSE response = { 0 };
	response.common.msgType = CB_FORMAT_DATA_RESPONSE;
	response.common.msgFlags = CB_RESPONSE_FAIL;

	WCHAR* wide = NULL;
	if (request->requestedFormatId == CF_UNICODETEXT)
	{
		EnterCriticalSection(&s->lock);
		char* text = s->local_text ? _strdup(s->local_text) : NULL;
		LeaveCriticalSection(&s->lock);
		if (text)
		{
			size_t lf = 0;
			for (const char* p = text; *p; p++)
				if (*p == '\n')
					lf++;
			char* crlf = calloc(strlen(text) + lf + 1, 1);
			if (crlf)
			{
				char* o = crlf;
				for (const char* p = text; *p; p++)
				{
					if (*p == '\n' && (p == text || p[-1] != '\r'))
						*o++ = '\r';
					*o++ = *p;
				}
				size_t wlen = 0;
				wide = ConvertUtf8ToWCharAlloc(crlf, &wlen);
				if (wide)
				{
					response.common.msgFlags = CB_RESPONSE_OK;
					response.common.dataLen = (UINT32)((wlen + 1) * sizeof(WCHAR));
					response.requestedFormatData = (const BYTE*)wide;
				}
				free(crlf);
			}
			free(text);
		}
	}
	const UINT rc = clip->ClientFormatDataResponse(clip, &response);
	report(s, 1, "clipboard: server asked format %u, sent %u bytes", request->requestedFormatId,
	       response.common.dataLen);
	free(wide);
	return rc;
}

static void setup_cliprdr(rb_session* s, CliprdrClientContext* clip)
{
	clip->custom = s;
	clip->MonitorReady = rb_cliprdr_monitor_ready;
	clip->ServerCapabilities = rb_cliprdr_server_capabilities;
	clip->ServerFormatList = rb_cliprdr_server_format_list;
	clip->ServerFormatListResponse = rb_cliprdr_server_format_list_response;
	clip->ServerFormatDataResponse = rb_cliprdr_server_format_data_response;
	clip->ServerFormatDataRequest = rb_cliprdr_server_format_data_request;
	EnterCriticalSection(&s->lock);
	s->cliprdr = clip;
	LeaveCriticalSection(&s->lock);
}

/* ---------------------------------------------------------------- channels */

static void rb_on_channel_connected(void* context, const ChannelConnectedEventArgs* e)
{
	rb_session* s = session_of((rdpContext*)context);
	if (strcmp(e->name, CLIPRDR_SVC_CHANNEL_NAME) == 0)
		setup_cliprdr(s, (CliprdrClientContext*)e->pInterface);
	else if (strcmp(e->name, DISP_DVC_CHANNEL_NAME) == 0)
	{
		EnterCriticalSection(&s->lock);
		s->disp = (DispClientContext*)e->pInterface;
		LeaveCriticalSection(&s->lock);
	}
	else
		freerdp_client_OnChannelConnectedEventHandler(context, e);
}

static void rb_on_channel_disconnected(void* context, const ChannelDisconnectedEventArgs* e)
{
	rb_session* s = session_of((rdpContext*)context);
	if (strcmp(e->name, CLIPRDR_SVC_CHANNEL_NAME) == 0)
	{
		EnterCriticalSection(&s->lock);
		s->cliprdr = NULL;
		s->cliprdr_ready = FALSE;
		LeaveCriticalSection(&s->lock);
		((CliprdrClientContext*)e->pInterface)->custom = NULL;
	}
	else if (strcmp(e->name, DISP_DVC_CHANNEL_NAME) == 0)
	{
		EnterCriticalSection(&s->lock);
		s->disp = NULL;
		LeaveCriticalSection(&s->lock);
	}
	else
		freerdp_client_OnChannelDisconnectedEventHandler(context, e);
}

/* ---------------------------------------------------------------- connection */

static DWORD verify(rb_session* s, const char* host, UINT16 port, const char* subject,
                    const char* issuer, const char* fingerprint, int changed)
{
	if (s->ignore_certificate)
		return 2;
	if (!s->cb.verify_certificate)
		return 0;
	switch (s->cb.verify_certificate(s->user, host, port, subject ? subject : "",
	                                 issuer ? issuer : "", fingerprint ? fingerprint : "", changed))
	{
		case RB_CERT_ACCEPT:
			return 1;
		case RB_CERT_ACCEPT_ONCE:
			return 2;
		default:
			return 0;
	}
}

static DWORD rb_verify_certificate(freerdp* instance, const char* host, UINT16 port,
                                   const char* common_name, const char* subject, const char* issuer,
                                   const char* fingerprint, DWORD flags)
{
	WINPR_UNUSED(common_name);
	WINPR_UNUSED(flags);
	return verify(session_of(instance->context), host, port, subject, issuer, fingerprint, 0);
}

static DWORD rb_verify_changed_certificate(freerdp* instance, const char* host, UINT16 port,
                                           const char* common_name, const char* subject,
                                           const char* issuer, const char* new_fingerprint,
                                           const char* old_subject, const char* old_issuer,
                                           const char* old_fingerprint, DWORD flags)
{
	WINPR_UNUSED(common_name);
	WINPR_UNUSED(old_subject);
	WINPR_UNUSED(old_issuer);
	WINPR_UNUSED(old_fingerprint);
	WINPR_UNUSED(flags);
	return verify(session_of(instance->context), host, port, subject, issuer, new_fingerprint, 1);
}

/* No interactive prompts: the app collects the password before connecting. */
static BOOL rb_authenticate(freerdp* instance, char** username, char** password, char** domain,
                            rdp_auth_reason reason)
{
	WINPR_UNUSED(instance);
	WINPR_UNUSED(reason);
	WINPR_UNUSED(domain);
	return (username && *username && password && *password) ? TRUE : FALSE;
}

static BOOL rb_pre_connect(freerdp* instance)
{
	rdpSettings* settings = instance->context->settings;
	if (!freerdp_settings_set_uint32(settings, FreeRDP_OsMajorType, OSMAJORTYPE_MACINTOSH))
		return FALSE;
	if (!freerdp_settings_set_uint32(settings, FreeRDP_OsMinorType, OSMINORTYPE_MACINTOSH))
		return FALSE;
	if (PubSub_SubscribeChannelConnected(instance->context->pubSub, rb_on_channel_connected) < 0)
		return FALSE;
	if (PubSub_SubscribeChannelDisconnected(instance->context->pubSub, rb_on_channel_disconnected) <
	    0)
		return FALSE;
	return TRUE;
}

static BOOL rb_post_connect(freerdp* instance)
{
	if (!gdi_init(instance, PIXEL_FORMAT_BGRX32))
		return FALSE;
	rdpContext* context = instance->context;
	context->update->BeginPaint = rb_begin_paint;
	context->update->EndPaint = rb_end_paint;
	context->update->DesktopResize = rb_desktop_resize;
	context->update->PlaySound = rb_play_sound;
	context->update->SetKeyboardIndicators = rb_keyboard_set_indicators;
	context->update->SetKeyboardImeStatus = rb_keyboard_set_ime_status;

	rb_session* s = session_of(context);
	if (s && s->cb.connected)
		s->cb.connected(s->user, (int)context->gdi->width, (int)context->gdi->height);
	return TRUE;
}

static void rb_post_disconnect(freerdp* instance)
{
	if (!instance || !instance->context)
		return;
	PubSub_UnsubscribeChannelConnected(instance->context->pubSub, rb_on_channel_connected);
	PubSub_UnsubscribeChannelDisconnected(instance->context->pubSub, rb_on_channel_disconnected);
	gdi_free(instance);
}

static BOOL rb_client_new(freerdp* instance, rdpContext* context)
{
	WINPR_UNUSED(context);
	instance->PreConnect = rb_pre_connect;
	instance->PostConnect = rb_post_connect;
	instance->PostDisconnect = rb_post_disconnect;
	instance->AuthenticateEx = rb_authenticate;
	instance->VerifyCertificateEx = rb_verify_certificate;
	instance->VerifyChangedCertificateEx = rb_verify_changed_certificate;
	return TRUE;
}

static void rb_client_free(freerdp* instance, rdpContext* context)
{
	WINPR_UNUSED(instance);
	WINPR_UNUSED(context);
}

static int rb_client_start(rdpContext* context)
{
	WINPR_UNUSED(context);
	return 0;
}

static int rb_client_stop(rdpContext* context)
{
	WINPR_UNUSED(context);
	return 0;
}

static DWORD WINAPI rb_thread(LPVOID arg)
{
	rb_session* s = (rb_session*)arg;
	freerdp* instance = s->context->instance;
	DWORD error = 0;

	if (!freerdp_connect(instance))
	{
		error = freerdp_get_last_error(s->context);
		goto done;
	}

	while (!freerdp_shall_disconnect_context(s->context))
	{
		HANDLE handles[MAXIMUM_WAIT_OBJECTS] = { 0 };
		const DWORD count = freerdp_get_event_handles(s->context, handles, ARRAYSIZE(handles));
		if (count == 0)
			break;
		if (WaitForMultipleObjects(count, handles, FALSE, 250) == WAIT_FAILED)
			break;
		if (!freerdp_check_event_handles(s->context))
		{
			/* Network lost: let FreeRDP reconnect the same session (settings allow it). */
			if (!s->stopping && client_auto_reconnect_ex(instance, NULL))
				continue;
			break;
		}
	}
	error = freerdp_get_last_error(s->context);

done:
	freerdp_disconnect(instance);
	if (s->cb.disconnected)
	{
		const char* message = error ? freerdp_get_last_error_string(error) : "";
		s->cb.disconnected(s->user, s->stopping ? 0 : error, message ? message : "");
	}
	return error;
}

/* ---------------------------------------------------------------- API */

RB_API const char* rb_version(void)
{
	return freerdp_get_version_string();
}

RB_API rb_session* rb_create(const rb_callbacks* callbacks, void* user)
{
#if defined(_WIN32)
	/* Sockets need Winsock started once per process (only used by the Windows test build). */
	static LONG wsa_started = 0;
	if (InterlockedCompareExchange(&wsa_started, 1, 0) == 0)
	{
		WSADATA wsa;
		WSAStartup(MAKEWORD(2, 2), &wsa);
	}
#endif
	rb_session* s = calloc(1, sizeof(rb_session));
	if (!s)
		return NULL;
	s->cb = *callbacks;
	s->user = user;
	InitializeCriticalSection(&s->lock);

	RDP_CLIENT_ENTRY_POINTS entry = { 0 };
	entry.Version = RDP_CLIENT_INTERFACE_VERSION;
	entry.Size = sizeof(RDP_CLIENT_ENTRY_POINTS_V1);
	entry.ContextSize = sizeof(rb_context);
	entry.ClientNew = rb_client_new;
	entry.ClientFree = rb_client_free;
	entry.ClientStart = rb_client_start;
	entry.ClientStop = rb_client_stop;
	s->context = freerdp_client_context_new(&entry);
	if (!s->context)
	{
		DeleteCriticalSection(&s->lock);
		free(s);
		return NULL;
	}
	((rb_context*)s->context)->session = s;
	return s;
}

static UINT32 device_scale_for(UINT32 desktop)
{
	/* Windows accepts only 100, 140 or 180 here. */
	if (desktop >= 165)
		return 180;
	if (desktop >= 120)
		return 140;
	return 100;
}

/* Scale of the remote desktop in percent (100 = 1:1). Applies to the next connect and resize. */
RB_API void rb_set_scale(rb_session* s, int percent)
{
	if (!s)
		return;
	if (percent < 100)
		percent = 100;
	if (percent > 500)
		percent = 500;
	s->scale = (UINT32)percent;
}

/* Starts connecting on a new thread. width/height: desktop size in pixels. */
RB_API int rb_connect(rb_session* s, const char* host, int port, const char* username,
                      const char* domain, const char* password, int width, int height,
                      int flags)
{
	if (!s || !host)
		return -1;
	rdpSettings* st = s->context->settings;
	s->ignore_certificate = (flags & RB_IGNORE_CERTIFICATE) != 0;

	BOOL ok = freerdp_settings_set_string(st, FreeRDP_ServerHostname, host) &&
	          freerdp_settings_set_uint32(st, FreeRDP_ServerPort, (UINT32)port) &&
	          freerdp_settings_set_uint32(st, FreeRDP_DesktopWidth, (UINT32)width) &&
	          freerdp_settings_set_uint32(st, FreeRDP_DesktopHeight, (UINT32)height) &&
	          freerdp_settings_set_uint32(st, FreeRDP_ColorDepth, 32) &&
	          freerdp_settings_set_uint32(st, FreeRDP_DesktopScaleFactor, s->scale ? s->scale : 100) &&
	          freerdp_settings_set_uint32(st, FreeRDP_DeviceScaleFactor,
	                                      device_scale_for(s->scale ? s->scale : 100)) &&
	          freerdp_settings_set_bool(st, FreeRDP_SupportGraphicsPipeline, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_GfxH264, FALSE) &&
	          freerdp_settings_set_bool(st, FreeRDP_GfxAVC444, FALSE) &&
	          freerdp_settings_set_bool(st, FreeRDP_RemoteFxCodec, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_SupportDisplayControl, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_DynamicResolutionUpdate, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_RedirectClipboard,
	                                    (flags & RB_REDIRECT_CLIPBOARD) != 0) &&
	          freerdp_settings_set_bool(st, FreeRDP_RedirectDrives, FALSE) &&
	          freerdp_settings_set_bool(st, FreeRDP_RedirectPrinters, FALSE) &&
	          freerdp_settings_set_bool(st, FreeRDP_RedirectSmartCards, FALSE) &&
	          freerdp_settings_set_bool(st, FreeRDP_AutoReconnectionEnabled, TRUE) &&
	          freerdp_settings_set_uint32(st, FreeRDP_AutoReconnectMaxRetries, 20) &&
	          freerdp_settings_set_bool(st, FreeRDP_NetworkAutoDetect, TRUE) &&
	          freerdp_settings_set_uint32(st, FreeRDP_ConnectionType, CONNECTION_TYPE_AUTODETECT) &&
	          freerdp_settings_set_bool(st, FreeRDP_AllowFontSmoothing, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_AllowDesktopComposition, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_DisableWallpaper, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_DisableFullWindowDrag, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_DisableMenuAnims, TRUE) &&
	          freerdp_settings_set_bool(st, FreeRDP_IgnoreCertificate, FALSE) &&
	          freerdp_settings_set_bool(st, FreeRDP_AutoAcceptCertificate, FALSE);
	if (ok && username && *username)
		ok = freerdp_settings_set_string(st, FreeRDP_Username, username);
	if (ok && domain && *domain)
		ok = freerdp_settings_set_string(st, FreeRDP_Domain, domain);
	if (ok && password && *password)
		ok = freerdp_settings_set_string(st, FreeRDP_Password, password);
	if (!ok)
		return -2;

	if (freerdp_client_start(s->context) != 0)
		return -3;
	s->thread = CreateThread(NULL, 0, rb_thread, s, 0, NULL);
	return s->thread ? 0 : -4;
}

/* flags: PTR_FLAGS_* from FreeRDP (move, button down/up, wheel). x/y in desktop pixels. */
RB_API void rb_mouse(rb_session* s, int flags, int x, int y)
{
	if (!s || !s->context || !s->context->input)
		return;
	if (x < 0)
		x = 0;
	if (y < 0)
		y = 0;
	freerdp_input_send_mouse_event(s->context->input, (UINT16)flags, (UINT16)x, (UINT16)y);
}

/* scancode: RDP scancode (0xE0-prefixed keys have KBDEXT set, e.g. 0x11D for right Ctrl). */
RB_API void rb_key(rb_session* s, int scancode, int down)
{
	if (!s || !s->context || !s->context->input)
		return;
	freerdp_input_send_keyboard_event_ex(s->context->input, down ? TRUE : FALSE, FALSE,
	                                     (UINT32)scancode);
}

RB_API void rb_unicode(rb_session* s, int code, int down)
{
	if (!s || !s->context || !s->context->input)
		return;
	freerdp_input_send_unicode_keyboard_event(s->context->input, down ? 0 : KBD_FLAGS_RELEASE,
	                                          (UINT16)code);
}

/* Text copied on the Mac (UTF-8); NULL or "" clears it. Announced to the server at once. */
RB_API void rb_set_clipboard_text(rb_session* s, const char* utf8)
{
	if (!s)
		return;
	EnterCriticalSection(&s->lock);
	free(s->local_text);
	s->local_text = (utf8 && *utf8) ? _strdup(utf8) : NULL;
	const BOOL ready = s->cliprdr_ready && s->cliprdr;
	LeaveCriticalSection(&s->lock);
	report(s, 1, "clipboard: local text %s, channel %s", (utf8 && *utf8) ? "set" : "cleared",
	       ready ? "ready" : "not ready");
	if (ready)
		send_client_format_list(s);
}

/* Ask the server to change the desktop size (needs the display control channel). */
RB_API int rb_resize(rb_session* s, int width, int height)
{
	if (!s)
		return 0;
	EnterCriticalSection(&s->lock);
	DispClientContext* disp = s->disp;
	LeaveCriticalSection(&s->lock);
	if (!disp || width < 200 || height < 200)
		return 0;
	DISPLAY_CONTROL_MONITOR_LAYOUT layout = { 0 };
	layout.Flags = DISPLAY_CONTROL_MONITOR_PRIMARY;
	layout.Width = (UINT32)(width & ~1);
	layout.Height = (UINT32)height;
	layout.Orientation = ORIENTATION_LANDSCAPE;
	layout.DesktopScaleFactor = s->scale ? s->scale : 100;
	layout.DeviceScaleFactor = device_scale_for(layout.DesktopScaleFactor);
	return disp->SendMonitorLayout(disp, 1, &layout) == CHANNEL_RC_OK ? 1 : 0;
}

RB_API void rb_disconnect(rb_session* s)
{
	if (!s || !s->context)
		return;
	InterlockedExchange(&s->stopping, 1);
	freerdp_abort_connect_context(s->context);
}

/* Waits for the session thread to end and frees everything. */
RB_API void rb_free(rb_session* s)
{
	if (!s)
		return;
	if (s->thread)
	{
		rb_disconnect(s);
		WaitForSingleObject(s->thread, INFINITE);
		CloseHandle(s->thread);
	}
	if (s->context)
	{
		freerdp_client_stop(s->context);
		freerdp_client_context_free(s->context);
	}
	free(s->local_text);
	DeleteCriticalSection(&s->lock);
	free(s);
}
