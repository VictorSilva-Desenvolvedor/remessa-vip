namespace RemessaVip.Core.Dominio;

/// <summary>Uma linha do ranking do mês, com o prêmio "se o mês acabasse agora" (RN-32).</summary>
public sealed record PosicaoNoRanking(
    int Posicao,
    Cliente Cliente,
    int TotalPacotes,
    int Etiquetas,
    int Sacos,
    DateTimeOffset AlcancouEm);

/// <summary>Um colocado do Top 10 de um mês encerrado, congelado (RN-33).</summary>
public sealed record Premiado(
    int Posicao,
    Guid ClienteId,
    string NomeExibicao,
    int Pacotes,
    int Etiquetas,
    int Sacos,
    DateTimeOffset? EntregueEm)
{
    public bool TemPremio => Etiquetas > 0 || Sacos > 0;
}

/// <summary>Resultado final congelado no encerramento (RN-33, INV-08).</summary>
public sealed record ResultadoFinal(
    DateTimeOffset EncerradoEm,
    RegraEtiquetas RegraEtiquetas,
    IReadOnlyList<Premiado> Premiados)
{
    /// <summary>Premiados com algo a receber que ainda não receberam (RN-34).</summary>
    public int FaltamEntregar => Premiados.Count(p => p.TemPremio && p.EntregueEm is null);
}

/// <summary>Os lançamentos de uma competência e, se encerrada, o resultado congelado.</summary>
public sealed record MesDeLancamentos(
    Competencia Competencia,
    bool Encerrada,
    IReadOnlyList<Lancamento> Lancamentos,
    ResultadoFinal? ResultadoFinal)
{
    public static MesDeLancamentos Vazio(Competencia competencia) => new(competencia, false, [], null);
}
