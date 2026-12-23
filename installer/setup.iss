; ============================================================
; 提词器 Teleprompter —— Inno Setup 6 安装包脚本
; 使用方法：先执行 dotnet publish 生成绿色版 exe，再用 Inno Setup 6 打开本文件
; 菜单 Build -> Compile，输出 installer/Output/提词器安装包.exe
; ============================================================

#define MyAppName      "提词器"
#define MyAppNameEn    "Teleprompter"
#define MyAppVersion   "1.0.0"
#define MyAppPublisher "YZCC.NET"
#define MyAppExeName   "Teleprompter.exe"

[Setup]
; 全局唯一标识：换版本时请保持不变，保证升级/卸载识别为同一程序
AppId={{A7E3C1F2-5B64-4D90-9E11-3C8F2A6D7B40}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppNameEn}
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName} {#MyAppVersion}
OutputDir=Output
OutputBaseFilename=提词器安装包
SetupIconFile=..\src\Teleprompter\Resources\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; 绿色单文件自包含，无需依赖，允许普通用户安装（不强制管理员）
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

[Languages]
Name: "chinese"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务:"; Flags: checked

[Files]
; 绿色版单文件 exe 随包嵌入；另附 README（图标由构建前脚本生成并嵌入 exe）
Source: "..\publish\win-x64\{#MyAppExeName}"; DestDir: "{app}"; DestName: "提词器.exe"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\提词器.exe"; IconFilename: "{app}\提词器.exe"
Name: "{group}\卸载 {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\提词器.exe"; Tasks: desktopicon; IconFilename: "{app}\提词器.exe"

[Run]
Filename: "{app}\提词器.exe"; Description: "立即运行 {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
