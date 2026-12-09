# Architecture — TimeZoneSwitcher Windows Edition

## Overview
TimeZoneSwitcher Windows Edition is a native Windows 11 desktop application built on **.NET 10 LTS**, **C# 14**, and **WinUI 3 (Windows App SDK)**.

## Solution Layers
1. **`TimeZoneSwitcher.Core`**: Pure .NET 10 class library containing domain models (`TimeZoneItem`, `ClockSnapshot`, `AppSettingsData`, `SearchResult`, `TimezoneSwitchResult`), service interfaces, CLDR-backed catalog (`TimeZoneConverter`), historical/future DST conversion (`TimeZoneInfo`), ranked/fuzzy search, and the 1-second aligned `ClockTickerService`.
2. **`TimeZoneSwitcher.Infrastructure`**: Windows & persistence adapters:
   - `SqliteDbContext` + `DatabaseMigrator` (WAL mode, indexed tables, corrupt DB recovery)
   - Repositories (`FavoritesRepository`, `RecentTimezonesRepository`, `SettingsRepository`)
   - `SystemTimeZoneService` + `NativeTimeZoneApi` (`GetDynamicTimeZoneInformation`, `SetDynamicTimeZoneInformation`, `EnumDynamicTimeZoneInformation`, `WM_SETTINGCHANGE`)
   - `WindowsNotificationService` (`Microsoft.Windows.AppNotifications.AppNotificationManager`)
   - `WindowsStartupService` (`HKCU\...\Run`)
3. **`TimeZoneSwitcher.ElevatedHelper`**: Narrowly-scoped UAC-elevated helper (`requireAdministrator` manifest) invoked *only* when the current user lacks `SeTimeZonePrivilege` in their standard token.
   - Re-validates the Windows timezone ID and named pipe name using strict regexes.
   - Enables `SeTimeZonePrivilege` via `AdjustTokenPrivileges`.
   - Calls `SetDynamicTimeZoneInformation` and broadcasts `WM_SETTINGCHANGE`.
   - Returns structured JSON over a per-invocation `NamedPipeServerStream` (`TimeZoneSwitcher_IPC_<guid>`).
   - Never stores credentials and never executes shell commands.
4. **`TimeZoneSwitcher.App`**: WinUI 3 Fluent Design desktop app with `MicaBackdrop` main dashboard, `DesktopAcrylicBackdrop` compact system tray popup, and native Win32 `Shell_NotifyIconW` tray integration.
