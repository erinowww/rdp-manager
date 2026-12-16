# Synthetic "server dashboard" shown full screen in the Linux demo sessions (xrdp under WSL on the runner).
# Same look as Dashboard.ps1; everything on it is made up. The clock and uptime keep ticking while the
# session is hidden, which shows the connection stays live.
import getpass
import math
import re
import subprocess
import time
import tkinter as tk

user = getpass.getuser()
CFG = {
    "demo1": dict(title="FS-01", role="File Server", bg="#0F1A2B", panel="#16263D", accent="#3FB6FF", kind="disks"),
    "demo2": dict(title="BUILD-02", role="Build Agent", bg="#221812", panel="#33241A", accent="#FF9F43", kind="builds"),
    "demo3": dict(title="DB-03", role="Database", bg="#1A1430", panel="#271E47", accent="#B48CFF", kind="chart"),
}.get(user, dict(title="SRV", role="Server", bg="#102018", panel="#183024", accent="#4ADE80", kind="chart"))
FG, MUTED = "#EBF0F5", "#96A5B4"
F = "DejaVu Sans"
TR = {
    "File Server": "Dosya Sunucusu", "Build Agent": "Derleme Ajanı", "Database": "Veritabanı",
    "synthetic demo server": "örnek test sunucusu", "session uptime": "oturum süresi",
    "Build queue": "Derleme kuyruğu", "running": "çalışıyor", "passed": "başarılı", "failed": "hatalı",
    "Agent": "Ajan", "agent: online": "ajan: çevrimiçi", "queue: 1 running": "kuyruk: 1 çalışıyor",
    "cache: 18.4 GB": "önbellek: 18,4 GB", "last deploy: 09:42": "son dağıtım: 09:42",
    "Volumes": "Birimler", "Shares": "Paylaşımlar", "Queries per second": "Saniyedeki sorgu",
    "Status": "Durum", "connections: 128": "bağlantı: 128", "replication: healthy": "çoğaltma: sağlıklı",
    "size: 42.7 GB": "boyut: 42,7 GB", "backup: 02:00 daily": "yedek: her gün 02:00",
    "C:  System": "C:  Sistem", "D:  Projects": "D:  Projeler", "E:  Archive": "E:  Arşiv", "F:  Scans": "F:  Taramalar",
}
LANG = "en"


def T(text):
    return TR.get(text, text) if LANG == "tr" else text


def read_lang():
    try:
        with open("/opt/demo/lang") as f:
            return f.read().strip() or "en"
    except OSError:
        return "en"
start = time.time()

root = tk.Tk()
root.overrideredirect(True)
W, H = root.winfo_screenwidth(), root.winfo_screenheight()
root.geometry(f"{W}x{H}+0+0")
cv = tk.Canvas(root, width=W, height=H, bg=CFG["bg"], highlightthickness=0)
cv.pack(fill="both", expand=True)


def rr(x, y, w, h, r, fill):
    cv.create_rectangle(x + r, y, x + w - r, y + h, fill=fill, width=0)
    cv.create_rectangle(x, y + r, x + w, y + h - r, fill=fill, width=0)
    for cx, cy in ((x, y), (x + w - 2 * r, y), (x, y + h - 2 * r), (x + w - 2 * r, y + h - 2 * r)):
        cv.create_oval(cx, cy, cx + 2 * r, cy + 2 * r, fill=fill, width=0)


def screen_size():
    # The remote desktop can change size during the demo (leaving full screen); follow it.
    try:
        out = subprocess.run(["xrandr", "--current"], capture_output=True, text=True, timeout=2).stdout
        m = re.search(r"current (\d+) x (\d+)", out)
        if m:
            return int(m.group(1)), int(m.group(2))
    except Exception:
        pass
    return W, H


