; AlaskaLauncher installer (Inno Setup 6).
; Build it with installer\build-installer.ps1, which publishes both executables
; and passes the version in as AppVersion.

#ifndef AppVersion
  #define AppVersion "0.1.9"
#endif

#ifndef SourceDir
  #define SourceDir "..\artifacts\install"
#endif

#define AppName        "AlaskaLauncher"
#define AppPublisher   "AlaskaLauncher"
#define AppExe         "Launcher.exe"
#define MainExe        "AlaskaLauncher.exe"

[Setup]
AppId={{7B0E5C43-9A1D-4F2B-8C6E-2D4A9F1B7C30}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
VersionInfoVersion={#AppVersion}.0
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} Setup
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#MainExe}
SetupIconFile=..\src\AlaskaLauncher\Assets\logo.ico
OutputDir=..\artifacts
OutputBaseFilename={#AppName}-{#AppVersion}-win-x64-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=classic
DisableWelcomePage=no
DisableDirPage=no
DisableReadyPage=no
DisableFinishedPage=no
WizardSizePercent=115
ShowLanguageDialog=yes
WizardImageFile=wizard-large.bmp
WizardSmallImageFile=wizard-small.bmp
; Per-user install by default: no elevation prompt, and Discord's IPC pipe stays reachable
; (an elevated launcher cannot talk to a non-elevated Discord client).
; Pass /ALLUSERS for an administrator installation.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex=Local\{#AppName}.Desktop
CloseApplications=yes
RestartApplications=no
AllowNoIcons=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "hungarian"; MessagesFile: "compiler:Languages\Hungarian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "InstallDir"; ValueData: "{app}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "Version"; ValueData: "{#AppVersion}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "Installed"; ValueData: "1"; Flags: uninsdeletekey

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

