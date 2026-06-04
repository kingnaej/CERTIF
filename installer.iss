; =============================================================================
; Inno Setup Script - Installer CERTIF
; Commune de Treichville - Gestion des Certificats
; =============================================================================

#define MyAppName "CERTIF"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Commune de Treichville"
#define MyAppURL ""
#define MyAppExeName "CERTIF.exe"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppPublisher}\{#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=LICENSE.txt
OutputDir=installer_output
OutputBaseFilename=Setup_CERTIF
SetupIconFile=assets\logo.ico
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "quicklaunchicon"; Description: "{cm:CreateQuickLaunchIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked; OnlyBelowVersion: 6.1; Check: not IsAdminInstallMode

[Files]
; Executable principal
Source: "dist\CERTIF\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

; Dlls et dependances PyInstaller
Source: "dist\CERTIF\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; Templates Word (copies dans AppData a l'installation)
Source: "templates\*"; DestDir: "{userappdata}\CommuneTreichville\templates"; Flags: ignoreversion recursesubdirs createallsubdirs

; Assets (logo)
Source: "assets\*"; DestDir: "{userappdata}\CommuneTreichville\assets"; Flags: ignoreversion recursesubdirs createallsubdirs

[Dirs]
; Dossiers de donnees utilisateur (creees si absents)
Name: "{userappdata}\CommuneTreichville\base_donnees"
Name: "{userappdata}\CommuneTreichville\sorties"
Name: "{userappdata}\CommuneTreichville\templates"
Name: "{userappdata}\CommuneTreichville\assets"

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Lancer l'application apres installation
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Registry]
; Optionnel : ajouter une entree dans Ajouter/Supprimer des programmes
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Uninstall\{#MyAppName}"; ValueType: string; ValueName: "DisplayName"; ValueData: "{#MyAppName}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Uninstall\{#MyAppName}"; ValueType: string; ValueName: "DisplayVersion"; ValueData: "{#MyAppVersion}"
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Uninstall\{#MyAppName}"; ValueType: string; ValueName: "Publisher"; ValueData: "{#MyAppPublisher}"
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Uninstall\{#MyAppName}"; ValueType: string; ValueName: "UninstallString"; ValueData: "\"{uninstallexe}\""
