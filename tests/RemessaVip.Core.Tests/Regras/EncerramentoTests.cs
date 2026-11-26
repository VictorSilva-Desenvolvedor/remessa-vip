using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class EncerramentoTests
{
    private static (MesDeLancamentos Mes, List<Cliente> Clientes) MesCom(int clientes)
    {
        var lista = Enumerable.Range(1, clientes).Select(i => Cliente($"C{i:00}")).ToList();
        var lancamentos = lista.Select((c, i) => Lancamento(c, 100 * (i + 1) + 50, Em(2026, 11, 2))).ToList();
        return (MesDeLancamentos.Vazio(Novembro) with { Lancamentos = lancamentos }, lista);
    }

    private static readonly DateTimeOffset Virada = Em(2026, 12, 1, 0, 0, 30);

    [Fact]
    public void RN33_congela_o_top10_com_a_configuracao_do_momento()
    {
        var (mes, clientes) = MesCom(12);
        var config = ConfiguracaoPremios.Padrao with { EnvelopesPorPosicao = [10, 5, 1] };

        var encerrado = Encerramento.Encerrar(mes, clientes, config, Virada);

        Assert.True(encerrado.Encerrada);
        var resultado = Assert.IsType<ResultadoFinal>(encerrado.ResultadoFinal);
        Assert.Equal(Virada, resultado.EncerradoEm);
        Assert.Equal(10, resultado.Premiados.Count);
        Assert.Equal(("C12", 1250, 1200, 10), (resultado.Premiados[0].NomeExibicao, resultado.Premiados[0].Pacotes,
            resultado.Premiados[0].Etiquetas, resultado.Premiados[0].Envelopes));
        Assert.Equal(config.Etiquetas, resultado.RegraEtiquetas);
        Assert.Equal(mes.Lancamentos, encerrado.Lancamentos);
    }

    [Fact]
    public void RN33_encerrar_de_novo_nao_muda_nada()
    {
        var (mes, clientes) = MesCom(3);
        var encerrado = Encerramento.Encerrar(mes, clientes, ConfiguracaoPremios.Padrao, Virada);

        var deNovo = Encerramento.Encerrar(encerrado, clientes, ConfiguracaoPremios.Padrao with { EnvelopesPorPosicao = [1, 1, 1] }, Virada.AddDays(3));

        Assert.Same(encerrado, deNovo);
    }

    [Fact]
    public void RN34_marcar_e_desmarcar_entrega()
    {
        var (mes, clientes) = MesCom(3);
        var encerrado = Encerramento.Encerrar(mes, clientes, ConfiguracaoPremios.Padrao, Virada);
        var primeiro = encerrado.ResultadoFinal!.Premiados[0].ClienteId;
        var entregaEm = Em(2026, 12, 2, 10, 0);

        var marcado = Encerramento.MarcarEntrega(encerrado, primeiro, entregaEm);
        Assert.Equal(entregaEm, marcado.ResultadoFinal!.Premiados[0].EntregueEm);
        Assert.Equal(2, marcado.ResultadoFinal.FaltamEntregar);

        var desmarcado = Encerramento.MarcarEntrega(marcado, primeiro, null);
        Assert.Null(desmarcado.ResultadoFinal!.Premiados[0].EntregueEm);
        Assert.Equal(3, desmarcado.ResultadoFinal.FaltamEntregar);
    }

    [Fact]
    public void RN34_quem_nao_tem_premio_nao_conta_em_faltam_entregar()
    {
        var semPremio = Cliente("Pequeno");
        var mes = MesDeLancamentos.Vazio(Novembro) with
        {
            Lancamentos = Enumerable.Range(1, 4).Select(_ => Lancamento(semPremio, 20, Em(2026, 11, 3))).ToList(),
        };

        var resultado = Encerramento.Encerrar(mes, [semPremio], ConfiguracaoPremios.Padrao with { EnvelopesPorPosicao = [0, 0, 0] }, Virada).ResultadoFinal!;

        Assert.False(resultado.Premiados[0].TemPremio);
        Assert.Equal(0, resultado.FaltamEntregar);
    }

    [Fact]
    public void INV03_so_mes_encerrado_aceita_marcar_entrega()
    {
        var (mes, _) = MesCom(3);

        var erro = Assert.Throws<OperacaoInvalidaException>(() => Encerramento.MarcarEntrega(mes, Guid.NewGuid(), Virada));
        Assert.Equal("O mês ainda está aberto.", erro.Message);
    }

    [Fact]
    public void RN34_cliente_fora_do_resultado_e_recusado()
    {
        var (mes, clientes) = MesCom(3);
        var encerrado = Encerramento.Encerrar(mes, clientes, ConfiguracaoPremios.Padrao, Virada);

        Assert.Throws<OperacaoInvalidaException>(() => Encerramento.MarcarEntrega(encerrado, Guid.NewGuid(), Virada));
    }
}
