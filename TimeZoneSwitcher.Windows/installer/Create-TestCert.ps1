param(
    [string]$OutputPath = ".\TimeZoneSwitcher-Dev.pfx",
    [string]$Password = "TimeZoneSwitcherDev!"
)

$ErrorActionPreference = "Stop"
$cert = New-SelfSignedCertificate `
    -Type Custom `
    -Subject "CN=TimeZoneSwitcher" `
    -KeyUsage DigitalSignature `
    -FriendlyName "TimeZoneSwitcher Windows Dev Certificate" `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")

$securePwd = ConvertTo-SecureString -String $Password -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath $OutputPath -Password $securePwd | Out-Null

Write-Host "Created self-signed test certificate: $OutputPath"
Write-Host "To trust locally for sideloading (Run as Administrator):"
Write-Host "  Import-PfxCertificate -FilePath '$OutputPath' -CertStoreLocation Cert:\LocalMachine\TrustedPeople -Password (ConvertTo-SecureString '$Password' -AsPlainText -Force)"
