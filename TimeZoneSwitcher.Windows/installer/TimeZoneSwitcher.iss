#define MyAppName "TimeZone Switcher"
#define MyAppVersion "1.0.2"
#define MyAppPublisher "siranjeevan"
#define MyAppExeName "TimeZoneSwitcher.App.exe"
#define PublishDir "..\artifacts\publish\x64"

[Setup]
AppId={{7E4A8F1B-3A9D-4C5D-8E7B-1234567890AB}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\TimeZoneSwitcher
DefaultGroupName={#MyAppName}
PrivilegesRequired=lowest
OutputDir=..\artifacts\installer
OutputBaseFilename=TimeZoneSwitcher-Setup-x64
SetupIconFile=..\src\TimeZoneSwitcher.App\Assets\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
AppMutex=Local\TimeZoneSwitcher.Windows.SingleInstance.Mutex
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "Launch TimeZone Switcher automatically at Windows startup"; GroupDescription: "Additional options:"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "TimeZoneSwitcher"; ValueData: """{app}\{#MyAppExeName}"" --minimized"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
