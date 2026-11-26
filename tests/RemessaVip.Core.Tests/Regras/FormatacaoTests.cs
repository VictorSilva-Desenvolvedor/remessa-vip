using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class FormatacaoTests
{
    [Theory]
    [InlineData(5178, "5.178")]
    [InlineData(999, "999")]
    [InlineData(0, "0")]
    [InlineData(1234567, "1.234.567")]
    public void RN50_numeros_com_separador_de_milhar_pt_BR(int numero, string esperado)
    {
        Assert.Equal(esperado, Formatacao.Numero(numero));
    }

    [Theory]
    [InlineData(2026, 10, "Outubro de 2026")]
    [InlineData(2027, 3, "Março de 2027")]
    public void Mes_por_extenso_para_listas(int ano, int mes, string esperado)
    {
        Assert.Equal(esperado, Formatacao.Mes(new Competencia(ano, mes)));
    }

    [Fact]
    public void Posicao_com_ordinal()
    {
        Assert.Equal("4º", Formatacao.Posicao(4));
    }

    private static ResultadoDoLancamento Resultado(int pacotes, int total, int posicao, int? antes)
    {
        var loja = Cliente("Loja da Moda");
        return new ResultadoDoLancamento(Lancamento(loja, pacotes, Em(2026, 11, 26)), loja, total, posicao, antes);
    }

    [Fact]
    public void Mensagem_quando_sobe_de_posicao()
    {
        Assert.Equal("✓ +200 para Loja da Moda — total 3.200 — agora em 4º (subiu 2)",
            Formatacao.MensagemDeLancamento(Resultado(200, 3200, 4, 6)));
    }

    [Fact]
    public void Mensagem_quando_entra_no_ranking()
    {
        Assert.Equal("✓ +50 para Loja da Moda — total 50 — entrou em 12º",
            Formatacao.MensagemDeLancamento(Resultado(50, 50, 12, null)));
    }

    [Fact]
    public void Mensagem_quando_mantem_a_posicao()
    {
        Assert.Equal("✓ +10 para Loja da Moda — total 1.010 — segue em 1º",
            Formatacao.MensagemDeLancamento(Resultado(10, 1010, 1, 1)));
    }

    [Fact]
    public void Mensagem_de_desfeito()
    {
        var loja = Cliente("Loja da Moda");

        Assert.Equal("↶ Desfeito: +1.200 para Loja da Moda",
            Formatacao.MensagemDeDesfeito(Lancamento(loja, 1200, Em(2026, 11, 26)), loja.NomeExibicao));
    }
}

public class DistanciaTests
{
    private static IReadOnlyList<PosicaoNoRanking> Ranking(params int[] totais)
    {
        var clientes = totais.Select((_, i) => Cliente($"C{i}")).ToList();
        var lancamentos = totais.Select((t, i) => Lancamento(clientes[i], t, Em(2026, 11, 2, 8, i))).ToList();
        return CalculadoraDeRanking.Calcular(clientes, lancamentos, Novembro, ConfiguracaoPremios.Padrao);
    }

    [Fact]
    public void Primeiro_nao_tem_quem_passar()
    {
        Assert.Null(Distancia.ParaPassar(Ranking(300, 200), posicao: 1));
    }

    [Fact]
    public void Para_passar_precisa_de_um_a_mais_que_a_diferenca()
    {
        // Empatar não basta: no empate fica na frente quem chegou primeiro (RN-23).
        Assert.Equal(101, Distancia.ParaPassar(Ranking(300, 200), posicao: 2));
    }

    [Fact]
    public void Empatado_atras_precisa_de_um()
    {
        Assert.Equal(1, Distancia.ParaPassar(Ranking(200, 200), posicao: 2));
    }
}
