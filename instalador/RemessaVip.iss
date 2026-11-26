; Instalador do Remessa VIP (Inno Setup 6). Gere com: instalador\gerar-instalador.ps1
; Resultado: instalador\saida\RemessaVip-Setup-<versão>.exe — um arquivo só para compartilhar.
;
; - Instala só para o usuário atual, sem pedir administrador (pasta em AppData\Local\Programs).
; - Atalho no Menu Iniciar e, se quiser, na Área de Trabalho; abre o programa ao terminar.
; - Desinstalar remove o programa e o "abrir com o Windows", mas NUNCA os dados
;   (Documentos\RemessaVip): ranking, clientes e backups continuam lá.
; - Identidade da loja Jasmine Dresses: assistente escuro, cabide com vestido de pétalas (imagens de gerar-imagens.py).

#define Versao "1.2.0"
#define Nome "Remessa VIP"
#define Exe "RemessaVip.exe"

[Setup]
AppId={{6F1C9A52-3E8B-4C1D-9B2E-52A1D0C7E4B1}
AppName={#Nome}
AppVersion={#Versao}
AppVerName={#Nome} {#Versao}
AppPublisher={#Nome}
VersionInfoVersion={#Versao}
VersionInfoDescription=Instalador do {#Nome}
DefaultDirName={localappdata}\Programs\{#Nome}
DisableDirPage=auto
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=saida
OutputBaseFilename=RemessaVip-Setup-{#Versao}
SetupIconFile=..\src\RemessaVip.App\Recursos\RemessaVip.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#Nome}
Compression=lzma2/ultra64
SolidCompression=yes
; Fecha o programa aberto antes de atualizar (mesmo mutex da instância única do app).
AppMutex=Local\RemessaVip.InstanciaUnica
CloseApplications=yes
; Visual: escuro sempre, como o Balcão (grafite #0F0F11), imagens com o símbolo da Jasmine Dresses.
WizardStyle=modern dark
WizardBackColor=#0F0F11
WizardImageFile=assistente-lateral.bmp
WizardSmallImageFile=assistente-pequena.bmp
WizardImageBackColor=#0F0F11

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
ptbr.WelcomeLabel1=Bem-vindo ao {#Nome}
ptbr.WelcomeLabel2=Vamos instalar o {#Nome} {#Versao}: o ranking mensal de clientes do balcão, com o Telão para o monitor vertical.%n%nNão precisa instalar mais nada. Leva menos de um minuto.
ptbr.FinishedHeadingLabel=Pronto!
ptbr.FinishedLabel=O {#Nome} está instalado. Abra pelo atalho do Menu Iniciar (ou da Área de Trabalho).%n%nOs dados ficam em Documentos\RemessaVip.

[CustomMessages]
ptbr.Atalhos=Atalhos:
ptbr.AtalhoNaAreaDeTrabalho=Criar atalho na Área de Trabalho
ptbr.AbrirAgora=Abrir o {#Nome} agora
ptbr.DadosMantidos=O {#Nome} foi removido.%n%nOs seus dados (ranking, clientes e cópias de segurança) continuam em Documentos\RemessaVip. Para apagá-los de vez, apague essa pasta.

[Tasks]
Name: "areadetrabalho"; Description: "{cm:AtalhoNaAreaDeTrabalho}"; GroupDescription: "{cm:Atalhos}"

[Files]
Source: "..\publicar\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#Nome}"; Filename: "{app}\{#Exe}"; Comment: "Ranking do mês"
Name: "{autodesktop}\{#Nome}"; Filename: "{app}\{#Exe}"; Comment: "Ranking do mês"; Tasks: areadetrabalho

[Run]
Filename: "{app}\{#Exe}"; Description: "{cm:AbrirAgora}"; Flags: nowait postinstall skipifsilent

[Registry]
; O próprio programa liga/desliga o "abrir com o Windows" (Configurações). Aqui só garantimos que
; a desinstalação apaga esse valor; nada é criado na instalação.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "RemessaVip"; Flags: uninsdeletevalue dontcreatekey

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
    MsgBox(CustomMessage('DadosMantidos'), mbInformation, MB_OK);
end;
