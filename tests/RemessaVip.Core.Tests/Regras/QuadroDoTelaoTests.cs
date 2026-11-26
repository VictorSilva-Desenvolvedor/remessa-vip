using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class QuadroDoTelaoTests
{
    private static PainelDoRanking Painel(int[] totais, int? linhaDeCorte = null, ResultadoFinal? campeoes = null)
    {
        var clientes = totais.Select((_, i) => Cliente($"Loja {i + 1:00}")).ToList();
        var lancamentos = totais.Select((t, i) => Lancamento(clientes[i], t, Em(2026, 11, 2, 8, i))).ToList();
        var ranking = CalculadoraDeRanking.Calcular(clientes, lancamentos, Novembro, ConfiguracaoPremios.Padrao);
        return new PainelDoRanking(Novembro, ranking, linhaDeCorte, campeoes, 0, ConfiguracaoApp.Padrao);
    }

    [Fact]
    public void RN03_titulo_em_duas_linhas_e_subtitulo()
    {
        var quadro = QuadroDoTelao.Montar(Painel([]));

        Assert.Equal(("RANKING DE", "NOVEMBRO", "DESTAQUES DO MÊS"), (quadro.Titulo, quadro.Mes, quadro.Subtitulo));
    }

    [Fact]
    public void RN24_sempre_3_no_podio_e_12_na_lista_mesmo_com_vagas()
    {
        var quadro = QuadroDoTelao.Montar(Painel([500, 400, 300, 200, 100]));

        Assert.Equal(3, quadro.Podio.Count);
        Assert.Equal(12, quadro.Lista.Count);
        Assert.Equal(Enumerable.Range(4, 12).Select(n => $"{n}º"), quadro.Lista.Select(l => l.Posicao));
        Assert.Equal([false, false], quadro.Lista.Take(2).Select(l => l.Vaga));
        Assert.All(quadro.Lista.Skip(2), l => Assert.True(l.Vaga));
    }

    [Fact]
    public void RN24_mostra_so_o_top15()
    {
        var quadro = QuadroDoTelao.Montar(Painel(Enumerable.Range(1, 18).Select(i => 2000 - i * 10).ToArray()));

        Assert.Equal("Loja 15", quadro.Lista[^1].Nome);
    }

    [Fact]
    public void RN24_do_11o_ao_15o_aparece_sem_premio()
    {
        var quadro = QuadroDoTelao.Montar(Painel(Enumerable.Range(1, 15).Select(i => 2000 - i * 10).ToArray()));
        var decimo = quadro.Lista.Single(l => l.Numero == 10);
        var depois = quadro.Lista.Where(l => l.Numero > 10).ToList();

        Assert.Equal((true, "1.900"), (decimo.Premiada, decimo.Etiquetas));
        Assert.Equal(5, depois.Count);
        Assert.All(depois, l => Assert.Equal((false, null, null), (l.Premiada, l.Etiquetas, l.Envelopes)));
        Assert.All(depois, l => Assert.NotNull(l.Pacotes));
    }

    [Fact]
    public void RN50_numeros_formatados_e_premio_do_podio()
    {
        var quadro = QuadroDoTelao.Montar(Painel([2360, 248, 90]));

        Assert.Equal(("Loja 01", "2.360", "2.300", "1.000"),
            (quadro.Podio[0].Nome, quadro.Podio[0].Pacotes, quadro.Podio[0].Etiquetas, quadro.Podio[0].Envelopes));
        Assert.Equal("200", quadro.Podio[1].Etiquetas);
    }

    [Fact]
    public void RN30_sem_etiquetas_nao_mostra_zero()
    {
        var quadro = QuadroDoTelao.Montar(Painel([2360, 248, 90]));

        Assert.Null(quadro.Podio[2].Etiquetas);
        Assert.Equal("500", quadro.Podio[2].Envelopes);
    }

    [Fact]
    public void RN31_quarto_lugar_nao_tem_envelopes()
    {
        var quadro = QuadroDoTelao.Montar(Painel([900, 800, 700, 600]));

        Assert.Null(quadro.Lista[0].Envelopes);
        Assert.Equal("600", quadro.Lista[0].Etiquetas);
    }

    [Fact]
    public void RN25_linha_de_corte_so_quando_o_painel_traz()
    {
        Assert.Null(QuadroDoTelao.Montar(Painel([100])).LinhaDeCorte);
        Assert.Equal("1.250", QuadroDoTelao.Montar(Painel([100], linhaDeCorte: 1250)).LinhaDeCorte);
    }

    [Fact]
    public void B02_seta_so_para_quem_subiu_desde_o_comeco_do_dia()
    {
        var painel = Painel([500, 400, 300]);
        var ids = painel.Ranking.Select(p => p.Cliente.Id).ToArray();
        var (primeiro, segundo) = (ids[0], ids[1]);
        painel = painel with
        {
            PosicaoNoComecoDoDia = new Dictionary<Guid, int> { [primeiro] = 2, [segundo] = 1 },
        };

        var quadro = QuadroDoTelao.Montar(painel);

        Assert.Equal([true, false, false], quadro.Podio.Select(l => l.SubiuHoje));
        Assert.False(quadro.Lista[0].SubiuHoje);
    }

    [Fact]
    public void RN52_rodape_vem_da_configuracao()
    {
        Assert.Equal(ConfiguracaoApp.FraseRodapePadrao, QuadroDoTelao.Montar(Painel([])).Rodape);
    }

    [Fact]
    public void RN26_campeoes_do_mes_anterior_com_nome_congelado()
    {
        var resultado = new ResultadoFinal(
            Em(2026, 11, 1, 0, 0, 5),
            ConfiguracaoPremios.Padrao.Etiquetas,
            [
                new Premiado(1, Guid.NewGuid(), "Campeã de Outubro", 5178, 5100, 1000, null),
                new Premiado(2, Guid.NewGuid(), "Vice", 3000, 3000, 700, null),
            ]);

        var campeoes = QuadroDoTelao.Montar(Painel([10], campeoes: resultado)).Campeoes;

        Assert.NotNull(campeoes);
        Assert.Equal(("CAMPEÕES DE", "OUTUBRO"), (campeoes.Titulo, campeoes.Mes));
        Assert.Equal(("Campeã de Outubro", "5.178", "5.100", "1.000"),
            (campeoes.Podio[0].Nome, campeoes.Podio[0].Pacotes, campeoes.Podio[0].Etiquetas, campeoes.Podio[0].Envelopes));
        Assert.True(campeoes.Podio[2].Vaga);
    }

    [Fact]
    public void RN26_sem_campeoes_nao_ha_tela_de_campeoes()
    {
        Assert.Null(QuadroDoTelao.Montar(Painel([10])).Campeoes);
    }
}

