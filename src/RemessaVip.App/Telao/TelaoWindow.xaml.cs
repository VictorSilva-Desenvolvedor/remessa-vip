using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using RemessaVip.App.Infra;

namespace RemessaVip.App.Telao;

/// <summary>
/// Janela do cliente. Com um monitor extra, ocupa-o inteiro, sem borda, sem cursor e sem nunca
/// receber foco sozinho (regra de fronteira 5); clicar nele e apertar ESC fecha. Só com o monitor
/// principal, abre como janela de prévia.
/// </summary>
public partial class TelaoWindow : Window
{
    private readonly Monitores.Monitor? _monitor;

    internal TelaoWindow(TelaoViewModel viewModel, Monitores.Monitor? monitor)
    {
        InitializeComponent();
        PaletasDoTelao.Aplicar(Superficie, viewModel.Fundo);
        DataContext = viewModel;
        _monitor = monitor;

        // O ViewModel vive mais que a janela: assina ao abrir e larga ao fechar.
        void AoMudar(object? _, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TelaoViewModel.MostrandoCampeoes))
            {
                TrocarTela(viewModel.MostrandoCampeoes);
            }
            else if (e.PropertyName == nameof(TelaoViewModel.Fundo))
            {
                PaletasDoTelao.Aplicar(Superficie, viewModel.Fundo);
            }
        }

        viewModel.PropertyChanged += AoMudar;
        Closed += (_, _) => viewModel.PropertyChanged -= AoMudar;
        MouseLeftButtonDown += (_, _) => Pegar();
        PreviewKeyDown += AoTeclar;

        if (monitor is null)
        {
            Title = "Remessa VIP — Telão (prévia: ligue o monitor vertical para tela cheia)";
            Width = 540;
            Height = 990;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            BarraDeTitulo.Escurecer(this);
            return;
        }

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Cursor = Cursors.None;
        SourceInitialized += (_, _) =>
        {
            var janela = new WindowInteropHelper(this).Handle;
            Monitores.NuncaAtivar(janela);
            Monitores.OcuparMonitor(janela, monitor);
        };
    }

    /// <summary>
    /// Em tela cheia o Telão não recebe foco sozinho (clique sem querer não tira o teclado do Balcão).
    /// Clicar nele é intenção: ele pega o teclado para o ESC funcionar.
    /// </summary>
    private void Pegar()
    {
        Activate();
        Focus();
        Keyboard.Focus(this);
    }

    /// <summary>ESC fecha o Telão. Qualquer outra tecla devolve o teclado ao Balcão.</summary>
    private void AoTeclar(object sender, KeyEventArgs e)
    {
        // Alt+tecla (Key.System) e Ctrl/Shift/Windows sozinhos não são "digitar": ficam com o Windows. Marcar o
        // Alt+F4 como tratado o impedia de fechar o Telão, e o Alt sozinho já devolvia o teclado ao Balcão, onde o
        // F4 seguinte pediria para fechar o programa inteiro.
        if (e.Key is Key.System or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            Close();
            return;
        }

        Application.Current.MainWindow?.Activate();
    }

    /// <summary>RN-26: troca suave (~400 ms) entre o ranking e os campeões do mês anterior.</summary>
    private void TrocarTela(bool campeoes)
    {
        var duracao = (Duration)FindResource("TDuracaoTroca");
        Ranking.BeginAnimation(OpacityProperty, new DoubleAnimation(campeoes ? 0 : 1, duracao));
        Campeoes.BeginAnimation(OpacityProperty, new DoubleAnimation(campeoes ? 1 : 0, duracao));
    }

    /// <summary>Nome do monitor em uso, para o Balcão mostrar; <c>null</c> na prévia.</summary>
    internal string? NomeDoMonitor => _monitor?.Dados.Nome;
}
