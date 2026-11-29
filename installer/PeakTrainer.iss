; Installateur Windows de PEAK Trainer (Inno Setup 6).
; Compilé par build.ps1 :  ISCC.exe /DAppVersion=2.0.0 installer\PeakTrainer.iss
;
; Ce qu'il fait :
;  - trouve tout seul le dossier de PEAK (bibliothèques Steam) ;
;  - installe BepInEx (chargeur de mods) dans le jeu s'il n'y est pas déjà ;
;  - installe PEAK Trainer, crée un raccourci « PEAK Trainer » sur le Bureau ;
;  - en option, copie aussi le trainer dans le profil r2modman « Default ».
; Désinstallation : Paramètres Windows > Applications > PEAK Trainer.

#define AppName "PEAK Trainer"
#ifndef AppVersion
  #define AppVersion "2.0.0"
#endif
#define SteamAppId "3527290"
#define PluginDir "{app}\BepInEx\plugins\PeakTrainer"

[Setup]
AppId={{6A3E2F1C-9B7D-4E58-A1C2-5D8F0B3E7A41}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=PEAK Trainer
VersionInfoVersion={#AppVersion}
VersionInfoDescription=Installateur de PEAK Trainer
DefaultDirName={code:DefaultGameDir}
AppendDefaultDirName=no
DirExistsWarning=no
UsePreviousAppDir=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=PEAK-Trainer-Setup-{#AppVersion}
SetupIconFile=..\assets\icon.ico
WizardImageFile=..\assets\wizard.bmp
WizardSmallImageFile=..\assets\wizard-small.bmp
WizardStyle=modern
UninstallDisplayIcon={#PluginDir}\icon.ico
UninstallDisplayName={#AppName}
UninstallFilesDir={#PluginDir}
Compression=lzma2/max
SolidCompression=yes
ShowLanguageDialog=no
CloseApplications=no

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[Messages]
WelcomeLabel2=Ce programme installe [name/ver] : un menu de mods en jeu pour PEAK (vol, invincibilité, objets, caméra 3e personne, préréglages…).%n%nBepInEx, le chargeur de mods, est installé aussi s'il n'est pas déjà présent.%n%nFerme PEAK avant de continuer.
SelectDirLabel3=Le trainer s'installe dans le dossier du jeu PEAK, détecté automatiquement. Clique simplement sur Suivant.
SelectDirBrowseLabel=Si ce n'est pas le bon dossier, choisis celui qui contient PEAK.exe (Steam > PEAK > Gérer > Parcourir les fichiers locaux).
FinishedLabel=PEAK Trainer est installé.%n%nLance PEAK, puis appuie sur Inser (ou F1) pour ouvrir le menu.

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci « PEAK Trainer » sur le Bureau"; GroupDescription: "Raccourci :"
Name: "r2modman"; Description: "Installer aussi dans r2modman (profil Default)"; GroupDescription: "r2modman :"; Check: R2ProfileExists

[Files]
; BepInEx (chargeur de mods) : seulement s'il n'est pas déjà installé. Conservé à la désinstallation
; (une question propose de le supprimer, au cas où d'autres mods l'utilisent).
Source: "payload\BepInExPack\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs uninsneveruninstall; Check: NeedBepInEx
; Le trainer
Source: "..\bin\PeakTrainer.dll"; DestDir: "{#PluginDir}"; Flags: ignoreversion
Source: "..\assets\icon.ico"; DestDir: "{#PluginDir}"; Flags: ignoreversion
Source: "Guide.txt"; DestDir: "{#PluginDir}"; DestName: "PEAK Trainer - Guide.txt"; Flags: ignoreversion
Source: "THIRD-PARTY-NOTICES.txt"; DestDir: "{#PluginDir}"; Flags: ignoreversion
; Copie pour r2modman (option)
Source: "..\bin\PeakTrainer.dll"; DestDir: "{userappdata}\r2modmanPlus-local\PEAK\profiles\Default\BepInEx\plugins\PeakTrainer"; Flags: ignoreversion; Tasks: r2modman

[Icons]
Name: "{userdesktop}\PEAK Trainer"; Filename: "{code:SteamExe}"; Parameters: "-applaunch {#SteamAppId}"; IconFilename: "{#PluginDir}\icon.ico"; Comment: "Lance PEAK avec PEAK Trainer"; Tasks: desktopicon

[Run]
Filename: "{code:SteamExe}"; Parameters: "-applaunch {#SteamAppId}"; Description: "Lancer PEAK maintenant"; Flags: postinstall nowait skipifsilent

[Code]
var
  SteamPath: String;
  HadBepInEx, BepChecked: Boolean;

function GetSteamPath(): String;
var
  S: String;
begin
  if SteamPath = '' then
  begin
    if RegQueryStringValue(HKCU, 'Software\Valve\Steam', 'SteamPath', S) then
    begin
      StringChangeEx(S, '/', '\', True);
      SteamPath := S;
    end
    else if RegQueryStringValue(HKLM, 'SOFTWARE\WOW6432Node\Valve\Steam', 'InstallPath', S) then
      SteamPath := S
    else
      SteamPath := ExpandConstant('{commonpf32}\Steam');
  end;
  Result := SteamPath;
end;

function SteamExe(Param: String): String;
begin
  Result := AddBackslash(GetSteamPath()) + 'steam.exe';
end;

function GameIn(Lib: String): String;
begin
  Result := AddBackslash(Lib) + 'steamapps\common\PEAK';
  if not FileExists(AddBackslash(Result) + 'PEAK.exe') then
    Result := '';
end;

{ Cherche PEAK dans la bibliothèque Steam principale puis dans celles de libraryfolders.vdf. }
function DefaultGameDir(Param: String): String;
var
  Lines: TArrayOfString;
  I, P: Integer;
  L, Path: String;
begin
  Result := GameIn(GetSteamPath());
  if Result <> '' then Exit;
  if LoadStringsFromFile(AddBackslash(GetSteamPath()) + 'steamapps\libraryfolders.vdf', Lines) then
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      L := Trim(Lines[I]);
      if Pos('"path"', L) = 1 then
      begin
        Delete(L, 1, 6);
        P := Pos('"', L);
        if P > 0 then
        begin
          Delete(L, 1, P);
          P := Pos('"', L);
          if P > 0 then
          begin
            Path := Copy(L, 1, P - 1);
            StringChangeEx(Path, '\\', '\', True);
            Result := GameIn(Path);
            if Result <> '' then Exit;
          end;
        end;
      end;
    end;
  Result := AddBackslash(GetSteamPath()) + 'steamapps\common\PEAK';
end;

function BepInExInstalled(): Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\BepInEx\core\BepInEx.Preloader.dll'))
    and FileExists(ExpandConstant('{app}\winhttp.dll'));
end;

{ Évalué une seule fois juste avant l'installation : sinon, la condition deviendrait vraie
  dès les premiers fichiers copiés et le reste de BepInEx serait sauté. }
function NeedBepInEx(): Boolean;
begin
  if not BepChecked then
  begin
    HadBepInEx := BepInExInstalled();
    BepChecked := True;
  end;
  Result := not HadBepInEx;
end;

function R2ProfileExists(): Boolean;
begin
  Result := DirExists(ExpandConstant('{userappdata}\r2modmanPlus-local\PEAK\profiles\Default\BepInEx'));
end;

function IsPeakRunning(): Boolean;
var
  Locator, Service, Procs: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Procs := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''PEAK.exe''');
    Result := Procs.Count > 0;
  except
    Result := False;
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = wpSelectDir then BepChecked := False;
  if (CurPageID = wpSelectDir) and not FileExists(AddBackslash(WizardDirValue) + 'PEAK.exe') then
  begin
    SuppressibleMsgBox('Ce dossier ne contient pas PEAK.exe.' + #13#10 +
      'Choisis le dossier du jeu (Steam > PEAK > Gérer > Parcourir les fichiers locaux).', mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  BepChecked := False;
  NeedBepInEx();
  if ExpandConstant('{param:skipgamecheck|0}') <> '0' then Exit;
  while IsPeakRunning() do
  begin
    if SuppressibleMsgBox('PEAK est ouvert. Ferme le jeu, puis clique sur Réessayer.', mbInformation, MB_RETRYCANCEL, IDCANCEL) = IDCANCEL then
    begin
      Result := 'PEAK est ouvert : ferme le jeu puis relance l''installation.';
      Exit;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  App: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  App := ExpandConstant('{app}');
  if not DirExists(App + '\BepInEx') then Exit;
  if SuppressibleMsgBox('Supprimer aussi BepInEx (le chargeur de mods) ?' + #13#10 +
    'Réponds Non si tu utilises d''autres mods installés à la main.', mbConfirmation, MB_YESNO, IDNO) = IDYES then
  begin
    DelTree(App + '\BepInEx', True, True, True);
    DeleteFile(App + '\winhttp.dll');
    DeleteFile(App + '\doorstop_config.ini');
    DeleteFile(App + '\.doorstop_version');
  end;
end;
