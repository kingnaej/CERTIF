; Installateur hors ligne de la nouvelle version C# de CERTIF.
; Les données personnelles restent hors du répertoire programme et sont préservées à la désinstallation.

#define MyAppName "CERTIF"
#define MyAppVersion "4.3.0"
#define MyAppPublisher "Commune de Treichville"
#define MyAppExeName "Certif.exe"

[Setup]
AppId={{9844E825-10B6-4A74-AFD6-41897B2723E1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\CERTIF
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=installer_output\csharp
OutputBaseFilename=CERTIF-{#MyAppVersion}-Setup-x64
SetupIconFile=assets\logo1.ico
LicenseFile=LICENSE.txt
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
Uninstallable=yes
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; GroupDescription: "Raccourcis :"; Flags: unchecked

[Files]
Source: "installer_output\publish-{#MyAppVersion}-x64\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "COMPILATION.md"; DestDir: "{app}"; DestName: "README-CERTIF.md"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\CERTIF"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\CERTIF"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Lancer CERTIF"; Flags: nowait postinstall skipifsilent
