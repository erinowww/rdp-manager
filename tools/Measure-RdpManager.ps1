<#
.SYNOPSIS
  Samples memory and CPU of the running RDP Manager process and writes them to a CSV file.

.DESCRIPTION
  Uses only built-in Windows/.NET APIs. Nothing is sent anywhere. Start RDP Manager first, then run:

    powershell -ExecutionPolicy Bypass -File tools\Measure-RdpManager.ps1 -Minutes 10 -Label "5 sessions idle"

  Each row: time, label, private memory (MB), working set (MB), CPU % (of all cores) over the interval,
  handle count, GDI and USER object counts, thread count.
  See docs/PERFORMANCE.md for the full test procedure.
#>
param(
    [string]$ProcessName = "RDPManager",
    [double]$Minutes = 5,
    [double]$IntervalSeconds = 2,
    [string]$Label = "",
    [string]$Output = (Join-Path (Get-Location) ("rdpmanager-perf-{0:yyyyMMdd-HHmmss}.csv" -f (Get-Date)))
)
$ErrorActionPreference = "Stop"

Add-Type -Namespace Native -Name User32 -MemberDefinition @'
[DllImport("user32.dll")] public static extern uint GetGuiResources(IntPtr hProcess, uint uiFlags);
'@

$p = Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $p) { throw "Process '$ProcessName' is not running. Start RDP Manager first." }

$cores = [Environment]::ProcessorCount
$end = (Get-Date).AddMinutes($Minutes)
$rows = New-Object System.Collections.Generic.List[object]
$p.Refresh()
$lastCpu = $p.TotalProcessorTime
$lastTime = Get-Date

Write-Host "Sampling PID $($p.Id) every $IntervalSeconds s for $Minutes min -> $Output"
while ((Get-Date) -lt $end -and -not $p.HasExited) {
    Start-Sleep -Seconds $IntervalSeconds
    $p.Refresh()
    $now = Get-Date
    $cpu = $p.TotalProcessorTime
    $cpuPercent = 100 * ($cpu - $lastCpu).TotalMilliseconds / (($now - $lastTime).TotalMilliseconds * $cores)
    $lastCpu = $cpu; $lastTime = $now
    $row = [pscustomobject]@{
        Time        = $now.ToString("HH:mm:ss")
        Label       = $Label
        PrivateMB   = [math]::Round($p.PrivateMemorySize64 / 1MB, 1)
        WorkingSetMB = [math]::Round($p.WorkingSet64 / 1MB, 1)
        CpuPercent  = [math]::Round($cpuPercent, 2)
        Handles     = $p.HandleCount
        GdiObjects  = [Native.User32]::GetGuiResources($p.Handle, 0)
        UserObjects = [Native.User32]::GetGuiResources($p.Handle, 1)
        Threads     = $p.Threads.Count
    }
    $rows.Add($row)
    Write-Host ("{0}  private {1,7} MB  ws {2,7} MB  cpu {3,6} %  gdi {4,5}" -f $row.Time, $row.PrivateMB, $row.WorkingSetMB, $row.CpuPercent, $row.GdiObjects)
}

$rows | Export-Csv -Path $Output -NoTypeInformation -Encoding UTF8
if ($rows.Count -gt 0) {
    $m = $rows | Measure-Object PrivateMB -Average -Maximum
    $c = $rows | Measure-Object CpuPercent -Average -Maximum
    Write-Host ""
    Write-Host ("Private memory: avg {0:N1} MB, max {1:N1} MB" -f $m.Average, $m.Maximum)
    Write-Host ("CPU:            avg {0:N2} %, max {1:N2} %" -f $c.Average, $c.Maximum)
    Write-Host ("GDI objects:    first {0}, last {1}" -f $rows[0].GdiObjects, $rows[-1].GdiObjects)
}
Write-Host "Saved: $Output"
