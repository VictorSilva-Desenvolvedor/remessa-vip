using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;

namespace RemessaVip.Core.Tests.Regras;

public class CalculadoraDePremiosTests
{
    private static readonly ConfiguracaoPremios Padrao = ConfiguracaoPremios.Padrao;

    [Theory]
    [InlineData(2360, 2300)]
    [InlineData(248, 200)]
    [InlineData(100, 100)]
    [InlineData(99, 0)]
    [InlineData(5178, 5100)]
    public void RN30_modo_centena_arredonda_para_baixo(int pacotes, int etiquetas)
    {
        Assert.Equal(etiquetas, CalculadoraDePremios.Etiquetas(pacotes, posicao: 4, Padrao));
    }

    [Theory]
    [InlineData(2360)]
    [InlineData(248)]
    [InlineData(99)]
    public void RN30_modo_exato_e_igual_aos_pacotes(int pacotes)
    {
        var config = Padrao with { Etiquetas = new RegraEtiquetas(ModoEtiquetas.Exato, ModoEtiquetas.Exato) };

        Assert.Equal(pacotes, CalculadoraDePremios.Etiquetas(pacotes, posicao: 1, config));
    }

    [Fact]
    public void RN30_top3_e_demais_tem_modos_independentes()
    {
        var config = Padrao with { Etiquetas = new RegraEtiquetas(Top3: ModoEtiquetas.Exato, Demais: ModoEtiquetas.Centena) };

        Assert.Equal(248, CalculadoraDePremios.Etiquetas(248, posicao: 3, config));
        Assert.Equal(200, CalculadoraDePremios.Etiquetas(248, posicao: 4, config));
    }

    [Fact]
    public void RN30_padrao_e_centena_nas_duas_faixas()
    {
        Assert.Equal(new RegraEtiquetas(ModoEtiquetas.Centena, ModoEtiquetas.Centena), Padrao.Etiquetas);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(25)]
    public void RN30_fora_do_top10_nao_ganha_etiquetas(int posicao)
    {
        Assert.Equal(0, CalculadoraDePremios.Etiquetas(5000, posicao, Padrao));
    }

    [Theory]
    [InlineData(1, 1000)]
    [InlineData(2, 700)]
    [InlineData(3, 500)]
    [InlineData(4, 0)]
    [InlineData(10, 0)]
    public void RN31_envelopes_padrao_por_posicao(int posicao, int envelopes)
    {
        Assert.Equal(envelopes, CalculadoraDePremios.Envelopes(posicao, Padrao));
    }

    [Fact]
    public void RN31_envelopes_seguem_a_configuracao()
    {
        var config = Padrao with { EnvelopesPorPosicao = [1200, 800, 400] };

        Assert.Equal(1200, CalculadoraDePremios.Envelopes(1, config));
        Assert.Equal(400, CalculadoraDePremios.Envelopes(3, config));
    }
}
