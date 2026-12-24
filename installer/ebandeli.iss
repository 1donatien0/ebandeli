; Installateur d'Ebandeli : une installation pour l'utilisateur courant, sans droits d'administrateur.
; Le programme publié est attendu dans installer\stage ; build.ps1 le prépare puis appelle Inno Setup.

#define MyAppName "Ebandeli"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Donatien Byakombe"
#define MyAppURL "https://github.com/1donatien0/ebandeli"
#define MyAppExeName "ebandeli.exe"

[Setup]
AppId={{D04179BB-A6C8-4435-8DE0-FC96A39BBC11}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=output
OutputBaseFilename=ebandeli-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
SetupIconFile=..\src\Ebandeli\Assets\ebandeli.ico
LicenseFile=..\LICENSE
; Ebandeli ouvert est fermé par le code ci-dessous, avant la mise à jour ou la désinstallation.
CloseApplications=no

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "stage\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Le raccourci de « Lancer avec Windows », créé par Ebandeli lui-même.
Type: files; Name: "{userstartup}\ebandeli.lnk"

[Code]
// Ebandeli reste ouvert en permanence : il est fermé pour que son fichier puisse être remplacé ou retiré.
procedure CloseEbandeli();
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM {#MyAppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseEbandeli();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseEbandeli();
  Result := True;
end;
