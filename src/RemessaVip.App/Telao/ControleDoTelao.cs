using Microsoft.Win32;
using RemessaVip.App.Infra;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Telao;

/// <summary>Abre e fecha o Telão no monitor certo; o Balcão usa para o botão "Abrir/Fechar Telão".</summary>
public sealed class ControleDoTelao(ServicoDeRanking servico, TelaoViewModel viewModel)
{
    private TelaoWindow? _janela;
    private bool _assinado;

    /// <summary>Disparado quando o Telão abre ou fecha.</summary>
    public event Action? Mudou;

    public bool Aberto => _janela is not null;

    /// <summary>"no monitor \\.\DISPLAY2", "em janela de prévia" ou "fechado".</summary>
    public string Situacao => _janela switch
    {
        null => "fechado",
        { NomeDoMonitor: { } nome } => $"aberto no monitor {nome.Replace(@"\\.\", "")}",
        _ => "em janela de prévia (só há um monitor)",
    };

    public void Abrir()
    {
        if (_janela is not null)
        {
            return;
        }

        var monitores = Monitores.Listar();
        var escolhido = MonitorDoTelao.Escolher(monitores.Select(m => m.Dados).ToList(), servico.Configuracao.Telao.Monitor);
        var monitor = monitores.FirstOrDefault(m => m.Dados == escolhido);

        AssinarMudancaDeMonitores();
        _janela = new TelaoWindow(viewModel, monitor);
        _janela.Closed += (_, _) =>
        {
            _janela = null;
            Mudou?.Invoke();
        };
        _janela.Show();
        Mudou?.Invoke();
    }

    public void Fechar() => _janela?.Close();

    /// <summary>
    /// Monitor ligado, desligado ou com resolução trocada: o Windows empurraria a janela fixa do Telão
    /// para outro lugar (talvez em cima do Balcão). Reabre no monitor certo para isso não acontecer.
    /// </summary>
    private void AssinarMudancaDeMonitores()
    {
        if (_assinado)
        {
            return;
        }

        _assinado = true;
        SystemEvents.DisplaySettingsChanged += (_, _) =>
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(Reabrir);
    }

    /// <summary>Depois de trocar o monitor nas configurações: fecha e abre no novo, se estava aberto.</summary>
    public void Reabrir()
    {
        if (_janela is null)
        {
            return;
        }

        Fechar();
        Abrir();
    }
}
