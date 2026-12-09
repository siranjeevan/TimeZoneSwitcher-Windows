# Troubleshooting Guide

## UAC Prompt Appears When Switching Timezone
On domain-joined or multi-user Windows 11 PCs, `SeTimeZonePrivilege` is restricted to Administrators. `TimeZoneSwitcher.App` first attempts a direct in-process switch; if `SeTimeZonePrivilege` is not held, it launches `TimeZoneSwitcher.ElevatedHelper.exe` via standard Windows UAC.

## MSIX Sideloading Fails ("App installation failed with error message: A certificate chain processed...")
Unsigned or self-signed MSIX packages require either:
1. Sideloading / Developer Mode enabled in **Windows Settings -> System -> For developers**, and
2. The signing certificate imported into `Cert:\LocalMachine\TrustedPeople`.

## Tray Icon Does Not Appear
Check **Settings -> Personalization -> Taskbar -> Other system tray icons** in Windows 11 and ensure **TimeZone Switcher** is toggled On.
