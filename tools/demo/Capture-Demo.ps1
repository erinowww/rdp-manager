# Records the README screenshots and the demo GIF frames on a disposable Windows machine (GitHub Actions).
# Everything is synthetic: local test users on the same machine, loopback addresses, made-up names.
# Output: $Out\frames\*.jpg (screen recording), $Out\stills\*.png, $Out\markers.txt
param(
    [Parameter(Mandatory)] [string]$Exe,
    [Parameter(Mandatory)] [string]$Out,
    [Parameter(Mandatory)] [string]$Password
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type -Namespace Demo -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
'@
$A = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
New-Item -ItemType Directory -Force "$Out\frames", "$Out\stills" | Out-Null
$markers = "$Out\markers.txt"
$t0 = Get-Date
function Mark($label) { "{0} {1}" -f [int]((Get-Date) - $t0).TotalMilliseconds, $label | Add-Content $markers; Write-Host "[mark] $label" }

# --- screen recorder (background runspace, ~8 fps) ---
$rs = [runspacefactory]::CreateRunspace(); $rs.Open()
$rec = [powershell]::Create(); $rec.Runspace = $rs
[void]$rec.AddScript({
    param($dir, $t0)
    Add-Type -AssemblyName System.Drawing, System.Windows.Forms
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq "image/jpeg"
    $ep = New-Object System.Drawing.Imaging.EncoderParameters 1
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, [long]88)
    while ($true) {
        $ms = [int]((Get-Date) - $t0).TotalMilliseconds
        $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try { $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size) } catch { }
        $p = [System.Windows.Forms.Cursor]::Position
        [System.Windows.Forms.Cursors]::Arrow.Draw($g, (New-Object System.Drawing.Rectangle $p.X, $p.Y, 32, 32))
        $bmp.Save((Join-Path $dir ("{0:D7}.jpg" -f $ms)), $codec, $ep)
        $g.Dispose(); $bmp.Dispose()
        Start-Sleep -Milliseconds 110
    }
}).AddArgument("$Out\frames").AddArgument($t0)
$recHandle = $rec.BeginInvoke()

