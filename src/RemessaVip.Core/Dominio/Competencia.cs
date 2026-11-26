using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RemessaVip.Core.Dominio;

/// <summary>O mês do ranking, identificado por "AAAA-MM" (RN-01).</summary>
public readonly record struct Competencia : IComparable<Competencia>
{
    private static readonly string[] Meses =
    [
        "JANEIRO", "FEVEREIRO", "MARÇO", "ABRIL", "MAIO", "JUNHO",
        "JULHO", "AGOSTO", "SETEMBRO", "OUTUBRO", "NOVEMBRO", "DEZEMBRO",
    ];

    public Competencia(int ano, int mes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ano, 2000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ano, 9999);
        ArgumentOutOfRangeException.ThrowIfLessThan(mes, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(mes, 12);
        Ano = ano;
        Mes = mes;
    }

    public int Ano { get; }
    public int Mes { get; }

    /// <summary>Competência da data, no fuso em que ela foi registrada.</summary>
    public static Competencia De(DateTimeOffset data) => new(data.Year, data.Month);

    /// <summary>Competência de agora, no fuso local da loja.</summary>
    public static Competencia Atual(TimeProvider relogio) => De(relogio.GetLocalNow());

    public bool Contem(DateTimeOffset data) => De(data) == this;

    public Competencia Anterior => Mes == 1 ? new(Ano - 1, 12) : new(Ano, Mes - 1);
    public Competencia Proxima => Mes == 12 ? new(Ano + 1, 1) : new(Ano, Mes + 1);

    /// <summary>Nome do mês em maiúsculas, pt-BR (RN-03).</summary>
    public string NomeDoMes => Meses[Mes - 1];

    /// <summary>"RANKING DE NOVEMBRO" (RN-03).</summary>
    public string Titulo => $"RANKING DE {NomeDoMes}";

    public override string ToString() => $"{Ano:0000}-{Mes:00}";

    public static bool TryParse([NotNullWhen(true)] string? texto, out Competencia competencia)
    {
        competencia = default;
        if (texto is not { Length: 7 } || texto[4] != '-')
        {
            return false;
        }

        if (!int.TryParse(texto.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var ano)
            || !int.TryParse(texto.AsSpan(5, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var mes)
            || ano < 2000 || mes is < 1 or > 12)
        {
            return false;
        }

        competencia = new Competencia(ano, mes);
        return true;
    }

    public static Competencia Parse(string texto) =>
        TryParse(texto, out var competencia) ? competencia : throw new FormatException($"Competência inválida: \"{texto}\".");

    public int CompareTo(Competencia outra) => (Ano, Mes).CompareTo((outra.Ano, outra.Mes));

    public static bool operator <(Competencia a, Competencia b) => a.CompareTo(b) < 0;
    public static bool operator >(Competencia a, Competencia b) => a.CompareTo(b) > 0;
    public static bool operator <=(Competencia a, Competencia b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Competencia a, Competencia b) => a.CompareTo(b) >= 0;
}
