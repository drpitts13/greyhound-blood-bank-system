# Shared by Install-BloodBank.ps1 and Update-BloodBank.ps1.
$ErrorActionPreference = "Stop"
$Api = "BloodBankLIS-Api"
$Web = "BloodBankLIS-Web"

function Assert-Administrator {
    $me = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
    if (-not $me.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw "Run this in PowerShell as an administrator." }
}

function Assert-Package([string]$Package) {
    Write-Host "Checking the package files"
    foreach ($line in Get-Content (Join-Path $Package "SHA256SUMS.txt") -Encoding utf8) {
        $hash, $file = $line -split "  ", 2
        $path = Join-Path $Package $file
        if (-not (Test-Path -LiteralPath $path)) { throw "The package is not complete. $file is missing." }
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $hash) { throw "$file is not the file that was packaged. Get the package again." }
    }
}

function Copy-Version([string]$Package, [string]$Root) {
    $version = (Get-Content (Join-Path $Package "version.txt")).Trim()
    $target = Join-Path $Root "versions\$version"
    if (Test-Path $target) { throw "Version $version is already in $target." }
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    foreach ($part in "api", "web", "tools") { Copy-Item (Join-Path $Package $part) $target -Recurse }
    return $target
}

# Runs the database tool. Its answer is 0 done, 1 stopped with the live database unchanged, 2 the live database may be part way.
function Invoke-DatabaseTool([string]$Version, [string]$Connection, [string[]]$Arguments) {
    $env:BLOODBANK_DB = $Connection
    try { & (Join-Path $Version "tools\BloodBankLIS.DbMigrator.exe") @Arguments | Out-Host } finally { Remove-Item Env:BLOODBANK_DB }
    return $LASTEXITCODE
}

function Set-ServiceProgram([string]$Service, [string]$Program) {
    # Quoted, because a path with a space and no quotes could start another program.
    Set-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Services\$Service" -Name ImagePath -Value ('"{0}"' -f $Program)
}

function Wait-Ready([string]$Url, [int]$Seconds = 120) {
    $end = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $end) {
        try { if ((Invoke-WebRequest $Url -UseBasicParsing -TimeoutSec 10).StatusCode -eq 200) { return $true } } catch { }
        Start-Sleep -Seconds 2
    }
    return $false
}
