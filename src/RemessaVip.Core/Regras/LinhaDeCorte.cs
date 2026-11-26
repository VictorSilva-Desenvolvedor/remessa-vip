using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Regras;

/// <summary>Total do 10º colocado — quanto é preciso para entrar no Top 10 (RN-25).</summary>
public static class LinhaDeCorte
{
    public static int? Calcular(IReadOnlyList<PosicaoNoRanking> ranking) =>
        ranking.Count >= CalculadoraDePremios.TamanhoDoTop
            ? ranking[CalculadoraDePremios.TamanhoDoTop - 1].TotalPacotes
            : null;
}

/// <summary>Se o Telão alterna com "CAMPEÕES DE {MÊS ANTERIOR}" (RN-26).</summary>
public static class CampeoesDoMesAnterior
{
    public static bool DeveMostrar(DateTimeOffset agora, int dias, ResultadoFinal? anterior) =>
        dias > 0 && agora.Day <= dias && anterior is { Premiados.Count: > 0 };
}
