#define MyAppName "Aurora Wallpaper (极光壁纸)"
#define MyAppShortName "Aurora Wallpaper"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Aurora Wallpaper Project"
#define MyAppExeName "AuroraWallpaper.exe"

[Setup]
AppId={{D92B6F18-3A74-4E21-9A55-7F8C1234AB90}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\AuroraWallpaper
DefaultGroupName={#MyAppShortName}
AllowNoIcons=yes
LicenseFile=..\docs\THIRD_PARTY_LICENSES.md
OutputDir=..\dist\output
OutputBaseFilename=AuroraWallpaper-Setup
SetupIconFile=..\src\AuroraWallpaper\Assets\aurora.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
CloseApplications=yes

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务:"
Name: "autostart"; Description: "开机自动启动（后台托盘运行）"; GroupDescription: "附加任务:"; Flags: unchecked

[Files]
Source: "..\dist\publish-installer\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\卸载 {#MyAppShortName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AuroraWallpaper"; ValueData: """{app}\{#MyAppExeName}"" --minimized"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "立即启动 {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: string;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{localappdata}\AuroraWallpaper');
    if DirExists(DataDir) then
    begin
      if MsgBox('是否同时清理极光壁纸的本地配置、数据库与缩略图缓存？' + #13#10 + DataDir, mbConfirmation, MB_YESNO) = IDYES then
      begin
        DelTree(DataDir, True, True, True);
      end;
    end;
  end;
end;
