using Microsoft.Extensions.Time.Testing;
using RemessaVip.Core.Dominio;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Dominio;

public class CompetenciaTests
{
    [Fact]
    public void RN01_identificador_e_AAAA_MM()
    {
        Assert.Equal("2026-11", new Competencia(2026, 11).ToString());
        Assert.Equal("2027-01", new Competencia(2027, 1).ToString());
    }

    [Fact]
    public void RN01_identificador_volta_do_texto()
    {
        Assert.Equal(new Competencia(2026, 11), Competencia.Parse("2026-11"));
    }

    [Theory]
    [InlineData("2026-13")]
    [InlineData("2026-1")]
    [InlineData("novembro")]
    public void RN01_identificador_invalido_e_recusado(string texto)
    {
        Assert.False(Competencia.TryParse(texto, out _));
    }

    [Fact]
    public void RN01_mes_vai_do_primeiro_ao_ultimo_segundo()
    {
        var novembro = new Competencia(2026, 11);

        Assert.True(novembro.Contem(Em(2026, 11, 1, 0, 0, 0)));
        Assert.True(novembro.Contem(Em(2026, 11, 30, 23, 59, 59)));
        Assert.False(novembro.Contem(Em(2026, 12, 1, 0, 0, 0)));
        Assert.False(novembro.Contem(Em(2026, 10, 31, 23, 59, 59)));
    }

    [Fact]
    public void RN01_competencia_atual_usa_o_fuso_local_da_loja()
    {
        // 02:30 UTC de 1º/12 ainda é 23:30 de 30/11 em Brasília.
        var relogio = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 2, 30, 0, TimeSpan.Zero));
        relogio.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("BRT", Fuso, "BRT", "BRT"));

        Assert.Equal(new Competencia(2026, 11), Competencia.Atual(relogio));
    }

    [Fact]
    public void RN01_anterior_e_proxima_atravessam_o_ano()
    {
        Assert.Equal(new Competencia(2025, 12), new Competencia(2026, 1).Anterior);
        Assert.Equal(new Competencia(2027, 1), new Competencia(2026, 12).Proxima);
    }

    [Fact]
    public void RN01_competencias_se_ordenam_no_tempo()
    {
        Assert.True(new Competencia(2026, 10) < new Competencia(2026, 11));
        Assert.True(new Competencia(2026, 12) < new Competencia(2027, 1));
    }

    [Theory]
    [InlineData(1, "JANEIRO")]
    [InlineData(3, "MARÇO")]
    [InlineData(11, "NOVEMBRO")]
    [InlineData(12, "DEZEMBRO")]
    public void RN03_nome_do_mes_em_maiusculas_pt_BR(int mes, string esperado)
    {
        Assert.Equal(esperado, new Competencia(2026, mes).NomeDoMes);
    }

    [Fact]
    public void RN03_titulo_do_telao()
    {
        Assert.Equal("RANKING DE NOVEMBRO", Novembro.Titulo);
    }
}
