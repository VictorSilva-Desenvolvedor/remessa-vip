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

        Directory.CreateDirectory(destino);
        CopiarSeExistir(Path.Combine(pastaDados, "config.json"), Path.Combine(destino, "config.json"));
        CopiarSeExistir(Path.Combine(pastaDados, "clientes.json"), Path.Combine(destino, "clientes.json"));

        var meses = Path.Combine(pastaDados, "meses");
        if (Directory.Exists(meses))
        {
            var destinoMeses = Directory.CreateDirectory(Path.Combine(destino, "meses")).FullName;
            foreach (var arquivo in Directory.GetFiles(meses, "*.json"))
            {
                File.Copy(arquivo, Path.Combine(destinoMeses, Path.GetFileName(arquivo)));
            }
        }

        ApagarAntigos(raiz, hoje.AddDays(-DiasGuardados));
    }

    private static void CopiarSeExistir(string origem, string destino)
    {
        if (File.Exists(origem))
        {
            File.Copy(origem, destino);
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
