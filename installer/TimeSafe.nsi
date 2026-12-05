; Installateur TimeSafe — aucun PowerShell, aucune connexion réseau.
Unicode true
!include "MUI2.nsh"

Name "TimeSafe"
OutFile "TimeSafe-Setup.exe"
InstallDir "$PROGRAMFILES64\TimeSafe"
RequestExecutionLevel admin
SetCompressor /SOLID lzma

!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\TimeSafe.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Ouvrir TimeSafe maintenant"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "French"

Section "Install"
  SetRegView 64
  SetOutPath "$INSTDIR"
  File "${PUBLISH_DIR}\TimeSafe.exe"
  WriteUninstaller "$INSTDIR\Desinstaller.exe"
  CreateShortcut "$DESKTOP\TimeSafe.lnk" "$INSTDIR\TimeSafe.exe"
  CreateDirectory "$SMPROGRAMS\TimeSafe"
  CreateShortcut "$SMPROGRAMS\TimeSafe\TimeSafe.lnk" "$INSTDIR\TimeSafe.exe"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeSafe" "DisplayName" "TimeSafe"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeSafe" "UninstallString" '"$INSTDIR\Desinstaller.exe"'
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeSafe" "DisplayVersion" "2.0.0"
  WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeSafe" "NoModify" 1
SectionEnd

; La désinstallation ne touche jamais aux sauvegardes ni à l'historique (ProgramData\TimeSafe).
Section "Uninstall"
  SetRegView 64
  nsExec::Exec '"$SYSDIR\schtasks.exe" /Delete /TN TimeSafeMensuelle /F'
  Delete "$DESKTOP\TimeSafe.lnk"
  Delete "$SMPROGRAMS\TimeSafe\TimeSafe.lnk"
  RMDir "$SMPROGRAMS\TimeSafe"
  Delete "$INSTDIR\TimeSafe.exe"
  Delete "$INSTDIR\Desinstaller.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\TimeSafe"
SectionEnd
