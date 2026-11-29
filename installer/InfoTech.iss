; Instalador do InfoTech (Inno Setup 6). Gerado por tools/publicar.ps1, que passa /DAppVersion e /DAppExe.
; Instala o app em Arquivos de Programas, cria atalhos, liga "iniciar com o Windows" (opcional) e,
; se a pessoa marcar, baixa e executa o instalador OFICIAL do driver PawnIO (temperatura da CPU).
; O PawnIO não é embutido: o instalador assinado dele não tem licença de redistribuição
; (decisão D-13 em docs/PROJETO.md). A internet só é usada aqui, durante a instalação; o app segue sem rede.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef AppExe
  #define AppExe "..\publish\InfoTech-" + AppVersion + "\InfoTech.exe"
#endif

#define AppName "InfoTech"
#define AppPublisher "Gidelmar Júnior"
#define AppUrl "https://github.com/gidelmarjr-art/InfoTech"
#define PawnIoUrl "https://github.com/namazso/PawnIO.Setup/releases/latest/download/PawnIO_setup.exe"

[Setup]
AppId={{6E1E3C2A-4B7D-4F5E-9A8C-1D2B3C4E5F60}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Administrador: Arquivos de Programas e o driver PawnIO exigem.
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\publish
OutputBaseFilename=InfoTech-{#AppVersion}-Setup
SetupIconFile=..\src\InfoTech\Assets\app.ico
UninstallDisplayIcon={app}\InfoTech.exe
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
; Fecha o widget aberto antes de atualizar (o .exe em uso não pode ser substituído).
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
ptbr.TaskPawnIo=Instalar o driver PawnIO (necessário para mostrar a temperatura da CPU; baixa do site oficial)
ptbr.TaskStartup=Iniciar o InfoTech junto com o Windows
ptbr.GroupDriver=Temperatura da CPU:
ptbr.GroupStartup=Inicialização:
ptbr.DownloadingPawnIo=Baixando o instalador oficial do PawnIO...
ptbr.PawnIoDownloadFailed=Não foi possível baixar o PawnIO (sem internet?). O InfoTech será instalado normalmente; a temperatura da CPU aparecerá como "—" até você instalar o PawnIO pelo site https://pawnio.eu (também há um botão em Configurações → Sobre).
ptbr.PawnIoRunFailed=O instalador do PawnIO não terminou com sucesso (código %1). Você pode instalá-lo depois pelo site https://pawnio.eu.
ptbr.RunningPawnIo=Instalando o driver PawnIO...

[Tasks]
Name: "pawnio"; Description: "{cm:TaskPawnIo}"; GroupDescription: "{cm:GroupDriver}"; Check: not IsPawnIoInstalled
Name: "startup"; Description: "{cm:TaskStartup}"; GroupDescription: "{cm:GroupStartup}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\InfoTech.exe"
Name: "{group}\Configurações do {#AppName}"; Filename: "{app}\InfoTech.exe"; Parameters: "--settings"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\InfoTech.exe"; Tasks: desktopicon

[Registry]
; Mesmo nome que o app usa (Settings/StartupRegistration.cs), então o interruptor da janela já aparece ligado.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "InfoTech"; ValueData: """{app}\InfoTech.exe"""; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\InfoTech.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

; As configurações do usuário (%APPDATA%\InfoTech) são mantidas de propósito na desinstalação.
[UninstallRun]
; Fecha o widget e remove a tarefa "Iniciar como administrador", se o usuário tiver ligado no app.
Filename: "{sys}\taskkill.exe"; Parameters: "/IM InfoTech.exe /F"; Flags: runhidden; RunOnceId: "FecharInfoTech"
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN ""InfoTech"" /F"; Flags: runhidden; RunOnceId: "RemoverTarefa"

[Code]
var
  DownloadPage: TDownloadWizardPage;
  PawnIoReady: Boolean;

{ Mesmo critério do app (Sensors/CpuTemperatureSupport.cs): o serviço do driver existe. }
function IsPawnIoInstalled: Boolean;
begin
  Result := RegKeyExists(HKLM, 'SYSTEM\CurrentControlSet\Services\PawnIO');
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(SetupMessage(msgWizardPreparing), CustomMessage('DownloadingPawnIo'), nil);
  PawnIoReady := False;
end;

{ Baixa o PawnIO ao clicar em "Instalar", só se a caixinha estiver marcada. Falha não impede a instalação. }
function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpReady) and WizardIsTaskSelected('pawnio') then
  begin
    DownloadPage.Clear;
    DownloadPage.Add('{#PawnIoUrl}', 'PawnIO_setup.exe', '');
    DownloadPage.Show;
    try
      try
        DownloadPage.Download;
        PawnIoReady := True;
      except
        if not WizardSilent then
          MsgBox(CustomMessage('PawnIoDownloadFailed'), mbInformation, MB_OK);
      end;
    finally
      DownloadPage.Hide;
    end;
  end;
end;

{ Depois de copiar o app, abre o instalador oficial do PawnIO (com as telas dele; ele também pede confirmação). }
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep = ssPostInstall) and PawnIoReady then
  begin
    WizardForm.StatusLabel.Caption := CustomMessage('RunningPawnIo');
    if not Exec(ExpandConstant('{tmp}\PawnIO_setup.exe'), '', '', SW_SHOW, ewWaitUntilTerminated, ResultCode)
       or ((ResultCode <> 0) and (ResultCode <> 3010)) then
    begin
      if not WizardSilent then
        MsgBox(FmtMessage(CustomMessage('PawnIoRunFailed'), [IntToStr(ResultCode)]), mbInformation, MB_OK);
    end;
  end;
end;
