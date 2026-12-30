Unicode true
RequestExecutionLevel user
!include "MUI2.nsh"
!include "LogicLib.nsh"
Name "小梨子千川助手 · 通用版 0.11.3"
!define APP "小梨子千川助手.exe"
!define LABEL "小梨子千川助手 · 通用版"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\PearQianchuanSharedKey${SUFFIX}"
OutFile "${OUTPUT}"
SetCompressor /SOLID lzma
Icon "..\Lantern.ico"
UninstallIcon "..\Lantern.ico"
VIProductVersion "0.11.3.0"
VIAddVersionKey "FileVersion" "0.11.3"
VIAddVersionKey "ProductName" "小梨子千川助手 · 通用版"
VIAddVersionKey "FileDescription" "小梨子千川助手安装程序"
VIAddVersionKey "LegalCopyright" "小梨子"
!define MUI_ICON "..\Lantern.ico"
!define MUI_UNICON "..\Lantern.ico"
!define MUI_WELCOMEPAGE_TITLE "安装小梨子千川助手"
!define MUI_WELCOMEPAGE_TEXT "通用版  0.11.3   /   Windows x64$\r$\n$\r$\n安装到当前用户的本地应用目录，创建桌面和开始菜单快捷方式。保留账号、通知规则和经营数据。已启用的通知后台将迁移到安装目录。$\r$\n$\r$\n请先退出已打开的千川助手窗口。无需关闭独立的报表后台。"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP}"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"
InstallDir "$LOCALAPPDATA\Programs\PearQianchuanShare\${BUILD}"
Var desk
Var menu
Var startupLink
!macro paths
 SetShellVarContext current
 SetRegView 64
!ifdef VERIFY
 StrCpy $desk "${VERIFY}\Desktop"
 StrCpy $menu "${VERIFY}\Programs"
 StrCpy $startupLink "${VERIFY}\test.lnk"
!else
 StrCpy $desk "$DESKTOP"
 StrCpy $menu "$SMPROGRAMS"
 StrCpy $startupLink "$SMSTARTUP\小梨子千川助手 · 通用版报表.lnk"
!endif
!macroend
Function .onInit
 !insertmacro paths
FunctionEnd
Function un.onInit
 !insertmacro paths
FunctionEnd
!macro worker mode
 InitPluginsDir
 File "/oname=$PLUGINSDIR\Route.exe" "Route.exe"
 ExecWait '"$PLUGINSDIR\Route.exe" ${mode} "$startupLink" "$INSTDIR\${APP}"' $0
 ${If} $0 != 0
  MessageBox MB_ICONEXCLAMATION "通知后台切换未完成（$0）。请检查消息中心中的后台状态。" /SD IDOK
  SetErrorLevel 5
 ${EndIf}
!macroend
!macro stage n
 FileOpen $9 "$EXEDIR\stage" w
 FileWrite $9 "${n}"
 FileClose $9
 ClearErrors
!macroend
Section
 !insertmacro paths
 StrCpy $8 71
 !insertmacro stage 25
 SetOutPath "$INSTDIR"
 SetOverwrite ifdiff
 File "..\out\${APP}"
 IfErrors failed
 StrCpy $8 72
 !insertmacro stage 68
 SetOverwrite on
 WriteUninstaller "$INSTDIR\卸载.exe"
 CreateDirectory "$desk"
 CreateDirectory "$menu"
 IfFileExists "$EXEDIR\skipdesk" +2 0
 CreateShortcut "$desk\${LABEL}.lnk" "$INSTDIR\${APP}"
 CreateShortcut "$menu\${LABEL}.lnk" "$INSTDIR\${APP}"
 IfErrors failed
 StrCpy $8 73
 !insertmacro stage 80
 WriteRegStr HKCU "${KEY}" "DisplayName" "${LABEL}"
 WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.11.3"
 WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
 WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\${APP}"
 WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\卸载.exe"'
 WriteRegDWORD HKCU "${KEY}" "NoModify" 1
 WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
 IfErrors failed
 !insertmacro stage 92
 !insertmacro worker install
 Goto done
 failed:
 SetErrorLevel $8
 Abort
 done:
SectionEnd
Section "Uninstall"
 !insertmacro worker remove
 ${If} $0 != 0
  Abort
 ${EndIf}
 Delete "$INSTDIR\${APP}"
 IfFileExists "$INSTDIR\${APP}" 0 +3
 SetErrorLevel 6
 Abort
 Delete "$desk\${LABEL}.lnk"
 Delete "$menu\${LABEL}.lnk"
 DeleteRegKey HKCU "${KEY}"
 Delete "$INSTDIR\卸载.exe"
 RMDir "$INSTDIR"
SectionEnd