#ifndef Version
  #error Missing Version
#endif
#ifndef Payload
  #error Missing Payload
#endif
[Setup]
AppId={{272DB7DA-3EB3-472F-A522-D067801CBE3B}
AppName=Artigo33
AppVersion={#Version}
AppPublisher=Artigo33
VersionInfoVersion={#Version}.0
DefaultDirName={localappdata}\Programs\Artigo33
UsePreviousAppDir=yes
DefaultGroupName=Artigo33
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputBaseFilename=Artigo33-Setup-{#Version}-win-x64
UninstallDisplayIcon={app}\Artigo33.Launcher.exe
CloseApplications=yes
RestartApplications=no
AppMutex=Local\Artigo33.Supervisor,Local\Artigo33.Launcher
[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
[Files]
Source: "{#Payload}\Artigo33.Launcher.exe"; DestDir: "{app}"
[Icons]
Name: "{userdesktop}\Artigo33"; Filename: "{app}\Artigo33.Launcher.exe"; WorkingDir: "{app}"
Name: "{userprograms}\Artigo33"; Filename: "{app}\Artigo33.Launcher.exe"; WorkingDir: "{app}"
[Run]
Filename: "{app}\Artigo33.Launcher.exe"; Description: "Abrir o Artigo33"; Flags: nowait postinstall skipifsilent
