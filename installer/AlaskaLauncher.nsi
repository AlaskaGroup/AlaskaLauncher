Unicode true
RequestExecutionLevel admin
Name "AlaskaLauncher"
OutFile "${Output}"
InstallDir "$PROGRAMFILES64\AlaskaLauncher"
SetCompressor /SOLID lzma
AllowSkipFiles off
VIProductVersion "${Version}.0"
VIAddVersionKey "ProductName" "AlaskaLauncher"
VIAddVersionKey "FileDescription" "AlaskaLauncher Setup"
VIAddVersionKey "FileVersion" "${Version}"
VIAddVersionKey "LegalCopyright" "AlaskaLauncher"

!include "MUI2.nsh"
!include "FileFunc.nsh"
!define MUI_ICON "..\src\AlaskaLauncher\Assets\logo.ico"
!define MUI_UNICON "..\src\AlaskaLauncher\Assets\logo.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${NSISDIR}\Contrib\Graphics\Wizard\win.bmp"
BrandingText " "

Var DestinationLabel
Var ShortcutBox
Var ShortcutState
Var WelcomeIcon
Var Writable

!define MUI_WELCOMEPAGE_TITLE "$(WelcomeTitle)"
!define MUI_WELCOMEPAGE_TEXT " "
!define MUI_PAGE_CUSTOMFUNCTION_SHOW WelcomeOptions
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE SaveOptions
!define MUI_PAGE_CUSTOMFUNCTION_DESTROYED ReleaseIcon
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Hungarian"
!insertmacro MUI_LANGUAGE "German"

LangString WelcomeTitle ${LANG_ENGLISH} "Welcome to the install wizard for$\r$\nAlaskaLauncher ${Version}"
LangString WelcomeTitle ${LANG_HUNGARIAN} "Üdvözöl az AlaskaLauncher$\r$\n${Version} telepítővarázslója"
LangString WelcomeTitle ${LANG_GERMAN} "Willkommen beim Setup von$\r$\nAlaskaLauncher ${Version}"
LangString Destination ${LANG_ENGLISH} "AlaskaLauncher will be installed in the following folder."
LangString Destination ${LANG_HUNGARIAN} "Az AlaskaLauncher a következő mappába kerül."
LangString Destination ${LANG_GERMAN} "AlaskaLauncher wird im folgenden Ordner installiert."
LangString ChangeFolder ${LANG_ENGLISH} "Change"
LangString ChangeFolder ${LANG_HUNGARIAN} "Módosítás"
LangString ChangeFolder ${LANG_GERMAN} "Ändern"
LangString ReadyText ${LANG_ENGLISH} "Click Next to start installation."
LangString ReadyText ${LANG_HUNGARIAN} "A telepítés indításához kattints a Tovább gombra."
LangString ReadyText ${LANG_GERMAN} "Klicke zum Installieren auf Weiter."
LangString DesktopOption ${LANG_ENGLISH} "Place shortcut on Desktop"
LangString DesktopOption ${LANG_HUNGARIAN} "Parancsikon létrehozása az asztalon"
LangString DesktopOption ${LANG_GERMAN} "Desktopverknüpfung erstellen"
LangString FolderError ${LANG_ENGLISH} "Setup cannot write to this folder. Close AlaskaLauncher or choose another folder using Change."
LangString FolderError ${LANG_HUNGARIAN} "A telepítő nem tud ebbe a mappába írni. Zárd be az AlaskaLaunchert, vagy válassz másik mappát a Módosítás gombbal."
LangString FolderError ${LANG_GERMAN} "Kein Schreibzugriff. Schließe AlaskaLauncher oder wähle über Ändern einen anderen Ordner."
LangString CloseApp ${LANG_ENGLISH} "Close AlaskaLauncher before updating."
LangString CloseApp ${LANG_HUNGARIAN} "A frissítés előtt zárd be az AlaskaLaunchert."
LangString CloseApp ${LANG_GERMAN} "Schließe AlaskaLauncher vor dem Update."

; Test the actual destination with this process's access rights. Never truncate a DLL.
Function CheckDestination
    StrCpy $Writable 0
    StrCmp $INSTDIR "" done
    IfFileExists "$INSTDIR\portable.flag" done
    StrCpy $3 0
    IfFileExists "$INSTDIR\." probe
    ; The parent may be writable even if inspecting higher-level folders fails.
    System::Call 'kernel32::CreateDirectoryW(w "$INSTDIR", p 0) i.r2'
    StrCmp $2 0 done
    StrCpy $3 1
    probe:
    ClearErrors
    GetTempFileName $0 "$INSTDIR"
    IfErrors cleanup
    ClearErrors
    FileOpen $1 "$0" w
    IfErrors failed
    FileWrite $1 "AlaskaLauncher"
    FileClose $1
    IfErrors failed
    Delete "$0"
    IfErrors cleanup
    IfFileExists "$INSTDIR\Accessibility.dll" 0 success
    System::Call 'kernel32::CreateFileW(w "$INSTDIR\Accessibility.dll", i 0x40000000, i 7, p 0, i 3, i 0, p 0) p.r2'
    StrCmp $2 -1 cleanup
    System::Call 'kernel32::CloseHandle(p r2)'
    success:
    StrCpy $Writable 1
    Goto cleanup
    failed:
    Delete "$0"
    cleanup:
    StrCmp $3 1 0 done
    RMDir "$INSTDIR"
    done:
    ClearErrors
FunctionEnd

Function CheckRunning
    System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\AlaskaLauncher.Desktop") p.r0'
    StrCmp $0 0 done
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(CloseApp)" /SD IDOK
    SetErrorLevel 2
    Abort
    done:
FunctionEnd

