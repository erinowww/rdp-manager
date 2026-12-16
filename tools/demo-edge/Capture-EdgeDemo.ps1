# Records the full-screen edge-arrow demo on a disposable Windows machine (GitHub Actions).
# Everything is synthetic: local test users on this machine, loopback addresses, made-up server names.
# Output: $Out\screen.mkv (ffmpeg gdigrab recording), $Out\markers.txt (ms since recording start), $Out\stills\*.png
param(
    [Parameter(Mandatory)] [string]$Exe,
    [Parameter(Mandatory)] [string]$Out,
    [ValidateSet("en", "tr")] [string]$Lang = "en"
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type -Namespace Demo -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
'@
$A = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
New-Item -ItemType Directory -Force "$Out\stills" | Out-Null
# Made-up connections in the interface language; the demo dashboards switch language too.
$N = if ($Lang -eq "tr") { @("Dosya Sunucusu", "Derleme Ajanı", "Veritabanı", "Yedek NAS") } else { @("File Server", "Build Agent", "Database", "Backup NAS") }
$idp = if ($Lang -eq "tr") { "1" } else { "0" }
$data = $env:RDPMANAGER_DATA
$conns = @(
    @{ Id = "0f3c6a50-2b1e-4c55-9a51-6d1b7f0a20${idp}1"; Name = $N[0]; Host = "127.0.0.2"; Port = 3390; Username = "demo1"; SavePassword = $true; FullScreen = $true; IgnoreCertificateWarning = $true; IsFavorite = $true; CreatedAt = "2026-11-02T09:00:00"; LastConnectedAt = "2026-12-15T16:40:00" },
    @{ Id = "0f3c6a50-2b1e-4c55-9a51-6d1b7f0a20${idp}2"; Name = $N[1]; Host = "127.0.0.3"; Port = 3390; Username = "demo2"; SavePassword = $true; FullScreen = $true; IgnoreCertificateWarning = $true; IsFavorite = $false; CreatedAt = "2026-11-05T10:00:00"; LastConnectedAt = "2026-12-14T11:15:00" },
    @{ Id = "0f3c6a50-2b1e-4c55-9a51-6d1b7f0a20${idp}3"; Name = $N[2]; Host = "127.0.0.4"; Port = 3390; Username = "demo3"; SavePassword = $true; FullScreen = $true; IgnoreCertificateWarning = $true; IsFavorite = $false; CreatedAt = "2026-11-06T10:00:00"; LastConnectedAt = "2026-12-13T09:05:00" },
    @{ Id = "0f3c6a50-2b1e-4c55-9a51-6d1b7f0a20${idp}4"; Name = $N[3]; Host = "10.0.40.12"; Port = 3389; Username = "backup"; SavePassword = $false; FullScreen = $true; IgnoreCertificateWarning = $false; IsFavorite = $false; CreatedAt = "2026-11-08T10:00:00"; LastConnectedAt = "2026-12-01T08:30:00" }
)
ConvertTo-Json $conns -Depth 3 | Set-Content "$data\connections.json" -Encoding UTF8
function Settings($tile, $theme) {
    ('{ "Language": "' + $Lang + '", "ShowSplash": false, "TileView": ' + $tile + ', "FullScreenByDefault": true, "Theme": ' + $theme + ', "EdgeArrows": true }') |
        Set-Content "$data\settings.json" -Encoding UTF8
}
Settings "true" 2
wsl.exe -d Ubuntu-24.04 -u root -- bash -c "echo $Lang > /opt/demo/lang" 2>$null
# Make sure the demo RDP servers (xrdp in WSL) are running; WSL may have stopped them.
wsl.exe -d Ubuntu-24.04 -u root -- bash -c "pgrep -x xrdp-sesman >/dev/null || /usr/sbin/xrdp-sesman; pgrep -x xrdp >/dev/null || /usr/sbin/xrdp; sleep 2; pgrep -a xrdp"
$markers = "$Out\markers.txt"
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$SW = $screen.Width; $SH = $screen.Height

# --- recorder: ffmpeg at 30 fps; Matroska survives an abrupt stop ---
$ff = (Get-Command ffmpeg).Source
$psi = New-Object System.Diagnostics.ProcessStartInfo $ff
$psi.Arguments = "-hide_banner -loglevel warning -f gdigrab -framerate 30 -draw_mouse 1 -i desktop -c:v libx264 -preset ultrafast -crf 16 -pix_fmt yuv420p `"$Out\screen.mkv`""
$psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true
$rec = [System.Diagnostics.Process]::Start($psi)
Start-Sleep -Milliseconds 1500
$t0 = Get-Date
function Mark($label) { "{0} {1}" -f [int]((Get-Date) - $t0).TotalMilliseconds, $label | Add-Content $markers; Write-Host "[mark] $label" }

function AppWindows {
    $all = @()
    foreach ($w in $A::RootElement.FindAll($TS::Children, [System.Windows.Automation.Condition]::TrueCondition)) {
        if ($w.Current.ProcessId -ne $script:app.Id) { continue }
        $all += $w
        # Owned windows (full-screen bar, edge arrows, menus) are listed under their owner.
        $wc = New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
        foreach ($c in $w.FindAll($TS::Children, $wc)) { $all += $c }
    }
    $all
}
function Find($root, $id, $timeout = 20) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($A::AutomationIdProperty, $id)
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) { $e = $root.FindFirst($TS::Descendants, $cond); if ($e) { return $e }; Start-Sleep -Milliseconds 200 }
    throw "Element '$id' not found"
}
function FindInApp($prop, $value, $timeout = 10) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($prop, $value)
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) {
        foreach ($w in (AppWindows)) { $e = $w.FindFirst($TS::Descendants, $cond); if ($e) { return $e } }
        Start-Sleep -Milliseconds 200
    }
    throw "Element '$value' not found in app windows"
}
# Smooth, eased mouse movement (looks natural in the GIF).
function Glide($x, $y, $ms = 600) {
    $p = [System.Windows.Forms.Cursor]::Position
    $steps = [Math]::Max(8, [int]($ms / 12))
    for ($i = 1; $i -le $steps; $i++) {
        $t = $i / $steps; $e = 0.5 - 0.5 * [Math]::Cos([Math]::PI * $t)
        [Demo.Win]::SetCursorPos([int]($p.X + ($x - $p.X) * $e), [int]($p.Y + ($y - $p.Y) * $e)) | Out-Null
        Start-Sleep -Milliseconds 12
    }
}
function ClickHere { [Demo.Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 70; [Demo.Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero) }
function Click($el, [switch]$Double, $ms = 600) {
    $r = $el.Current.BoundingRectangle
    Glide ([int]($r.X + $r.Width / 2)) ([int]($r.Y + $r.Height / 2)) $ms
    Start-Sleep -Milliseconds 200
    ClickHere
    if ($Double) { Start-Sleep -Milliseconds 60; ClickHere }
    Start-Sleep -Milliseconds 300
}
function Still($name) {
    $bmp = New-Object System.Drawing.Bitmap $SW, $SH
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen(0, 0, 0, 0, $bmp.Size)
    $bmp.Save("$Out\stills\$name.png", [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}
function Sessions { (qwinsta 2>&1 | Out-String).Trim() }
# Wait until a demo user's session shell has started (the dashboard needs a few more seconds).
function WaitLogon($user, $timeout = 150) {
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) {
        $q = qwinsta 2>&1 | Out-String
        if ($q -match "\s$user\s+\d+\s+Active") { Start-Sleep -Seconds 12; return $true }
        # Linux demo servers (xrdp in WSL): ready once the dashboard runs.
        $l = wsl.exe -d Ubuntu-24.04 -u root -- pgrep -u $user -f dash.py 2>$null
        if ($l) { Start-Sleep -Seconds 4; return $true }
        Start-Sleep -Seconds 2
    }
    Write-Host "Session for $user did not become active:`n$(Sessions)"
    return $false
}
# Open another saved connection from the full-screen top bar (+ menu).
function OpenFromBar($name) {
    $r = New-Object Demo.Win+RECT; [Demo.Win]::GetWindowRect($app.MainWindowHandle, [ref]$r) | Out-Null
    Glide ([int](($r.Left + $r.Right) / 2 - 60)) ($r.Top + 2) 700
    Start-Sleep -Milliseconds 900
    Click (FindInApp $A::AutomationIdProperty "NewButton") -ms 400
    Start-Sleep -Milliseconds 700
    Click (FindInApp $A::NameProperty $name) -ms 500
}
# Rest at an edge until the arrow slides in, then click it.
function UseArrow($side, $y, $clicks = 1) {
    $x = if ($side -eq "left") { 0 } else { $SW - 1 }
    $inX = if ($side -eq "left") { $SW * 0.12 } else { $SW * 0.88 }
    Glide ([int]$inX) $y 500
    Start-Sleep -Milliseconds 400
    Glide $x $y 700
    Start-Sleep -Milliseconds 1100
    Mark "arrow-$side"
    Still "arrow-$side"
    # The arrow is ~60 px wide from the edge; nudge onto it.
    $ax = if ($side -eq "left") { 30 } else { $SW - 31 }
    Glide $ax $y 250
    Start-Sleep -Milliseconds 500
    for ($i = 0; $i -lt $clicks; $i++) {
        ClickHere
        Mark "arrow-click-$side"
        Start-Sleep -Milliseconds 1700
    }
}

