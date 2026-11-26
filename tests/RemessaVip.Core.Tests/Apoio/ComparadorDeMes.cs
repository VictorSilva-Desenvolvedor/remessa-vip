using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Tests.Apoio;

/// <summary>Records com listas comparam por referência; este compara o conteúdo.</summary>
internal sealed class ComparadorDeMes : IEqualityComparer<MesDeLancamentos>
{
    public bool Equals(MesDeLancamentos? a, MesDeLancamentos? b)
    {
        if (a is null || b is null)
        {
            return a is null && b is null;
        }

        return a.Competencia == b.Competencia
            && a.Encerrada == b.Encerrada
            && a.Lancamentos.SequenceEqual(b.Lancamentos)
            && MesmoResultado(a.ResultadoFinal, b.ResultadoFinal);
    }

    private static bool MesmoResultado(ResultadoFinal? a, ResultadoFinal? b) =>
        a is null || b is null
            ? a is null && b is null
            : a.EncerradoEm == b.EncerradoEm && a.RegraEtiquetas == b.RegraEtiquetas && a.Premiados.SequenceEqual(b.Premiados);

    public int GetHashCode(MesDeLancamentos mes) => mes.Competencia.GetHashCode();
}
