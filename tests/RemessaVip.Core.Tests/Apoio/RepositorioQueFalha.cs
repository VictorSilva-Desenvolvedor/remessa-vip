using RemessaVip.Core.Dominio;
using RemessaVip.Core.Persistencia;

namespace RemessaVip.Core.Tests.Apoio;

/// <summary>Repositório real com um interruptor para simular disco cheio/arquivo travado (INV-06).</summary>
internal sealed class RepositorioQueFalha(IRepositorio real) : IRepositorio
{
    public bool Falhar { get; set; }

    private void TalvezFalhar()
    {
        if (Falhar)
        {
            throw new FalhaAoGravarException("Não consegui salvar (simulado).", new IOException("disco cheio"));
        }
    }

    public IReadOnlyList<Cliente> CarregarClientes() => real.CarregarClientes();

    public void SalvarClientes(IReadOnlyList<Cliente> clientes)
    {
        TalvezFalhar();
        real.SalvarClientes(clientes);
    }

    public MesDeLancamentos CarregarMes(Competencia competencia) => real.CarregarMes(competencia);

    public void SalvarMes(MesDeLancamentos mes)
    {
        TalvezFalhar();
        real.SalvarMes(mes);
    }

    public IReadOnlyList<Competencia> CompetenciasGravadas() => real.CompetenciasGravadas();

    public ConfiguracaoApp CarregarConfiguracao() => real.CarregarConfiguracao();

    public void SalvarConfiguracao(ConfiguracaoApp configuracao)
    {
        TalvezFalhar();
        real.SalvarConfiguracao(configuracao);
    }

    public string SalvarExportacao(string nomeDoArquivo, string conteudo)
    {
        TalvezFalhar();
        return real.SalvarExportacao(nomeDoArquivo, conteudo);
    }
}