try {
    $script:app = Start-Process $Exe -PassThru
    $end = (Get-Date).AddSeconds(60)
    while ($app.MainWindowHandle -eq 0 -and (Get-Date) -lt $end) { Start-Sleep -Milliseconds 300; $app.Refresh() }
    # The app opens maximized by itself; moving it from outside would confuse its saved window position.
    [Demo.Win]::SetForegroundWindow($app.MainWindowHandle) | Out-Null
    $main = $A::FromHandle($app.MainWindowHandle)
    Glide ([int]($SW / 2)) ([int]($SH / 2)) 300
    Start-Sleep -Seconds 2
    Mark "intro"
    Start-Sleep -Seconds 2

    # 1. Connect to the first server from the tile view; it opens full screen.
    $list = Find $main "ConnectionList"
    Click (FindInApp $A::NameProperty $N[0]) -Double -ms 900
    Mark "connect-1"
    if (-not (WaitLogon "demo1")) { throw "first session failed" }
    Mark "ready-1"
    $r = New-Object Demo.Win+RECT; [Demo.Win]::GetWindowRect($app.MainWindowHandle, [ref]$r) | Out-Null
    Write-Host "Main window in full screen: $($r.Left),$($r.Top) - $($r.Right),$($r.Bottom) (screen ${SW}x${SH})"
    Start-Sleep -Seconds 2

    # 2. Two more servers from the top bar.
    OpenFromBar $N[1]
    Mark "connect-2"
    $ok2 = WaitLogon "demo2"
    Mark "ready-2"
    Start-Sleep -Seconds 1
    OpenFromBar $N[2]
    Mark "connect-3"
    $ok3 = WaitLogon "demo3"
    Mark "ready-3"
    Write-Host "Sessions after connecting:`n$(Sessions)"
    Start-Sleep -Seconds 2
    Glide ([int]($SW / 2)) ([int]($SH / 2)) 500
    Start-Sleep -Seconds 1

    # 3. The feature: edge arrows. Now on the last session; go back twice, then forward twice.
    Mark "edge-start"
    UseArrow "left" ([int]($SH * 0.5)) 2
    Glide ([int]($SW * 0.5)) ([int]($SH * 0.55)) 700
    Start-Sleep -Seconds 1
    UseArrow "right" ([int]($SH * 0.45)) 2
    Glide ([int]($SW * 0.5)) ([int]($SH * 0.5)) 700
    Start-Sleep -Seconds 1
    Mark "edge-end"

    # 4. The top bar shows all live sessions.
    Glide ([int]($SW / 2)) 2 700
    Start-Sleep -Seconds 2
    Still "bar"
    Mark "bar"
    Mark "end"

    # 5. Leave full screen: the sessions stay open in the sidebar; the Display menu sets the remote scale.
    Click (FindInApp $A::AutomationIdProperty "ExitButton") -ms 500
    Mark "windowed"
    Glide ([int]($SW * 0.6)) ([int]($SH * 0.55)) 600
    Start-Sleep -Seconds 3
    # Sidebar entry of the first session (its text is e.g. "1  File Server").
    $item = $null
    foreach ($w in (AppWindows)) {
        foreach ($e in $w.FindAll($TS::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            $r = $e.Current.BoundingRectangle
            if ($e.Current.Name -like "*$($N[0])*" -and $r.X -lt 260 -and $r.Width -gt 0) { $item = $e; break }
        }
        if ($item) { break }
    }
    if ($item) { Click $item -ms 700 } else { Write-Host "sidebar item not found"; Glide 110 182 700; ClickHere }
    Mark "sidebar-switch"
    Start-Sleep -Seconds 2
    Click (FindInApp $A::AutomationIdProperty "DisplayButton") -ms 700
    Mark "display-menu"
    Start-Sleep -Milliseconds 2500
    Still "display-menu"
    [System.Windows.Forms.SendKeys]::SendWait("{ESC}")
    Glide ([int]($SW * 0.6)) ([int]($SH * 0.55)) 600
    Start-Sleep -Seconds 1
    Mark "finish"

    # 6. Screenshots for the documentation (sessions are left; tiles show their last picture).
    function Relaunch($tile, $theme) {
        try { $script:app.Kill() } catch { }
        Start-Sleep -Seconds 2
        Settings $tile $theme
        $script:app = Start-Process $Exe -PassThru
        $end = (Get-Date).AddSeconds(60)
        while ($script:app.MainWindowHandle -eq 0 -and (Get-Date) -lt $end) { Start-Sleep -Milliseconds 300; $script:app.Refresh() }
        [Demo.Win]::SetForegroundWindow($script:app.MainWindowHandle) | Out-Null
        [Demo.Win]::SetCursorPos($SW - 2, $SH - 2) | Out-Null
        Start-Sleep -Seconds 4
    }
    Relaunch "true" 1
    Still "shot-tiles"
    Relaunch "false" 2
    Still "shot-list-dark"
    Relaunch "true" 1
    Click (FindInApp $A::AutomationIdProperty "AddButton") -ms 300
    Start-Sleep -Seconds 2
    [Demo.Win]::SetCursorPos($SW - 2, $SH - 2) | Out-Null
    Start-Sleep -Milliseconds 500
    $dlg = $null
    foreach ($w in (AppWindows)) { if ($w.Current.NativeWindowHandle -ne [int]$script:app.MainWindowHandle -and $w.Current.BoundingRectangle.Width -gt 200) { $dlg = $w } }
    Still "shot-new-connection"
    if ($dlg) { $r = $dlg.Current.BoundingRectangle; "$([int]$r.X) $([int]$r.Y) $([int]$r.Width) $([int]$r.Height)" | Set-Content "$Out\dialog-rect.txt" }
    [System.Windows.Forms.SendKeys]::SendWait("{ESC}")
}
finally {
    Write-Host "Final sessions:`n$(Sessions)"
    try { $rec.StandardInput.Write("q"); $rec.StandardInput.Flush(); $rec.WaitForExit(20000) | Out-Null } catch { }
    if (-not $rec.HasExited) { $rec.Kill() }
    Get-ChildItem "$env:RDPMANAGER_DATA\logs" -ErrorAction SilentlyContinue | Copy-Item -Destination $Out
}
