#if (Ver & 0xffffff00) != 0x06070000
  #error Usa Inno Setup 6.7.0
#endif

[Setup]
AppId={{3A0E9B87-0893-454D-A83A-2C7F3232F74E}
AppName=SINCO
AppVersion={#VersionBeta}
VersionInfoVersion={#VersionWindows}
AppPublisher=Semillero GIMATICA - Universidad de Cartagena
DefaultDirName={localappdata}\Programs\SINCO
DefaultGroupName=SINCO
UninstallDisplayIcon={app}\SINCO.exe
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19044
DisableProgramGroupPage=yes
AllowNoIcons=yes
OutputBaseFilename=SINCO-{#VersionBeta}-windows-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "{#Player}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\SINCO"; Filename: "{app}\SINCO.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\SINCO.exe"; Description: "Abrir SINCO"; Flags: nowait postinstall skipifsilent
