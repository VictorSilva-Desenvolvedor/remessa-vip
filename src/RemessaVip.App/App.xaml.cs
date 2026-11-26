using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using RemessaVip.App.Balcao;
using RemessaVip.App.Infra;
using RemessaVip.App.Telao;
using RemessaVip.Core;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App;

/// <summary>
/// Composição do app (ADR-0003): um processo, uma instância de <see cref="ServicoDeRanking"/>
/// compartilhada pelas janelas. Composição à mão — poucas peças não justificam contêiner de DI.
/// </summary>
public partial class App : Application
{
    private InstanciaUnica? _instancia;
    private DispatcherTimer? _relogioDaVirada;
    private string _pastaDados = RepositorioJson.PastaPadrao;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        UsarPortugues();

        // Para teste/demonstração: RemessaVip.App.exe --dados "C:\outra\pasta"
        var indice = Array.IndexOf(e.Args, "--dados");
        if (indice >= 0 && indice + 1 < e.Args.Length)
        {
            _pastaDados = e.Args[indice + 1];
        }

        // Gera PNGs do Telão sem abrir janela nenhuma (revisão visual, prints do manual):
        // RemessaVip.App.exe --dados <pasta> --renderizar <pasta-de-saída>
        var render = Array.IndexOf(e.Args, "--renderizar");
        if (render >= 0 && render + 1 < e.Args.Length)
        {
            Shutdown(RenderizacaoDoTelao.Gerar(_pastaDados, e.Args[render + 1]));
            return;
        }

        _instancia = InstanciaUnica.Tentar(() => Dispatcher.BeginInvoke(TrazerBalcaoParaFrente));
        if (_instancia is null)
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += AoErroInesperado;

        var relogio = TimeProvider.System;
        var repositorio = new RepositorioJson(_pastaDados, relogio);
        var servico = new ServicoDeRanking(repositorio, relogio);
        if (!AbrirDados(servico, relogio))
        {
            Shutdown(1);
            return;
        }

        InicioComWindows.Permitido = indice < 0;
#if DEBUG
        InicioComWindows.Permitido = false;
#endif

#if !DEBUG
        // Só no .exe publicado e com os dados de verdade: o teste (--dados, Debug) nunca mexe no Windows.
        if (indice < 0)
        {
            SincronizarInicioComWindows(servico.Configuracao.IniciarComWindows);
        }
#endif

        var telao = new ControleDoTelao(servico, new TelaoViewModel(servico));
        var balcao = new BalcaoWindow(new BalcaoViewModel(servico, relogio, _pastaDados, telao));
        MainWindow = balcao;
        balcao.Show();
        if (servico.Configuracao.Telao.AbrirAoIniciar)
        {
            telao.Abrir();
            balcao.Activate();
        }

