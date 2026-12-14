<#
.SYNOPSIS
  Measures memory, CPU and handle use of a running RDP Manager and writes CSV and Markdown reports.

.DESCRIPTION
  Optional and independent of the app: it only reads the process counters Windows already exposes and,
  if the app was started with RDPMANAGER_PERFLOG=1, the app's own local log file. Nothing is sent anywhere.
  Works in Windows PowerShell 5.1 and PowerShell 7.

  Scenarios (use -Scenario; the script does not open or close sessions itself, you do that in the app):
    Idle          app open, no sessions
    Sessions1     1 open session
    Sessions5     5 open sessions
    Sessions10    10 open sessions
    Sessions20    20 open sessions
    MaxTested     as many sessions as you can open; give the number with -TargetSessions
    LongRun       several sessions left open for a long time (e.g. -Minutes 120) to see memory drift
    ConnectChurn  connect and disconnect sessions repeatedly during the run (leak check)
    Custom        anything else; describe it with -Label

  Output (in -OutputDir):
    <name>-samples.csv    one row per sample
    <name>-switches.csv   session switch times from the app log (only with RDPMANAGER_PERFLOG=1)
    <name>-summary.md     Markdown summary; values that could not be measured are left empty

  Example:
    $env:RDPMANAGER_PERFLOG = "1"; Start-Process .\RDPManager.exe
    powershell -ExecutionPolicy Bypass -File tools\Measure-RdpManager.ps1 -Scenario Sessions5 -Minutes 10
  See docs/PERFORMANCE.md (English) and docs/OLCUM-REHBERI.md (Turkish) for the full procedure.
#>
param(
    [ValidateSet("Idle", "Sessions1", "Sessions5", "Sessions10", "Sessions20", "MaxTested", "LongRun", "ConnectChurn", "Custom")]
    [string]$Scenario = "Custom",
    [double]$Minutes = 5,
    [double]$IntervalSeconds = 2,
    [string]$Label = "",
    [int]$TargetSessions = -1,
    [string]$ProcessName = "RDPManager",
    [string]$OutputDir = (Get-Location).Path,
    [string]$LogDir = ""
)
$ErrorActionPreference = "Stop"

$targets = @{ Idle = 0; Sessions1 = 1; Sessions5 = 5; Sessions10 = 10; Sessions20 = 20 }
if ($TargetSessions -lt 0 -and $targets.ContainsKey($Scenario)) { $TargetSessions = $targets[$Scenario] }

if (-not $LogDir) {
    $dataRoot = if ($env:RDPMANAGER_DATA) { $env:RDPMANAGER_DATA } else { Join-Path $env:APPDATA "RdpManager" }
    $LogDir = Join-Path $dataRoot "logs"
}

Add-Type -Namespace Native -Name User32 -MemberDefinition @'
[DllImport("user32.dll")] public static extern uint GetGuiResources(IntPtr hProcess, uint uiFlags);
'@

$p = Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $p) { throw "Process '$ProcessName' is not running. Start RDP Manager first." }

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$stamp = "{0:yyyyMMdd-HHmmss}" -f (Get-Date)
$base = Join-Path $OutputDir ("rdpmanager-{0}-{1}" -f $Scenario.ToLowerInvariant(), $stamp)

# --- log reading: PERF lines written by the app while this script runs ---
$perfPattern = '^(?<t>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}) \[PERF \] (?<m>.*)$'
function Get-PerfLines([datetime]$since) {
    if (-not (Test-Path $LogDir)) { return @() }
    $files = Get-ChildItem -Path $LogDir -Filter "app-*.log" | Where-Object { $_.LastWriteTime -ge $since.AddMinutes(-1) }
    foreach ($f in $files) {
        foreach ($line in [IO.File]::ReadAllLines($f.FullName)) {
            $m = [regex]::Match($line, $perfPattern)
            if (-not $m.Success) { continue }
            $t = [datetime]::ParseExact($m.Groups["t"].Value, "yyyy-MM-dd HH:mm:ss", $null)
            if ($t -ge $since.AddSeconds(-1)) { [pscustomobject]@{ Time = $t; Text = $m.Groups["m"].Value } }
        }
    }
}
function Get-Field([string]$text, [string]$name) {
    $m = [regex]::Match($text, "(?:^| )$name=(\S+)")
    if ($m.Success) { $m.Groups[1].Value } else { $null }
}
# Open-session count right now: from the latest PERF line that carries "sessions=".
$sessionsBefore = $null
$earlier = @(Get-PerfLines ((Get-Date).AddDays(-1)) | Where-Object { Get-Field $_.Text "sessions" })
if ($earlier.Count -gt 0) { $sessionsBefore = [int](Get-Field $earlier[-1].Text "sessions") }

$cores = [Environment]::ProcessorCount
$start = Get-Date
$end = $start.AddMinutes($Minutes)
$rows = New-Object System.Collections.Generic.List[object]
$p.Refresh()
$lastCpu = $p.TotalProcessorTime
$lastTime = Get-Date
$sessions = $sessionsBefore

