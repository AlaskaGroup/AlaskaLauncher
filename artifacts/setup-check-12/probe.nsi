Unicode true
RequestExecutionLevel user
Name "AlaskaLauncher destination test"
OutFile "Check.exe"
SilentInstall silent
Section
StrCpy $INSTDIR "$LOCALAPPDATA\Programs\AlaskaLauncher-Probe-12"
System::Call 'kernel32::CreateDirectoryW(w "$INSTDIR", p 0) i.r2 ?e'
Pop $3
StrCmp $2 0 failed
GetTempFileName $0 "$INSTDIR"
IfErrors temp
FileOpen $1 "$0" w
IfErrors write
FileWrite $1 "AlaskaLauncher"
FileClose $1
Delete "$0"
RMDir "$INSTDIR"
SetErrorLevel 0
Quit
temp:
SetErrorLevel 101
RMDir "$INSTDIR"
Quit
write:
SetErrorLevel 102
Delete "$0"
RMDir "$INSTDIR"
Quit
failed:
SetErrorLevel $3
SectionEnd
