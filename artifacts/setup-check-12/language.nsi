Unicode true
RequestExecutionLevel user
Name "AlaskaLauncher language test"
OutFile "CheckLanguage.exe"
SilentInstall silent
!include "LogicLib.nsh"
LoadLanguageFile "${NSISDIR}\Contrib\Language files\English.nlf"
LoadLanguageFile "${NSISDIR}\Contrib\Language files\Hungarian.nlf"
LoadLanguageFile "${NSISDIR}\Contrib\Language files\German.nlf"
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
Function TestLanguage
    StrCpy $LANGUAGE ${LANG_ENGLISH}
    StrCpy $0 0
    StrCpy $0 $R0
    IntOp $0 $0 & 0x3ff
    IntOp $1 ${LANG_HUNGARIAN} & 0x3ff
    IntOp $2 ${LANG_GERMAN} & 0x3ff
    ${If} $0 == $1
        StrCpy $LANGUAGE ${LANG_HUNGARIAN}
    ${ElseIf} $0 == $2
        StrCpy $LANGUAGE ${LANG_GERMAN}
    ${EndIf}
FunctionEnd
Section
!macro Check Id Expected
    StrCpy $R0 ${Id}
    Call TestLanguage
    StrCmp $LANGUAGE ${Expected} +3
    SetErrorLevel 1
    Quit
!macroend
!insertmacro Check 1038 1038
!insertmacro Check 1031 1031
!insertmacro Check 3079 1031
!insertmacro Check 2057 1033
!insertmacro Check 1036 1033
!insertmacro Check 0 1033
Call SelectSetupLanguage
SetErrorLevel $LANGUAGE
SectionEnd