def draw():
    global W, H, LANG
    LANG = read_lang()
    w, h = screen_size()
    if (w, h) != (W, H):
        W, H = w, h
        root.geometry(f"{W}x{H}+0+0")
        cv.config(width=W, height=H)
    cv.delete("all")
    now = time.time()
    t = now - start
    m = int(W * 0.05)
    acc = CFG["accent"]
    rr(m, m + 6, 10, 64, 5, acc)
    cv.create_text(m + 26, m - 2, text=CFG["title"], anchor="nw", fill=FG, font=(F, 30, "bold"))
    cv.create_text(m + 30, m + 52, text=T(CFG["role"]) + "  |  " + T("synthetic demo server"), anchor="nw", fill=MUTED, font=(F, 15))
    cv.create_text(W - m, m - 6, text=time.strftime("%H:%M:%S"), anchor="ne", fill=FG, font=(F, 34))
    up = int(t)
    cv.create_text(W - m, m + 54, text=T("session uptime") + f" {up // 3600:02d}:{up % 3600 // 60:02d}:{up % 60:02d}",
                   anchor="ne", fill=acc, font=(F, 12))
    top = m + 120
    ph = H - top - m
    gap = 24
    w1 = int((W - 2 * m - gap) * 0.62)
    w2 = W - 2 * m - gap - w1
    rr(m, top, w1, ph, 12, CFG["panel"])
    rr(m + w1 + gap, top, w2, ph, 12, CFG["panel"])
    x, y = m + 28, top + 24
    if CFG["kind"] == "builds":
        cv.create_text(x, y, text=T("Build queue"), anchor="nw", fill=FG, font=(F, 13, "bold"))
        rows = [("#1842  web-frontend", "running"), ("#1841  api-service", "passed"), ("#1840  mobile-app", "passed"),
                ("#1839  web-frontend", "failed"), ("#1838  docs", "passed")]
        for i, (name, st) in enumerate(rows):
            yy = y + 50 + i * 56
            col = acc if st == "running" else ("#50C878" if st == "passed" else "#EB5A5A")
            cv.create_oval(x, yy + 6, x + 14, yy + 20, fill=col, width=0)
            cv.create_text(x + 28, yy, text=name, anchor="nw", fill=FG, font=(F, 12))
            cv.create_text(x + w1 - 140, yy, text=T(st), anchor="nw", fill=MUTED, font=(F, 12))
            if st == "running":
                p = 0.5 + 0.45 * math.sin(t / 3)
                rr(x + 28, yy + 30, max(8, int((w1 - 90) * p)), 6, 3, acc)
        lines, title2 = [T(v) for v in ["agent: online", "queue: 1 running", "cache: 18.4 GB", "last deploy: 09:42"]], T("Agent")
    elif CFG["kind"] == "disks":
        cv.create_text(x, y, text=T("Volumes"), anchor="nw", fill=FG, font=(F, 13, "bold"))
        vols = [("C:  System", 0.42), ("D:  Projects", 0.71), ("E:  Archive", 0.88), ("F:  Scans", 0.23)]
        bw = w1 - 56
        for i, (name, frac) in enumerate(vols):
            yy = y + 50 + i * 70
            cv.create_text(x, yy, text=T(name), anchor="nw", fill=FG, font=(F, 12))
            cv.create_text(x + bw, yy, text=f"{frac:.0%}", anchor="ne", fill=MUTED, font=(F, 12))
            rr(x, yy + 28, bw, 12, 6, "#2A3A52")
            rr(x, yy + 28, int(bw * frac), 12, 6, acc)
        lines, title2 = ["\\\\fs-01\\projects", "\\\\fs-01\\scans", "\\\\fs-01\\archive", "\\\\fs-01\\public"], T("Shares")
    else:
        cv.create_text(x, y, text=T("Queries per second"), anchor="nw", fill=FG, font=(F, 13, "bold"))
        cw, ch, cy = w1 - 56, ph - 110, y + 50
        for k in range(5):
            cv.create_line(x, cy + ch * k / 4, x + cw, cy + ch * k / 4, fill="#3A3358")
        pts = []
        for k in range(61):
            v = 0.5 + 0.25 * math.sin((k + t) / 5) + 0.12 * math.sin((k + t) / 1.7)
            pts += [x + cw * k / 60, cy + ch * (1 - v)]
        cv.create_line(*pts, fill=acc, width=3, smooth=True)
        lines, title2 = [T(v) for v in ["connections: 128", "replication: healthy", "size: 42.7 GB", "backup: 02:00 daily"]], T("Status")
    x2 = m + w1 + gap + 28
    cv.create_text(x2, y, text=title2, anchor="nw", fill=FG, font=(F, 13, "bold"))
    for i, line in enumerate(lines):
        cv.create_text(x2, y + 50 + i * 40, text=line, anchor="nw", fill=MUTED, font=(F, 12))
    root.after(500, draw)


draw()
root.mainloop()
