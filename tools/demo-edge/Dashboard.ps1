# Synthetic "server dashboard" shown full screen in each demo remote session, so the sessions look different.
# Everything on it is made up. A ticking clock and uptime show the session stays live while it is hidden.
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$u = $env:USERNAME
$cfg = switch ($u) {
    "demo1" { @{ Title = "FS-01"; Role = "File Server";  Bg = "#0F1A2B"; Panel = "#16263D"; Accent = "#3FB6FF"; Kind = "disks" } }
    "demo2" { @{ Title = "BUILD-02"; Role = "Build Agent"; Bg = "#221812"; Panel = "#33241A"; Accent = "#FF9F43"; Kind = "builds" } }
    default { @{ Title = "DB-03"; Role = "Database";     Bg = "#1A1430"; Panel = "#271E47"; Accent = "#B48CFF"; Kind = "chart" } }
}
$c = { param($h) [System.Drawing.ColorTranslator]::FromHtml($h) }
$bg = & $c $cfg.Bg; $panel = & $c $cfg.Panel; $accent = & $c $cfg.Accent
$fg = [System.Drawing.Color]::FromArgb(235, 240, 245); $muted = [System.Drawing.Color]::FromArgb(150, 165, 180)
$start = Get-Date

$form = New-Object System.Windows.Forms.Form
$form.FormBorderStyle = "None"; $form.WindowState = "Maximized"; $form.TopMost = $true
$form.BackColor = $bg; $form.ShowInTaskbar = $false
$prop = [System.Windows.Forms.Control].GetProperty("DoubleBuffered", [System.Reflection.BindingFlags]"Instance,NonPublic")
$prop.SetValue($form, $true, $null)

$fTitle = New-Object System.Drawing.Font("Segoe UI Semibold", 30)
$fRole = New-Object System.Drawing.Font("Segoe UI", 16)
$fH = New-Object System.Drawing.Font("Segoe UI Semibold", 13)
$fB = New-Object System.Drawing.Font("Segoe UI", 12)
$fBig = New-Object System.Drawing.Font("Segoe UI Light", 34)

function Rr($g, $brush, $x, $y, $w, $h, $r = 12) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc($x, $y, 2*$r, 2*$r, 180, 90); $p.AddArc($x+$w-2*$r, $y, 2*$r, 2*$r, 270, 90)
    $p.AddArc($x+$w-2*$r, $y+$h-2*$r, 2*$r, 2*$r, 0, 90); $p.AddArc($x, $y+$h-2*$r, 2*$r, 2*$r, 90, 90); $p.CloseFigure()
    $g.FillPath($brush, $p); $p.Dispose()
}