public class MonitorDoTelaoTests
{
    private static readonly MonitorDisponivel Principal = new(@"\\.\DISPLAY1", Principal: true, 1920, 1080);
    private static readonly MonitorDisponivel Vertical = new(@"\\.\DISPLAY2", Principal: false, 1080, 1920);
    private static readonly MonitorDisponivel Horizontal = new(@"\\.\DISPLAY3", Principal: false, 1920, 1080);

    [Fact]
    public void Usa_o_monitor_configurado_quando_ele_existe()
    {
        Assert.Equal(Horizontal, MonitorDoTelao.Escolher([Principal, Vertical, Horizontal], @"\\.\DISPLAY3"));
    }

    [Fact]
    public void Sem_configuracao_prefere_o_vertical_que_nao_e_o_principal()
    {
        Assert.Equal(Vertical, MonitorDoTelao.Escolher([Principal, Horizontal, Vertical], configurado: null));
    }

    [Fact]
    public void Configurado_que_sumiu_cai_na_escolha_automatica()
    {
        Assert.Equal(Horizontal, MonitorDoTelao.Escolher([Principal, Horizontal], @"\\.\DISPLAY9"));
    }

    [Fact]
    public void So_com_o_monitor_principal_nao_ha_onde_por_o_telao()
    {
        Assert.Null(MonitorDoTelao.Escolher([Principal], configurado: null));
    }
}
