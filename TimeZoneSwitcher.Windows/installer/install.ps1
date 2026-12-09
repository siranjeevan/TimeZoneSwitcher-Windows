$ErrorActionPreference = "Stop"

$repo = "siranjeevan/TimeZoneSwitcher-Windows"
$arch = if ($env:PROCESSOR_ARCHITECTURE -eq "ARM64") { "ARM64" } else { "x64" }
$assetName = "TimeZoneSwitcher-Windows-$arch.zip"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\TimeZoneSwitcher"
$zipPath = Join-Path $env:TEMP $assetName

Write-Host "Installing TimeZone Switcher ($arch)..." -ForegroundColor Cyan

$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers @{ "User-Agent" = "TimeZoneSwitcher-Installer" }
$asset = $release.assets | Where-Object { $_.name -eq $assetName } | Select-Object -First 1

if (-not $asset) {
    throw "Release asset '$assetName' was not found in the latest GitHub release ($($release.tag_name))."
}

Write-Host "Downloading $($asset.name) ($($release.tag_name))..."
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -UseBasicParsing

Get-Process -Name "TimeZoneSwitcher.App" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

if (Test-Path $installDir) {
    Remove-Item $installDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $installDir | Out-Null

Write-Host "Extracting to $installDir..."
Expand-Archive -Path $zipPath -DestinationPath $installDir -Force
Remove-Item $zipPath -Force -ErrorAction SilentlyContinue

$exePath = Join-Path $installDir "TimeZoneSwitcher.App.exe"
$iconPath = Join-Path $installDir "Assets\app.ico"

# Start Menu shortcut
$ws = New-Object -ComObject WScript.Shell
$startMenuLnk = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\TimeZone Switcher.lnk"
$sc = $ws.CreateShortcut($startMenuLnk)
$sc.TargetPath = $exePath
$sc.WorkingDirectory = $installDir
if (Test-Path $iconPath) { $sc.IconLocation = $iconPath }
$sc.Save()

# Enable auto-start at Windows login by default (--minimized)
$runPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (-not (Test-Path $runPath)) { New-Item -Path $runPath -Force | Out-Null }
Set-ItemProperty -Path $runPath -Name "TimeZoneSwitcher" -Value "`"$exePath`" --minimized"

# Register in Windows Settings -> Apps (Current User, no Admin required)
$uninstallCmd = "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command `"Get-Process -Name 'TimeZoneSwitcher.App' -ErrorAction SilentlyContinue | Stop-Process -Force; Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'TimeZoneSwitcher' -ErrorAction SilentlyContinue; Remove-Item '$installDir' -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item '$startMenuLnk' -Force -ErrorAction SilentlyContinue; Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeZoneSwitcher' -Force -ErrorAction SilentlyContinue`""
$regPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeZoneSwitcher"
New-Item -Path $regPath -Force | Out-Null
Set-ItemProperty -Path $regPath -Name "DisplayName" -Value "TimeZone Switcher"
Set-ItemProperty -Path $regPath -Name "DisplayVersion" -Value ($release.tag_name -replace '^win-v', '')
Set-ItemProperty -Path $regPath -Name "Publisher" -Value "siranjeevan"
Set-ItemProperty -Path $regPath -Name "InstallLocation" -Value $installDir
Set-ItemProperty -Path $regPath -Name "DisplayIcon" -Value $exePath
Set-ItemProperty -Path $regPath -Name "UninstallString" -Value $uninstallCmd
Set-ItemProperty -Path $regPath -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $regPath -Name "NoRepair" -Value 1 -Type DWord

Write-Host "Installed TimeZone Switcher successfully!" -ForegroundColor Green
Start-Process $exePath