$form.Add_Paint({
    param($s, $e)
    $g = $e.Graphics; $g.SmoothingMode = "AntiAlias"; $g.TextRenderingHint = "ClearTypeGridFit"
    $W = $form.ClientSize.Width; $H = $form.ClientSize.Height
    $fgB = New-Object System.Drawing.SolidBrush $fg; $muB = New-Object System.Drawing.SolidBrush $muted
    $acB = New-Object System.Drawing.SolidBrush $accent; $paB = New-Object System.Drawing.SolidBrush $panel
    $m = [int]($W * 0.05)
    # header
    Rr $g $acB $m ($m + 6) 10 64 5
    $g.DrawString($cfg.Title, $fTitle, $fgB, $m + 24, $m - 4)
    $g.DrawString($cfg.Role + "  ·  synthetic demo server", $fRole, $muB, $m + 28, $m + 48)
    $now = Get-Date
    $up = $now - $start
    $clock = $now.ToString("HH:mm:ss")
    $sz = $g.MeasureString($clock, $fBig)
    $g.DrawString($clock, $fBig, $fgB, $W - $m - $sz.Width, $m - 8)
    $ut = "session uptime " + $up.ToString("hh\:mm\:ss")
    $sz2 = $g.MeasureString($ut, $fB)
    $g.DrawString($ut, $fB, $acB, $W - $m - $sz2.Width, $m + 52)

    $top = $m + 120; $ph = $H - $top - $m; $gap = 24
    $w1 = [int](($W - 2*$m - $gap) * 0.62); $w2 = $W - 2*$m - $gap - $w1
    Rr $g $paB $m $top $w1 $ph
    Rr $g $paB ($m + $w1 + $gap) $top $w2 $ph
    $x = $m + 28; $y = $top + 24
    switch ($cfg.Kind) {
        "disks" {
            $g.DrawString("Volumes", $fH, $fgB, $x, $y)
            $vols = @(@("C:  System", 0.42), @("D:  Projects", 0.71), @("E:  Archive", 0.88), @("F:  Scans", 0.23))
            $i = 0
            foreach ($v in $vols) {
                $yy = $y + 50 + $i * 70
                $g.DrawString($v[0], $fB, $fgB, $x, $yy)
                $g.DrawString(("{0:P0}" -f $v[1]), $fB, $muB, $x + $w1 - 120, $yy)
                $bw = $w1 - 56
                Rr $g (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(40, 255, 255, 255))) $x ($yy + 28) $bw 12 6
                Rr $g $acB $x ($yy + 28) ([int]($bw * $v[1])) 12 6
                $i++
            }
            $lines = @("\\fs-01\projects", "\\fs-01\scans", "\\fs-01\archive", "\\fs-01\public")
            $title2 = "Shares"
        }
        "builds" {
            $g.DrawString("Build queue", $fH, $fgB, $x, $y)
            $rows = @(@("#1842  web-frontend", "running", 0.64), @("#1841  api-service", "passed", 1), @("#1840  mobile-app", "passed", 1),
                      @("#1839  web-frontend", "failed", 1), @("#1838  docs", "passed", 1))
            $i = 0
            foreach ($r in $rows) {
                $yy = $y + 50 + $i * 56
                $col = switch ($r[1]) { "running" { $accent } "passed" { [System.Drawing.Color]::FromArgb(80, 200, 120) } default { [System.Drawing.Color]::FromArgb(235, 90, 90) } }
                $g.FillEllipse((New-Object System.Drawing.SolidBrush $col), $x, $yy + 6, 14, 14)
                $g.DrawString($r[0], $fB, $fgB, $x + 28, $yy)
                $g.DrawString($r[1], $fB, $muB, $x + $w1 - 140, $yy)
                if ($r[1] -eq "running") {
                    $p = 0.5 + 0.45 * [Math]::Sin(($now - $start).TotalSeconds / 3)
                    Rr $g $acB ($x + 28) ($yy + 30) ([int](($w1 - 90) * $p)) 6 3
                }
                $i++
            }
            $lines = @("agent: online", "queue: 1 running", "cache: 18.4 GB", "last deploy: 09:42")
            $title2 = "Agent"
        }
        default {
            $g.DrawString("Queries per second", $fH, $fgB, $x, $y)
            $cw = $w1 - 56; $ch = $ph - 110; $cy = $y + 50
            $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(40, 255, 255, 255)), 1
            for ($k = 0; $k -le 4; $k++) { $g.DrawLine($pen, $x, $cy + $ch * $k / 4, $x + $cw, $cy + $ch * $k / 4) }
            $t = ($now - $start).TotalSeconds
            $pts = for ($k = 0; $k -le 60; $k++) {
                $v = 0.5 + 0.25 * [Math]::Sin(($k + $t) / 5) + 0.12 * [Math]::Sin(($k + $t) / 1.7)
                New-Object System.Drawing.PointF ([single]($x + $cw * $k / 60)), ([single]($cy + $ch * (1 - $v)))
            }
            $lp = New-Object System.Drawing.Pen $accent, 3
            $g.DrawLines($lp, [System.Drawing.PointF[]]$pts)
            $lines = @("connections: 128", "replication: healthy", "size: 42.7 GB", "backup: 02:00 daily")
            $title2 = "Status"
        }
    }
    $x2 = $m + $w1 + $gap + 28
    $g.DrawString($title2, $fH, $fgB, $x2, $y)
    $i = 0
    foreach ($l in $lines) { $g.DrawString($l, $fB, $muB, $x2, $y + 50 + $i * 40); $i++ }
})
$form.Add_Resize({ $form.Invalidate() })
$timer = New-Object System.Windows.Forms.Timer; $timer.Interval = 500
$timer.Add_Tick({ $form.Invalidate() }); $timer.Start()
[System.Windows.Forms.Application]::Run($form)
