Unicode true
RequestExecutionLevel user
Name "AlaskaLauncher path test"
OutFile "CheckPath.exe"
SilentInstall silent
InstallDir "$PROGRAMFILES64\AlaskaLauncher"
Section
SetRegView 64
SetShellVarContext all
StrCmp $INSTDIR "C:\Program Files\AlaskaLauncher" 0 wrong
SetErrorLevel 0
Quit
wrong:
SetErrorLevel 4
SectionEnd