; Match the Windows display language, including regional variants such as de-AT.
Function SelectSetupLanguage
    StrCpy $LANGUAGE ${LANG_ENGLISH}
    StrCpy $0 0
    System::Call 'kernel32::GetUserDefaultUILanguage() i.r0'
    IntOp $0 $0 & 0x3ff
    IntOp $1 ${LANG_HUNGARIAN} & 0x3ff
    IntOp $2 ${LANG_GERMAN} & 0x3ff
    ${If} $0 == $1
        StrCpy $LANGUAGE ${LANG_HUNGARIAN}
    ${ElseIf} $0 == $2
        StrCpy $LANGUAGE ${LANG_GERMAN}
    ${EndIf}
FunctionEnd

Function .onInit
    Call SelectSetupLanguage
    SetRegView 64
    SetShellVarContext all
    StrCpy $ShortcutState ${BST_CHECKED}
    Call CheckRunning
FunctionEnd

Function un.onInit
    SetRegView 64
    SetShellVarContext all
FunctionEnd

Function WelcomeOptions
    ShowWindow $mui.WelcomePage.Text ${SW_HIDE}
    ${NSD_SetText} $mui.Button.Next "$(^NextBtn)"
    ${NSD_CreateIcon} 295u 6u 24u 24u ""
    Pop $0
    ${NSD_SetIconFromInstaller} $0 $WelcomeIcon

    ${NSD_CreateLabel} 120u 43u 199u 22u "$(Destination)"
    Pop $0
    SetCtlColors $0 000000 FFFFFF
    ${NSD_CreateLabel} 120u 67u 199u 12u "$INSTDIR"
    Pop $DestinationLabel
    ${NSD_AddStyle} $DestinationLabel ${SS_PATHELLIPSIS}|${SS_NOPREFIX}
    SetCtlColors $DestinationLabel 000000 D9E6FC
    ${NSD_CreateLink} 272u 80u 47u 12u "$(ChangeFolder)"
    Pop $0
    SetCtlColors $0 0000CC FFFFFF
    ${NSD_OnClick} $0 BrowseDestination

    ${NSD_CreateLabel} 120u 106u 199u 24u "$(ReadyText)"
    Pop $0
    SetCtlColors $0 000000 FFFFFF
    ${NSD_CreateCheckBox} 120u 143u 199u 15u "$(DesktopOption)"
    Pop $ShortcutBox
    SetCtlColors $ShortcutBox 000000 FFFFFF
    ${NSD_SetState} $ShortcutBox $ShortcutState
FunctionEnd

Function BrowseDestination
    Pop $0
    nsDialogs::SelectFolderDialog "$(Destination)" "$INSTDIR"
    Pop $0
    StrCmp $0 "error" done
    StrCmp $0 "" done
    ${GetFileName} "$0" $1
    StrCmp $1 "AlaskaLauncher" +2
    StrCpy $0 "$0\AlaskaLauncher"
    StrCpy $INSTDIR "$0"
    ${NSD_SetText} $DestinationLabel "$INSTDIR"
    done:
FunctionEnd

Function SaveOptions
    ${NSD_GetState} $ShortcutBox $ShortcutState
    Call CheckRunning
    Call CheckDestination
    StrCmp $Writable 1 done
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(FolderError)$\r$\n$INSTDIR"
    Abort
    done:
FunctionEnd

Function ReleaseIcon
    ${NSD_FreeIcon} $WelcomeIcon
FunctionEnd

!define UninstallKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\AlaskaLauncher"
Section "AlaskaLauncher ${Version}" Main
    SectionIn RO
    IfSilent 0 checked
    Call CheckDestination
    StrCmp $Writable 1 0 destinationFailed
    checked:
    IfFileExists "$INSTDIR\." ready
    System::Call 'kernel32::CreateDirectoryW(w "$INSTDIR", p 0) i.r2'
    StrCmp $2 0 destinationFailed
    ready:
    ClearErrors
    SetOutPath "$INSTDIR"
    IfErrors destinationFailed
    SetOverwrite ifdiff
    File /r "${SourceDir}\*"
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    WriteRegStr HKLM "Software\AlaskaLauncher" "InstallDir" "$INSTDIR"
    WriteRegStr HKLM "Software\AlaskaLauncher" "Version" "${Version}"
    WriteRegStr HKLM "${UninstallKey}" "DisplayName" "AlaskaLauncher"
    WriteRegStr HKLM "${UninstallKey}" "DisplayVersion" "${Version}"
    WriteRegStr HKLM "${UninstallKey}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKLM "${UninstallKey}" "DisplayIcon" "$INSTDIR\Launcher.exe"
    WriteRegStr HKLM "${UninstallKey}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    ; A silent install is an update: keep the existing shortcuts as they are.
    IfSilent done
    CreateShortcut "$SMPROGRAMS\AlaskaLauncher.lnk" "$INSTDIR\Launcher.exe"
    Goto done
    destinationFailed:
    SetErrorLevel 3
    Abort "$(FolderError)"
    done:
SectionEnd

Section "-Desktop shortcut"
    IfSilent desktopDone
    StrCmp $ShortcutState 1 0 desktopDone
    CreateShortcut "$DESKTOP\AlaskaLauncher.lnk" "$INSTDIR\Launcher.exe"
    desktopDone:
SectionEnd

Section "Uninstall"
    !include "${UninstallFiles}"
    Delete "$SMPROGRAMS\AlaskaLauncher.lnk"
    Delete "$DESKTOP\AlaskaLauncher.lnk"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
    DeleteRegKey HKLM "${UninstallKey}"
    DeleteRegValue HKLM "Software\AlaskaLauncher" "InstallDir"
    DeleteRegValue HKLM "Software\AlaskaLauncher" "Version"
    DeleteRegKey /ifempty HKLM "Software\AlaskaLauncher"
SectionEnd
