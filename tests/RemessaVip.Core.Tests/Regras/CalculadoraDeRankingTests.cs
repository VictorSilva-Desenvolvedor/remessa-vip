using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class CalculadoraDeRankingTests
{
    private static IReadOnlyList<PosicaoNoRanking> Calcular(IEnumerable<Cliente> clientes, IEnumerable<Lancamento> lancamentos) =>
        CalculadoraDeRanking.Calcular(clientes.ToList(), lancamentos.ToList(), Novembro, ConfiguracaoPremios.Padrao);

    [Fact]
    public void RN20_total_e_a_soma_dos_lancamentos_nao_cancelados()
    {
        var loja = Cliente("Loja da Moda");
        var ranking = Calcular([loja],
        [
            Lancamento(loja, 3000, Em(2026, 11, 3)),
            Lancamento(loja, 200, Em(2026, 11, 25)),
            Lancamento(loja, 999, Em(2026, 11, 26), cancelado: true),
        ]);

        Assert.Equal(3200, Assert.Single(ranking).TotalPacotes);
    }

    [Fact]
    public void RN20_lancamento_de_outro_mes_nao_conta()
    {
        var loja = Cliente("Loja da Moda");
        var ranking = Calcular([loja],
        [
            Lancamento(loja, 100, Em(2026, 10, 31, 23, 59, 59)),
            Lancamento(loja, 200, Em(2026, 11, 1, 0, 0, 0)),
            Lancamento(loja, 400, Em(2026, 12, 1, 0, 0, 0)),
        ]);

        Assert.Equal(200, Assert.Single(ranking).TotalPacotes);
    }

    [Fact]
    public void RN21_cliente_inativo_nao_entra()
    {
        var ativo = Cliente("Ativo");
        var inativo = Cliente("Inativo", ativo: false);

        var ranking = Calcular([ativo, inativo],
            [Lancamento(ativo, 10, Em(2026, 11, 2)), Lancamento(inativo, 500, Em(2026, 11, 2))]);

        Assert.Equal("Ativo", Assert.Single(ranking).Cliente.NomeExibicao);
    }

    [Fact]
    public void RN21_total_zero_nao_entra()
    {
        var semNada = Cliente("Sem nada");
        var tudoCancelado = Cliente("Tudo cancelado");

        var ranking = Calcular([semNada, tudoCancelado],
            [Lancamento(tudoCancelado, 50, Em(2026, 11, 2), cancelado: true)]);

        Assert.Empty(ranking);
    }

    [Fact]
    public void RN21_lancamento_de_cliente_desconhecido_e_ignorado()
    {
        var fantasma = Cliente("Fantasma");

        Assert.Empty(Calcular([], [Lancamento(fantasma, 50, Em(2026, 11, 2))]));
    }

    [Fact]
    public void RN22_ordena_do_maior_para_o_menor_com_posicoes_sequenciais()
    {
        var a = Cliente("A");
        var b = Cliente("B");
        var c = Cliente("C");

        var ranking = Calcular([a, b, c],
        [
            Lancamento(a, 10, Em(2026, 11, 2)),
            Lancamento(b, 30, Em(2026, 11, 2)),
            Lancamento(c, 20, Em(2026, 11, 2)),
        ]);

        Assert.Equal(["B", "C", "A"], ranking.Select(p => p.Cliente.NomeExibicao));
        Assert.Equal([1, 2, 3], ranking.Select(p => p.Posicao));
    }

    [Fact]
    public void RN23_empate_fica_na_frente_quem_chegou_primeiro()
    {
        var bazar = Cliente("Bazar Central");
        var mundo = Cliente("Mundo Fitness");

        var ranking = Calcular([bazar, mundo],
        [
            Lancamento(bazar, 1500, Em(2026, 11, 5)),
            Lancamento(bazar, 250, Em(2026, 11, 20)),
            Lancamento(mundo, 1750, Em(2026, 11, 18)),
        ]);

        Assert.Equal(["Mundo Fitness", "Bazar Central"], ranking.Select(p => p.Cliente.NomeExibicao));
        Assert.Equal(Em(2026, 11, 18), ranking[0].AlcancouEm);
        Assert.Equal(Em(2026, 11, 20), ranking[1].AlcancouEm);
    }

    [Fact]
    public void RN23_empate_no_mesmo_instante_vai_por_ordem_alfabetica_sem_acento()
    {
        var quando = Em(2026, 11, 10);
        var eletro = Cliente("Élite Modas");
        var bela = Cliente("bela Casa");
        var ze = Cliente("Zé Variedades");

        var ranking = Calcular([ze, eletro, bela],
        [
            Lancamento(ze, 100, quando),
            Lancamento(eletro, 100, quando),
            Lancamento(bela, 100, quando),
        ]);

        Assert.Equal(["bela Casa", "Élite Modas", "Zé Variedades"], ranking.Select(p => p.Cliente.NomeExibicao));
        Assert.Equal([1, 2, 3], ranking.Select(p => p.Posicao));
    }

    [Fact]
    public void RN24_ranking_completo_inclui_do_11_em_diante()
    {
        var clientes = Enumerable.Range(1, 12).Select(i => Cliente($"Cliente {i:00}")).ToList();
        var lancamentos = clientes.Select((c, i) => Lancamento(c, 100 + i, Em(2026, 11, 2))).ToList();

        var ranking = Calcular(clientes, lancamentos);

        Assert.Equal(12, ranking.Count);
        Assert.Equal(12, ranking[^1].Posicao);
        Assert.Equal(0, ranking[10].Etiquetas);
    }

    [Fact]
    public void RN30_RN31_cada_posicao_traz_o_premio_calculado()
    {
        var a = Cliente("A");
        var b = Cliente("B");

        var ranking = Calcular([a, b], [Lancamento(a, 2360, Em(2026, 11, 2)), Lancamento(b, 248, Em(2026, 11, 2))]);

        Assert.Equal((2300, 1000), (ranking[0].Etiquetas, ranking[0].Envelopes));
        Assert.Equal((200, 700), (ranking[1].Etiquetas, ranking[1].Envelopes));
    }

    [Fact]
    public void INV04_mesma_ordem_independente_da_ordem_de_entrada()
    {
        var quando = Em(2026, 11, 10);
        var clientes = Enumerable.Range(1, 8).Select(i => Cliente(i % 2 == 0 ? "Mesmo Nome" : $"Loja {i}")).ToList();
        var lancamentos = clientes.Select(c => Lancamento(c, 100, quando)).ToList();

        var normal = Calcular(clientes, lancamentos).Select(p => p.Cliente.Id).ToList();
        var invertido = Calcular(Enumerable.Reverse(clientes), Enumerable.Reverse(lancamentos)).Select(p => p.Cliente.Id).ToList();

        Assert.Equal(normal, invertido);
    }
}
