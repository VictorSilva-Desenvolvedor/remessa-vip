using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Persistencia;

/// <summary>
/// Único ponto que toca em disco (regra de fronteira 4). Gravações são atômicas e,
/// se falharem, lançam <see cref="FalhaAoGravarException"/> (INV-06). Leituras de
/// arquivo ilegível lançam <see cref="DadosInvalidosException"/>.
/// </summary>
public interface IRepositorio
{
    IReadOnlyList<Cliente> CarregarClientes();

    void SalvarClientes(IReadOnlyList<Cliente> clientes);

    /// <summary>Mês sem arquivo volta vazio e aberto.</summary>
    MesDeLancamentos CarregarMes(Competencia competencia);

    void SalvarMes(MesDeLancamentos mes);

    /// <summary>Competências que têm arquivo, da mais antiga para a mais nova.</summary>
    IReadOnlyList<Competencia> CompetenciasGravadas();

    ConfiguracaoApp CarregarConfiguracao();

    void SalvarConfiguracao(ConfiguracaoApp configuracao);

    /// <summary>Grava um arquivo em <c>exportacoes/</c> (UTF-8 com BOM, abre direto no Excel) e devolve o caminho.</summary>
    string SalvarExportacao(string nomeDoArquivo, string conteudo);
}