        // RN-02: o PC pode ficar ligado na virada do mês.
        _relogioDaVirada = new DispatcherTimer(TimeSpan.FromMinutes(1), DispatcherPriority.Background,
            (_, _) => ((BalcaoViewModel)balcao.DataContext).VerificarVirada(), Dispatcher);
        _relogioDaVirada.Start();
    }

    /// <summary>
    /// Carrega os dados. Se um arquivo estiver ilegível, oferece voltar ao último backup bom
    /// (docs/05-dados.md); os arquivos com problema ficam guardados, nada se perde de vez.
    /// </summary>
    private bool AbrirDados(ServicoDeRanking servico, TimeProvider relogio)
    {
        try
        {
            servico.Iniciar();
            return true;
        }
        catch (DadosInvalidosException erro) when (erro.InnerException is IOException)
        {
            // Arquivo em uso por outro programa (Excel, antivírus, sincronização) ou disco instável: ele NÃO está
            // estragado. Oferecer o backup aqui trocaria dados bons por dados velhos à toa.
            RegistroDeErros.Anotar(_pastaDados, erro);
            Avisar($"Não consegui abrir o arquivo \"{erro.Arquivo}\". Ele pode estar aberto em outro programa.\n\n"
                + "Feche os outros programas que usam a pasta dos dados e abra o Remessa VIP de novo. "
                + "Nada foi alterado. Se continuar assim, chame quem cuida do computador.\n\n"
                + $"Os dados ficam em:\n{_pastaDados}");
            return false;
        }
        catch (DadosInvalidosException erro)
        {
            RegistroDeErros.Anotar(_pastaDados, erro);
            if (Backup.UltimoValido(_pastaDados) is not { } dia)
            {
                Avisar($"Um arquivo de dados está com problema e o programa não consegue abrir.\n\n{erro.Message}\n\n"
                    + "Não há cópia de segurança para voltar. Nada foi apagado: os arquivos continuam na pasta dos dados. "
                    + "Chame quem cuida do computador.\n\n"
                    + $"Os dados ficam em:\n{_pastaDados}");
                return false;
            }

            var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
            var restaurar = Dialogo.Perguntar(
                null, "Arquivo com problema", PerguntaDaCopia(erro, dia, hoje),
                sim: "Voltar a cópia", nao: "Fechar sem mexer", tipo: TipoDeDialogo.Aviso);
            if (!restaurar)
            {
                return false;
            }

            try
            {
                // UX-04: só os arquivos estragados voltam; os bons ficam como estão.
                var restaurados = Backup.Restaurar(_pastaDados, dia, relogio);
                servico.Iniciar();
                Dialogo.Mostrar(
                    null, "Cópia de segurança restaurada",
                    $"Pronto: voltei só o que estava com problema ({string.Join(", ", restaurados)}) "
                    + $"para a cópia do começo do dia {dia:dd/MM/yyyy}. O resto ficou como estava.\n\n"
                    + "Confira o ranking: o que estava nesse arquivo e foi lançado depois da cópia precisa ser lançado de novo.",
                    TipoDeDialogo.Informacao);
                return true;
            }
            catch (Exception falha) when (falha is DadosInvalidosException or FalhaAoGravarException or IOException
                                              or UnauthorizedAccessException)
            {
                RegistroDeErros.Anotar(_pastaDados, falha);
                Avisar($"Não consegui voltar a cópia.\n\n{MotivoParaOLeigo(falha)}\n\n"
                    + "Nada foi apagado de vez: uma cópia dos arquivos de antes fica na subpasta \"backup\". "
                    + "Chame quem cuida do computador.\n\n"
                    + $"Os dados ficam em:\n{_pastaDados}");
                return false;
            }
        }
        catch (Exception erro) when (erro is FalhaAoGravarException or IOException or UnauthorizedAccessException)
        {
            RegistroDeErros.Anotar(_pastaDados, erro);
            Avisar($"{MotivoParaOLeigo(erro)}\n\n"
                + "Feche os outros programas que usam a pasta dos dados e abra o Remessa VIP de novo. "
                + "Se continuar assim, chame quem cuida do computador.\n\n"
                + $"Os dados ficam em:\n{_pastaDados}");
            return false;
        }
    }

    /// <summary>
    /// O que o "Sim" desfaz, dito sem rodeio. A cópia do dia D é tirada antes da primeira gravação de D
    /// (docs/05-dados.md): tem tudo até o fim de D-1 e nada de D em diante.
    /// </summary>
    private static string PerguntaDaCopia(DadosInvalidosException erro, DateOnly dia, DateOnly hoje)
    {
        var oQueSePerde = dia >= hoje
            ? "O que estava nesse arquivo e foi lançado hoje precisa ser lançado de novo."
            : $"O que estava nesse arquivo e foi lançado de {dia:dd/MM/yyyy} até hoje precisa ser lançado de novo.";

        return "Um arquivo de dados está com problema e o programa não consegue abrir.\n\n"
            + $"{erro.Message}\n\n"
            + $"Posso voltar para a cópia de segurança de {dia:dd/MM/yyyy}? Ela guarda os dados como estavam no começo desse dia.\n\n"
            + $"•  Sim: só o arquivo com problema volta para a cópia; os outros ficam como estão. {oQueSePerde}\n"
            + "•  Não: o programa fecha e nada é mexido.\n\n"
            + "Os arquivos com problema ficam guardados na subpasta \"backup\" (nome começando com \"quebrado\"); nada é apagado de vez.";
    }

    /// <summary>Mensagem do Core já é para leigo; erro cru do Windows ("Access to the path…") não é.</summary>
    private static string MotivoParaOLeigo(Exception erro) =>
        erro is DadosInvalidosException or FalhaAoGravarException
            ? erro.Message
            : "O Windows não deixou mexer nos arquivos de dados (talvez estejam abertos em outro programa).";

    private static void Avisar(string texto) =>
        Dialogo.Mostrar(null, "O Remessa VIP não conseguiu abrir", texto, TipoDeDialogo.Erro);

