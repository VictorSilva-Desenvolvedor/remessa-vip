using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

public sealed record LinhaDoRanking(
    string Posicao,
    string Cliente,
    string Pacotes,
    string Etiquetas,
    string Envelopes,
    string ParaPassar,
    bool NoTop10);

/// <summary>Aba "Ranking": o mesmo do Telão, completo (11º em diante também), com "quanto falta".</summary>
public sealed partial class RankingViewModel : ObservableObject
{
    [ObservableProperty]
    private string _resumo = "";

    [ObservableProperty]
    private string _linhaDeCorte = "";

    public ObservableCollection<LinhaDoRanking> Linhas { get; } = [];

    public void Atualizar(PainelDoRanking painel)
    {
        Linhas.Clear();
        foreach (var p in painel.Ranking)
        {
            var acima = p.Posicao > 1 ? painel.Ranking[p.Posicao - 2].Cliente.NomeExibicao : null;
            var falta = Distancia.ParaPassar(painel.Ranking, p.Posicao);
            Linhas.Add(new LinhaDoRanking(
                Formatacao.Posicao(p.Posicao),
                p.Cliente.NomeExibicao,
                Formatacao.Numero(p.TotalPacotes),
                p.Etiquetas > 0 ? Formatacao.Numero(p.Etiquetas) : "—",
                p.Envelopes > 0 ? Formatacao.Numero(p.Envelopes) : "—",
                falta is { } f ? $"faltam {Formatacao.Numero(f)} para passar {acima}" : "lidera o mês",
                p.Posicao <= CalculadoraDePremios.TamanhoDoTop));
        }

        var total = painel.Ranking.Sum(p => p.TotalPacotes);
        Resumo = painel.Ranking.Count == 0
            ? "Ninguém lançou pacotes neste mês ainda."
            : $"{painel.Ranking.Count} cliente(s) no ranking · {Formatacao.Numero(total)} pacotes no mês";

        var corte = RemessaVip.Core.Regras.LinhaDeCorte.Calcular(painel.Ranking);
        LinhaDeCorte = corte is { } c
            ? $"Para entrar no TOP 10: mais de {Formatacao.Numero(c)} pacotes"
                + (painel.LinhaDeCorte is null ? "  (desligado no Telão)" : "")
            : "Ainda não há 10 clientes no ranking.";
    }
}
