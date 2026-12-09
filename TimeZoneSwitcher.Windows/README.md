# TimeZone Switcher — Windows Edition

Native Windows 11 desktop application built with **C# 14**, **.NET 10 LTS**, **WinUI 3**, **Windows App SDK**, **SQLite**, and **Windows Time Zone API**.

## One-Line Install (Windows 11)
Open PowerShell and run:
```powershell
irm https://raw.githubusercontent.com/siranjeevan/TimeZoneSwitcher-Windows/main/TimeZoneSwitcher.Windows/installer/install.ps1 | iex
```
This installs `TimeZone Switcher` to `%LOCALAPPDATA%\Programs\TimeZoneSwitcher`, adds a Start Menu shortcut, and registers an uninstaller in **Windows Settings → Apps** (no Admin or certificate import required).

## Features
- **Native Windows 11 Fluent UI**: Mica & Desktop Acrylic backdrops, Light/Dark/System themes, high-DPI (`PerMonitorV2`), touch-friendly targets, and keyboard navigation.
- **System Tray Integration**: Native `Shell_NotifyIconW` tray icon with left-click compact quick-switcher popup, right-click context menu, minimize/close-to-tray, and single-instance enforcement.
- **World Clock Dashboard**: Synchronized 1-second ticks with city, country, flag, local time, date, UTC offset, DST/STD badge, and day/night indicator.
- **Global Timezone Explorer**: Browse all 9 continental regions using canonical IANA IDs mapped via CLDR (`TimeZoneConverter`) to Windows timezone IDs.
- **Command Palette (`Ctrl + K`)**: Instant ranked & fuzzy search across city, country, IANA ID, Windows ID, UTC offset, abbreviations (`PST`, `PDT`, `EST`, `EDT`, `IST`), and aliases.
- **Secure System Timezone Switching**: Uses `SetDynamicTimeZoneInformation` directly when `SeTimeZonePrivilege` is held, or delegates to the narrowly-scoped `TimeZoneSwitcher.ElevatedHelper` via UAC + named pipe IPC without storing credentials.
- **SQLite Persistence**: Favorites (with custom ordering), Pinned locations, Recent history (up to 20), and Settings export/import/reset.

## Building & Testing
```powershell
cd TimeZoneSwitcher.Windows
dotnet test tests\TimeZoneSwitcher.Core.Tests\TimeZoneSwitcher.Core.Tests.csproj
dotnet test tests\TimeZoneSwitcher.Timezone.Tests\TimeZoneSwitcher.Timezone.Tests.csproj
dotnet test tests\TimeZoneSwitcher.Integration.Tests\TimeZoneSwitcher.Integration.Tests.csproj
dotnet build src\TimeZoneSwitcher.App\TimeZoneSwitcher.App.csproj -c Release -p:Platform=x64
```

## Documentation
- [Architecture](docs/ARCHITECTURE.md)
- [Installation Guide](docs/INSTALLATION.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Release & Publishing](docs/RELEASE.md)
