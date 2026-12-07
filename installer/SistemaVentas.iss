; Inno Setup 6.3 or later. See README.md in this folder for the build steps.

#ifndef BuildDir
  #define BuildDir "..\CapaPresentacion\bin\Release"
#endif
#define AppExe "SistemaVentasDemo.exe"
#define Pkg "..\packages"

[Setup]
AppId={{7C1E5B0A-3F4D-4E9B-9C57-2A8D6F1B4E30}
AppName=Sistema de Ventas
AppVersion=1.0.0
DefaultDirName={autopf}\SistemaVentas
DefaultGroupName=Sistema de Ventas
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\CapaPresentacion\logocanal.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=Output
OutputBaseFilename=SistemaVentas-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"
Name: "usuarios"; Description: "Permitir que todos los usuarios de Windows de este equipo lean y modifiquen los datos de DBSISTEMA (solo con SQL Server local)"; GroupDescription: "Acceso a la base de datos:"; Flags: unchecked

; The list is explicit on purpose: a wildcard would pick up stale DLLs left in bin\Release.
; Add a line here when the application gains a dependency.
[Files]
Source: "{#BuildDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\{#AppExe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\CapaDatos.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\CapaEntidad.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\CapaNegocio.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\AForge.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\AForge.Video.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\AForge.Video.DirectShow.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\ClosedXML.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\DocumentFormat.OpenXml.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\ExcelNumberFormat.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\FontAwesome.Sharp.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\HtmlRenderer.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\HtmlRenderer.PdfSharp.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\Microsoft.Bcl.HashCode.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\PdfSharp.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\de\PdfSharp.resources.dll"; DestDir: "{app}\de"; Flags: ignoreversion
Source: "{#BuildDir}\System.Buffers.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Collections.Immutable.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Formats.Nrbf.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.IO.Packaging.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Memory.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Numerics.Vectors.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Reflection.Metadata.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Resources.Extensions.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#BuildDir}\System.Runtime.CompilerServices.Unsafe.dll"; DestDir: "{app}"; Flags: ignoreversion

; Licence notices, plus the files each package ships
Source: "AVISOS-DE-TERCEROS.txt"; DestDir: "{app}\licencias"; Flags: ignoreversion
Source: "{#Pkg}\System.Collections.Immutable.10.0.0\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\licencias\System.Collections.Immutable"; Flags: ignoreversion
Source: "{#Pkg}\System.Formats.Nrbf.10.0.0\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\licencias\System.Formats.Nrbf"; Flags: ignoreversion
Source: "{#Pkg}\System.Reflection.Metadata.10.0.0\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\licencias\System.Reflection.Metadata"; Flags: ignoreversion
Source: "{#Pkg}\System.Resources.Extensions.10.0.0\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\licencias\System.Resources.Extensions"; Flags: ignoreversion
Source: "{#Pkg}\System.IO.Packaging.4.0.0\dotnet_library_license.txt"; DestDir: "{app}\licencias\System.IO.Packaging"; Flags: ignoreversion
Source: "{#Pkg}\System.IO.Packaging.4.0.0\ThirdPartyNotices.txt"; DestDir: "{app}\licencias\System.IO.Packaging"; Flags: ignoreversion

; Database scripts, used during setup
Source: "..\database\000_install.sql"; Flags: dontcopy
Source: "grant_users.sql"; Flags: dontcopy

[Icons]
Name: "{group}\Sistema de Ventas"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\Sistema de Ventas"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

; No [UninstallDelete] entries: the database and %ProgramData%\SistemaVentas stay in place.

[Code]
const
  DatabaseName = 'DBSISTEMA';
  NetRelease48 = 528040;
  DbMissing = 10;
  DbReady = 11;
  DbIncomplete = 12;
  ServerTooOld = 13;

var
  ServerPage: TInputQueryWizardPage;
  SqlCmd: String;
  SqlCmdExtra: String;

function ConnectionFile: String;
begin
  Result := ExpandConstant('{commonappdata}\SistemaVentas\connection.txt');
end;

function SqlLog: String;
begin
  Result := ExpandConstant('{%TEMP}\SistemaVentas_sql.log');
end;

function InitializeSetup: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
    and (Release >= NetRelease48);
  if not Result then
    SuppressibleMsgBox('Se necesita .NET Framework 4.8 o posterior.' + #13#10 +
      'Instálelo y vuelva a ejecutar este instalador.', mbCriticalError, MB_OK, IDOK);
end;

{ Value of one key of the saved connection string, or empty }
function SavedValue(Key: String): String;
var
  Lines: TArrayOfString;
  Text, Part: String;
  I, P: Integer;
begin
  Result := '';
  if not LoadStringsFromFile(ConnectionFile, Lines) then
    exit;
  Text := '';
  for I := 0 to GetArrayLength(Lines) - 1 do
    Text := Text + Lines[I];
  { Skip a UTF-8 byte order mark }
  P := Pos('Data Source=', Text);
  if P > 1 then
    Delete(Text, 1, P - 1);
  Text := Text + ';';
  repeat
    P := Pos(';', Text);
    Part := Trim(Copy(Text, 1, P - 1));
    Delete(Text, 1, P);
    if CompareText(Copy(Part, 1, Length(Key) + 1), Key + '=') = 0 then
      Result := Trim(Copy(Part, Length(Key) + 2, Length(Part)));
  until Text = '';
end;

function DefaultServer: String;
var
  Names: TArrayOfString;
  Root, I: Integer;
begin
  Result := '.\SQLEXPRESS';
  if IsWin64 then Root := HKLM64 else Root := HKLM;
  if not RegGetValueNames(Root, 'SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL', Names) then
    exit;
  if GetArrayLength(Names) = 0 then
    exit;
  for I := 0 to GetArrayLength(Names) - 1 do
    if CompareText(Names[I], 'SQLEXPRESS') = 0 then
      exit;
  if CompareText(Names[0], 'MSSQLSERVER') = 0 then
    Result := '.'
  else
    Result := '.\' + Names[0];
end;

procedure InitializeWizard;
var
  Server: String;
begin
  ServerPage := CreateInputQueryPage(wpSelectDir, 'SQL Server',
    'Indique el servidor de base de datos',
    'Se necesita un SQL Server 2014 o posterior ya instalado; este instalador no lo incluye.' + #13#10 +
    'La base de datos ' + DatabaseName + ' solo se crea si no existe.');
  ServerPage.Add('Servidor (por ejemplo .\SQLEXPRESS):', False);
  Server := ExpandConstant('{param:SERVIDOR|}');
  if Server = '' then
    Server := DefaultServer;
  ServerPage.Values[0] := Server;
end;

{ A saved connection is never replaced, so its server is the one to use }
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = ServerPage.ID) and FileExists(ConnectionFile);
end;

