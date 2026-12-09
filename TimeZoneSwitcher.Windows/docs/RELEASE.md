# Release & Publishing Guide

## Local MSIX Packaging
```powershell
cd TimeZoneSwitcher.Windows\installer
.\build-msix.ps1 -Platform x64 -Configuration Release
```
This outputs:
- `TimeZoneSwitcher.Windows\artifacts\msix\TimeZoneSwitcher-Windows-x64.msix`
- `TimeZoneSwitcher.Windows\artifacts\msix\TimeZoneSwitcher-Windows-x64.msix.sha256`

To sign the MSIX during packaging:
```powershell
.\build-msix.ps1 -Platform x64 -Configuration Release -CertificatePath .\TimeZoneSwitcher-Dev.pfx -CertificatePassword "YourPassword"
```

## GitHub Actions Automated Release
1. Configure repository secrets (optional, for signed releases):
   - `WINDOWS_SIGNING_PFX_BASE64`
   - `WINDOWS_SIGNING_PASSWORD`
2. Push a tag matching `win-v*` (for example `git tag win-v1.0.0 && git push origin win-v1.0.0`).
3. The `.github/workflows/release-windows.yml` workflow builds `x64` and `ARM64`, runs all unit and integration tests, packages MSIX installers, computes SHA-256 checksums, and creates a GitHub Release.
