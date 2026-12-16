#define AppVersion GetStringFileInfo("src\YAYTD.exe","ProductVersion")
[Setup]
AppId={{63AD9134-3DC7-45B0-A8EA-25BF9085F193}
AppName=YAYTD
AppVersion={#AppVersion}
AppVerName=YAYTD {#AppVersion}
AppPublisher=tuli
AppPublisherURL=https://github.com/tulipzinha/YAYTD
AppUpdatesURL=https://github.com/tulipzinha/YAYTD/releases
DefaultDirName={localappdata}\Programs\YAYTD
DefaultGroupName=YAYTD
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\YAYTD.exe
SetupIconFile=src\YAYTD.ico
VersionInfoVersion={#GetVersionNumbersString("src\YAYTD.exe")}
VersionInfoProductVersion={#GetVersionNumbersString("src\YAYTD.exe")}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoDescription=YAYTD Setup
WizardStyle=modern
OutputDir=dist
OutputBaseFilename=YAYTD-{#AppVersion}-Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
[Files]
Source: "src\YAYTD.exe"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\YAYTD"; Filename: "{app}\YAYTD.exe"
Name: "{autodesktop}\YAYTD"; Filename: "{app}\YAYTD.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\YAYTD.exe"; Description: "{cm:LaunchProgram,YAYTD}"; Flags: nowait postinstall skipifsilent
[Code]
function InitializeSetup(): Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then MsgBox('YAYTD requires Microsoft .NET Framework 4.8.', mbError, MB_OK);
end;

