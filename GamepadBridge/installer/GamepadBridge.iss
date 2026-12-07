[Setup]
AppId=GamepadBridge.Windows.x64
AppName=Gamepad Bridge
AppVersion={#AppVersion}
AppPublisher=Gamepad Bridge
AppPublisherURL=https://github.com/1adalberto2/gamepad-bridge
AppUpdatesURL=https://github.com/1adalberto2/gamepad-bridge/releases/latest
DefaultDirName={localappdata}\Programs\Gamepad Bridge\Studio
DisableDirPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
MinVersion=10.0.26100
LicenseFile=..\..\LICENSE
SetupIconFile=..\src\GamepadBridge\gamepad.ico
UninstallDisplayIcon={app}\GamepadBridge.exe
OutputDir={#DistDir}
OutputBaseFilename=GamepadBridge-Setup
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#AppVersion}.0

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"
Name: "startmenu"; Description: "Criar atalho no Menu Iniciar"
Name: "autostart"; Description: "Iniciar na bandeja com o Windows"; Flags: unchecked; Check: not ExistingStartup
Name: "usbip"; Description: "Preparar saída virtual USB/IP (driver assinado; solicita administrador se necessário)"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\..\LICENSE"; DestDir: "{app}"; DestName: "GamepadBridge-LICENSE.txt"

[Icons]
Name: "{userdesktop}\Gamepad Bridge"; Filename: "{app}\GamepadBridge.exe"; Tasks: desktopicon
Name: "{userprograms}\Gamepad Bridge"; Filename: "{app}\GamepadBridge.exe"; Tasks: startmenu

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "GamepadBridge"; ValueType: string; ValueData: """{app}\GamepadBridge.exe"" --tray"; Check: EnableStartup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\GamepadBridge.exe"; Description: "Abrir Gamepad Bridge"; Flags: postinstall nowait skipifsilent

[Code]
var DriverRestart: Boolean;

function ExistingStartup: Boolean;
begin
  Result := RegValueExists(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','GamepadBridge');
end;

function EnableStartup: Boolean;
begin
  Result := ExistingStartup or WizardIsTaskSelected('autostart');
end;

function CloseBridge: Boolean;
var Exe: String; Code, I: Integer;
begin
  Result := True;
  if not CheckForMutexes('Local\GamepadBridge.DragonRise') then exit;
  Exe := ExpandConstant('{app}\GamepadBridge.exe');
  if FileExists(Exe) then Exec(Exe,'--request-exit','',SW_HIDE,ewWaitUntilTerminated,Code);
  for I := 1 to 20 do begin
    if not CheckForMutexes('Local\GamepadBridge.DragonRise') then exit;
    Sleep(150);
  end;
  Result := False;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not CloseBridge then Result := 'Encerre o Gamepad Bridge pelo menu Sair da bandeja e tente novamente.';
end;

procedure CurStepChanged(Step: TSetupStep);
var Code: Integer; Exe: String;
begin
  if (Step <> ssPostInstall) or not WizardIsTaskSelected('usbip') then exit;
  Exe := ExpandConstant('{app}\GamepadBridge.exe');
  if Exec(Exe,'--check-usbip','',SW_HIDE,ewWaitUntilTerminated,Code) and (Code=0) then exit;
  repeat
    if ShellExec('runas',Exe,'--install-usbip','',SW_HIDE,ewWaitUntilTerminated,Code) then begin
      if Code=0 then exit;
      if (Code=3010) or (Code=1641) then begin DriverRestart:=True; exit; end;
    end;
    Log(Format('Preparação USB/IP incompleta (%d)',[Code]));
    if WizardSilent then exit;
  until MsgBox('A saída USB/IP não ficou disponível. O diagnóstico USB já está instalado. Tentar novamente?',mbError,MB_YESNO)=IDNO;
end;

function NeedRestart: Boolean;
begin
  Result:=DriverRestart;
end;

function InitializeUninstall: Boolean;
begin
  Result:=CloseBridge;
  if not Result then MsgBox('Encerre o Gamepad Bridge pelo menu Sair e repita a desinstalação.',mbError,MB_OK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var Folder: String;
begin
  if Step<>usPostUninstall then exit;
  RegDeleteValue(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','GamepadBridge');
  if UninstallSilent then exit;
  if MsgBox('Excluir o perfil, a calibração, as preferências e os logs locais?',mbConfirmation,MB_YESNO or MB_DEFBUTTON2)<>IDYES then exit;
  Folder:=ExpandConstant('{localappdata}\Gamepad Bridge\');
  DeleteFile(Folder+'dragonrise.json');
  DeleteFile(Folder+'output-model.txt');
  DeleteFile(Folder+'visual-layout.txt');
  DeleteFile(Folder+'bridge.log');
  DeleteFile(Folder+'bridge.log.old');
  RemoveDir(Folder);
end;