Write-Host "Scenario $Scenario, PID $($p.Id), every $IntervalSeconds s for $Minutes min"
if (-not $env:RDPMANAGER_PERFLOG -and -not (Get-PerfLines $start.AddMinutes(-10))) {
    Write-Host "Note: no PERF lines found. Start the app with RDPMANAGER_PERFLOG=1 to record session counts and switch times."
}
while ((Get-Date) -lt $end -and -not $p.HasExited) {
    Start-Sleep -Seconds $IntervalSeconds
    $p.Refresh()
    $now = Get-Date
    $cpu = $p.TotalProcessorTime
    $cpuPercent = 100 * ($cpu - $lastCpu).TotalMilliseconds / (($now - $lastTime).TotalMilliseconds * $cores)
    $lastCpu = $cpu; $lastTime = $now
    $latest = @(Get-PerfLines $start | Where-Object { Get-Field $_.Text "sessions" })
    if ($latest.Count -gt 0) { $sessions = [int](Get-Field $latest[-1].Text "sessions") }
    $row = [pscustomobject]@{
        Time         = $now.ToString("yyyy-MM-dd HH:mm:ss")
        ElapsedSec   = [math]::Round(($now - $start).TotalSeconds, 0)
        Scenario     = $Scenario
        Label        = $Label
        Sessions     = $sessions
        PrivateMB    = [math]::Round($p.PrivateMemorySize64 / 1MB, 1)
        WorkingSetMB = [math]::Round($p.WorkingSet64 / 1MB, 1)
        CpuPercent   = [math]::Round($cpuPercent, 2)
        Handles      = $p.HandleCount
        GdiObjects   = [Native.User32]::GetGuiResources($p.Handle, 0)
        UserObjects  = [Native.User32]::GetGuiResources($p.Handle, 1)
        Threads      = $p.Threads.Count
    }
    $rows.Add($row)
    Write-Host ("{0}  sessions {1,3}  private {2,7} MB  ws {3,7} MB  cpu {4,6} %  handles {5,5}  gdi {6,5}" -f `
        $row.Time.Substring(11), $(if ($null -eq $sessions) { "?" } else { $sessions }), $row.PrivateMB, $row.WorkingSetMB,
        $row.CpuPercent, $row.Handles, $row.GdiObjects)
}
$stop = Get-Date
$exited = $p.HasExited

# --- write CSV files ---
$samplesCsv = "$base-samples.csv"
$rows | Export-Csv -Path $samplesCsv -NoTypeInformation -Encoding UTF8

$perf = @(Get-PerfLines $start | Where-Object { $_.Time -le $stop.AddSeconds(1) })
$switches = @($perf | Where-Object { Get-Field $_.Text "switch_ms" } | ForEach-Object {
    [pscustomobject]@{
        Time      = $_.Time.ToString("yyyy-MM-dd HH:mm:ss")
        SwitchMs  = [int](Get-Field $_.Text "switch_ms")
        Sessions  = Get-Field $_.Text "sessions"
    }
})
$switchesCsv = "$base-switches.csv"
$switches | Export-Csv -Path $switchesCsv -NoTypeInformation -Encoding UTF8
$connects = @($perf | Where-Object { (Get-Field $_.Text "event") -eq "connect" }).Count
$closes = @($perf | Where-Object { (Get-Field $_.Text "event") -eq "close" }).Count
$swipes = @($perf | Where-Object { $_.Text -like "swipe *" }).Count

# --- summary helpers: empty string when there is nothing measured ---
function Fmt($v, [string]$f = "N1") { if ($null -eq $v) { "" } else { ("{0:$f}" -f $v) } }
function Stat($name) {
    if ($rows.Count -eq 0) { return $null }
    $m = $rows | Measure-Object $name -Average -Maximum -Minimum
    [pscustomobject]@{ Avg = $m.Average; Min = $m.Minimum; Max = $m.Maximum; First = $rows[0].$name; Last = $rows[-1].$name }
}
function Percentile([double[]]$values, [double]$p) {
    if ($values.Count -eq 0) { return $null }
    $sorted = $values | Sort-Object
    $sorted[[math]::Min($sorted.Count - 1, [math]::Ceiling($p * $sorted.Count) - 1)]
}
# Memory drift per hour: least-squares slope of private memory over elapsed time (needs >= 2 samples spanning >= 1 min).
function Slope-PerHour($name) {
    if ($rows.Count -lt 2 -or $rows[-1].ElapsedSec -lt 60) { return $null }
    $n = $rows.Count; $sx = 0.0; $sy = 0.0; $sxx = 0.0; $sxy = 0.0
    foreach ($r in $rows) { $x = [double]$r.ElapsedSec; $y = [double]$r.$name; $sx += $x; $sy += $y; $sxx += $x * $x; $sxy += $x * $y }
    $d = $n * $sxx - $sx * $sx
    if ($d -eq 0) { return $null }
    3600 * ($n * $sxy - $sx * $sy) / $d
}

$exe = $null
try { $exe = $p.MainModule.FileVersionInfo } catch { }
$os = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
$cpuName = (Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1).Name

$pm = Stat "PrivateMB"; $ws = Stat "WorkingSetMB"; $cp = Stat "CpuPercent"
$hd = Stat "Handles"; $gd = Stat "GdiObjects"; $us = Stat "UserObjects"; $th = Stat "Threads"
$sw = [double[]]@($switches | ForEach-Object { $_.SwitchMs })
$observed = @($rows | Where-Object { $null -ne $_.Sessions } | ForEach-Object { $_.Sessions } | Sort-Object -Unique)

$md = New-Object System.Collections.Generic.List[string]
$md.Add("# RDP Manager measurement: $Scenario")
$md.Add("")
$md.Add("Only measured values are shown. An empty cell means the value could not be measured in this run.")
$md.Add("")
$md.Add("| Item | Value |")
$md.Add("| --- | --- |")
$md.Add("| Scenario | $Scenario |")
$md.Add("| Label | $Label |")
$md.Add("| Start / end | $($start.ToString('yyyy-MM-dd HH:mm:ss')) / $($stop.ToString('yyyy-MM-dd HH:mm:ss')) |")
$md.Add("| Samples (interval) | $($rows.Count) ($IntervalSeconds s) |")
$md.Add("| App version | $(if ($exe) { $exe.FileVersion }) |")
$md.Add("| Windows | $(if ($os) { "$($os.Caption) $($os.Version)" }) |")
$md.Add("| CPU (logical cores) | $cpuName ($cores) |")
$md.Add("| RAM | $(if ($os) { Fmt ($os.TotalVisibleMemorySize / 1MB) 'N1' } ) GB |")
$md.Add("| Target sessions | $(if ($TargetSessions -ge 0) { $TargetSessions }) |")
$md.Add("| Observed sessions | $($observed -join ', ') |")
$md.Add("| App exited during run | $exited |")
$md.Add("")
$md.Add("## Process counters")
$md.Add("")
$md.Add("| Counter | Average | Min | Max | First | Last | Change |")
$md.Add("| --- | --- | --- | --- | --- | --- | --- |")
foreach ($pair in @(@("Private memory (MB)", $pm, "N1"), @("Working set (MB)", $ws, "N1"), @("CPU (% of all cores)", $cp, "N2"),
                    @("Handles", $hd, "N0"), @("GDI objects", $gd, "N0"), @("USER objects", $us, "N0"), @("Threads", $th, "N0"))) {
    $s = $pair[1]; $f = $pair[2]
    if ($null -eq $s) { $md.Add("| $($pair[0]) | | | | | | |"); continue }
    $md.Add("| $($pair[0]) | $(Fmt $s.Avg $f) | $(Fmt $s.Min $f) | $(Fmt $s.Max $f) | $(Fmt $s.First $f) | $(Fmt $s.Last $f) | $(Fmt ($s.Last - $s.First) $f) |")
}
$md.Add("")
$md.Add("Private memory trend: $(Fmt (Slope-PerHour 'PrivateMB') 'N1') MB per hour (least-squares slope over the run).")
$md.Add("")
$md.Add("## Session switching (from the app log)")
$md.Add("")
$md.Add("| Switches | Median ms | 95th percentile ms | Max ms | Three-finger swipes | Connects | Disconnects |")
$md.Add("| --- | --- | --- | --- | --- | --- | --- |")
$hasPerf = $perf.Count -gt 0
$md.Add("| $(if ($hasPerf) { $sw.Count }) | $(Fmt (Percentile $sw 0.5) 'N0') | $(Fmt (Percentile $sw 0.95) 'N0') | $(Fmt $(if ($sw.Count) { ($sw | Measure-Object -Maximum).Maximum }) 'N0') | $(if ($hasPerf) { $swipes }) | $(if ($hasPerf) { $connects }) | $(if ($hasPerf) { $closes }) |")
if (-not $hasPerf) {
    $md.Add("")
    $md.Add("No PERF lines were found in $LogDir. Start the app with RDPMANAGER_PERFLOG=1 to fill this table.")
}
$md.Add("")
$md.Add("Files: $(Split-Path $samplesCsv -Leaf), $(Split-Path $switchesCsv -Leaf)")
$summary = "$base-summary.md"
[IO.File]::WriteAllLines($summary, $md, (New-Object Text.UTF8Encoding($false)))

Write-Host ""
if ($pm) { Write-Host ("Private memory: avg {0:N1} MB, max {1:N1} MB, change {2:N1} MB" -f $pm.Avg, $pm.Max, ($pm.Last - $pm.First)) }
if ($cp) { Write-Host ("CPU:            avg {0:N2} %, max {1:N2} %" -f $cp.Avg, $cp.Max) }
if ($sw.Count) { Write-Host ("Switches:       {0}, median {1} ms" -f $sw.Count, (Percentile $sw 0.5)) }
Write-Host "Saved: $samplesCsv"
Write-Host "       $switchesCsv"
Write-Host "       $summary"