# --- helpers ---
function Find($root, $id, $timeout = 20) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($A::AutomationIdProperty, $id)
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) { $e = $root.FindFirst($TS::Descendants, $cond); if ($e) { return $e }; Start-Sleep -Milliseconds 200 }
    throw "Element '$id' not found"
}
function FindByName($root, $name, $timeout = 20) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $name)
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) { $e = $root.FindFirst($TS::Descendants, $cond); if ($e) { return $e }; Start-Sleep -Milliseconds 200 }
    throw "Element named '$name' not found"
}
function Window($title, $timeout = 20) {
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) {
        foreach ($w in (AppWindows)) { if ($w.Current.Name -eq $title) { return $w } }
        Start-Sleep -Milliseconds 200
    }
    throw "Window '$title' not found"
}
# Top-level windows of the app, including dialogs that UI Automation lists under their owner window.
function AppWindows {
    $all = @()
    foreach ($w in $A::RootElement.FindAll($TS::Children, [System.Windows.Automation.Condition]::TrueCondition)) {
        if ($w.Current.ProcessId -ne $script:app.Id) { continue }
        $all += $w
        $wc = New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
        foreach ($c in $w.FindAll($TS::Children, $wc)) { $all += $c }
    }
    $all
}
function FindInApp($name, $timeout = 10) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $name)
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) {
        foreach ($w in (AppWindows)) { $e = $w.FindFirst($TS::Descendants, $cond); if ($e) { return $e } }
        Start-Sleep -Milliseconds 200
    }
    throw "Element named '$name' not found in app windows"
}
function Glide($x, $y, $steps = 18) {
    $p = [System.Windows.Forms.Cursor]::Position
    for ($i = 1; $i -le $steps; $i++) {
        [Demo.Win]::SetCursorPos([int]($p.X + ($x - $p.X) * $i / $steps), [int]($p.Y + ($y - $p.Y) * $i / $steps)) | Out-Null
        Start-Sleep -Milliseconds 15
    }
}
function Click($el, [switch]$Double) {
    $r = $el.Current.BoundingRectangle
    Glide ([int]($r.X + $r.Width / 2)) ([int]($r.Y + $r.Height / 2))
    Start-Sleep -Milliseconds 150
    $n = if ($Double) { 2 } else { 1 }
    for ($i = 0; $i -lt $n; $i++) { [Demo.Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); [Demo.Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 60 }
    Start-Sleep -Milliseconds 300
}
function TypeInto($el, $text) {
    Click $el
    foreach ($ch in $text.ToCharArray()) {
        $k = "$ch" -replace '([+^%~(){}\[\]])', '{$1}'
        [System.Windows.Forms.SendKeys]::SendWait($k); Start-Sleep -Milliseconds 55
    }
    Start-Sleep -Milliseconds 250
}
function Bounds($el) {
    # Visible frame only (without the invisible resize border Windows 11 adds around each window).
    $h = [IntPtr]$el.Current.NativeWindowHandle
    $r = New-Object Demo.Win+RECT
    if ($h -ne [IntPtr]::Zero -and [Demo.Win]::DwmGetWindowAttribute($h, 9, [ref]$r, 16) -eq 0) {
        return [System.Drawing.Rectangle]::FromLTRB($r.Left, $r.Top, $r.Right, $r.Bottom)
    }
    $b = $el.Current.BoundingRectangle
    return New-Object System.Drawing.Rectangle ([int]$b.X), ([int]$b.Y), ([int]$b.Width), ([int]$b.Height)
}
function Still($name, $el) {
    Start-Sleep -Milliseconds 400
    $r = Bounds $el
    $bmp = New-Object System.Drawing.Bitmap $r.Width, $r.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($r.X, $r.Y, 0, 0, $bmp.Size)
    $bmp.Save("$Out\stills\$name.png", [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Mark ("rect {0} {1},{2},{3},{4}" -f $name, $r.X, $r.Y, $r.Width, $r.Height)
    Write-Host "[still] $name"
}
function StartApp {
    $script:app = Start-Process $Exe -PassThru
    $end = (Get-Date).AddSeconds(60)
    while ($script:app.MainWindowHandle -eq 0 -and (Get-Date) -lt $end) { Start-Sleep -Milliseconds 300; $script:app.Refresh() }
    Start-Sleep -Seconds 2
    $sb = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $x = [Math]::Max(0, [int](($sb.Width - 1000) / 2)); $y = [Math]::Max(0, [int](($sb.Height - 840) / 2))
    # Tall enough that the dialogs (centred on the window) stay inside the window's frame.
    [Demo.Win]::SetWindowPos($script:app.MainWindowHandle, [IntPtr]::Zero, $x, $y, 1000, 840, 0x0040) | Out-Null
    [Demo.Win]::SetForegroundWindow($script:app.MainWindowHandle) | Out-Null
    Start-Sleep -Seconds 1
    $script:main = $A::FromHandle($script:app.MainWindowHandle)
}

try {
    StartApp
    Mark "start"
    Start-Sleep -Seconds 2
    Still "list-empty-thumbs" $main

    # 1. Add a server
    Mark "add"
    Click (Find $main "AddButton")
    $dlg = Window "New RDP connection"
    TypeInto (Find $dlg "NameBox") "Test VM"
    TypeInto (Find $dlg "HostBox") "127.0.0.3"
    TypeInto (Find $dlg "UserBox") "demo2"
    Click (Find $dlg "SavePasswordCheck")
    TypeInto (Find $dlg "PasswordBox") $Password
    Click (Find $dlg "IgnoreCertCheck")
    Still "new-connection" $dlg
    Click (FindByName $dlg "Save")
    Mark "added"
    Start-Sleep -Seconds 1

    # 2. Connect to the first server
    Mark "connect1"
    Click (FindByName (Find $main "ConnectionList") "File Server") -Double
    Start-Sleep -Seconds 4
    Mark "wait1"
    Start-Sleep -Seconds 50
    Mark "connected1"
    Start-Sleep -Seconds 3

    # The runner image shows a "temporary paging file" notice at every sign-in; dismiss it in the remote session.
    $panes = $main.FindAll($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($A::FrameworkIdProperty, "WinForm")))
    $rdp = $panes | Sort-Object { $_.Current.BoundingRectangle.Width * $_.Current.BoundingRectangle.Height } -Descending | Select-Object -First 1
    if ($rdp) {
        $b = $rdp.Current.BoundingRectangle
        Glide ([int]($b.X + $b.Width / 2)) ([int]($b.Y + $b.Height / 2 - 10))
        [Demo.Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); [Demo.Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
        Start-Sleep -Milliseconds 600
        [System.Windows.Forms.SendKeys]::SendWait("{ENTER}")
        Start-Sleep -Seconds 2
        Glide ([int]($b.X + $b.Width * 0.8)) ([int]($b.Y + $b.Height * 0.4))
        Start-Sleep -Seconds 1
    } else { Write-Host "RDP pane not found" }

    # 3. The hosted Windows runner allows only one remote session next to its console,
    #    so the demo shows one live session (a second one stops at "too many users").
    Still "session" $main
    Start-Sleep -Seconds 2

    # 5. Back to the list: thumbnails
    Click (Find $main "HomeNav")
    Start-Sleep -Seconds 2
    Mark "tiles"
    Still "tile-view" $main
    Start-Sleep -Seconds 2

    # 6. Settings: language switch live
    Mark "settings"
    Click (Find $main "LogoButton")
    Start-Sleep -Milliseconds 600
    Click (FindInApp "Settings")
    $set = Window "Settings"
    Still "settings" $set
    $lang = Find $set "LanguageBox"
    Click $lang; Start-Sleep -Milliseconds 500
    Click (FindInApp "Türkçe" 5); Start-Sleep -Seconds 2
    Mark "turkish"
    Click (Find $set "LanguageBox"); Start-Sleep -Milliseconds 500
    Click (FindInApp "English" 5); Start-Sleep -Seconds 1
    Click (FindByName $set "Cancel")
    Mark "end"
    Start-Sleep -Seconds 1

    # 7. Dark list view still (restart with dark theme and list view)
    $rec.Stop()
    Stop-Process -Id $app.Id -Force; Start-Sleep -Seconds 2
    $sf = Join-Path $env:RDPMANAGER_DATA "settings.json"
    $s = Get-Content $sf -Raw | ConvertFrom-Json
    $s.Theme = 2; $s.TileView = $false
    $s | ConvertTo-Json | Set-Content $sf -Encoding UTF8
    StartApp
    Start-Sleep -Seconds 2
    Still "list-dark" $main
}
finally {
    try { $rec.Stop() } catch { }
    Get-ChildItem "$env:RDPMANAGER_DATA\logs" -ErrorAction SilentlyContinue | Copy-Item -Destination $Out
}
