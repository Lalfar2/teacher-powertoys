#define AppName "Teacher PowerToys"
#define AppExe "Teacher PowerToys.exe"
#define AppVersion "3.0.1"
#define DataDir "{localappdata}\TeacherPowerToys\Data"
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
SetupIconFile=..\src\teacher-powertoys.ico
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
OutputBaseFilename=Teacher-PowerToys-Setup
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; Flags: unchecked
Name: "importlegacy"; Description: "Выбрать папку и перенести прежние группы и настройки"; Flags: unchecked; Check: CanImportLegacy

[Files]
Source: "{#AppBinary}"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion
Source: "installed.mode"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Открыть «{#AppName}»"; Flags: nowait postinstall skipifsilent; Check: CanLaunch

[Code]
var
  ImportFailed: Boolean;
  ImportPage: TInputDirWizardPage;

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
begin
  Result := not DirExists(ExpandConstant('{#DataDir}'));
end;

procedure InitializeWizard();
begin
  ImportPage := CreateInputDirPage(wpSelectTasks, 'Перенос групп и настроек',
    'Выберите папку с данными прежней версии.',
    'В папке должен быть файл classroom.json или один из файлов group-*.json.',
    False, '');
  ImportPage.Add('Папка с данными');
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = ImportPage.ID) and
    ((not CanImportLegacy()) or (not WizardIsTaskSelected('importlegacy')));
end;

function HasGroups(Folder: String): Boolean;
var
  Group: TFindRec;
begin
  Result := False;
  if (Folder = '') or (not DirExists(Folder)) then
    Exit;
  Result := FileExists(Folder + '\classroom.json');
  if (not Result) and FindFirst(Folder + '\group-*.json', Group) then
  begin
    Result := True;
    FindClose(Group);
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := (CurPageID <> ImportPage.ID) or HasGroups(Trim(ImportPage.Values[0]));
  if not Result then
    MsgBox('Выберите существующую папку с данными прежней версии.', mbError, MB_OK);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if WizardIsTaskSelected('importlegacy') and CanImportLegacy() and
     (not HasGroups(Trim(ImportPage.Values[0]))) then
    Result := 'Выберите существующую папку с данными прежней версии.';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep <> ssPostInstall) or (not WizardIsTaskSelected('importlegacy')) or (not CanImportLegacy()) then
    Exit;
  ImportFailed := True;
  if Exec(ExpandConstant('{app}\{#AppExe}'),
    '--import-legacy "' + AddBackslash(Trim(ImportPage.Values[0])) + '."',
    ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    ImportFailed := ResultCode <> 0;
  if ImportFailed then
    SuppressibleMsgBox('Перенос данных не выполнен. Если прежняя программа открыта, закройте её и повторите установку с переносом.', mbError, MB_OK, IDOK);
end;
