; Estergon-Kurulum.exe: oyunu yönetici izni istemeden, yalnız bu kullanıcıya kurar. Betiği Yayin/hazirla.py çalıştırır.
;
; Oyun kendi klasörüne güncelleme yazar (Kod/UpdateStore.cs). Bu yüzden Program Files'a değil, kullanıcının klasörüne kurulur;
; sonraki sürümler için kurulumu yeniden indirmek gerekmez.
; Hangi dosyaların oyuna ait olduğu {app}\dosyalar.txt içindedir. Bu liste güncellemeyle birlikte yenilenir; kaldırma yalnız
; listedekileri siler, klasöre sonradan konmuş başka dosyalara dokunmaz.

#ifndef Version
  #error Sürüm numarası verilmedi. Bu betiği Yayin\hazirla.py çalıştırır (SurumCikar.cmd).
#endif
#ifndef Game
  #error Oyunun klasörü verilmedi (/DGame=...).
#endif
#ifndef Art
  #error Simgelerin klasörü verilmedi (/DArt=...).
#endif

; Kimlik hiç değişmez: Windows, yeni kurulumun eskisinin üstüne geleceğini bundan bilir.
; Aşağıdakiler yalnız denemede /D ile değiştirilir ki gerçek kısayollara, ayarlara ve kayda dokunulmasın.
#ifndef Id
  #define Id "7C0F6B52-3E0B-4B6E-9A6D-5D1C1E57E260"
#endif
#ifndef Desktop
  #define Desktop "{autodesktop}"
#endif
#ifndef Programs
  #define Programs "{autoprograms}"
#endif
#ifndef UserData
  #define UserData "{userappdata}\Godot\app_userdata"
#endif
#ifndef Packing
  #define Packing "lzma2/max"
#endif

#define Name "Estergon"
#define Page "https://tariktunc.github.io/estergon/"

