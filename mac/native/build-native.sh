#!/usr/bin/env bash
# Builds the built-in RDP engine: FreeRDP (static, only what a desktop client needs) plus the small
# bridge library the app talks to (rdpbridge). Output: mac/native/out/<rid>/librdpbridge.(dylib|so)
#
#   ./build-native.sh osx-arm64 | osx-x64 | linux-x64
#
# macOS needs Xcode command line tools, cmake, ninja and pkg-config (brew install cmake ninja pkgconf);
# OpenSSL is built from source by this script.
# Linux (for development and tests) needs cmake, ninja, a C compiler and libssl-dev.
# FreeRDP is Apache-2.0 licensed; see THIRD-PARTY-NOTICES.md.
set -euo pipefail

RID="${1:?runtime: osx-arm64, osx-x64 or linux-x64}"
FREERDP_VERSION="${FREERDP_VERSION:-3.34.2}"
OPENSSL_VERSION="${OPENSSL_VERSION:-3.5.10}"
HERE="$(cd "$(dirname "$0")" && pwd)"
WORK="${NATIVE_WORK:-$HERE/work}"
SRC="$WORK/FreeRDP-$FREERDP_VERSION"
BUILD="$WORK/build-$RID"
PREFIX="$WORK/prefix-$RID"
OUT="$HERE/out/$RID"

EXTRA=()
case "$RID" in
  osx-arm64|osx-x64)
    ARCH=$([ "$RID" = osx-arm64 ] && echo arm64 || echo x86_64)
    # OpenSSL is built here (static, for macOS 12+) so the app runs on older macOS versions too
    # and never needs Homebrew. OPENSSL_ROOT_DIR can point to another static build instead.
    OPENSSL="${OPENSSL_ROOT_DIR:-$WORK/openssl-$RID}"
    if [ ! -f "$OPENSSL/lib/libcrypto.a" ]; then
      OSSL_SRC="$WORK/openssl-src-$OPENSSL_VERSION"
      [ -d "$OSSL_SRC" ] || git clone --quiet --depth 1 --branch "openssl-$OPENSSL_VERSION" https://github.com/openssl/openssl "$OSSL_SRC"
      OSSL_BUILD="$WORK/openssl-build-$RID"
      rm -rf "$OSSL_BUILD" && mkdir -p "$OSSL_BUILD"
      (cd "$OSSL_BUILD" && "$OSSL_SRC/Configure" "darwin64-$ARCH-cc" no-shared no-tests no-docs no-apps \
         -mmacosx-version-min=12.0 --prefix="$OPENSSL" --libdir=lib && make -j"$(sysctl -n hw.ncpu)" && make install_sw > /dev/null)
    fi
    EXTRA+=(-DCMAKE_OSX_ARCHITECTURES="$ARCH" -DCMAKE_OSX_DEPLOYMENT_TARGET=12.0
            -DOPENSSL_ROOT_DIR="$OPENSSL" -DOPENSSL_USE_STATIC_LIBS=ON -DWITH_CLIENT_MAC=OFF)
    LIBNAME=librdpbridge.dylib ;;
  linux-x64)
    LIBNAME=librdpbridge.so ;;
  *) echo "unknown runtime $RID" >&2; exit 1 ;;
esac

mkdir -p "$WORK" "$OUT"
if [ ! -d "$SRC" ]; then
  git clone --quiet --depth 1 --branch "$FREERDP_VERSION" https://github.com/FreeRDP/FreeRDP "$SRC"
fi

