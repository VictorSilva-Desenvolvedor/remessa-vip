using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

public sealed record OpcaoDeMes(Competencia Competencia, string Texto);

public sealed record LinhaDePremiado(
    Guid ClienteId,
    string Posicao,
    string Nome,
    string Pacotes,
    string Etiquetas,
    string Sacos,
    bool TemPremio,
    bool Entregue,
    string Situacao)
{
    public string TextoDoBotao => Entregue ? "Desmarcar" : "Marcar entregue";
}

/// <summary>Aba "Meses anteriores": resultado congelado (RN-33), entrega dos prêmios (RN-34) e CSV.</summary>
public sealed partial class MesesAnterioresViewModel : ObservableObject
{
    private readonly ServicoDeRanking _servico;
    private readonly BalcaoViewModel _balcao;

    [ObservableProperty]
    private OpcaoDeMes? _mes;

    [ObservableProperty]
    private string _resumo = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagem))]
    private string? _mensagem;

    [ObservableProperty]
    private bool _mensagemDeErro;

    [ObservableProperty]
    private string? _ultimoArquivo;

    public MesesAnterioresViewModel(ServicoDeRanking servico, BalcaoViewModel balcao)
    {
        _servico = servico;
        _balcao = balcao;
        Atualizar();
    }

    public ObservableCollection<OpcaoDeMes> Meses { get; } = [];
    public ObservableCollection<LinhaDePremiado> Premiados { get; } = [];

    public bool TemMeses => Meses.Count > 0;
    public bool TemMensagem => Mensagem is not null;

    partial void OnMesChanged(OpcaoDeMes? value)
    {
        Mensagem = null;
        Mostrar();
    }

    /// <summary>Relê a lista de meses (na virada aparece um novo) mantendo o escolhido.</summary>
    public void Atualizar()
    {
        var escolhido = Mes?.Competencia;
        Meses.Clear();
        foreach (var competencia in _servico.MesesEncerrados())
        {
            Meses.Add(new OpcaoDeMes(competencia, Formatacao.Mes(competencia)));
        }

        OnPropertyChanged(nameof(TemMeses));
        Mes = Meses.FirstOrDefault(m => m.Competencia == escolhido) ?? Meses.FirstOrDefault();
        Mostrar();
    }

    [RelayCommand]
    private void AlternarEntrega(LinhaDePremiado linha)
    {
        if (Mes is not { } mes)
        {
            return;
        }

        if (_balcao.Executar(() => _servico.MarcarEntrega(mes.Competencia, linha.ClienteId, !linha.Entregue), Erro))
        {
            Mostrar();
            Ok(linha.Entregue ? $"{linha.Nome}: entrega desmarcada." : $"{linha.Nome}: prêmio marcado como entregue.");
        }
    }

    [RelayCommand]
    private void Exportar()
    {
        if (Mes is not { } mes)
        {
            return;
        }

        string? caminho = null;
        if (_balcao.Executar(() => caminho = _servico.ExportarCsv(mes.Competencia), Erro) && caminho is not null)
        {
            UltimoArquivo = caminho;
            Ok($"Planilha salva: {Path.GetFileName(caminho)} (pasta \"exportacoes\"). Abre no Excel.");
        }
    }

    [RelayCommand]
    private void AbrirPlanilha()
    {
        if (UltimoArquivo is { } arquivo && File.Exists(arquivo))
        {
            Process.Start(new ProcessStartInfo(arquivo) { UseShellExecute = true });
        }
    }

    private void Mostrar()
    {
        Premiados.Clear();
        if (Mes is not { } mes)
        {
            Resumo = "Ainda não há mês encerrado. O primeiro aparece aqui no dia 1º do mês que vem.";
            return;
        }

        var resultado = _servico.ResultadoDe(mes.Competencia).ResultadoFinal;
        if (resultado is null)
        {
            Resumo = "Este mês não tem resultado guardado.";
            return;
        }

        foreach (var p in resultado.Premiados)
        {
            var situacao = !p.TemPremio ? "sem prêmio"
                : p.EntregueEm is { } quando ? $"entregue em {quando:dd/MM}"
                : "a entregar";
            Premiados.Add(new LinhaDePremiado(
                p.ClienteId,
                Formatacao.Posicao(p.Posicao),
                p.NomeExibicao,
                Formatacao.Numero(p.Pacotes),
                p.Etiquetas > 0 ? Formatacao.Numero(p.Etiquetas) : "—",
                p.Sacos > 0 ? Formatacao.Numero(p.Sacos) : "—",
                p.TemPremio,
                p.EntregueEm is not null,
                situacao));
        }

        var comPremio = resultado.Premiados.Count(p => p.TemPremio);
        Resumo = comPremio == 0
            ? "Ninguém ganhou prêmio neste mês."
            : resultado.FaltamEntregar == 0
                ? $"Todos os {comPremio} prêmios foram entregues."
                : $"Faltam entregar: {resultado.FaltamEntregar} de {comPremio}.";
    }

    private void Ok(string texto)
    {
        MensagemDeErro = false;
        Mensagem = texto;
    }

    private void Erro(string texto)
    {
        MensagemDeErro = true;
        Mensagem = texto;
    }
}
