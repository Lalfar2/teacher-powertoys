#define AppName "Teacher PowerToys"
#define AppExe "Teacher PowerToys.exe"
#define AppVersion "2.5.2"
#ifndef InstallId
  #define InstallId "TeacherPowerToys.Classroom"
#endif

[Setup]
AppId={#InstallId}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\TeacherPowerToys
DefaultGroupName={#AppName}
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
SetupIconFile=..\src\ocean.ico
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
OutputBaseFilename=Teacher-PowerToys-Setup
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; Flags: unchecked
Name: "importlegacy"; Description: "Перенести прежние группы и настройки из папки TeacherPowerToys.data рядом с установщиком"; Flags: unchecked; Check: CanImportLegacy

[Files]
Source: "{#AppBinary}"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion
Source: "installed.mode"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[InstallDelete]
Type: files; Name: "{userprograms}\Teacher PowerToys.lnk"
Type: files; Name: "{userdesktop}\Teacher PowerToys.lnk"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Открыть «{#AppName}»"; Flags: nowait postinstall skipifsilent; Check: CanLaunch

[Code]
var
  ImportFailed: Boolean;

function CanLaunch(): Boolean;
begin
  Result := not ImportFailed;
end;

function InitializeSetup(): Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    SuppressibleMsgBox('Для запуска программы установите Microsoft .NET Framework 4.8 или новее.', mbError, MB_OK, IDOK);
end;

function CanImportLegacy(): Boolean;
var
  Folder: String;
  Group: TFindRec;
begin
  Result := False;
  if DirExists(ExpandConstant('{localappdata}\TeacherPowerToys\Data')) then
    Exit;
  Folder := ExpandConstant('{src}\TeacherPowerToys.data');
  Result := FileExists(Folder + '\classroom.json');
  if (not Result) and FindFirst(Folder + '\group-*.json', Group) then
  begin
    Result := True;
    FindClose(Group);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep <> ssPostInstall) or (not WizardIsTaskSelected('importlegacy')) or (not CanImportLegacy()) then
    Exit;
  ImportFailed := True;
  if Exec(ExpandConstant('{app}\{#AppExe}'),
    '--import-legacy "' + ExpandConstant('{src}\TeacherPowerToys.data') + '"',
    ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    ImportFailed := ResultCode <> 0;
  if ImportFailed then
    SuppressibleMsgBox('Перенос данных не выполнен. Если прежняя программа открыта, закройте её и повторите установку с переносом.', mbError, MB_OK, IDOK);
end;
