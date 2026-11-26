using System.Globalization;

namespace RemessaVip.Core.Regras;

/// <summary>Comparação de nomes em pt-BR sem diferenciar maiúscula/minúscula nem acento (RN-23, RN-42).</summary>
public static class Nomes
{
    private static readonly CompareInfo Comparador = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;
    private const CompareOptions Opcoes = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    public static StringComparer Ordenacao { get; } = Comparador.GetStringComparer(Opcoes);

    public static bool Iguais(string a, string b) => Comparador.Compare(a.Trim(), b.Trim(), Opcoes) == 0;

    /// <summary>Busca do Balcão: "moda" acha "Loja da Moda", "loja" acha "Lojá".</summary>
    public static bool Contem(string nome, string trecho) =>
        Comparador.IndexOf(nome, trecho.Trim(), Opcoes) >= 0;
}
