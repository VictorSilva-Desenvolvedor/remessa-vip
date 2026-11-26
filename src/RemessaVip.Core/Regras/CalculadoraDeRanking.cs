using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Regras;

/// <summary>Ranking completo do mês (RN-20 a RN-24), ordem determinística (INV-04).</summary>
public static class CalculadoraDeRanking
{
    public static IReadOnlyList<PosicaoNoRanking> Calcular(
        IReadOnlyCollection<Cliente> clientes,
        IReadOnlyCollection<Lancamento> lancamentos,
        Competencia competencia,
        ConfiguracaoPremios config)
    {
        var ativos = clientes.Where(c => c.Ativo).ToDictionary(c => c.Id);

        var ordenados = lancamentos
            .Where(l => !l.Cancelado && competencia.Contem(l.DataHora) && ativos.ContainsKey(l.ClienteId))
            .GroupBy(l => l.ClienteId)
            .Select(g => (Cliente: ativos[g.Key], Total: g.Sum(l => l.Pacotes), AlcancouEm: g.Max(l => l.DataHora)))
            .Where(x => x.Total > 0)
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.AlcancouEm)
            .ThenBy(x => x.Cliente.NomeExibicao, Nomes.Ordenacao)
            .ThenBy(x => x.Cliente.Id);

        return ordenados
            .Select((x, i) => new PosicaoNoRanking(
                Posicao: i + 1,
                x.Cliente,
                x.Total,
                CalculadoraDePremios.Etiquetas(x.Total, i + 1, config),
                CalculadoraDePremios.Envelopes(i + 1, config),
                x.AlcancouEm))
            .ToList();
    }
}
