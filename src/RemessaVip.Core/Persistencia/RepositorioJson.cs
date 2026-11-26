using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;

namespace RemessaVip.Core.Persistencia;

/// <summary>
/// Dados em JSON legível (ADR-0002, docs/05-dados.md):
/// <c>config.json</c>, <c>clientes.json</c>, <c>meses/AAAA-MM.json</c> e <c>backup/AAAA-MM-DD/</c>.
/// </summary>
public sealed class RepositorioJson(string pasta, TimeProvider relogio) : IRepositorio
{
    private const int VersaoAtual = 1;
    private const string ArquivoClientes = "clientes.json";
    private const string ArquivoConfiguracao = "config.json";
    private const string PastaMeses = "meses";

    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    /// <summary>Documentos\RemessaVip — fácil de achar e copiar para um pendrive.</summary>
    public static string PastaPadrao =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "RemessaVip");

    public string Pasta { get; } = pasta;

    public IReadOnlyList<Cliente> CarregarClientes()
    {
        var arquivo = Ler<ArquivoDeClientes>(ArquivoClientes);
        if (arquivo is null)
        {
            return [];
        }

        if (arquivo.Clientes.Select(c => c.Id).Distinct().Count() != arquivo.Clientes.Count)
        {
            throw new DadosInvalidosException(ArquivoClientes, "há dois clientes com o mesmo id.");
        }

        return arquivo.Clientes;
    }

    public void SalvarClientes(IReadOnlyList<Cliente> clientes) =>
        Gravar(ArquivoClientes, new ArquivoDeClientes(VersaoAtual, clientes.ToList()));

    public MesDeLancamentos CarregarMes(Competencia competencia)
    {
        var relativo = CaminhoDoMes(competencia);
        var arquivo = Ler<ArquivoDeMes>(relativo);
        if (arquivo is null)
        {
            return MesDeLancamentos.Vazio(competencia);
        }

        if (arquivo.Competencia != competencia.ToString())
        {
            throw new DadosInvalidosException(relativo, $"a competência dentro do arquivo é \"{arquivo.Competencia}\".");
        }

        foreach (var lancamento in arquivo.Lancamentos)
        {
            if (Validacoes.Pacotes(lancamento.Pacotes) is not null)
            {
                throw new DadosInvalidosException(relativo, $"lançamento {lancamento.Id} tem {lancamento.Pacotes} pacotes.");
            }

            if (!competencia.Contem(lancamento.DataHora))
            {
                throw new DadosInvalidosException(relativo, $"lançamento {lancamento.Id} está com data fora do mês.");
            }
        }

        if (arquivo.Encerrada != arquivo.ResultadoFinal is not null)
        {
            throw new DadosInvalidosException(relativo, "\"encerrada\" e \"resultadoFinal\" não combinam.");
        }

        return new MesDeLancamentos(competencia, arquivo.Encerrada, arquivo.Lancamentos, arquivo.ResultadoFinal);
    }

    public void SalvarMes(MesDeLancamentos mes) =>
        Gravar(CaminhoDoMes(mes.Competencia), new ArquivoDeMes(
            VersaoAtual, mes.Competencia.ToString(), mes.Encerrada, mes.Lancamentos.ToList(), mes.ResultadoFinal));

    public IReadOnlyList<Competencia> CompetenciasGravadas()
    {
        var pastaMeses = Path.Combine(Pasta, PastaMeses);
        if (!Directory.Exists(pastaMeses))
        {
            return [];
        }

        return Directory.GetFiles(pastaMeses, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Select(nome => Competencia.TryParse(nome, out var c) ? c : (Competencia?)null)
            .OfType<Competencia>()
            .Order()
            .ToList();
    }

    public ConfiguracaoApp CarregarConfiguracao()
    {
        var arquivo = Ler<ArquivoDeConfiguracao>(ArquivoConfiguracao);
        if (arquivo is null)
        {
            return ConfiguracaoApp.Padrao;
        }

        if (arquivo.DiasCampeoesMesAnterior < 0 || arquivo.Premios.EnvelopesPorPosicao.Any(s => s < 0))
        {
            throw new DadosInvalidosException(ArquivoConfiguracao, "há número negativo.");
        }

        return new ConfiguracaoApp(
            arquivo.Telao, arquivo.Premios, arquivo.FraseRodape, arquivo.MostrarLinhaDeCorte,
            arquivo.DiasCampeoesMesAnterior, arquivo.IniciarComWindows);
    }

    public void SalvarConfiguracao(ConfiguracaoApp c) =>
        Gravar(ArquivoConfiguracao, new ArquivoDeConfiguracao(
            VersaoAtual, c.Telao, c.Premios, c.FraseRodape, c.MostrarLinhaDeCorte, c.DiasCampeoesMesAnterior, c.IniciarComWindows));

    public string SalvarExportacao(string nomeDoArquivo, string conteudo)
    {
        var caminho = Path.Combine(Pasta, "exportacoes", nomeDoArquivo);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
            File.WriteAllText(caminho, conteudo, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            return caminho;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FalhaAoGravarException($"Não consegui salvar \"{nomeDoArquivo}\". Se ele estiver aberto no Excel, feche e tente de novo.", e);
        }
    }

    private static string CaminhoDoMes(Competencia competencia) => Path.Combine(PastaMeses, $"{competencia}.json");

    private T? Ler<T>(string relativo)
        where T : class, IArquivoVersionado
    {
        var caminho = Path.Combine(Pasta, relativo);
        if (!File.Exists(caminho))
        {
            return null;
        }

        T? arquivo;
        try
        {
            using var fluxo = File.OpenRead(caminho);
            arquivo = JsonSerializer.Deserialize<T>(fluxo, Opcoes);
        }
        catch (JsonException e)
        {
            throw new DadosInvalidosException(relativo, $"formato inválido perto da linha {e.LineNumber + 1}.", e);
        }
        catch (IOException e)
        {
            throw new DadosInvalidosException(relativo, "não consegui abrir o arquivo.", e);
        }

        if (arquivo is null)
        {
            throw new DadosInvalidosException(relativo, "o arquivo está vazio.");
        }

        if (arquivo.Versao != VersaoAtual)
        {
            throw new DadosInvalidosException(relativo, $"versão {arquivo.Versao} não é suportada.");
        }

        return arquivo;
    }

    /// <summary>Backup do dia, grava em <c>.tmp</c> e troca de uma vez (INV-06).</summary>
    private void Gravar<T>(string relativo, T conteudo)
    {
        var caminho = Path.Combine(Pasta, relativo);
        var temporario = caminho + ".tmp";
        try
        {
            Backup.FazerSeNecessario(Pasta, DateOnly.FromDateTime(relogio.GetLocalNow().DateTime));
            Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);

            using (var fluxo = new FileStream(temporario, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(fluxo, conteudo, Opcoes);
                fluxo.Flush(flushToDisk: true);
            }

            File.Move(temporario, caminho, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ApagarSemFalhar(temporario);
            throw new FalhaAoGravarException($"Não consegui salvar \"{relativo}\". Nada foi alterado. Tente de novo.", e);
        }
    }

    private static void ApagarSemFalhar(string caminho)
    {
        try
        {
            File.Delete(caminho);
        }
        catch (IOException)
        {
            // O .tmp órfão é sobrescrito na próxima gravação; o erro que importa já está sendo lançado.
        }
        catch (UnauthorizedAccessException)
        {
            // Idem.
        }
    }

    private interface IArquivoVersionado
    {
        int Versao { get; }
    }

    private sealed record ArquivoDeClientes(int Versao, List<Cliente> Clientes) : IArquivoVersionado;

    private sealed record ArquivoDeMes(
        int Versao,
        string Competencia,
        bool Encerrada,
        List<Lancamento> Lancamentos,
        ResultadoFinal? ResultadoFinal) : IArquivoVersionado;

    private sealed record ArquivoDeConfiguracao(
        int Versao,
        ConfiguracaoTelao Telao,
        ConfiguracaoPremios Premios,
        string FraseRodape,
        bool MostrarLinhaDeCorte,
        int DiasCampeoesMesAnterior,
        bool IniciarComWindows) : IArquivoVersionado;
}
