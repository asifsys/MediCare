<#
.SYNOPSIS
  Stops every process that was started from this repository folder (services, gateway, web app,
  and the console windows opened by start-all.ps1).
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$targets = Get-CimInstance Win32_Process |
    Where-Object {
        $_.ProcessId -ne $PID -and (
            ($_.ExecutablePath -and $_.ExecutablePath -like "$root*") -or
            ($_.CommandLine    -and $_.CommandLine    -like "*$root*")
        )
    }

if (-not $targets) {
    Write-Host 'Nothing to stop.'
    return
}

foreach ($p in $targets) {
    Write-Host ("Stopping {0} (PID {1})" -f $p.Name, $p.ProcessId)
    Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
}
