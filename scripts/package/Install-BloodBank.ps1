#Requires -Version 5.1
<#
.SYNOPSIS
    Installs the Blood Bank LIS on this server for the first time.
.DESCRIPTION
    Creates the database, the folders, the settings, and two Windows services. Read INSTALLATION.md first.
.EXAMPLE
    .\Install-BloodBank.ps1 -SqlServer "localhost" -Admin jdoe -AdminName "J Doe" -HostName bloodbank.example.org -CertificateThumbprint 0123...
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SqlServer,
    [Parameter(Mandatory)][string]$Admin,
    [Parameter(Mandatory)][string]$AdminName,
    # The name people type in the browser, and a certificate for it in the computer's Personal store.
    [Parameter(Mandatory)][string]$HostName,
    [Parameter(Mandatory)][string]$CertificateThumbprint,
    [string]$Database = "BloodBankLIS",
    [string]$Root = "C:\BloodBankLIS",
    # The database server writes here, so it is a folder on that server.
    [string]$BackupFolder = "",
    [int]$SitePort = 443,
    [int]$ApiPort = 5177,
    # Set when other systems send messages to the API over HTTPS.
    [int]$ApiSecurePort = 0,
    # The account the API uses in the database. The default works when the database is on this server.
    [string]$DatabaseLogin = "",
    # Accept the database server's own certificate. Only when the database is on this server.
    [switch]$TrustDatabaseCertificate,
    # A copy to practice on: a banner on every page, and demonstration accounts and patients.
    [switch]$Training
)

. (Join-Path $PSScriptRoot "BloodBank.Common.ps1")
Assert-Administrator
if (Get-Service $Api, $Web -ErrorAction SilentlyContinue) { throw "The Blood Bank LIS is already installed here. Use Update-BloodBank.ps1." }
$thumbprint = $CertificateThumbprint -replace "\s", ""
$certificate = Get-Item "Cert:\LocalMachine\My\$thumbprint" -ErrorAction SilentlyContinue
if (-not $certificate) { throw "No certificate with that thumbprint is in the computer's Personal store." }
if (-not $certificate.HasPrivateKey) { throw "The certificate has no private key on this server." }
if ($certificate.NotAfter -lt (Get-Date)) { throw "The certificate has ended." }
Assert-Package $PSScriptRoot

if (-not $BackupFolder) { $BackupFolder = Join-Path $Root "backups" }
foreach ($folder in "settings", "keys", "versions", "backups") { New-Item -ItemType Directory -Force -Path (Join-Path $Root $folder) | Out-Null }
$version = Copy-Version $PSScriptRoot $Root
$connection = "Server=$SqlServer;Database=$Database;Integrated Security=true;Encrypt=true;TrustServerCertificate=$($TrustDatabaseCertificate.IsPresent.ToString().ToLowerInvariant());MultipleActiveResultSets=true"

$arguments = @("install", "--admin", $Admin, "--admin-name", $AdminName)
if ($Training) { $arguments += "--practice" }
if ((Invoke-DatabaseTool $version $connection $arguments) -ne 0) { throw "The database was not installed. Nothing else was set up. Remove $version before you try again." }

$https = @{ Url = "https://*:$SitePort"; Certificate = @{ Subject = $certificate.GetNameInfo("SimpleName", $false); Store = "My"; Location = "LocalMachine"; AllowInvalid = $false } }
$endpoints = @{ Local = @{ Url = "http://localhost:$ApiPort" } }
if ($ApiSecurePort -gt 0) { $endpoints.Https = $https.Clone(); $endpoints.Https.Url = "https://*:$ApiSecurePort" }
$apiSettings = Join-Path $Root "settings\api.json"
$webSettings = Join-Path $Root "settings\web.json"
@{
    ConnectionStrings = @{ BloodBankLIS = $connection }
    Auth = @{ DataProtectionKeysFolder = (Join-Path $Root "keys") }
    Backup = @{ Folder = $BackupFolder }
    Training = @{ Enabled = $Training.IsPresent }
    Kestrel = @{ Endpoints = $endpoints }
} | ConvertTo-Json -Depth 8 | Set-Content $apiSettings -Encoding utf8
@{
    AllowedHosts = "$HostName;localhost"
    Api = @{ BaseUrl = "http://localhost:$ApiPort/" }
    Kestrel = @{ Endpoints = @{ Https = $https } }
} | ConvertTo-Json -Depth 8 | Set-Content $webSettings -Encoding utf8

