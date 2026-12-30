Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!define UninstallKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\Shiyi"
!define LegacyKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\RightClickTranslate"
!define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

Name "Shiyi · 拾译"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\Programs\Shiyi"
InstallDirRegKey HKCU "${UninstallKey}" "InstallLocation"
RequestExecutionLevel user
SetCompressor zlib

!define MUI_ICON "..\src\Shiyi\Assets\Translator.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\App\Shiyi.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(RunApp)"
!define MUI_FINISHPAGE_SHOWREADME
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(DesktopIcon)"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION CreateDesktopShortcut
!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE ValidateDirectory
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "TradChinese"
!insertmacro MUI_LANGUAGE "Japanese"
!insertmacro MUI_LANGUAGE "Korean"
!insertmacro MUI_LANGUAGE "French"
!insertmacro MUI_LANGUAGE "German"
!insertmacro MUI_LANGUAGE "Spanish"
LangString RunApp ${LANG_ENGLISH} "Run Shiyi"
LangString DesktopIcon ${LANG_ENGLISH} "Create a desktop shortcut"
LangString QuitFirst ${LANG_ENGLISH} "Quit Shiyi from the system tray first."
LangString RequireX64 ${LANG_ENGLISH} "This installer requires 64-bit Windows (x64)."
LangString ChooseFolder ${LANG_ENGLISH} "This folder contains another application. Choose a different folder."

LangString RunApp ${LANG_SIMPCHINESE} "立即运行拾译"
LangString DesktopIcon ${LANG_SIMPCHINESE} "创建桌面快捷方式"
LangString QuitFirst ${LANG_SIMPCHINESE} "请先从托盘退出拾译。"
LangString RequireX64 ${LANG_SIMPCHINESE} "此安装包适用于 Windows x64。"
LangString ChooseFolder ${LANG_SIMPCHINESE} "该目录已有其他程序文件，请选择另一个安装目录。"

LangString RunApp ${LANG_TRADCHINESE} "執行拾譯"
LangString DesktopIcon ${LANG_TRADCHINESE} "建立桌面捷徑"
LangString QuitFirst ${LANG_TRADCHINESE} "請先從系統匣結束拾譯。"
LangString RequireX64 ${LANG_TRADCHINESE} "此安裝程式適用於 Windows x64。"
LangString ChooseFolder ${LANG_TRADCHINESE} "此資料夾已有其他程式，請選擇其他資料夾。"

LangString RunApp ${LANG_JAPANESE} "Shiyi を起動"
LangString DesktopIcon ${LANG_JAPANESE} "デスクトップにショートカットを作成"
LangString QuitFirst ${LANG_JAPANESE} "先にトレイから Shiyi を終了してください。"
LangString RequireX64 ${LANG_JAPANESE} "Windows x64 が必要です。"
LangString ChooseFolder ${LANG_JAPANESE} "別のアプリがあります。他のフォルダーを選択してください。"

LangString RunApp ${LANG_KOREAN} "Shiyi 실행"
LangString DesktopIcon ${LANG_KOREAN} "바탕 화면 바로 가기 만들기"
LangString QuitFirst ${LANG_KOREAN} "먼저 트레이에서 Shiyi를 종료하세요."
LangString RequireX64 ${LANG_KOREAN} "Windows x64가 필요합니다."
LangString ChooseFolder ${LANG_KOREAN} "다른 프로그램이 있습니다. 다른 폴더를 선택하세요."

LangString RunApp ${LANG_FRENCH} "Lancer Shiyi"
LangString DesktopIcon ${LANG_FRENCH} "Créer un raccourci sur le bureau"
LangString QuitFirst ${LANG_FRENCH} "Quittez Shiyi depuis la zone de notification."
LangString RequireX64 ${LANG_FRENCH} "Windows x64 est requis."
LangString ChooseFolder ${LANG_FRENCH} "Une autre application utilise ce dossier. Choisissez un autre dossier."

LangString RunApp ${LANG_GERMAN} "Shiyi starten"
LangString DesktopIcon ${LANG_GERMAN} "Desktopverknüpfung erstellen"
LangString QuitFirst ${LANG_GERMAN} "Bitte zuerst Shiyi im Infobereich beenden."
LangString RequireX64 ${LANG_GERMAN} "Windows x64 ist erforderlich."
LangString ChooseFolder ${LANG_GERMAN} "Dieser Ordner enthält ein anderes Programm. Bitte einen anderen Ordner wählen."

LangString RunApp ${LANG_SPANISH} "Ejecutar Shiyi"
LangString DesktopIcon ${LANG_SPANISH} "Crear acceso directo en el escritorio"
LangString QuitFirst ${LANG_SPANISH} "Cierra Shiyi desde la bandeja del sistema."
LangString RequireX64 ${LANG_SPANISH} "Se requiere Windows x64."
LangString ChooseFolder ${LANG_SPANISH} "Esta carpeta contiene otro programa. Elige otra carpeta."


!macro RequireAppClosed
  System::Call 'kernel32::OpenMutexW(i 0x00100000, i 0, w "Local\RightClickTranslate") p .r0'
  ${If} $0 != 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(QuitFirst)" /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
!macroend

Function .onInit
  ${IfNot} ${Silent}
    !insertmacro MUI_LANGDLL_DISPLAY
  ${EndIf}
  SetRegView 64
  ${IfNot} ${IsNativeAMD64}
    MessageBox MB_OK|MB_ICONSTOP "$(RequireX64)" /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  !insertmacro RequireAppClosed
  ; Offer an existing installation for in-place upgrades so its model stays available.
  ReadRegStr $0 HKCU "${UninstallKey}" "InstallLocation"
  ${If} $0 == ""
  ${AndIf} $INSTDIR == "$LOCALAPPDATA\Programs\Shiyi"
    ReadRegStr $0 HKCU "${LegacyKey}" "InstallLocation"
    ${If} $0 != ""
    ${AndIf} ${FileExists} "$0\App\RightClickTranslate.exe"
      StrCpy $INSTDIR "$0"
    ${EndIf}
  ${EndIf}