function TargetServer: String;
begin
  if FileExists(ConnectionFile) then
    Result := SavedValue('Data Source')
  else
    Result := Trim(ServerPage.Values[0]);
end;

{ The name goes into a command line and a connection string }
function ValidServer(Server: String): Boolean;
begin
  Result := (Server <> '') and (Pos('"', Server) = 0) and (Pos(';', Server) = 0) and (Pos('''', Server) = 0);
end;

function IsLocalServer(Server: String): Boolean;
var
  Host: String;
  P: Integer;
begin
  Host := Uppercase(Server);
  P := Pos('\', Host);
  if P > 0 then
    Host := Copy(Host, 1, P - 1);
  Result := (Host = '.') or (Host = '(LOCAL)') or (Host = 'LOCALHOST') or
    (Host = Uppercase(GetComputerNameString));
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = ServerPage.ID) and not ValidServer(Trim(ServerPage.Values[0])) then
  begin
    SuppressibleMsgBox('Indique un nombre de servidor sin comillas ni punto y coma.', mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

function FindSqlCmd: Boolean;
var
  Base, Candidate, Versions, Version: String;
  P: Integer;
begin
  Result := False;
  if IsWin64 then Base := ExpandConstant('{commonpf64}') else Base := ExpandConstant('{commonpf32}');
  Base := Base + '\Microsoft SQL Server\';
  Versions := 'Client SDK\ODBC\170|Client SDK\ODBC\130|Client SDK\ODBC\110|' +
    '120|130|140|150|160|Client SDK\ODBC\180|';
  while Versions <> '' do
  begin
    P := Pos('|', Versions);
    Version := Copy(Versions, 1, P - 1);
    Delete(Versions, 1, P);
    Candidate := Base + Version + '\Tools\Binn\SQLCMD.EXE';
    if FileExists(Candidate) then
    begin
      SqlCmd := Candidate;
      { Version 18 encrypts by default and rejects the self-signed certificate without -C }
      if Pos('\180', Version) > 0 then SqlCmdExtra := ' -C' else SqlCmdExtra := '';
      Result := True;
      exit;
    end;
  end;
end;

{ Exit code of sqlcmd, or -1 when it could not be started }
function RunSql(Server, Arguments: String): Integer;
begin
  if not Exec(SqlCmd, '-S "' + Server + '" -E -I -b -l 15 -f 65001' + SqlCmdExtra +
    ' -o "' + SqlLog + '" ' + Arguments, '', SW_HIDE, ewWaitUntilTerminated, Result) then
    Result := -1;
end;

function DatabaseState(Server: String): Integer;
begin
  Result := RunSql(Server, '-Q "SET NOCOUNT ON; EXIT(SELECT CASE' +
    ' WHEN CAST(PARSENAME(CAST(SERVERPROPERTY(''ProductVersion'') AS VARCHAR(30)), 4) AS INT) < 12 THEN 13' +
    ' WHEN DB_ID(N''' + DatabaseName + ''') IS NULL THEN 10' +
    ' WHEN OBJECT_ID(N''' + DatabaseName + '.dbo.USUARIO'') IS NULL THEN 12' +
    ' ELSE 11 END)"');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Server, Catalog: String;
  State: Integer;
begin
  Result := '';
  Server := TargetServer;

  if FileExists(ConnectionFile) then
  begin
    Catalog := SavedValue('Initial Catalog');
    if not ValidServer(Server) or (CompareText(Catalog, DatabaseName) <> 0) then
    begin
      SuppressibleMsgBox('Ya existe una configuración de conexión propia en ' + ConnectionFile + '.' + #13#10 +
        'Se conserva y no se crea ni se modifica ninguna base de datos.', mbInformation, MB_OK, IDOK);
      exit;
    end;
  end;

  if not ValidServer(Server) then
  begin
    Result := 'El nombre del servidor SQL no es válido.';
    exit;
  end;

  if not FindSqlCmd then
  begin
    Result := 'No se encontró sqlcmd. Instale SQL Server 2014 o posterior (por ejemplo, Express) ' +
      'con sus herramientas de línea de comandos y vuelva a ejecutar el instalador.';
    exit;
  end;

  State := DatabaseState(Server);

  if State = ServerTooOld then
    Result := 'El servidor ' + Server + ' es anterior a SQL Server 2014.'
  else if State = DbIncomplete then
    Result := 'La base de datos ' + DatabaseName + ' ya existe en ' + Server + ', pero no tiene las tablas del sistema ' +
      'o su cuenta no puede verlas. No se modificó. Revísela con el administrador de SQL Server.'
  else if State = DbMissing then
  begin
    ExtractTemporaryFile('000_install.sql');
    if (RunSql(Server, '-i "' + ExpandConstant('{tmp}\000_install.sql') + '"') <> 0) or
      (DatabaseState(Server) <> DbReady) then
      Result := 'No se pudo crear la base de datos ' + DatabaseName + '. Su cuenta de Windows necesita permiso ' +
        'para crear bases de datos. Si quedó creada a medias, un administrador debe eliminarla antes de reintentar. ' +
        'Detalle: ' + SqlLog;
  end
  else if State <> DbReady then
    Result := 'No se pudo conectar con SQL Server en ' + Server + ' con su cuenta de Windows. ' +
      'Compruebe que está instalado e iniciado. Detalle: ' + SqlLog;

  if (Result = '') and WizardIsTaskSelected('usuarios') then
  begin
    if not IsLocalServer(Server) then
      SuppressibleMsgBox('El servidor no es local: el administrador de SQL Server debe dar acceso a los usuarios.',
        mbInformation, MB_OK, IDOK)
    else
    begin
      ExtractTemporaryFile('grant_users.sql');
      if RunSql(Server, '-i "' + ExpandConstant('{tmp}\grant_users.sql') + '"') <> 0 then
        SuppressibleMsgBox('No se pudo dar acceso a los usuarios de Windows. La instalación continúa.' + #13#10 +
          'Detalle: ' + SqlLog, mbError, MB_OK, IDOK);
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Lines: TArrayOfString;
begin
  if (CurStep <> ssPostInstall) or FileExists(ConnectionFile) then
    exit;

  SetArrayLength(Lines, 1);
  Lines[0] := 'Data Source=' + Trim(ServerPage.Values[0]) + ';Initial Catalog=' + DatabaseName +
    ';Integrated Security=True;Encrypt=True;TrustServerCertificate=True';

  if not ForceDirectories(ExtractFileDir(ConnectionFile)) or
    not SaveStringsToUTF8File(ConnectionFile, Lines, False) then
    SuppressibleMsgBox('No se pudo guardar la conexión. La aplicación la pedirá al iniciar.',
      mbError, MB_OK, IDOK);
end;
