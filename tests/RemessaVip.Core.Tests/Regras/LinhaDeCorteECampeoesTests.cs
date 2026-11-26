using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class LinhaDeCorteECampeoesTests
{
    private static IReadOnlyList<PosicaoNoRanking> RankingCom(int quantidade)
    {
        var clientes = Enumerable.Range(1, quantidade).Select(i => Cliente($"C{i}")).ToList();
        var lancamentos = clientes.Select((c, i) => Lancamento(c, 1000 + i * 10, Em(2026, 11, 2))).ToList();
        return CalculadoraDeRanking.Calcular(clientes, lancamentos, Novembro, ConfiguracaoPremios.Padrao);
    }

    [Fact]
    public void RN25_com_menos_de_10_nao_ha_linha_de_corte()
    {
        Assert.Null(LinhaDeCorte.Calcular(RankingCom(9)));
    }

    [Fact]
    public void RN25_linha_de_corte_e_o_total_do_10_colocado()
    {
        var ranking = RankingCom(14);

        Assert.Equal(ranking[9].TotalPacotes, LinhaDeCorte.Calcular(ranking));
    }

    private static ResultadoFinal ResultadoCom(int premiados) => new(
        Em(2026, 11, 1, 0, 0, 5),
        ConfiguracaoPremios.Padrao.Etiquetas,
        Enumerable.Range(1, premiados)
            .Select(i => new Premiado(i, Guid.NewGuid(), $"C{i}", 100, 100, 0, null))
            .ToList());

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void RN26_mostra_campeoes_nos_primeiros_dias(int dia, bool mostra)
    {
        Assert.Equal(mostra, CampeoesDoMesAnterior.DeveMostrar(Em(2026, 12, dia), dias: 3, ResultadoCom(3)));
    }

    [Fact]
    public void RN26_zero_dias_desliga()
    {
        Assert.False(CampeoesDoMesAnterior.DeveMostrar(Em(2026, 12, 1), dias: 0, ResultadoCom(3)));
    }

    [Fact]
    public void RN26_sem_resultado_anterior_nao_mostra()
    {
        Assert.False(CampeoesDoMesAnterior.DeveMostrar(Em(2026, 12, 1), dias: 3, anterior: null));
        Assert.False(CampeoesDoMesAnterior.DeveMostrar(Em(2026, 12, 1), dias: 3, ResultadoCom(0)));
    }
}
