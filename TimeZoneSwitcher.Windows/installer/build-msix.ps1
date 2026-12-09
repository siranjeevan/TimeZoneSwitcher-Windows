param(
    [ValidateSet("x64", "ARM64")]
    [string]$Platform = "x64",
    [string]$Configuration = "Release",
    [string]$CertificatePath = "",
    [string]$CertificatePassword = ""
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Resolve-Path (Join-Path $scriptDir "..")
$appProject = Join-Path $rootDir "src\TimeZoneSwitcher.App\TimeZoneSwitcher.App.csproj"
$helperProject = Join-Path $rootDir "src\TimeZoneSwitcher.ElevatedHelper\TimeZoneSwitcher.ElevatedHelper.csproj"
$rid = if ($Platform -eq "ARM64") { "win-arm64" } else { "win-x64" }

$dotnet = if (Get-Command dotnet -ErrorAction SilentlyContinue) { "dotnet" } else { "$env:USERPROFILE\.dotnet\dotnet.exe" }

Write-Host "Publishing ElevatedHelper ($Platform / $Configuration)..."
& $dotnet publish $helperProject -c $Configuration -r $rid --self-contained false -o (Join-Path $rootDir "artifacts\publish\$Platform")

Write-Host "Publishing TimeZoneSwitcher.App ($Platform / $Configuration)..."
& $dotnet publish $appProject -c $Configuration -p:Platform=$Platform -r $rid --self-contained true -o (Join-Path $rootDir "artifacts\publish\$Platform")

$publishDir = Join-Path $rootDir "artifacts\publish\$Platform"
Copy-Item (Join-Path $rootDir "src\TimeZoneSwitcher.App\Package.appxmanifest") (Join-Path $publishDir "AppxManifest.xml") -Force

$makeAppx = Get-ChildItem "$env:USERPROFILE\.nuget\packages\microsoft.windows.sdk.buildtools" -Filter "makeappx.exe" -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "x64" } | Select-Object -First 1 -ExpandProperty FullName

if (-not $makeAppx) {
    $makeAppx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Filter "makeappx.exe" -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match "x64" } | Select-Object -First 1 -ExpandProperty FullName
}

if (-not $makeAppx) {
    throw "makeappx.exe was not found in NuGet Microsoft.Windows.SDK.BuildTools or Windows 10/11 SDK."
}

$msixDir = Join-Path $rootDir "artifacts\msix"
New-Item -ItemType Directory -Force -Path $msixDir | Out-Null

# Create Portable ZIP for one-line installer and direct download
$zipPath = Join-Path $msixDir "TimeZoneSwitcher-Windows-$Platform.zip"
Write-Host "Creating Portable ZIP at $zipPath..."
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath -CompressionLevel Optimal
$zipHash = (Get-FileHash $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$zipHash  $(Split-Path -Leaf $zipPath)" | Out-File "$zipPath.sha256" -Encoding ascii

$msixPath = Join-Path $msixDir "TimeZoneSwitcher-Windows-$Platform.msix"

Write-Host "Creating MSIX package at $msixPath..."
& $makeAppx pack /d $publishDir /p $msixPath /o

if (-not [string]::IsNullOrWhiteSpace($CertificatePath) -and (Test-Path $CertificatePath)) {
    $signTool = Get-ChildItem "$env:USERPROFILE\.nuget\packages\microsoft.windows.sdk.buildtools" -Filter "signtool.exe" -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match "x64" } | Select-Object -First 1 -ExpandProperty FullName

    if ($signTool) {
        Write-Host "Signing MSIX package..."
        & $signTool sign /fd SHA256 /f $CertificatePath /p $CertificatePassword /tr http://timestamp.digicert.com /td SHA256 $msixPath
    }
} else {
    Write-Host "No signing certificate provided. Package is unsigned (use Create-TestCert.ps1 for local sideloading)."
}

$hash = (Get-FileHash $msixPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $(Split-Path -Leaf $msixPath)" | Out-File "$msixPath.sha256" -Encoding ascii
Write-Host "MSIX ready: $msixPath (SHA-256: $hash)"
