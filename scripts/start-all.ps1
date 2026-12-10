<#
.SYNOPSIS
  Builds the solution once, then starts every MediCare service, the gateway and the web app
  as plain .NET processes - each in its own console window. No containers involved.

.EXAMPLE
  .\scripts\start-all.ps1
  .\scripts\start-all.ps1 -Only Identity,Gateway,Web
  .\scripts\start-all.ps1 -SkipBuild
#>
[CmdletBinding()]
param(
    [string[]] $Only,
    [switch]   $SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$apps = @(
    [pscustomobject]@{ Name = 'Identity';     Path = 'src\Services\Identity.Api\Identity.Api.csproj';             Port = 7101 }
    [pscustomobject]@{ Name = 'Patient';      Path = 'src\Services\Patient.Api\Patient.Api.csproj';               Port = 7102 }
    [pscustomobject]@{ Name = 'Doctor';       Path = 'src\Services\Doctor.Api\Doctor.Api.csproj';                 Port = 7103 }
    [pscustomobject]@{ Name = 'Appointment';  Path = 'src\Services\Appointment.Api\Appointment.Api.csproj';       Port = 7104 }
    [pscustomobject]@{ Name = 'Payment';      Path = 'src\Services\Payment.Api\Payment.Api.csproj';               Port = 7105 }
    [pscustomobject]@{ Name = 'Report';       Path = 'src\Services\Report.Api\Report.Api.csproj';                 Port = 7106 }
    [pscustomobject]@{ Name = 'Notification'; Path = 'src\Services\Notification.Api\Notification.Api.csproj';     Port = 7107 }
    [pscustomobject]@{ Name = 'Telemedicine'; Path = 'src\Services\Telemedicine.Api\Telemedicine.Api.csproj';     Port = 7108 }
    [pscustomobject]@{ Name = 'Examination';  Path = 'src\Services\Examination.Api\Examination.Api.csproj';         Port = 7109 }
    [pscustomobject]@{ Name = 'Gateway';      Path = 'src\Gateway\MediCare.Gateway\MediCare.Gateway.csproj';      Port = 7201 }
    [pscustomobject]@{ Name = 'Web';          Path = 'src\Web\MediCare.Web\MediCare.Web.csproj';                  Port = 5000 }
)

if ($Only) {
    $apps = $apps | Where-Object { $Only -contains $_.Name }
    if (-not $apps) { throw "No matching app. Valid names: Identity, Patient, Doctor, Appointment, Payment, Report, Notification, Telemedicine, Examination, Gateway, Web" }
}

function Test-Port([string] $HostName, [int] $Port) {
    try {
        $client = New-Object System.Net.Sockets.TcpClient
        $connected = $client.ConnectAsync($HostName, $Port).Wait(1000) -and $client.Connected
        $client.Dispose()
        return $connected
    } catch {
        return $false
    }
}

# ---- infrastructure the services expect on this machine (warnings only) --------------------------
Write-Host 'Checking local infrastructure...' -ForegroundColor Cyan
$infra = @(
    @{ Name = 'RabbitMQ'; Port = 5672; Required = $true  }
    @{ Name = 'Redis';    Port = 6379; Required = $true  }
    @{ Name = 'Seq';      Port = 5341; Required = $false }
    @{ Name = 'SMTP sink'; Port = 1025; Required = $false }
)
foreach ($i in $infra) {
    if (Test-Port 'localhost' $i.Port) {
        Write-Host ("  [ok]   {0} on localhost:{1}" -f $i.Name, $i.Port) -ForegroundColor Green
    } elseif ($i.Required) {
        Write-Host ("  [WARN] {0} not reachable on localhost:{1} - some services will not work (see README)" -f $i.Name, $i.Port) -ForegroundColor Yellow
    } else {
        Write-Host ("  [info] {0} not reachable on localhost:{1} (optional)" -f $i.Name, $i.Port) -ForegroundColor DarkGray
    }
}

# ---- build once, so ten parallel 'dotnet run' calls do not fight over the shared projects ----------
if (-not $SkipBuild) {
    Write-Host 'Building solution...' -ForegroundColor Cyan
    dotnet build (Join-Path $root 'MediCare.slnx') --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw 'Build failed - fix the errors above, then run this script again.' }
}

# ---- launch ---------------------------------------------------------------------------------------
foreach ($app in $apps) {
    $project = Join-Path $root $app.Path
    $title   = "MediCare - $($app.Name) (:$($app.Port))"
    $command = "`$Host.UI.RawUI.WindowTitle = '$title'; dotnet run --project '$project' --no-build --launch-profile http"
    Start-Process -FilePath 'powershell' -ArgumentList @('-NoExit', '-NoProfile', '-Command', $command)
    Write-Host ("Started {0,-13} http://localhost:{1}" -f $app.Name, $app.Port)
    Start-Sleep -Milliseconds 500
}

Write-Host ''
Write-Host 'Web UI:   http://localhost:5000' -ForegroundColor Cyan
Write-Host 'Gateway:  http://localhost:7201'
