[Setup]
AppId={{7C1E5B0A-4E2D-4B7A-9C3F-2A8D6E1F5B90}
AppName=Glass Studio
AppVersion=1.0.0
DefaultDirName={autopf}\Glass Studio
DefaultGroupName=Glass Studio
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
OutputDir=..\Output
OutputBaseFilename=GlassStudio-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\GlassStudio.exe

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "Ярлык на рабочем столе"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\Glass Studio"; Filename: "{app}\GlassStudio.exe"
Name: "{autodesktop}\Glass Studio"; Filename: "{app}\GlassStudio.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\GlassStudio.exe"; Description: "Запустить Glass Studio"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\GlassStudio.exe"; Parameters: "--restore"; Flags: runhidden waituntilterminated; RunOnceId: "Restore"
