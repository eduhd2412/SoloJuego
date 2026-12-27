Unicode true
!include "MUI2.nsh"
!include "x64.nsh"

!define NOMBRE "Solo Juego"
!define VERSION "1.1.5"
!define CLAVE "Software\Microsoft\Windows\CurrentVersion\Uninstall\SoloJuego"

Name "${NOMBRE} ${VERSION}"
OutFile "..\SoloJuego-Setup-${VERSION}.exe"
InstallDir "$PROGRAMFILES64\Solo Juego"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
BrandingText "Edu Gaming"

VIProductVersion "1.1.5.0"
VIAddVersionKey /LANG=1034 "ProductName" "${NOMBRE}"
VIAddVersionKey /LANG=1034 "CompanyName" "Edu Gaming"
VIAddVersionKey /LANG=1034 "FileDescription" "Instalador de ${NOMBRE}"
VIAddVersionKey /LANG=1034 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1034 "LegalCopyright" "Edu Gaming"

!define MUI_ICON "..\img\icono.ico"
!define MUI_UNICON "..\img\icono.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "lateral.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "lateral.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_BITMAP "cabecera.bmp"
!define MUI_WELCOMEPAGE_TEXT "Una idea de Edu Gaming, programada con la ayuda de Claude (IA).$\r$\n$\r$\nCierra lo que no hace falta mientras juegas y lo devuelve al terminar.$\r$\n$\r$\nPulsa Siguiente para continuar."
!define MUI_FINISHPAGE_RUN "$INSTDIR\SoloJuego.exe"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Spanish"

; No instalar ni quitar mientras el programa está abierto o el modo juego sigue activo.
!macro Comprobar un
Function ${un}Comprobar
  System::Call 'kernel32::OpenMutex(i 0x100000, i 0, t "SoloJuego_unico") p .r0'
  ${If} $0 P<> 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_ICONEXCLAMATION "Cierra Solo Juego antes de continuar." /SD IDOK
    Abort
  ${EndIf}
  SetShellVarContext current
  ${If} ${FileExists} "$APPDATA\SoloJuego\estado.txt"
    MessageBox MB_ICONEXCLAMATION "El modo juego sigue activo. Abre Solo Juego, pulsa 'Restaurar todo' y ciérralo." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd
!macroend
!insertmacro Comprobar ""
!insertmacro Comprobar "un."

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Solo Juego necesita Windows de 64 bits." /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  Call Comprobar
FunctionEnd

Function un.onInit
  SetRegView 64
  Call un.Comprobar
FunctionEnd

Section "Instalar"
  SetOutPath "$INSTDIR"
  File "..\SoloJuego.exe"
  File "..\sjdx.dll"
  File "..\LEEME.md"
  SetOutPath "$INSTDIR\img"
  File "..\img\splash.png"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Desinstalar.exe"

  SetShellVarContext all
  CreateShortcut "$SMPROGRAMS\Solo Juego.lnk" "$INSTDIR\SoloJuego.exe"
  CreateShortcut "$DESKTOP\Solo Juego.lnk" "$INSTDIR\SoloJuego.exe"

  WriteRegStr HKLM "${CLAVE}" "DisplayName" "${NOMBRE}"
  WriteRegStr HKLM "${CLAVE}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${CLAVE}" "Publisher" "Edu Gaming"
  WriteRegStr HKLM "${CLAVE}" "DisplayIcon" "$INSTDIR\SoloJuego.exe"
  WriteRegStr HKLM "${CLAVE}" "UninstallString" '"$INSTDIR\Desinstalar.exe"'
  WriteRegDWORD HKLM "${CLAVE}" "NoModify" 1
  WriteRegDWORD HKLM "${CLAVE}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  Delete "$INSTDIR\SoloJuego.exe"
  Delete "$INSTDIR\sjdx.dll"
  Delete "$INSTDIR\LEEME.md"
  Delete "$INSTDIR\img\splash.png"
  RMDir "$INSTDIR\img"
  Delete "$INSTDIR\Desinstalar.exe"
  RMDir "$INSTDIR"
  SetShellVarContext all
  Delete "$SMPROGRAMS\Solo Juego.lnk"
  Delete "$DESKTOP\Solo Juego.lnk"
  DeleteRegKey HKLM "${CLAVE}"
SectionEnd
