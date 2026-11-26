using Microsoft.Extensions.Time.Testing;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Servicos;
using RemessaVip.Core.Tests.Apoio;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Servicos;

public sealed class ServicoDeRankingTests : IDisposable
{
    private readonly PastaTemporaria _pasta = new();
    private readonly FakeTimeProvider _relogio = new();
    private readonly RepositorioJson _disco;
    private readonly RepositorioQueFalha _repositorio;
    private readonly List<PainelDoRanking> _publicados = [];

    public ServicoDeRankingTests()
    {
        _relogio.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("BRT", Fuso, "BRT", "BRT"));
        _relogio.SetUtcNow(Em(2026, 11, 26, 15, 0).ToUniversalTime());
        _disco = new RepositorioJson(_pasta.Caminho, _relogio);
        _repositorio = new RepositorioQueFalha(_disco);
    }

    public void Dispose() => _pasta.Dispose();

    private ServicoDeRanking Iniciar()
    {
        var servico = new ServicoDeRanking(_repositorio, _relogio);
        servico.RankingAtualizado += _publicados.Add;
        servico.Iniciar();
        return servico;
    }

    [Fact]
    public void Iniciar_publica_o_painel_do_mes_atual()
    {
        var servico = Iniciar();

        Assert.Equal(Novembro, servico.Painel.Competencia);
        Assert.Equal("RANKING DE NOVEMBRO", servico.Painel.Titulo);
        Assert.Empty(servico.Painel.Ranking);
        Assert.Single(_publicados);
    }

    [Fact]
    public void Lancar_atualiza_o_ranking_publica_e_grava()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja da Moda");

        var resultado = servico.Lancar(loja.Id, 200);

        Assert.Equal((200, 1, (int?)null), (resultado.TotalDoMes, resultado.Posicao, resultado.PosicaoAnterior));
        Assert.Equal(200, Assert.Single(_publicados[^1].Ranking).TotalPacotes);
        Assert.Equal(Em(2026, 11, 26, 15, 0), resultado.Lancamento.DataHora);
        Assert.Single(_disco.CarregarMes(Novembro).Lancamentos);
    }

    [Fact]
    public void Lancar_informa_quantas_posicoes_subiu()
    {
        var servico = Iniciar();
        var a = servico.CadastrarCliente("A");
        var b = servico.CadastrarCliente("B");
        var c = servico.CadastrarCliente("C");
        servico.Lancar(a.Id, 300);
        servico.Lancar(b.Id, 200);
        servico.Lancar(c.Id, 100);

        var resultado = servico.Lancar(c.Id, 250);

        Assert.Equal((350, 1, (int?)3, (int?)2), (resultado.TotalDoMes, resultado.Posicao, resultado.PosicaoAnterior, resultado.Subiu));
    }

    [Fact]
    public void RN10_pacotes_invalidos_sao_recusados_sem_gravar()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");

        var erro = Assert.Throws<OperacaoInvalidaException>(() => servico.Lancar(loja.Id, 0));

        Assert.Equal("Digite um número de 1 a 9.999.", erro.Message);
        Assert.Empty(_disco.CarregarMes(Novembro).Lancamentos);
    }

    [Fact]
    public void RN11_lancar_em_dia_anterior_do_mes()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");

        var resultado = servico.Lancar(loja.Id, 50, Em(2026, 11, 20, 9, 0));

        Assert.Equal(Em(2026, 11, 20, 9, 0), resultado.Lancamento.DataHora);
    }

    [Fact]
    public void RN11_lancar_em_mes_encerrado_e_recusado()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");

        Assert.Throws<OperacaoInvalidaException>(() => servico.Lancar(loja.Id, 50, Em(2026, 10, 31, 9, 0)));
    }

    [Fact]
    public void RN21_cliente_inativo_nao_recebe_lancamento()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Inativar(loja.Id);

        var erro = Assert.Throws<OperacaoInvalidaException>(() => servico.Lancar(loja.Id, 10));
        Assert.Equal("Esse cliente está inativo.", erro.Message);
    }

    [Fact]
    public void RN12_INV02_cancelar_tira_da_soma_mas_fica_no_arquivo()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        var errado = servico.Lancar(loja.Id, 2000).Lancamento;
        servico.Lancar(loja.Id, 200);

        var cancelado = servico.Cancelar(errado.Id);

        Assert.True(cancelado.Cancelado);
        Assert.Equal(Em(2026, 11, 26, 15, 0), cancelado.CanceladoEm);
        Assert.Equal(200, Assert.Single(servico.Painel.Ranking).TotalPacotes);
        Assert.Equal(2, _disco.CarregarMes(Novembro).Lancamentos.Count);
    }

    [Fact]
    public void RN13_desfazer_cancela_o_ultimo_lancamento_da_sessao()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 100);
        var ultimo = servico.Lancar(loja.Id, 999).Lancamento;

        var desfeito = servico.DesfazerUltimo();

        Assert.Equal(ultimo.Id, desfeito?.Id);
        Assert.Equal(100, servico.Painel.Ranking[0].TotalPacotes);
    }

    [Fact]
    public void RN13_desfazer_pula_o_que_ja_foi_cancelado_e_para_quando_acaba()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        var primeiro = servico.Lancar(loja.Id, 100).Lancamento;
        var segundo = servico.Lancar(loja.Id, 200).Lancamento;
        servico.Cancelar(segundo.Id);

        Assert.Equal(primeiro.Id, servico.DesfazerUltimo()?.Id);
        Assert.Null(servico.DesfazerUltimo());
    }

    [Fact]
    public void RN13_desfazer_nao_alcanca_lancamentos_de_outra_sessao()
    {
        var loja = Iniciar().CadastrarCliente("Loja");
        var primeiraSessao = new ServicoDeRanking(_repositorio, _relogio);
        primeiraSessao.Iniciar();
        primeiraSessao.Lancar(loja.Id, 100);

        var novaSessao = new ServicoDeRanking(_repositorio, _relogio);
        novaSessao.Iniciar();

        Assert.Null(novaSessao.DesfazerUltimo());
    }

    [Fact]
    public void INV06_falha_ao_gravar_nao_muda_o_ranking_nem_publica()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 100);
        var publicacoes = _publicados.Count;
        _repositorio.Falhar = true;

        Assert.Throws<FalhaAoGravarException>(() => servico.Lancar(loja.Id, 500));

        Assert.Equal(100, servico.Painel.Ranking[0].TotalPacotes);
        Assert.Equal(publicacoes, _publicados.Count);

        // O lançamento que falhou não pode "reaparecer" na próxima operação.
        _repositorio.Falhar = false;
        servico.Lancar(loja.Id, 1);
        Assert.Equal(101, servico.Painel.Ranking[0].TotalPacotes);
        Assert.Equal(2, _disco.CarregarMes(Novembro).Lancamentos.Count);
        Assert.Equal(1, servico.DesfazerUltimo()?.Pacotes);
        Assert.Equal(100, servico.DesfazerUltimo()?.Pacotes);
    }

    [Fact]
    public void INV06_falha_ao_gravar_cliente_nao_cadastra()
    {
        var servico = Iniciar();
        _repositorio.Falhar = true;

        Assert.Throws<FalhaAoGravarException>(() => servico.CadastrarCliente("Loja"));

        Assert.Empty(servico.Clientes);
    }

    [Fact]
    public void RN41_RN42_cadastro_na_hora_recusa_nome_repetido()
    {
        var servico = Iniciar();
        servico.CadastrarCliente("Loja da Moda");

        var erro = Assert.Throws<OperacaoInvalidaException>(() => servico.CadastrarCliente("loja da moda "));

        Assert.Equal("Já existe um cliente com esse nome.", erro.Message);
        Assert.Single(_disco.CarregarClientes());
    }

    [Fact]
    public void UX02_cadastrar_e_lancar_cria_o_cliente_junto_com_o_lancamento()
    {
        var servico = Iniciar();

        var resultado = servico.CadastrarELancar("  Loja Nova ", 120);

        Assert.Equal(("Loja Nova", 120), (resultado.Cliente.NomeExibicao, resultado.TotalDoMes));
        Assert.Single(_disco.CarregarClientes());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public void UX02_pacotes_invalidos_nao_deixam_cliente_fantasma(int pacotes)
    {
        var servico = Iniciar();

        Assert.Throws<OperacaoInvalidaException>(() => servico.CadastrarELancar("Loja Nova", pacotes));

        Assert.Empty(servico.Clientes);
        Assert.Empty(_disco.CarregarClientes());
    }

    [Fact]
    public void UX02_nome_repetido_e_recusado_antes_de_lancar()
    {
        var servico = Iniciar();
        servico.CadastrarCliente("Loja");

        Assert.Throws<OperacaoInvalidaException>(() => servico.CadastrarELancar("loja", 10));
        Assert.Empty(_disco.CarregarMes(Novembro).Lancamentos);
    }

    [Fact]
    public void B02_painel_guarda_a_posicao_do_comeco_do_dia()
    {
        var servico = Iniciar();
        var a = servico.CadastrarCliente("A");
        var b = servico.CadastrarCliente("B");
        servico.Lancar(a.Id, 300, Em(2026, 11, 25, 10, 0));
        servico.Lancar(b.Id, 200, Em(2026, 11, 25, 11, 0));

        servico.Lancar(b.Id, 200);

        Assert.Equal(2, servico.Painel.PosicaoNoComecoDoDia[b.Id]);
        Assert.Equal(1, servico.Painel.PosicaoNoComecoDoDia[a.Id]);
        Assert.True(servico.Painel.SubiuHoje(b.Id));
        Assert.False(servico.Painel.SubiuHoje(a.Id));
    }

    [Fact]
    public void B02_quem_entrou_hoje_nao_ganha_seta()
    {
        var servico = Iniciar();
        var nova = servico.CadastrarCliente("Nova");

        servico.Lancar(nova.Id, 50);

        Assert.False(servico.Painel.SubiuHoje(nova.Id));
    }

    [Fact]
    public void B02_seta_some_no_dia_seguinte()
    {
        var servico = Iniciar();
        var a = servico.CadastrarCliente("A");
        var b = servico.CadastrarCliente("B");
        servico.Lancar(a.Id, 300, Em(2026, 11, 25, 10, 0));
        servico.Lancar(b.Id, 200, Em(2026, 11, 25, 11, 0));
        servico.Lancar(b.Id, 200);
        Assert.True(servico.Painel.SubiuHoje(b.Id));

        _relogio.SetUtcNow(Em(2026, 11, 27, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();

        Assert.False(_publicados[^1].SubiuHoje(b.Id));
    }

    [Fact]
    public void RN40_cadastro_guarda_o_nome_sem_espacos_nas_pontas()
    {
        var cliente = Iniciar().CadastrarCliente("  Loja da Moda ");

        Assert.Equal("Loja da Moda", cliente.NomeExibicao);
        Assert.True(cliente.Ativo);
    }

    [Fact]
    public void RN43_renomear_muda_o_nome_no_ranking()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja da Mod");
        servico.Lancar(loja.Id, 10);

        servico.Renomear(loja.Id, "Loja da Moda");

        Assert.Equal("Loja da Moda", servico.Painel.Ranking[0].Cliente.NomeExibicao);
        Assert.Equal("Loja da Moda", _disco.CarregarClientes()[0].NomeExibicao);
    }

    [Fact]
    public void RN40_inativar_tira_do_ranking_e_reativar_devolve()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 10);

        servico.Inativar(loja.Id);
        Assert.Empty(_publicados[^1].Ranking);

        servico.Reativar(loja.Id);
        Assert.Single(_publicados[^1].Ranking);
    }

    [Fact]
    public void RN42_reativar_com_nome_ja_usado_por_ativo_e_recusado()
    {
        var servico = Iniciar();
        var antiga = servico.CadastrarCliente("Loja");
        servico.Inativar(antiga.Id);
        servico.CadastrarCliente("Loja");

        Assert.Throws<OperacaoInvalidaException>(() => servico.Reativar(antiga.Id));
    }

    [Fact]
    public void Buscar_acha_por_trecho_sem_acento_e_mostra_quem_esta_no_ranking_primeiro()
    {
        var servico = Iniciar();
        servico.CadastrarCliente("Ateliê Bela");
        var moda = servico.CadastrarCliente("Moda Ateliê");
        servico.CadastrarCliente("Bazar");
        servico.Lancar(moda.Id, 10);

        var achados = servico.Buscar("atelie");

        Assert.Equal(["Moda Ateliê", "Ateliê Bela"], achados.Select(c => c.NomeExibicao));
    }

    [Fact]
    public void Lancamentos_do_cliente_no_mes_do_mais_recente_para_o_mais_antigo()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        var outra = servico.CadastrarCliente("Outra");
        var antigo = servico.Lancar(loja.Id, 1, Em(2026, 11, 2, 10, 0)).Lancamento;
        servico.Lancar(outra.Id, 5);
        var recente = servico.Lancar(loja.Id, 2).Lancamento;

        Assert.Equal([recente.Id, antigo.Id], servico.LancamentosDoCliente(loja.Id).Select(l => l.Id));
    }

    [Fact]
    public void Lancamentos_do_dia_em_ordem_do_mais_recente()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 1, Em(2026, 11, 25, 10, 0));
        var primeiro = servico.Lancar(loja.Id, 2).Lancamento;
        _relogio.Advance(TimeSpan.FromMinutes(5));
        var segundo = servico.Lancar(loja.Id, 3).Lancamento;

        Assert.Equal([segundo.Id, primeiro.Id], servico.LancamentosDoDia(new DateOnly(2026, 11, 26)).Select(l => l.Id));
    }

    [Fact]
    public void RN25_linha_de_corte_respeita_o_liga_desliga()
    {
        var servico = Iniciar();
        for (var i = 1; i <= 10; i++)
        {
            servico.Lancar(servico.CadastrarCliente($"C{i}").Id, i * 10);
        }

        Assert.Equal(10, servico.Painel.LinhaDeCorte);

        servico.AtualizarConfiguracao(servico.Configuracao with { MostrarLinhaDeCorte = false });
        Assert.Null(servico.Painel.LinhaDeCorte);
    }

    [Fact]
    public void RN30_mudar_regra_de_etiquetas_vale_na_hora_para_o_mes_aberto()
    {
        var servico = Iniciar();
        servico.Lancar(servico.CadastrarCliente("Loja").Id, 248);

        servico.AtualizarConfiguracao(servico.Configuracao with
        {
            Premios = servico.Configuracao.Premios with { Etiquetas = new RegraEtiquetas(ModoEtiquetas.Exato, ModoEtiquetas.Centena) },
        });

        Assert.Equal(248, _publicados[^1].Ranking[0].Etiquetas);
        Assert.Equal(ModoEtiquetas.Exato, _disco.CarregarConfiguracao().Premios.Etiquetas.Top3);
    }

    [Fact]
    public void Configuracao_com_numero_negativo_e_recusada()
    {
        var servico = Iniciar();

        Assert.Throws<OperacaoInvalidaException>(() =>
            servico.AtualizarConfiguracao(servico.Configuracao with { DiasCampeoesMesAnterior = -1 }));
        Assert.Throws<OperacaoInvalidaException>(() =>
            servico.AtualizarConfiguracao(servico.Configuracao with
            {
                Premios = servico.Configuracao.Premios with { EnvelopesPorPosicao = [1000, -1, 500] },
            }));
    }

    [Fact]
    public void RN52_frase_longa_demais_e_recusada_sem_gravar()
    {
        var servico = Iniciar();

        var erro = Assert.Throws<OperacaoInvalidaException>(() =>
            servico.AtualizarConfiguracao(servico.Configuracao with { FraseRodape = new string('x', 61) }));

        Assert.Equal("A frase pode ter no máximo 60 letras.", erro.Message);
        Assert.Equal(ConfiguracaoApp.FraseRodapePadrao, _disco.CarregarConfiguracao().FraseRodape);
    }

    [Fact]
    public void RN33_exportar_csv_do_mes_encerrado_grava_em_exportacoes()
    {
        var servico = Iniciar();
        servico.Lancar(servico.CadastrarCliente("Loja").Id, 300);
        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();

        var caminho = servico.ExportarCsv(Novembro);

        Assert.Equal(_pasta.Arquivo("exportacoes", "resultado-2026-11.csv"), caminho);
        var bytes = File.ReadAllBytes(caminho);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        Assert.Contains("1;Loja;300;300;1000;", File.ReadAllText(caminho));
    }

    [Fact]
    public void RN02_virada_encerra_o_mes_e_comeca_zerado()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 2360);

        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        var virou = servico.VerificarVirada();

        Assert.True(virou);
        Assert.Equal("RANKING DE DEZEMBRO", _publicados[^1].Titulo);
        Assert.Empty(_publicados[^1].Ranking);
        var novembro = _disco.CarregarMes(Novembro);
        Assert.True(novembro.Encerrada);
        Assert.Equal(2300, Assert.Single(novembro.ResultadoFinal!.Premiados).Etiquetas);
        Assert.Null(servico.DesfazerUltimo());
    }

    [Fact]
    public void RN02_sem_virada_nao_publica_nada_novo()
    {
        var servico = Iniciar();
        var publicacoes = _publicados.Count;

        _relogio.Advance(TimeSpan.FromMinutes(1));

        Assert.False(servico.VerificarVirada());
        Assert.Equal(publicacoes, _publicados.Count);
    }

    [Fact]
    public void RN02_lancar_depois_da_virada_sem_o_timer_ja_cai_no_mes_novo()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 100);

        _relogio.SetUtcNow(Em(2026, 12, 1, 8, 0).ToUniversalTime());
        servico.Lancar(loja.Id, 7);

        Assert.Equal(new Competencia(2026, 12), servico.Painel.Competencia);
        Assert.Equal(7, servico.Painel.Ranking[0].TotalPacotes);
        Assert.True(_disco.CarregarMes(Novembro).Encerrada);
    }

    [Fact]
    public void RN02_PC_desligado_na_virada_encerra_ao_abrir()
    {
        var loja = Iniciar().CadastrarCliente("Loja");
        var sessao = new ServicoDeRanking(_repositorio, _relogio);
        sessao.Iniciar();
        sessao.Lancar(loja.Id, 500);

        _relogio.SetUtcNow(Em(2026, 12, 3, 9, 0).ToUniversalTime());
        var aberto = Iniciar();

        Assert.Equal(new Competencia(2026, 12), aberto.Painel.Competencia);
        Assert.True(_disco.CarregarMes(Novembro).Encerrada);
    }

    [Fact]
    public void INV08_mudar_configuracao_depois_nao_altera_mes_encerrado()
    {
        var servico = Iniciar();
        servico.Lancar(servico.CadastrarCliente("Loja").Id, 248);
        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();

        servico.AtualizarConfiguracao(servico.Configuracao with
        {
            Premios = new ConfiguracaoPremios(new RegraEtiquetas(ModoEtiquetas.Exato, ModoEtiquetas.Exato), [1, 1, 1]),
        });

        var premiado = Assert.Single(servico.ResultadoDe(Novembro).ResultadoFinal!.Premiados);
        Assert.Equal((200, 1000), (premiado.Etiquetas, premiado.Envelopes));
    }

    [Fact]
    public void RN32_premio_do_painel_e_parcial_e_o_definitivo_e_o_congelado()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        servico.Lancar(loja.Id, 248);
        Assert.Equal((200, 1000), (servico.Painel.Ranking[0].Etiquetas, servico.Painel.Ranking[0].Envelopes));

        servico.Lancar(loja.Id, 60);
        Assert.Equal(300, servico.Painel.Ranking[0].Etiquetas);

        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();

        var definitivo = Assert.Single(servico.ResultadoDe(Novembro).ResultadoFinal!.Premiados);
        Assert.Equal((308, 300, 1000), (definitivo.Pacotes, definitivo.Etiquetas, definitivo.Envelopes));
    }

    [Fact]
    public void RN26_campeoes_do_mes_anterior_aparecem_nos_primeiros_dias()
    {
        var servico = Iniciar();
        servico.Lancar(servico.CadastrarCliente("Loja").Id, 300);
        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();

        Assert.Equal("Loja", Assert.Single(servico.Painel.CampeoesDoMesAnterior!.Premiados).NomeExibicao);
        Assert.Equal("CAMPEÕES DE NOVEMBRO", servico.Painel.TituloCampeoes);

        _relogio.SetUtcNow(Em(2026, 12, 4, 0, 0, 1).ToUniversalTime());
        servico.VerificarVirada();

        Assert.Null(_publicados[^1].CampeoesDoMesAnterior);
    }

    [Fact]
    public void RN34_marcar_entrega_e_contar_pendentes()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");
        var bazar = servico.CadastrarCliente("Bazar");
        servico.Lancar(loja.Id, 300);
        servico.Lancar(bazar.Id, 200);
        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();
        Assert.Equal(2, servico.Painel.PremiosNaoEntreguesDoMesAnterior);

        _relogio.SetUtcNow(Em(2026, 12, 2, 10, 0).ToUniversalTime());
        var mes = servico.MarcarEntrega(Novembro, loja.Id, entregue: true);

        Assert.Equal(Em(2026, 12, 2, 10, 0), mes.ResultadoFinal!.Premiados[0].EntregueEm);
        Assert.Equal(1, _publicados[^1].PremiosNaoEntreguesDoMesAnterior);
        Assert.Equal(Em(2026, 12, 2, 10, 0), _disco.CarregarMes(Novembro).ResultadoFinal!.Premiados[0].EntregueEm);
    }

    [Fact]
    public void INV03_mes_aberto_nao_aceita_marcar_entrega()
    {
        var servico = Iniciar();
        var loja = servico.CadastrarCliente("Loja");

        Assert.Throws<OperacaoInvalidaException>(() => servico.MarcarEntrega(Novembro, loja.Id, entregue: true));
    }

    [Fact]
    public void Meses_encerrados_listados_do_mais_novo_para_o_mais_antigo()
    {
        var servico = Iniciar();
        servico.Lancar(servico.CadastrarCliente("Loja").Id, 1);
        _relogio.SetUtcNow(Em(2026, 12, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();
        servico.Lancar(servico.Clientes[0].Id, 1);
        _relogio.SetUtcNow(Em(2027, 1, 1, 0, 0, 30).ToUniversalTime());
        servico.VerificarVirada();

        Assert.Equal([new Competencia(2026, 12), Novembro], servico.MesesEncerrados());
    }
}