[Setup]
AppId={{{#Id}}
AppName={#Name}
AppVersion={#Version}
AppPublisher={#Name}
AppPublisherURL={#Page}
AppSupportURL={#Page}
AppUpdatesURL={#Page}
AppCopyright=© 2026 {#Name}
VersionInfoVersion={#Version}.0
VersionInfoProductVersion={#Version}.0
VersionInfoCompany={#Name}
VersionInfoProductName={#Name}
VersionInfoDescription={#Name} kurulumu
SetupIconFile={#Art}\simge.ico
UninstallDisplayIcon={app}\Estergon.exe
UninstallDisplayName={#Name}

PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\Estergon
MinVersion=10.0
SetupArchitecture=x64

; Tek sayfa: kısayol kutusu, klasör ve Kur düğmesi.
DisableWelcomePage=yes
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
WizardStyle=modern dynamic
WizardImageFile={#Art}\yan.png
WizardSmallImageFile={#Art}\kose.png

; Oyunun açık olup olmadığına aşağıdaki kod bakar.
CloseApplications=no
RestartApplications=no

Compression={#Packing}
SolidCompression=yes
LZMANumBlockThreads=4
OutputBaseFilename=Estergon-Kurulum

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Messages]
SetupWindowTitle=%1 kurulumu
WizardSelectTasks=Estergon’u kur
SelectTasksDesc=Oyun yalnız senin hesabına kurulur; yönetici izni gerekmez.
SelectTasksLabel2=Hazır olunca Kur düğmesine bas. Sonraki sürümleri oyun kendisi indirir, bu dosyayı yeniden indirmen gerekmez.
WizardInstalling=Kuruluyor
InstallingLabel=Dosyalar açılıyor, birkaç dakika sürebilir.
FinishedHeadingLabel=Estergon kuruldu
FinishedLabel=Oyunu masaüstündeki ya da Başlat menüsündeki Estergon kısayoluyla açabilirsin.
FinishedLabelNoIcons=Oyunu Başlat menüsündeki Estergon kısayoluyla açabilirsin.
ClickFinish=
ConfirmUninstall=%1 kaldırılsın mı?%n%nOyunun dosyaları, kısayolları, ayarların ve kayıtların silinecek.
UninstalledAll=%1 kaldırıldı.
UninstalledMost=%1 kaldırıldı ama bazı dosyalar silinemedi. Onları elle silebilirsin.

[Tasks]
Name: "desktop"; Description: "Masaüstüne kısayol oluştur"

[InstallDelete]
; İnmiş ama yerine konmamış eski bir güncelleme, yeni kurulan dosyaların üstüne yazmasın.
Type: filesandordirs; Name: "{app}\guncelleme"
; Oyunun eski adlarından kalanlar
Type: files; Name: "{app}\KokBori.exe"
Type: files; Name: "{app}\KokBori.pck"
Type: files; Name: "{app}\KokBori.console.exe"
Type: files; Name: "{app}\KasabaCephesi.exe"
Type: files; Name: "{app}\KasabaCephesi.pck"
Type: files; Name: "{app}\KasabaCephesi.console.exe"
Type: files; Name: "{app}\data_KasabaCephesi_windows_x86_64\*.dll"
Type: files; Name: "{app}\data_KasabaCephesi_windows_x86_64\*.json"
Type: files; Name: "{app}\data_KasabaCephesi_windows_x86_64\createdump.exe"
Type: dirifempty; Name: "{app}\data_KasabaCephesi_windows_x86_64"

[Files]
Source: "{#Game}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{#Desktop}\Estergon"; Filename: "{app}\Estergon.exe"; WorkingDir: "{app}"; Tasks: desktop
Name: "{#Programs}\Estergon\Estergon"; Filename: "{app}\Estergon.exe"; WorkingDir: "{app}"
Name: "{#Programs}\Estergon\Estergon’u kaldır"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\Estergon.exe"; WorkingDir: "{app}"; Description: "Oyunu başlat"; Flags: nowait postinstall skipifsilent

[Code]
const
  { Güncelleme sırasında eski ve yeni dosyalar bir süre yan yana durur. }
  NeededGB = 2;

var
  FolderText: TNewStaticText;
  Listed: TStringList;

{ ---------------------------------------------------------------- Ortak }

{ Çalışan programın dosyası yazmaya açılamaz. Virüs programı aynı anda okuyor olabilir, o engel sayılmaz. }
function GameOpen: Boolean;
var
  Path: String;
begin
  Path := ExpandConstant('{app}\Estergon.exe');
  Result := False;
  if FileExists(Path) then
    try
      with TFileStream.Create(Path, fmOpenReadWrite or fmShareDenyNone) do
        Free;
    except
      Result := True;
    end;
end;

function WaitForGame: Boolean;
begin
  Result := True;
  while Result and GameOpen do
    Result := SuppressibleMsgBox('Estergon şu an açık. Oyunu kapat, sonra Yeniden Dene de.', mbError, MB_RETRYCANCEL, IDCANCEL) = IDRETRY;
end;

{ Klasördeki dosyalar.txt: oyuna ait dosyaların yolları. Klasörün dışını gösteren satır alınmaz. }
function ReadList: TStringList;
var
  Lines: TArrayOfString;
  Path: String;
  I: Integer;
begin
  Result := TStringList.Create;
  if LoadStringsFromFile(ExpandConstant('{app}\dosyalar.txt'), Lines) then
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      Path := Trim(Lines[I]);
      StringChangeEx(Path, '/', '\', True);
      if (Path <> '') and (Path[1] <> '\') and (Pos('..', Path) = 0) and (Pos(':', Path) = 0) then
        Result.Add(Path);
    end;
end;

{ Oyunun bir dosyasını ve boş kalan klasörlerini siler. }
procedure DropFile(const Path: String);
var
  Folder: String;
begin
  DeleteFile(ExpandConstant('{app}\') + Path);
  Folder := ExtractFileDir(Path);
  while Folder <> '' do
  begin
    if not RemoveDir(ExpandConstant('{app}\') + Folder) then
      Break;
    Folder := ExtractFileDir(Folder);
  end;
end;

{ ---------------------------------------------------------------- Kurulum }

{ Klasör yoksa açılabileceği en yakın üst klasöre bakılır. }
function CanWrite(Folder: String): Boolean;
var
  Probe: String;
begin
  while (Folder <> ExtractFileDir(Folder)) and not DirExists(Folder) do
    Folder := ExtractFileDir(Folder);
  Probe := AddBackslash(Folder) + 'estergon-deneme.tmp';
  Result := SaveStringToFile(Probe, '', False);
  if Result then
    DeleteFile(Probe);
end;

procedure ShowFolder;
begin
  FolderText.Caption := MinimizePathName(WizardForm.DirEdit.Text, FolderText.Font, FolderText.Width);
end;

procedure ChangeFolder(Sender: TObject);
var
  Folder: String;
begin
  Folder := ExtractFileDir(WizardForm.DirEdit.Text);
  if BrowseForFolder('Oyun, seçtiğin klasörün içindeki Estergon klasörüne kurulur.', Folder, False) then
  begin
    if CompareText(ExtractFileName(RemoveBackslash(Folder)), 'Estergon') <> 0 then
      Folder := AddBackslash(Folder) + 'Estergon';
    WizardForm.DirEdit.Text := Folder;
    ShowFolder;
  end;
end;

procedure InitializeWizard;
var
  Title: TNewStaticText;
  Change: TNewButton;
begin
  WizardForm.TasksList.Height := ScaleY(40);

  Title := TNewStaticText.Create(WizardForm);
  Title.Parent := WizardForm.SelectTasksPage;
  Title.Top := WizardForm.TasksList.Top + WizardForm.TasksList.Height + ScaleY(12);
  Title.Caption := 'Kurulacağı klasör:';

  Change := TNewButton.Create(WizardForm);
  Change.Parent := WizardForm.SelectTasksPage;
  Change.Caption := '&Değiştir...';
  Change.Width := WizardForm.CalculateButtonWidth(['&Değiştir...']);
  Change.Height := WizardForm.NextButton.Height;
  Change.Left := WizardForm.SelectTasksPage.Width - Change.Width;
  Change.Top := Title.Top + Title.Height + ScaleY(4);
  Change.OnClick := @ChangeFolder;

  FolderText := TNewStaticText.Create(WizardForm);
  FolderText.Parent := WizardForm.SelectTasksPage;
  FolderText.AutoSize := False;
  FolderText.ShowAccelChar := False;
  FolderText.Width := Change.Left - ScaleX(12);
  FolderText.Height := Title.Height;
  FolderText.Top := Change.Top + (Change.Height - FolderText.Height) div 2;
end;

procedure CurPageChanged(Page: Integer);
begin
  if Page = wpSelectTasks then
  begin
    ShowFolder;
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall);
  end
  else if Page = wpFinished then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonFinish);
end;

function NextButtonClick(Page: Integer): Boolean;
var
  Free, Total: Int64;
begin
  Result := True;
  if Page <> wpSelectTasks then
    Exit;
  if not CanWrite(WizardForm.DirEdit.Text) then
  begin
    MsgBox('Bu klasöre yazılamıyor. Oyun kendini güncelleyebilsin diye başka bir klasör seç.', mbError, MB_OK);
    Result := False;
  end
  else if GetSpaceOnDisk64(ExtractFileDrive(WizardForm.DirEdit.Text), Free, Total) and (Free < NeededGB * 1073741824) then
  begin
    MsgBox(Format('Diskte yeterli yer yok. Oyun ve güncellemeleri için %d GB boş yer gerekir.', [NeededGB]), mbError, MB_OK);
    Result := False;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not WaitForGame then
    Result := 'Oyun açık olduğu için kurulmadı. Oyunu kapatıp yeniden dene.';
end;

{ Oyunun eski adlı programını açan kısayollar. Adına değil, neyi açtığına bakılır. }
procedure DropOldShortcuts(const Folder: String);
var
  Found: TFindRec;
  Shell: Variant;
  Target: String;
begin
  if not FindFirst(Folder + '\*.lnk', Found) then
    Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    repeat
      try
        Target := ExtractFileName(Shell.CreateShortcut(Folder + '\' + Found.Name).TargetPath);
        if (CompareText(Target, 'KokBori.exe') = 0) or (CompareText(Target, 'KasabaCephesi.exe') = 0) then
          DeleteFile(Folder + '\' + Found.Name);
      except
        Log('Kısayol okunamadı: ' + Found.Name);
      end;
    until not FindNext(Found);
  except
    Log('Kısayollara bakılamadı: ' + GetExceptionMessage);
  finally
    FindClose(Found);
  end;
end;

procedure CurStepChanged(Step: TSetupStep);
var
  Fresh: TStringList;
  I: Integer;
begin
  if Step = ssInstall then
    Listed := ReadList
  else if Step = ssPostInstall then
  begin
    { Önceki sürümden kalıp bu sürümde olmayan dosyalar }
    Fresh := ReadList;
    for I := 0 to Listed.Count - 1 do
      if Fresh.IndexOf(Listed[I]) < 0 then
        DropFile(Listed[I]);
    DropOldShortcuts(ExpandConstant('{#Desktop}'));
    DropOldShortcuts(ExpandConstant('{#Programs}'));
    { Oyun kendini güncelledikçe buradaki sürüm numarası eskirdi; Windows'un listesinde numara görünmesin. }
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#Id}}_is1', 'DisplayVersion');
  end;
end;

{ ---------------------------------------------------------------- Kaldırma }

function InitializeUninstall: Boolean;
begin
  Result := WaitForGame;
end;

{ Oyunun ayarları, günlükleri ve önbelleği. Eski adlarla kalan ayarlar da gider; yoksa yeniden kurunca geri gelirler. }
procedure DropUserData;
var
  Names, Known: TStringList;
  Folder: String;
  I, J: Integer;
begin
  Folder := ExpandConstant('{#UserData}');
  DelTree(Folder + '\Estergon', True, True, True);
  Names := TStringList.Create;
  Names.CommaText := '"Kök Böri",KokBori,"Kasaba Cephesi"';
  Known := TStringList.Create;
  Known.CommaText := 'logs,shader_cache,vulkan,eosg-cache';
  for I := 0 to Names.Count - 1 do
  begin
    DeleteFile(Folder + '\' + Names[I] + '\ayarlar.cfg');
    for J := 0 to Known.Count - 1 do
      DelTree(Folder + '\' + Names[I] + '\' + Known[J], True, True, True);
    RemoveDir(Folder + '\' + Names[I]);
  end;
  { Bilgisayarda başka Godot oyunu yoksa bunlar da boş kalır. }
  if RemoveDir(Folder) then
    RemoveDir(ExtractFileDir(Folder));
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  I: Integer;
begin
  if Step = usUninstall then
    Listed := ReadList
  else if Step = usPostUninstall then
  begin
    for I := 0 to Listed.Count - 1 do
      DropFile(Listed[I]);
    DelTree(ExpandConstant('{app}\guncelleme'), True, True, True);
    RemoveDir(ExpandConstant('{app}'));
    DropUserData;
    if DirExists(ExpandConstant('{app}')) then
      SuppressibleMsgBox('Klasörde oyuna ait olmayan dosyalar var, onlara dokunulmadı:' #13#10#13#10 + ExpandConstant('{app}'), mbInformation, MB_OK, IDOK);
  end;
end;
