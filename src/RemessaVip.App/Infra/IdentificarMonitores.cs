using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace RemessaVip.App.Infra;

/// <summary>
/// Mostra por 3 s um número grande no meio de cada monitor, igual ao "Identificar" do Windows,
/// para o dono saber qual é o "Monitor 2" da lista de configurações.
/// </summary>
internal static class IdentificarMonitores
{
    private const int Lado = 260;

    public static void Mostrar(IReadOnlyList<Monitores.Monitor> monitores)
    {
        var janelas = monitores.Select((monitor, i) => Criar(monitor, i + 1)).ToList();
        foreach (var janela in janelas)
        {
            janela.Show();
        }

        var fechar = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        fechar.Tick += (_, _) =>
        {
            fechar.Stop();
            janelas.ForEach(j => j.Close());
        };
        fechar.Start();
    }

    private static Window Criar(Monitores.Monitor monitor, int numero)
    {
        var janela = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            Background = Brushes.Black,
            Content = new TextBlock
            {
                Text = numero.ToString(),
                FontSize = 180,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };

        janela.SourceInitialized += (_, _) =>
        {
            var x = monitor.X + ((monitor.Dados.Largura - Lado) / 2);
            var y = monitor.Y + ((monitor.Dados.Altura - Lado) / 2);
            Monitores.OcuparRetangulo(new WindowInteropHelper(janela).Handle, x, y, Lado, Lado);
        };
        return janela;
    }
}
