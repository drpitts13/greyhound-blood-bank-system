#Requires -Version 5.1
<#
.SYNOPSIS
    Builds the installation package: both programs, the database tool, the install and update scripts, and the guide.
.EXAMPLE
    .\scripts\package\New-Package.ps1 -Version 1.0.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$Output = "artifacts"
)

$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
if (-not [IO.Path]::IsPathRooted($Output)) { $Output = Join-Path $root $Output }
$name = "BloodBankLIS-$Version"
$package = Join-Path $Output $name
if (Test-Path $package) { throw "$package already exists. Choose another version, or remove it first." }
New-Item -ItemType Directory -Force -Path $package | Out-Null

# Self-contained, so the server needs no .NET installation and gets the runtime that was tested.
foreach ($part in @(@("BloodBankLIS.Api", "api"), @("BloodBankLIS.Web", "web"), @("BloodBankLIS.DbMigrator", "tools"))) {
    Write-Host "Building $($part[0])"
    & dotnet publish (Join-Path $root "src\$($part[0])") -c Release -r win-x64 --self-contained true -p:Version=$Version -p:DebugType=none -o (Join-Path $package $part[1]) --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "$($part[0]) did not build." }
}

# Settings that belong to a developer's computer stay out.
Get-ChildItem $package -Recurse -Filter "appsettings.Development.json" | Remove-Item
Copy-Item (Join-Path $PSScriptRoot "Install-BloodBank.ps1"), (Join-Path $PSScriptRoot "Update-BloodBank.ps1"), (Join-Path $PSScriptRoot "BloodBank.Common.ps1") $package
Copy-Item (Join-Path $root "docs\INSTALLATION.md") $package
Set-Content (Join-Path $package "version.txt") $Version -Encoding ascii

Write-Host "Writing checksums"
$lines = Get-ChildItem $package -Recurse -File | Sort-Object FullName | ForEach-Object {
    "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash)  $($_.FullName.Substring($package.Length + 1))"
}
Set-Content (Join-Path $package "SHA256SUMS.txt") $lines -Encoding utf8
$zip = "$package.zip"
Compress-Archive -Path $package -DestinationPath $zip -Force
Write-Host "Package: $zip"
Write-Host "SHA-256: $((Get-FileHash $zip -Algorithm SHA256).Hash)"
