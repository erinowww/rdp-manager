# Temporary: checks the Display menu's zoom out (50 %, 75 %) against a real Windows RDP session on a
# disposable runner. Synthetic data only. Output: $Out\stills\*.png and the app logs per variant.
param(
    [Parameter(Mandatory)] [string]$Exe,
    [Parameter(Mandatory)] [string]$Out,
    [string[]]$Variants = @("final")
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type -Namespace Demo -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
'@
$A = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
New-Item -ItemType Directory -Force "$Out\stills" | Out-Null
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$SW = $screen.Width; $SH = $screen.Height
$data = $env:RDPMANAGER_DATA

function AppWindows {
    $all = @()
    foreach ($w in $A::RootElement.FindAll($TS::Children, [System.Windows.Automation.Condition]::TrueCondition)) {
        if ($w.Current.ProcessId -ne $script:app.Id) { continue }
        $all += $w
        $wc = New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
        foreach ($c in $w.FindAll($TS::Children, $wc)) { $all += $c }
    }
    # Context menus are top-level popups of the same process.
    $all
}
function FindInApp($prop, $value, $timeout = 15) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($prop, $value)
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) {
        foreach ($w in (AppWindows)) {
            if ($w.Current.Name -eq $value -or $w.Current.AutomationId -eq $value) { return $w }
            $e = $w.FindFirst($TS::Descendants, $cond); if ($e) { return $e }
        }
        Start-Sleep -Milliseconds 200
    }
    throw "Element '$value' not found in app windows"
}
function ClickAt($x, $y, [switch]$Double) {
    [Demo.Win]::SetCursorPos([int]$x, [int]$y) | Out-Null
    Start-Sleep -Milliseconds 150
    [Demo.Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 60; [Demo.Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
    if ($Double) { Start-Sleep -Milliseconds 60; [Demo.Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 60; [Demo.Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero) }
    Start-Sleep -Milliseconds 300
}
function Click($el, [switch]$Double) {
    $r = $el.Current.BoundingRectangle
    ClickAt ($r.X + $r.Width / 2) ($r.Y + $r.Height / 2) -Double:$Double
}
function Still($name) {
    # Park the mouse in a corner of the remote picture so no tooltip covers it.
    $bmp = New-Object System.Drawing.Bitmap $SW, $SH
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen(0, 0, 0, 0, $bmp.Size)
    $bmp.Save("$Out\stills\$name.png", [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host "[still] $name"
}
function SessionId($user) {
    foreach ($line in (qwinsta 2>&1)) { if ($line -match "\s$user\s+(\d+)\s") { return [int]$Matches[1] } }
    return $null
}
function WaitDesktop($user, $timeout = 240) {
    $end = (Get-Date).AddSeconds($timeout)
    while ((Get-Date) -lt $end) {
        $p = Get-Process explorer -IncludeUserName -ErrorAction SilentlyContinue | Where-Object { $_.UserName -like "*\$user" }
        if ($p) { Start-Sleep -Seconds 15; return $true }
        Start-Sleep -Seconds 2
    }
    Write-Host "No desktop for $user`n$(qwinsta | Out-String)"
    return $false
}
function PickScale($label) {
    Click (FindInApp $A::AutomationIdProperty "DisplayButton")
    Start-Sleep -Milliseconds 800
    Click (FindInApp $A::NameProperty $label)
    [Demo.Win]::SetCursorPos($SW - 5, [int]($SH / 2)) | Out-Null
    Start-Sleep -Seconds 7
}

foreach ($v in $Variants) {
    Write-Host "=== variant $v ==="
    $env:RDPMANAGER_SCALEEXP = $v
    Remove-Item "$data\logs" -Recurse -Force -ErrorAction SilentlyContinue
    '{ "Language": "en", "ShowSplash": false, "TileView": true, "FullScreenByDefault": false, "Theme": 2, "EdgeArrows": true, "RemoteScale": 50 }' |
        Set-Content "$data\settings.json" -Encoding UTF8
    $script:app = Start-Process $Exe -PassThru
    try {
        $end = (Get-Date).AddSeconds(60)
        while ($app.MainWindowHandle -eq 0 -and (Get-Date) -lt $end) { Start-Sleep -Milliseconds 300; $app.Refresh() }
        [Demo.Win]::SetForegroundWindow($app.MainWindowHandle) | Out-Null
        Start-Sleep -Seconds 3
        Click (FindInApp $A::NameProperty "File Server") -Double
        if (-not (WaitDesktop "demo1")) { throw "session failed" }
        [Demo.Win]::SetCursorPos($SW - 5, [int]($SH / 2)) | Out-Null
        Start-Sleep -Seconds 3
        Still "v$v-1-connect-50"
        PickScale "75% (zoom out, more fits on screen)"; Still "v$v-2-live-75"
        PickScale "100%"; Still "v$v-3-live-100"
        PickScale "50% (zoom out, more fits on screen)"; Still "v$v-4-live-50"
        Click (FindInApp $A::AutomationIdProperty "FullScreenButton")
        [Demo.Win]::SetCursorPos([int]($SW / 2), [int]($SH / 2)) | Out-Null
        Start-Sleep -Seconds 8
        Still "v$v-5-fullscreen-50"
        # Film leaving and entering full screen at 50 % (a brief cut-off picture was reported there).
        $ff = (Get-Command ffmpeg).Source
        $psi = New-Object System.Diagnostics.ProcessStartInfo $ff
        $psi.Arguments = "-hide_banner -loglevel warning -f gdigrab -framerate 30 -draw_mouse 1 -i desktop -c:v libx264 -preset ultrafast -crf 20 -pix_fmt yuv420p `"$Out\v$v-transitions.mkv`""
        $psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true
        $rec = [System.Diagnostics.Process]::Start($psi)
        Start-Sleep -Seconds 2
        [Demo.Win]::SetCursorPos([int]($SW / 2), 1) | Out-Null
        Start-Sleep -Milliseconds 1200
        Click (FindInApp $A::AutomationIdProperty "ExitButton")
        Write-Host "[t] exit full screen clicked"
        [Demo.Win]::SetCursorPos($SW - 5, [int]($SH / 2)) | Out-Null
        Start-Sleep -Seconds 6
        Still "v$v-6-windowed-again-50"
        Click (FindInApp $A::AutomationIdProperty "FullScreenButton")
        Write-Host "[t] full screen clicked"
        [Demo.Win]::SetCursorPos([int]($SW / 2), [int]($SH / 2)) | Out-Null
        Start-Sleep -Seconds 6
        Still "v$v-7-fullscreen-again-50"
        try { $rec.StandardInput.Write("q"); $rec.StandardInput.Flush(); $rec.WaitForExit(20000) | Out-Null } catch { }
    }
    catch { Write-Host "variant $v failed: $_" }
    finally {
        try { $app.Kill() } catch { }
        Start-Sleep -Seconds 3
        Get-ChildItem "$data\logs" -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName "$Out\v$v-$($_.Name)" }
        $id = SessionId "demo1"
        if ($id) { logoff $id; Start-Sleep -Seconds 10 }
        Write-Host (qwinsta | Out-String)
    }
}