if [ ! -f "$PREFIX/.done" ]; then
  cmake -S "$SRC" -B "$BUILD" -G Ninja \
    -DCMAKE_BUILD_TYPE=Release -DCMAKE_INSTALL_PREFIX="$PREFIX" -DCMAKE_POSITION_INDEPENDENT_CODE=ON \
    -DBUILD_SHARED_LIBS=OFF -DBUILD_TESTING=OFF -DWITH_MANPAGES=OFF \
    -DWITH_CLIENT=ON -DWITH_CLIENT_COMMON=ON -DWITH_CLIENT_CHANNELS=ON -DWITH_CHANNELS=ON \
    -DWITH_SAMPLE=OFF -DWITH_CLIENT_SDL=OFF -DWITH_X11=OFF -DWITH_WAYLAND=OFF \
    -DWITH_SERVER=OFF -DWITH_SHADOW=OFF -DWITH_PROXY=OFF -DWITH_PLATFORM_SERVER=OFF -DWITH_WINPR_TOOLS=OFF \
    -DWITH_FFMPEG=OFF -DWITH_SWSCALE=OFF -DWITH_DSP_FFMPEG=OFF -DWITH_OPENH264=OFF -DWITH_VIDEO_FFMPEG=OFF \
    -DWITH_CUPS=OFF -DWITH_PULSE=OFF -DWITH_ALSA=OFF -DWITH_OSS=OFF -DWITH_PCSC=OFF -DWITH_SMARTCARD=OFF \
    -DWITH_FUSE=OFF -DWITH_JPEG=OFF -DWITH_CAIRO=OFF -DWITH_KRB5=OFF -DWITH_PKCS11=OFF \
    -DWITH_AAD=OFF -DWITH_WEBVIEW=OFF -DWITH_CJSON_REQUIRED=OFF -DWITH_JSON_DISABLED=ON \
    -DWITH_LIBSYSTEMD=OFF -DWITH_FAAC=OFF -DWITH_FAAD2=OFF -DWITH_SOXR=OFF -DWITH_URIPARSER=OFF \
    -DWITH_LAME=OFF -DWITH_OPUS=OFF -DWITH_GSM=OFF -DWITH_SIMD=ON -DWITH_VERBOSE_WINPR_ASSERT=OFF -DWITH_ICU=OFF -DWITH_TIMEZONE_ICU=OFF \
    -DWITH_UNICODE_BUILTIN=ON -DWITH_INTERNAL_RC4=ON -DWITH_INTERNAL_MD4=ON -DWITH_INTERNAL_MD5=ON \
    -DCHANNEL_URBDRC=OFF -DCHANNEL_TSMF=OFF -DCHANNEL_PRINTER=OFF -DCHANNEL_SMARTCARD=OFF \
    -DCHANNEL_AUDIN=OFF -DCHANNEL_SERIAL=OFF -DCHANNEL_PARALLEL=OFF \
    -DCHANNEL_DRIVE=OFF -DCHANNEL_RAIL=OFF -DCHANNEL_RDPECAM=OFF -DCHANNEL_LOCATION=OFF \
    -DCHANNEL_SSHAGENT=OFF -DCHANNEL_TELEMETRY=OFF -DCHANNEL_VIDEO=OFF -DCHANNEL_GEOMETRY=OFF \
    "${EXTRA[@]}"
  cmake --build "$BUILD"
  cmake --install "$BUILD" > /dev/null
  touch "$PREFIX/.done"
fi

export PKG_CONFIG_PATH="$PREFIX/lib/pkgconfig:$PREFIX/lib64/pkgconfig"
CFLAGS=$(pkg-config --cflags freerdp-client3 freerdp3 winpr3)
LIBS=$(pkg-config --static --libs freerdp-client3 freerdp3 winpr3)

case "$RID" in
  osx-*)
    # Link OpenSSL statically: the .dylib next to the .a would make the app need Homebrew at run time.
    LIBS=$(echo " $LIBS " | sed -e "s# -lssl # $OPENSSL/lib/libssl.a #g" -e "s# -lcrypto # $OPENSSL/lib/libcrypto.a #g")
    cc -arch "$ARCH" -mmacosx-version-min=12.0 -O2 -fvisibility=hidden -dynamiclib \
      -install_name @rpath/librdpbridge.dylib $CFLAGS "$HERE/rdpbridge/rdpbridge.c" -o "$OUT/$LIBNAME" \
      -L"$OPENSSL/lib" $LIBS -framework CoreFoundation -framework Foundation -framework Security -framework IOKit -framework AppKit \
      -framework AudioToolbox -framework CoreAudio -framework AVFoundation -framework Carbon \
      -framework SystemConfiguration -framework CoreServices
    # Only system libraries may remain as dependencies.
    if otool -L "$OUT/$LIBNAME" | tail -n +2 | grep -vE "^\s*(/usr/lib/|/System/Library/|@rpath/librdpbridge)"; then
      echo "error: librdpbridge depends on non-system libraries (see above)" >&2
      exit 1
    fi
    ;;
  linux-x64)
    cc -O2 -fPIC -fvisibility=hidden -shared $CFLAGS "$HERE/rdpbridge/rdpbridge.c" -o "$OUT/$LIBNAME" \
      -Wl,--no-undefined $LIBS
    ;;
esac
# Licenses that must travel with the binary (Apache-2.0 asks for a copy).
mkdir -p "$OUT/licenses"
cp "$SRC/LICENSE" "$OUT/licenses/FreeRDP-LICENSE.txt"
if [ -n "${OPENSSL:-}" ] && [ -f "$OPENSSL/LICENSE.txt" ]; then cp "$OPENSSL/LICENSE.txt" "$OUT/licenses/OpenSSL-LICENSE.txt"; fi
echo "Built $OUT/$LIBNAME"
