; Inno Setup script for MGO.HR - ModernTime 2.0 Enterprise (v2.0.0).
; Compiled by CI (.github/workflows/build.yml, Inno Setup 6 / ISCC.exe).
; Package sources come from the workflow "Collect output" step (output\),
; which already contains ModernTime.exe, Database\ModernTime_Schema.sql,
; Database\PostgreSQL_Schema.sql and the bundled Npgsql 4.1.x assemblies.
;
; Deliberate deployment decisions:
;  - PostgreSQL Server is NEVER installed by this package. Access mode needs
;    no database engine at all, and a PostgreSQL-network client needs only
;    the bundled Npgsql assemblies; the optional task below merely opens the
;    official download page after explicit user consent.
;  - .NET Framework 4.8 is verified (registry Release >= 528040); the setup
;    opens the official download page instead of silently installing it.
;  - Runtime data (the Access MDB, configuration, logs, backups) is created in
;    {commonappdata}\MGO.HR (typically C:\ProgramData\MGO.HR): the application
;    separates program files from user data, never assumes the program folder is
;    writable, and keeps a legacy in-{app} layout working when it already exists
;    (upgraded installations are NOT silently migrated). The {app} folder holds
;    only the executable, libraries and the shipped schema SQL.

#define MyAppName "MGO.HR - ModernTime"
#define MyAppVersion "2.0.0"
#define MyAppExeName "ModernTime.exe"

[Setup]
AppId={{8C4F2A5B-9D1E-4E7A-B3C6-2F5A8D0E7C41}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=MGO.HR Project
DefaultDirName={autopf}\MGO.HR
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=MGO.HR-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
NetFramework48Missing=يتطلب MGO.HR - ModernTime تثبيت Microsoft .NET Framework 4.8 على هذا الجهاز. لم يتم العثور على الإصدار 4.8 (أو أحدث)، وسيتم فتح صفحة التحميل الرسمية الآن — أعد تشغيل برنامج التثبيت بعد إتمام تثبيت الإطار.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; \
    GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "openpgdownload"; Description: "فتح صفحة تنزيل PostgreSQL الرسمية بعد التثبيت (اختياري — غير مطلوب لوضع Access)"; \
    GroupDescription: "خيارات إضافية:"; Flags: unchecked

[Files]
Source: "..\output\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Dirs]
; User-data tree under CommonAppData. No uninsalwaysuninstall flag: at uninstall
; Inno removes a directory only when it is empty, so user data survives removal.
Name: "{commonappdata}\MGO.HR"
Name: "{commonappdata}\MGO.HR\Database"
Name: "{commonappdata}\MGO.HR\Configuration"
Name: "{commonappdata}\MGO.HR\Logs"
Name: "{commonappdata}\MGO.HR\Backups"
Name: "{commonappdata}\MGO.HR\Temporary"

[Icons]
Name: "{group}\MGO.HR - ModernTime"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\مجلد البرنامج وقاعدة البيانات"; Filename: "{app}"
Name: "{autodesktop}\MGO.HR - ModernTime"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,MGO.HR - ModernTime}"; Flags: nowait postinstall skipifsilent

[Code]
const
  NetFx48MinRelease = 528040;

function NetFramework48Release: Cardinal;
var
  Release: Cardinal;
begin
  Result := 0;
  if RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) then
    Result := Release;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ErrorCode: Integer;
begin
  Result := '';
  if NetFramework48Release < NetFx48MinRelease then
  begin
    Result := ExpandConstant('{cm:NetFramework48Missing}');
    ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet-framework/net48',
      '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  if CurStep = ssPostInstall then
  begin
    if IsTaskSelected('openpgdownload') then
      ShellExec('open', 'https://www.postgresql.org/download/windows/',
        '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;
end;
