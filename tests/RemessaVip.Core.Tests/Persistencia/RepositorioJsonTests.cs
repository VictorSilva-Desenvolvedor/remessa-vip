using Microsoft.Extensions.Time.Testing;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Tests.Apoio;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Persistencia;

public sealed class RepositorioJsonTests : IDisposable
{
    private readonly PastaTemporaria _pasta = new();
    private readonly FakeTimeProvider _relogio = new(Em(2026, 11, 26, 10, 0));
    private readonly RepositorioJson _repositorio;

    public RepositorioJsonTests()
    {
        _repositorio = new RepositorioJson(_pasta.Caminho, _relogio);
    }

    public void Dispose() => _pasta.Dispose();

    [Fact]
    public void Sem_arquivos_devolve_os_padroes()
    {
        Assert.Empty(_repositorio.CarregarClientes());
        Assert.Equal(MesDeLancamentos.Vazio(Novembro), _repositorio.CarregarMes(Novembro), new ComparadorDeMes());
        Assert.Equal(ConfiguracaoApp.Padrao, _repositorio.CarregarConfiguracao());
        Assert.Empty(_repositorio.CompetenciasGravadas());
    }

    [Fact]
    public void Clientes_vao_e_voltam()
    {
        var clientes = new[] { Cliente("Loja da Moda"), Cliente("Ateliê Bela", ativo: false) with { Observacao = "parou" } };

        _repositorio.SalvarClientes(clientes);

        Assert.Equal(clientes, _repositorio.CarregarClientes());
    }

    [Fact]
    public void Mes_aberto_vai_e_volta()
    {
        var loja = Cliente("Loja da Moda");
        var mes = MesDeLancamentos.Vazio(Novembro) with
        {
            Lancamentos = [Lancamento(loja, 200, Em(2026, 11, 25, 19, 47)), Lancamento(loja, 30, Em(2026, 11, 26), cancelado: true)],
        };

        _repositorio.SalvarMes(mes);

        Assert.Equal(mes, _repositorio.CarregarMes(Novembro), new ComparadorDeMes());
        Assert.Equal([Novembro], _repositorio.CompetenciasGravadas());
    }

    [Fact]
    public void RN33_resultado_congelado_vai_e_volta()
    {
        var resultado = new ResultadoFinal(
            Em(2026, 12, 1, 0, 0, 12),
            new RegraEtiquetas(ModoEtiquetas.Exato, ModoEtiquetas.Centena),
            [new Premiado(1, Guid.NewGuid(), "Loja da Moda", 5178, 5178, 1000, Em(2026, 12, 2))]);
        var mes = new MesDeLancamentos(Novembro, true, [], resultado);

        _repositorio.SalvarMes(mes);

        Assert.Equal(mes, _repositorio.CarregarMes(Novembro), new ComparadorDeMes());
    }

    [Fact]
    public void Configuracao_vai_e_volta()
    {
        var config = ConfiguracaoApp.Padrao with
        {
            Telao = new ConfiguracaoTelao(@"\\.\DISPLAY2", false, FundoDoTelao.Claro),
            Premios = new ConfiguracaoPremios(new RegraEtiquetas(ModoEtiquetas.Exato, ModoEtiquetas.Centena), [1200, 800, 400]),
            DiasCampeoesMesAnterior = 0,
        };

        _repositorio.SalvarConfiguracao(config);
        var lida = _repositorio.CarregarConfiguracao();

        Assert.Equal(config with { Premios = ConfiguracaoPremios.Padrao }, lida with { Premios = ConfiguracaoPremios.Padrao });
        Assert.Equal(config.Premios.Etiquetas, lida.Premios.Etiquetas);
        Assert.Equal(config.Premios.EnvelopesPorPosicao, lida.Premios.EnvelopesPorPosicao);
    }

    [Fact]
    public void Arquivo_antigo_abre_com_as_chaves_de_sacos_e_sem_fundo_do_telao()
    {
        // Os arquivos já gravados usam "sacosPorPosicao" e "sacos" (antes de virar "envelopes de segurança").
        _pasta.Escrever("""
            {
              "versao": 1,
              "telao": { "monitor": null, "abrirAoIniciar": true },
              "premios": { "etiquetas": { "top3": "centena", "demais": "exato" }, "sacosPorPosicao": [900, 600, 300] },
              "fraseRodape": "Vamos!",
              "mostrarLinhaDeCorte": true,
              "diasCampeoesMesAnterior": 3,
              "iniciarComWindows": false
            }
            """, "config.json");
        var resultado = new ResultadoFinal(
            Em(2026, 12, 1), new RegraEtiquetas(ModoEtiquetas.Centena, ModoEtiquetas.Centena),
            [new Premiado(1, Guid.NewGuid(), "Loja da Moda", 500, 500, 1000, null)]);
        _repositorio.SalvarMes(new MesDeLancamentos(Novembro, true, [], resultado));

        Assert.Equal([900, 600, 300], _repositorio.CarregarConfiguracao().Premios.EnvelopesPorPosicao);
        Assert.Equal(FundoDoTelao.PretoDourado, _repositorio.CarregarConfiguracao().Telao.Fundo);
        Assert.Contains("\"sacos\": 1000", File.ReadAllText(_pasta.Arquivo("meses", "2026-11.json")));
        Assert.Equal(1000, _repositorio.CarregarMes(Novembro).ResultadoFinal!.Premiados[0].Envelopes);
    }

