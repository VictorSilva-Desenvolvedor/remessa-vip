using Microsoft.Extensions.Time.Testing;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Servicos;
using RemessaVip.Core.Tests.Apoio;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests;

/// <summary>Aceitação da Fase 1: os arquivos de docs/exemplos geram a tabela de docs/exemplos/README.md.</summary>
public sealed class AceitacaoExemplosTests : IDisposable
{
    private readonly PastaTemporaria _pasta = new();

    public void Dispose() => _pasta.Dispose();

    private ServicoDeRanking AbrirExemplos()
    {
        var origem = Path.Combine(AppContext.BaseDirectory, "exemplos");
        foreach (var arquivo in Directory.GetFiles(origem, "*.json", SearchOption.AllDirectories))
        {
            var relativo = Path.GetRelativePath(origem, arquivo);
            Directory.CreateDirectory(Path.GetDirectoryName(_pasta.Arquivo(relativo))!);
            File.Copy(arquivo, _pasta.Arquivo(relativo));
        }

        var relogio = new FakeTimeProvider(Em(2026, 11, 26, 15, 0).ToUniversalTime());
        relogio.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("BRT", Fuso, "BRT", "BRT"));
        var servico = new ServicoDeRanking(new RepositorioJson(_pasta.Caminho, relogio), relogio);
        servico.Iniciar();
        return servico;
    }

    [Fact]
    public void Exemplos_geram_o_ranking_documentado()
    {
        var painel = AbrirExemplos().Painel;

        Assert.Equal("RANKING DE NOVEMBRO", painel.Titulo);
        Assert.Equal(
            [
                (1, "Loja da Moda", 3200, 3200, 1000),
                (2, "Mundo Fitness", 1750, 1700, 700),
                (3, "Bazar Central", 1750, 1700, 500),
                (4, "Eletrônicos Vitória", 248, 200, 0),
                (5, "Casa & Cia", 90, 0, 0),
            ],
            painel.Ranking.Select(p => (p.Posicao, p.Cliente.NomeExibicao, p.TotalPacotes, p.Etiquetas, p.Envelopes)));
        Assert.Null(painel.LinhaDeCorte);
        Assert.Null(painel.CampeoesDoMesAnterior);
    }

    [Fact]
    public void Configuracao_de_exemplo_e_lida()
    {
        var configuracao = AbrirExemplos().Configuracao;

        Assert.Equal(@"\\.\DISPLAY2", configuracao.Telao.Monitor);
        Assert.Equal([1000, 700, 500], configuracao.Premios.EnvelopesPorPosicao);
        Assert.Equal(3, configuracao.DiasCampeoesMesAnterior);
    }
}
