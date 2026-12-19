; AlaskaLauncher installer (Inno Setup 6).
; Build it with installer\build-installer.ps1, which publishes both executables
; and passes the version in as AppVersion.

#ifndef AppVersion
  #define AppVersion "0.3.1"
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
DefaultDirName={code:DefaultInstallDir}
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
ShowLanguageDialog=no
WizardImageFile=wizard-large.bmp
WizardSmallImageFile=wizard-small.bmp
; Match the existing NSIS installation and auto-updater's machine-wide registry.
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex=Local\{#AppName}.Desktop
CloseApplications=yes
RestartApplications=no
AllowNoIcons=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "hungarian"; MessagesFile: "compiler:Languages\Hungarian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{commonprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKLM64; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "InstallDir"; ValueData: "{app}"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKLM64; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "Version"; ValueData: "{#AppVersion}"; Flags: uninsdeletevalue uninsdeletekeyifempty

[Code]
function DefaultInstallDir(Param: String): String;
begin
  if not RegQueryStringValue(HKLM64, 'Software\AlaskaLauncher', 'InstallDir', Result) or (Result = '') then
    Result := ExpandConstant('{autopf}\AlaskaLauncher');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\portable.flag')) then
    Result := 'Choose the installed AlaskaLauncher folder, not a portable copy.';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var PreviousDir: String;
begin
  { Migrate the old NSIS uninstall entry only after a successful install,
    and only when it points at the exact same installation directory. }
  if (CurStep = ssPostInstall) and
     RegQueryStringValue(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\AlaskaLauncher', 'InstallLocation', PreviousDir) and
     (CompareText(RemoveBackslashUnlessRoot(PreviousDir), RemoveBackslashUnlessRoot(ExpandConstant('{app}'))) = 0) then
  begin
    DeleteFile(ExpandConstant('{app}\Uninstall.exe'));
    RegDeleteKeyIncludingSubkeys(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\AlaskaLauncher');
  end;
end;

