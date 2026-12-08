; Copyright © Charlie Howard 2025-2026 All rights reserved

#ifndef AppVersion
  #define AppVersion "0.0.0.0"
#endif
#ifndef AppDisplayVersion
  #define AppDisplayVersion AppVersion
#endif
#ifndef SourceExe
  #define SourceExe "..\..\publish-win-x64\PlutoPrice-Updater.exe"
#endif

#define AppName "PlutoPrice Updater"
#define AppExe "PlutoPriceUpdater.exe"

[Setup]
AppId={{78F1A035-D3F7-45AD-A96F-AE630B0DB53E}
AppName={#AppName}
AppVersion={#AppDisplayVersion}
AppVerName={#AppName} {#AppDisplayVersion}
AppPublisher=Charlie Howard
AppCopyright=Copyright © Charlie Howard 2025-2026
AppPublisherURL=https://github.com/ProfessorShroom/PlutoPriceUpdater
AppSupportURL=https://github.com/ProfessorShroom/PlutoPriceUpdater/issues
AppUpdatesURL=https://github.com/ProfessorShroom/PlutoPriceUpdater/releases
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
DisableReadyPage=yes
UsePreviousAppDir=yes
UsePreviousTasks=yes
LicenseFile=..\..\LICENSE.md
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=..\..\src\Avalonia\Assets\app-icon.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=force
RestartApplications=no
OutputDir=..\..\installer-output
OutputBaseFilename=PlutoPriceUpdater-Setup

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: ShouldRelaunch

[Code]
function ShouldRelaunch: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:RELAUNCH|0}') = '1');
end;
