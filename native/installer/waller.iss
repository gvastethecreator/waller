; Waller per-user installer (Inno Setup 6). scripts\BuildInstaller.ps1 publishes the unpackaged
; build and compiles this; by hand:
;   ISCC.exe /DVersion=1.1.0 /DStageDir=<publish folder> /DOutDir=<output folder> installer\waller.iss
;
; No admin rights: files go to %LOCALAPPDATA%\Programs\Waller. "Start with Windows" lives in the
; app (HKCU Run value "Waller"); the uninstaller removes that value too.
; The build is unsigned: Windows SmartScreen shows "More info" > "Run anyway".

#ifndef Version
  #define Version "1.1.0"
#endif
#ifndef StageDir
  #define StageDir "..\artifacts\installer\stage"
#endif
#ifndef OutDir
  #define OutDir "..\artifacts\installer"
#endif

[Setup]
AppId={{4F1C2B7E-9D3A-4E58-A6B1-7C2D9E0F3A51}
AppName=Waller
AppVersion={#Version}
VersionInfoVersion={#Version}.0
AppVerName=Waller {#Version}
AppPublisher=gvastethecreator
AppPublisherURL=https://github.com/gvastethecreator/waller
AppSupportURL=https://github.com/gvastethecreator/waller/issues
AppUpdatesURL=https://github.com/gvastethecreator/waller/releases
DefaultDirName={localappdata}\Programs\Waller
UsePreviousAppDir=yes
DisableDirPage=auto
DisableProgramGroupPage=yes
LicenseFile=..\..\LICENSE
OutputDir={#OutDir}
OutputBaseFilename=Waller-{#Version}-Setup-x64
SetupIconFile=..\Waller.Native.App\Assets\AppIcon.ico
UninstallDisplayIcon={app}\Waller.exe
UninstallDisplayName=Waller
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
CloseApplications=yes
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Waller"; Filename: "{app}\Waller.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\Waller.exe"; WorkingDir: "{app}"; Description: "Open Waller"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/IM Waller.exe /F"; Flags: runhidden; RunOnceId: "StopWaller"

[Registry]
; Created by the app's "Start with Windows" toggle; removed on uninstall either way.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Waller"; Flags: dontcreatekey uninsdeletevalue

[UninstallDelete]
Type: dirifempty; Name: "{app}"
