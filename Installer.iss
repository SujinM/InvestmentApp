; =============================================================================
; Inno Setup Script for InvestPro Terminal (WPF .NET Framework 4.8.1)
; Open this file in Inno Setup Compiler (or run Publish-App.ps1) to generate
; a single professional Windows installer: publish\InvestProTerminal_Setup.exe
; =============================================================================

#define MyAppName "InvestPro Terminal"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "InvestPro Financial Suite"
#define MyAppExeName "InvestmentApp.exe"

[Setup]
AppId={{B900EFC2-1FFA-4DAF-854F-EFC30D07C24A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
; Installs for current user without requiring UAC admin prompt if desired (or change to admin)
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=publish
OutputBaseFilename=InvestProTerminal_Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "publish\InvestProTerminal\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\InvestProTerminal\InvestmentApp.exe.config"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
