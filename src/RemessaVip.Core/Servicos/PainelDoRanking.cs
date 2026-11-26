using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;

namespace RemessaVip.Core.Servicos;

/// <summary>
/// Foto imutável do que as duas janelas mostram (ADR-0003). O Telão e o Balcão recebem
/// a mesma instância, então mostram sempre a mesma ordem (INV-04).
/// </summary>
public sealed record PainelDoRanking(
    Competencia Competencia,
    IReadOnlyList<PosicaoNoRanking> Ranking,
    int? LinhaDeCorte,
    ResultadoFinal? CampeoesDoMesAnterior,
    int PremiosNaoEntreguesDoMesAnterior,
    ConfiguracaoApp Configuracao)
{
    /// <summary>B-02: posição de cada cliente no começo de hoje (só quem já estava no ranking).</summary>
    public IReadOnlyDictionary<Guid, int> PosicaoNoComecoDoDia { get; init; } = new Dictionary<Guid, int>();

    /// <summary>B-02: estava no ranking no começo do dia e hoje está numa posição melhor.</summary>
    public bool SubiuHoje(Guid clienteId) =>
        PosicaoNoComecoDoDia.TryGetValue(clienteId, out var antes)
        && Ranking.FirstOrDefault(p => p.Cliente.Id == clienteId) is { } agora
        && agora.Posicao < antes;

    /// <summary>"RANKING DE NOVEMBRO" (RN-03).</summary>
    public string Titulo => Competencia.Titulo;

    /// <summary>"CAMPEÕES DE OUTUBRO" (RN-26).</summary>
    public string TituloCampeoes => $"CAMPEÕES DE {Competencia.Anterior.NomeDoMes}";

    /// <summary>O que o Telão mostra (RN-24).</summary>
    public IReadOnlyList<PosicaoNoRanking> Top10 => Ranking.Take(CalculadoraDePremios.TamanhoDoTop).ToList();
}

/// <summary>Retorno de um lançamento, para a mensagem do Balcão: "✓ +200 … agora em 4º (subiu 2)".</summary>
public sealed record ResultadoDoLancamento(
    Lancamento Lancamento,
    Cliente Cliente,
    int TotalDoMes,
    int Posicao,
    int? PosicaoAnterior)
{
    /// <summary>Quantas posições subiu; <c>null</c> se não estava no ranking ou não subiu.</summary>
    public int? Subiu => PosicaoAnterior is { } antes && antes > Posicao ? antes - Posicao : null;
}