#if !DEBUG
    private void SincronizarInicioComWindows(bool ligar)
    {
        try
        {
            if (InicioComWindows.Ligado() != ligar)
            {
                InicioComWindows.Aplicar(ligar);
            }
        }
        catch (Exception erro) when (erro is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            RegistroDeErros.Anotar(_pastaDados, erro);
        }
    }
#endif

    protected override void OnExit(ExitEventArgs e)
    {
        _relogioDaVirada?.Stop();
        _instancia?.Dispose();
        base.OnExit(e);
    }

    private static void UsarPortugues()
    {
        var cultura = Formatacao.Cultura;
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));
    }

    private void TrazerBalcaoParaFrente()
    {
        if (MainWindow is not { } janela)
        {
            return;
        }

        if (janela.WindowState == WindowState.Minimized)
        {
            janela.WindowState = WindowState.Normal;
        }

        // Sem janela.Focus(): ele puxa o foco para a própria janela, tirando-o do campo em que o atendente
        // estava (Cliente ou Pacotes). Activate() já devolve o foco ao último elemento focado da janela.
        janela.Activate();
        janela.Topmost = true;
        janela.Topmost = false;
    }

    private void AoErroInesperado(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (MainWindow is null)
        {
            // Erro antes de a janela abrir: sem janela o programa ficaria invisível segurando a
            // instância única. Anota, avisa e fecha.
            RegistroDeErros.Anotar(_pastaDados, e.Exception);
            AvisarComReserva(
                "O Remessa VIP não conseguiu abrir",
                $"Aconteceu um erro ao abrir. Os detalhes para quem cuida do computador ficam em:\n{Path.Combine(_pastaDados, "erros.log")}",
                TipoDeDialogo.Erro);
            e.Handled = true;
            Shutdown(1);
            return;
        }

        RegistroDeErros.Anotar(_pastaDados, e.Exception);

        // Sem e.Exception.Message: texto técnico em inglês não ajuda o atendente. Ele vai para o erros.log.
        AvisarComReserva(
            "Erro inesperado",
            "Aconteceu um erro inesperado, mas o programa continua aberto.\n\n"
            + "Confira se o último lançamento aparece na lista \"Lançamentos de hoje\" e, se não aparecer, lance de novo. "
            + $"Se o erro voltar, avise quem cuida do computador: os detalhes ficam em\n{Path.Combine(_pastaDados, "erros.log")}",
            TipoDeDialogo.Aviso);
        e.Handled = true;
    }

    /// <summary>
    /// Avisa com a caixa do programa; se ela mesma falhar (o erro pode estar justamente na tela),
    /// cai na caixa do Windows para o aviso nunca se perder nem virar um laço de erros.
    /// </summary>
    private void AvisarComReserva(string titulo, string mensagem, TipoDeDialogo tipo)
    {
        try
        {
            Dialogo.Mostrar(MainWindow, titulo, mensagem, tipo);
        }
        catch (Exception falha) when (falha is InvalidOperationException or System.Windows.Markup.XamlParseException
                                          or ResourceReferenceKeyNotFoundException)
        {
            RegistroDeErros.Anotar(_pastaDados, falha);
            MessageBox.Show(mensagem, $"Remessa VIP — {titulo}", MessageBoxButton.OK,
                tipo == TipoDeDialogo.Erro ? MessageBoxImage.Error : MessageBoxImage.Warning);
        }
    }
}
