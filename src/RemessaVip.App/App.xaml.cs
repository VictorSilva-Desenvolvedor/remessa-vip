using System.Globalization;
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
        try
        {
            servico.Iniciar();
        }
        catch (Exception erro) when (erro is DadosInvalidosException or FalhaAoGravarException)
        {
            RegistroDeErros.Anotar(_pastaDados, erro);
            MessageBox.Show(
                $"{erro.Message}\n\nOs dados ficam em:\n{_pastaDados}\n\nHá cópias de segurança na pasta \"backup\".",
                "Remessa VIP não conseguiu abrir", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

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
        RegistroDeErros.Anotar(_pastaDados, e.Exception);

        // Sem e.Exception.Message: texto técnico em inglês não ajuda o atendente. Ele vai para o erros.log.
        MessageBox.Show(
            "Aconteceu um erro inesperado, mas o programa continua aberto.\n\n"
            + "Confira se o último lançamento aparece na lista \"Lançamentos de hoje\" e, se não aparecer, lance de novo. "
            + $"Se o erro voltar, avise quem cuida do computador: os detalhes ficam em\n{_pastaDados}\\erros.log",
            "Remessa VIP", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
