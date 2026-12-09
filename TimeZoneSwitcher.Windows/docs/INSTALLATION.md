# Installation Guide — TimeZoneSwitcher Windows Edition

## System Requirements
- **OS:** Windows 11 (or Windows 10 version 2004 / build 19041 or later)
- **Architecture:** x64 (or ARM64)
- **Permissions:** Standard user account (UAC prompt appears only if your account does not hold `SeTimeZonePrivilege`)

## Option 1: Install via MSIX Package
1. Download `TimeZoneSwitcher-Windows-x64.msix` (or `ARM64`) from the GitHub Releases page.
2. Verify the SHA-256 checksum against the `.sha256` file:
   ```powershell
   Get-FileHash .\TimeZoneSwitcher-Windows-x64.msix -Algorithm SHA256
   ```
3. If the package is signed with a self-signed or test certificate, install the certificate to **Local Machine -> Trusted People** first (Run PowerShell as Administrator):
   ```powershell
   Import-PfxCertificate -FilePath .\TimeZoneSwitcher-Dev.pfx -CertStoreLocation Cert:\LocalMachine\TrustedPeople
   ```
4. Double-click the `.msix` file and click **Install**.

## Option 2: Build & Run from Source
```powershell
cd TimeZoneSwitcher.Windows
dotnet restore src\TimeZoneSwitcher.App\TimeZoneSwitcher.App.csproj -p:Platform=x64
dotnet build src\TimeZoneSwitcher.App\TimeZoneSwitcher.App.csproj -c Release -p:Platform=x64
```
