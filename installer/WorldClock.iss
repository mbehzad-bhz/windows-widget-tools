; Built by build.ps1, which passes SourceDir, OutputDir and AppVersion.
#define AppName "Desk Tools Widgets"
#define AppExe "WorldClock.exe"

[Setup]
AppId={{6B0E7C52-0F5B-4E0B-9C57-3C1B7E0D9A41}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Majid Behzadnasab
AppPublisherURL=https://github.com/mbehzad-bhz/windows-widget-tools
; Installs for the current user, so no administrator rights are needed.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
SetupIconFile=..\src\WorldClock\WorldClock.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
VersionInfoVersion={#AppVersion}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir={#OutputDir}
OutputBaseFilename=WorldClockSetup

[Tasks]
Name: startup; Description: "Start {#AppName} with Windows"
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked

[InstallDelete]
; The shortcuts of version 1.1.0 and earlier, when the app was called World Clock.
Type: files; Name: "{autoprograms}\World Clock.lnk"
Type: files; Name: "{autodesktop}\World Clock.lnk"; Tasks: desktopicon

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "Time and date around the world"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; The same entry as "Start with Windows" in the widget's own menu. An update leaves the user's choice alone.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "WorldClock"; ValueData: """{app}\{#AppExe}"""; Tasks: startup; Check: not IsUpdate
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "WorldClock"; Flags: dontcreatekey uninsdeletevalue

[Run]
Filename: "{app}\{#AppExe}"; Description: "Open {#AppName}"; Flags: nowait postinstall skipifsilent

[Code]
{ True when the widget itself started this installer, see UpdateStatus.cs. }
function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

procedure QuitWidget;
var
  ExitCode: Integer;
begin
  if FileExists(ExpandConstant('{app}\{#AppExe}')) then
  begin
    Exec(ExpandConstant('{app}\{#AppExe}'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, ExitCode);
    Sleep(500);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  QuitWidget;
  Result := '';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ExitCode: Integer;
begin
  if CurStep = ssPostInstall then
  begin
    { Also closes a copy that was started from another folder. }
    QuitWidget;
    if IsUpdate then
      Exec(ExpandConstant('{app}\{#AppExe}'), '', '', SW_SHOWNORMAL, ewNoWait, ExitCode);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    QuitWidget;
  if (CurUninstallStep = usPostUninstall) and DirExists(ExpandConstant('{userappdata}\WorldClock')) then
    if SuppressibleMsgBox('Also delete your chosen locations and settings?',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
      DelTree(ExpandConstant('{userappdata}\WorldClock'), True, True, True);
end;
