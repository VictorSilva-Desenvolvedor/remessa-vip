using System.Globalization;

namespace RemessaVip.Core.Persistencia;

/// <summary>Cópia diária dos dados em <c>backup/AAAA-MM-DD/</c>, guardando 60 dias (docs/05-dados.md).</summary>
public static class Backup
{
    public const int DiasGuardados = 60;
    private const string FormatoDaPasta = "yyyy-MM-dd";

    /// <summary>Na primeira gravação do dia, copia o que existe antes de mudar qualquer coisa.</summary>
    public static void FazerSeNecessario(string pastaDados, DateOnly hoje)
    {
        var raiz = Path.Combine(pastaDados, "backup");
        var destino = Path.Combine(raiz, hoje.ToString(FormatoDaPasta, CultureInfo.InvariantCulture));
        if (Directory.Exists(destino))
        {
            return;
        }

        CopiarDados(pastaDados, destino);

        ApagarAntigos(raiz, hoje.AddDays(-DiasGuardados));
    }

    /// <summary>
    /// O backup mais novo que abre inteiro (todos os arquivos válidos e ao menos um arquivo). Usado ao
    /// abrir com arquivo ilegível. <c>null</c> se não houver nenhum.
    /// </summary>
    public static DateOnly? UltimoValido(string pastaDados)
    {
        var raiz = Path.Combine(pastaDados, "backup");
        if (!Directory.Exists(raiz))
        {
            return null;
        }

        var dias = Directory.GetDirectories(raiz)
            .Select(pasta => (Pasta: pasta, Ok: DateOnly.TryParseExact(Path.GetFileName(pasta), FormatoDaPasta,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia), Dia: dia))
            .Where(x => x.Ok)
            .OrderByDescending(x => x.Dia);

        foreach (var (pasta, _, dia) in dias)
        {
            if (AbreInteiro(pasta))
            {
                return dia;
            }
        }

        return null;
    }

    /// <summary>
    /// Volta os dados para o backup do <paramref name="dia"/>. Os arquivos atuais (talvez quebrados)
    /// são guardados antes em <c>backup/quebrado-AAAAMMDD-HHMMSS/</c>; nada é apagado de vez.
    /// </summary>
    public static void Restaurar(string pastaDados, DateOnly dia, TimeProvider relogio)
    {
        var origem = Path.Combine(pastaDados, "backup", dia.ToString(FormatoDaPasta, CultureInfo.InvariantCulture));
        if (!Directory.Exists(origem))
        {
            throw new DirectoryNotFoundException($"Não há backup de {dia:dd/MM/yyyy}.");
        }

        var guarda = Path.Combine(pastaDados, "backup", $"quebrado-{relogio.GetLocalNow():yyyyMMdd-HHmmss}");
        CopiarDados(pastaDados, guarda);

        foreach (var arquivo in ArquivosDeDados(pastaDados))
        {
            File.Delete(arquivo);
        }

        CopiarDados(origem, pastaDados);
    }

    private static bool AbreInteiro(string pasta)
    {
        if (!ArquivosDeDados(pasta).Any())
        {
            return false;
        }

        try
        {
            var repositorio = new RepositorioJson(pasta, TimeProvider.System);
            repositorio.CarregarClientes();
            repositorio.CarregarConfiguracao();
            foreach (var competencia in repositorio.CompetenciasGravadas())
            {
                repositorio.CarregarMes(competencia);
            }

            return true;
        }
        catch (DadosInvalidosException)
        {
            return false;
        }
    }

    private static IEnumerable<string> ArquivosDeDados(string pasta)
    {
        foreach (var nome in new[] { "config.json", "clientes.json" })
        {
            var caminho = Path.Combine(pasta, nome);
            if (File.Exists(caminho))
            {
                yield return caminho;
            }
        }

        var meses = Path.Combine(pasta, "meses");
        if (Directory.Exists(meses))
        {
            foreach (var arquivo in Directory.GetFiles(meses, "*.json"))
            {
                yield return arquivo;
            }
        }
    }

    /// <summary>Copia config, clientes e meses de uma pasta de dados para outra.</summary>
    private static void CopiarDados(string origem, string destino)
    {
        Directory.CreateDirectory(destino);
        foreach (var arquivo in ArquivosDeDados(origem).ToList())
        {
            var relativo = Path.GetRelativePath(origem, arquivo);
            var alvo = Path.Combine(destino, relativo);
            Directory.CreateDirectory(Path.GetDirectoryName(alvo)!);
            File.Copy(arquivo, alvo, overwrite: true);
        }
    }

    private static void ApagarAntigos(string raiz, DateOnly limite)
    {
        foreach (var pasta in Directory.GetDirectories(raiz))
        {
            var nome = Path.GetFileName(pasta);
            if (DateOnly.TryParseExact(nome, FormatoDaPasta, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia)
                && dia < limite)
            {
                Directory.Delete(pasta, recursive: true);
            }
        }
    }
}