    [Fact]
    public void Arquivo_e_legivel_no_bloco_de_notas()
    {
        _repositorio.SalvarClientes([Cliente("Ateliê Bela")]);
        _repositorio.SalvarConfiguracao(ConfiguracaoApp.Padrao);

        var clientes = File.ReadAllText(_pasta.Arquivo("clientes.json"));
        var config = File.ReadAllText(_pasta.Arquivo("config.json"));

        Assert.Contains("\"nomeExibicao\": \"Ateliê Bela\"", clientes);
        Assert.Contains("\"versao\": 1", clientes);
        Assert.Contains("\"top3\": \"centena\"", config);
        Assert.Contains("\"fundo\": \"pretoDourado\"", config);
    }

    [Fact]
    public void INV06_gravacao_nao_deixa_arquivo_temporario()
    {
        _repositorio.SalvarMes(MesDeLancamentos.Vazio(Novembro));
        _repositorio.SalvarMes(MesDeLancamentos.Vazio(Novembro));

        Assert.Empty(Directory.GetFiles(_pasta.Caminho, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public void INV06_falha_de_disco_vira_FalhaAoGravar_e_mantem_o_arquivo_anterior()
    {
        var loja = Cliente("Loja da Moda");
        _repositorio.SalvarClientes([loja]);
        var caminho = _pasta.Arquivo("clientes.json");

        using (new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var erro = Assert.Throws<FalhaAoGravarException>(() => _repositorio.SalvarClientes([loja, Cliente("Outra")]));
            Assert.StartsWith("Não consegui salvar", erro.Message);
        }

        Assert.Equal([loja], _repositorio.CarregarClientes());
    }

    [Theory]
    [InlineData("{ isto não é json")]
    [InlineData("{\"versao\": 1}")]
    [InlineData("{\"versao\": 2, \"clientes\": []}")]
    public void Arquivo_invalido_diz_qual_arquivo(string conteudo)
    {
        _pasta.Escrever(conteudo, "clientes.json");

        var erro = Assert.Throws<DadosInvalidosException>(() => _repositorio.CarregarClientes());
        Assert.Equal("clientes.json", erro.Arquivo);
    }

    [Theory]
    [InlineData("\"pacotes\": 0")]
    [InlineData("\"pacotes\": 10000")]
    [InlineData("\"dataHora\": \"2026-10-31T10:00:00-03:00\"")]
    public void Mes_com_lancamento_impossivel_e_invalido(string trecho)
    {
        var json = $$"""
            {
              "versao": 1, "competencia": "2026-11", "encerrada": false, "resultadoFinal": null,
              "lancamentos": [ { "id": "{{Guid.NewGuid()}}", "clienteId": "{{Guid.NewGuid()}}",
                "pacotes": 5, "dataHora": "2026-11-02T10:00:00-03:00", "cancelado": false, "canceladoEm": null, {{trecho}} } ]
            }
            """;
        _pasta.Escrever(json, "meses", "2026-11.json");

        var erro = Assert.Throws<DadosInvalidosException>(() => _repositorio.CarregarMes(Novembro));
        Assert.Equal(Path.Combine("meses", "2026-11.json"), erro.Arquivo);
    }

    [Fact]
    public void Mes_com_competencia_trocada_e_invalido()
    {
        _pasta.Escrever("""{"versao":1,"competencia":"2026-10","encerrada":false,"lancamentos":[],"resultadoFinal":null}""", "meses", "2026-11.json");

        Assert.Throws<DadosInvalidosException>(() => _repositorio.CarregarMes(Novembro));
    }

    [Fact]
    public void Backup_e_feito_uma_vez_por_dia_antes_de_gravar()
    {
        _repositorio.SalvarClientes([Cliente("Antes")]);
        _relogio.Advance(TimeSpan.FromDays(1));

        _repositorio.SalvarClientes([Cliente("Depois")]);
        _repositorio.SalvarClientes([Cliente("Depois de novo")]);

        var backup = _pasta.Arquivo("backup", "2026-11-27", "clientes.json");
        Assert.True(File.Exists(backup));
        Assert.Contains("Antes", File.ReadAllText(backup));
    }

    [Fact]
    public void Backup_mais_velho_que_60_dias_e_apagado()
    {
        Directory.CreateDirectory(_pasta.Arquivo("backup", "2026-09-26"));
        Directory.CreateDirectory(_pasta.Arquivo("backup", "2026-09-28"));
        Directory.CreateDirectory(_pasta.Arquivo("backup", "nao-e-data"));

        _repositorio.SalvarClientes([Cliente("Qualquer")]);

        Assert.False(Directory.Exists(_pasta.Arquivo("backup", "2026-09-26")));
        Assert.True(Directory.Exists(_pasta.Arquivo("backup", "2026-09-28")));
        Assert.True(Directory.Exists(_pasta.Arquivo("backup", "nao-e-data")));
    }
}