foreach ($item in @(@($Api, "api\BloodBankLIS.Api.exe", $apiSettings, "Blood Bank LIS server"), @($Web, "web\BloodBankLIS.Web.exe", $webSettings, "Blood Bank LIS site"))) {
    New-Service -Name $item[0] -BinaryPathName ('"{0}"' -f (Join-Path $version $item[1])) -DisplayName $item[3] -StartupType Automatic | Out-Null
    # Each service runs under an account of its own that can do nothing else on this server.
    & sc.exe config $item[0] obj= "NT SERVICE\$($item[0])" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "The account of the service $($item[0]) could not be set." }
    & sc.exe failure $item[0] reset= 86400 actions= restart/60000/restart/60000/restart/300000 | Out-Null
    New-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Services\$($item[0])" -Name Environment -PropertyType MultiString -Value @("ASPNETCORE_ENVIRONMENT=Production", "BLOODBANK_SETTINGS=$($item[2])") -Force | Out-Null
}
& sc.exe config $Web depend= $Api | Out-Null
# The services may write to the event log, but only an administrator can register their names in it.
foreach ($source in "BloodBankLIS.Api", "BloodBankLIS.Web") { if (-not [Diagnostics.EventLog]::SourceExists($source)) { [Diagnostics.EventLog]::CreateEventSource($source, "Application") } }

Write-Host "Setting folder rights"
# Settings and keys are for administrators and the services only. *S-1-5-32-544 is Administrators, *S-1-5-18 is the system.
foreach ($folder in "settings", "keys") { & icacls.exe (Join-Path $Root $folder) /inheritance:r /grant "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F" | Out-Null }
& icacls.exe $apiSettings /grant "NT SERVICE\${Api}:R" | Out-Null
& icacls.exe $webSettings /grant "NT SERVICE\${Web}:R" | Out-Null
& icacls.exe (Join-Path $Root "settings") /grant "NT SERVICE\${Api}:(RX)" "NT SERVICE\${Web}:(RX)" | Out-Null
& icacls.exe (Join-Path $Root "keys") /grant "NT SERVICE\${Api}:(OI)(CI)M" | Out-Null
$private = [System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($certificate)
$keyFile = if ($private -is [System.Security.Cryptography.RSACng]) { Get-ChildItem "$env:ProgramData\Microsoft\Crypto\Keys", "$env:ProgramData\Microsoft\Crypto\RSA\MachineKeys" -Filter $private.Key.UniqueName -ErrorAction SilentlyContinue | Select-Object -First 1 }
if ($keyFile) {
    & icacls.exe $keyFile.FullName /grant "NT SERVICE\${Web}:R" "NT SERVICE\${Api}:R" | Out-Null
} else {
    Write-Warning "Give the accounts 'NT SERVICE\$Web' and 'NT SERVICE\$Api' read rights to the certificate's private key by hand. See INSTALLATION.md."
}

if (-not $DatabaseLogin) { $DatabaseLogin = "NT SERVICE\$Api" }
if ((Invoke-DatabaseTool $version $connection @("grant", "--login", $DatabaseLogin)) -ne 0) { throw "The account $DatabaseLogin could not be let into the database. See INSTALLATION.md, Database rights." }

Start-Service $Api, $Web
if (-not (Wait-Ready "http://localhost:$ApiPort/health/ready")) { throw "The server did not become ready. Look in Event Viewer, Windows Logs, Application." }
Write-Host "Installed. Open https://$HostName$(if ($SitePort -ne 443) { ":$SitePort" }) and sign in as $Admin with the password above. Then follow Administration, Go-live checklist."
