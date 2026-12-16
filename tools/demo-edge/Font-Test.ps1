# Temporary: stills of the Turkish home page heading with different heading fonts.
param([Parameter(Mandatory)] [string]$Exe, [Parameter(Mandatory)] [string]$Out)
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
New-Item -ItemType Directory -Force "$Out\stills" | Out-Null
$data = $env:RDPMANAGER_DATA
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$i = 0
foreach ($font in @("", "Segoe UI", "Segoe UI Semibold", "Segoe UI Variable Display Semibold")) {
    $i++
    $env:RDPMANAGER_FONTEXP = $font
    '{ "Language": "tr", "ShowSplash": false, "TileView": true, "Theme": 2 }' | Set-Content "$data\settings.json" -Encoding UTF8
    $app = Start-Process $Exe -PassThru
    Start-Sleep -Seconds 8
    $bmp = New-Object System.Drawing.Bitmap 900, 160
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen(0, 0, 0, 0, $bmp.Size)
    $bmp.Save("$Out\stills\font-$i.png", [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    "$i = '$font'" | Add-Content "$Out\fonts.txt"
    $app.Kill(); Start-Sleep -Seconds 2
}