FunctionEnd

Function ValidateDirectory
  ReadRegStr $0 HKCU "${UninstallKey}" "UninstallString"
  ${If} $0 == '"$INSTDIR\Uninstall.exe"'
    Return
  ${EndIf}
  ReadRegStr $0 HKCU "${LegacyKey}" "UninstallString"
  ${If} $0 == '"$INSTDIR\Uninstall.exe"'
  ${AndIf} ${FileExists} "$INSTDIR\App\RightClickTranslate.exe"
    Return
  ${EndIf}
  ${If} ${FileExists} "$INSTDIR\App\*.*"
  ${OrIf} ${FileExists} "$INSTDIR\Uninstall.exe"
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(ChooseFolder)" /SD IDOK
    IfSilent 0 +2
      SetErrorLevel 1
    Abort
  ${EndIf}
FunctionEnd

Function un.onInit
  !insertmacro RequireAppClosed
FunctionEnd

Function CreateDesktopShortcut
  SetShellVarContext current
  CreateShortcut "$DESKTOP\拾译.lnk" "$INSTDIR\App\Shiyi.exe" "" "$INSTDIR\App\Shiyi.exe" 0
FunctionEnd

Section "Install"
  SetRegView 64
  SetShellVarContext current
  Call ValidateDirectory
  CreateDirectory "$INSTDIR\Model"
  SetOutPath "$INSTDIR\App"
  File /r /x Model /x v5 "${STAGE}\*"
  SetOutPath "$INSTDIR\App\models\v5"
  File "${STAGE}\models\v5\ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx"
  Delete "$INSTDIR\App\models\v5\ch_PP-OCRv5_mobile_det.onnx"
  Delete "$INSTDIR\App\models\v5\ch_PP-OCRv5_rec_mobile.onnx"
  Delete "$INSTDIR\App\models\v5\ppocrv5_dict.txt"
  SetOutPath "$INSTDIR\App"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "Software\Google\Chrome\NativeMessagingHosts\com.shiyi.translation" "" "$INSTDIR\App\com.shiyi.translation.json"
  WriteRegStr HKCU "Software\Microsoft\Edge\NativeMessagingHosts\com.shiyi.translation" "" "$INSTDIR\App\com.shiyi.translation.json"
  ${If} ${FileExists} "$LOCALAPPDATA\RightClickTranslate\settings.json"
  ${AndIfNot} ${FileExists} "$LOCALAPPDATA\Shiyi\settings.json"
    CreateDirectory "$LOCALAPPDATA\Shiyi"
    Rename "$LOCALAPPDATA\RightClickTranslate\settings.json" "$LOCALAPPDATA\Shiyi\settings.json"
    RMDir "$LOCALAPPDATA\RightClickTranslate"
  ${EndIf}
  ReadRegStr $0 HKCU "${LegacyKey}" "InstallLocation"
  ${If} $0 == $INSTDIR
    ReadRegStr $1 HKCU "${RunKey}" "拾译"
    ${If} $1 == '"$INSTDIR\App\RightClickTranslate.exe"'
    ${OrIf} $1 == "$INSTDIR\App\RightClickTranslate.exe"
      WriteRegStr HKCU "${RunKey}" "拾译" '"$INSTDIR\App\Shiyi.exe"'
    ${EndIf}
    Delete "$INSTDIR\App\RightClickTranslate.exe"
    Delete "$INSTDIR\App\RightClickTranslate.dll"
    Delete "$INSTDIR\App\RightClickTranslate.deps.json"
    Delete "$INSTDIR\App\RightClickTranslate.runtimeconfig.json"
    Delete "$SMPROGRAMS\右键翻译.lnk"
    DeleteRegKey HKCU "${LegacyKey}"
  ${EndIf}
  CreateShortcut "$SMPROGRAMS\拾译.lnk" "$INSTDIR\App\Shiyi.exe"
  ${If} ${Silent}
  ${OrIf} ${FileExists} "$DESKTOP\拾译.lnk"
    Call CreateDesktopShortcut
  ${EndIf}
  WriteRegStr HKCU "${UninstallKey}" "DisplayName" "拾译"
  WriteRegStr HKCU "${UninstallKey}" "DisplayVersion" "1.8.0"
  WriteRegStr HKCU "${UninstallKey}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UninstallKey}" "DisplayIcon" "$INSTDIR\App\Shiyi.exe"
  WriteRegStr HKCU "${UninstallKey}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UninstallKey}" "NoModify" 1
  WriteRegDWORD HKCU "${UninstallKey}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  SetRegView 64
  SetShellVarContext current
  ReadRegStr $0 HKCU "${UninstallKey}" "InstallLocation"
  ${If} $0 == $INSTDIR
    Delete "$SMPROGRAMS\拾译.lnk"
    Delete "$DESKTOP\拾译.lnk"
    DeleteRegKey HKCU "Software\Google\Chrome\NativeMessagingHosts\com.shiyi.translation"
    DeleteRegKey HKCU "Software\Microsoft\Edge\NativeMessagingHosts\com.shiyi.translation"
    DeleteRegValue HKCU "${RunKey}" "拾译"
    DeleteRegKey HKCU "${UninstallKey}"
  ${EndIf}
  ${If} ${FileExists} "$INSTDIR\App\Shiyi.exe"
    RMDir /r "$INSTDIR\App"
  ${EndIf}
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR\Model"
  RMDir "$INSTDIR"
SectionEnd
