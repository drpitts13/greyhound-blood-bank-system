#Requires -Version 5.1
<#
.SYNOPSIS
    Updates the Blood Bank LIS on this server to the version in this package.
.DESCRIPTION
    Tries the database update on a restored copy of a new backup before it changes the live database.
    With -CheckOnly it stops there, and people can go on working.
.EXAMPLE
    .\Update-BloodBank.ps1 -CheckOnly
#>
[CmdletBinding()]
param(
    [string]$Root = "C:\BloodBankLIS",
    [string]$BackupFolder = "",
    [switch]$CheckOnly
)

. (Join-Path $PSScriptRoot "BloodBank.Common.ps1")
Assert-Administrator
if (@(Get-Service $Api, $Web -ErrorAction SilentlyContinue).Count -ne 2) { throw "The Blood Bank LIS is not installed here. Use Install-BloodBank.ps1." }
Assert-Package $PSScriptRoot
$settings = Get-Content (Join-Path $Root "settings\api.json") -Raw -Encoding utf8 | ConvertFrom-Json
$connection = $settings.ConnectionStrings.BloodBankLIS
if (-not $BackupFolder) { $BackupFolder = $settings.Backup.Folder }

if ($CheckOnly) {
    exit (Invoke-DatabaseTool $PSScriptRoot $connection @("check", "--backup-folder", $BackupFolder))
}

$programs = @{}
foreach ($service in $Api, $Web) { $programs[$service] = (Get-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Services\$service").ImagePath.Trim('"') }
$version = Copy-Version $PSScriptRoot $Root
Write-Host "Stopping the application"
Stop-Service $Web, $Api

$status = & { $env:BLOODBANK_DB = $connection; try { & (Join-Path $version "tools\BloodBankLIS.DbMigrator.exe") status } finally { Remove-Item Env:BLOODBANK_DB } }
Write-Host $status
if ("$status" -notlike "Current:*") {
    $result = Invoke-DatabaseTool $version $connection @("update", "--backup-folder", $BackupFolder)
    if ($result -eq 1) {
        Start-Service $Api, $Web
        Remove-Item $version -Recurse
        throw "The update did not start. The live database was not changed, and the version in use before is running again."
    }
    if ($result -ne 0) { throw "The live database may be part way. The application stays stopped. Follow INSTALLATION.md, Go back to the version before, and use the downtime procedure until then." }
}

Set-ServiceProgram $Api (Join-Path $version "api\BloodBankLIS.Api.exe")
Set-ServiceProgram $Web (Join-Path $version "web\BloodBankLIS.Web.exe")
Start-Service $Api, $Web
$url = $settings.Kestrel.Endpoints.Local.Url
if (-not (Wait-Ready "$url/health/ready")) {
    throw "The new version did not become ready. Look in Event Viewer, Windows Logs, Application. The programs of the version before are $($programs[$Api]) and $($programs[$Web])."
}
Write-Host "Updated to $((Get-Content (Join-Path $PSScriptRoot "version.txt")).Trim()). Do the checks your procedure asks for before people sign in."
