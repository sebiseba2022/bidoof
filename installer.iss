#define AppName "Bidoof"
#define AppVersion "1.0.0"

[Setup]
AppId={{E02CE932-BEC4-4B5D-B032-1E7FCF0E7617}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Bidoof
DefaultDirName={localappdata}\Programs\Bidoof
DefaultGroupName=Bidoof
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=artifacts
OutputBaseFilename=Bidoof-Setup
SetupIconFile=assets\bidoof.ico
UninstallDisplayIcon={app}\Bidoof.exe
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\Bidoof"; Filename: "{app}\Bidoof.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Bidoof"; Filename: "{app}\Bidoof.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Bidoof.exe"; Description: "Launch Bidoof"; Flags: postinstall nowait skipifsilent
