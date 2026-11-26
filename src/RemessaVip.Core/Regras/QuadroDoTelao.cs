using RemessaVip.Core.Dominio;
using RemessaVip.Core.Servicos;

namespace RemessaVip.Core.Regras;

/// <summary>
/// Uma linha do Telão já em texto. <see cref="Vaga"/> = posição ainda sem ninguém;
/// <see cref="Premiada"/> = dentro do Top 10, que ganha prêmio (o 11º ao 15º aparece sem prêmio, RN-24).
/// </summary>
public sealed record LinhaDoTelao(
    int Numero,
    string Posicao,
    Guid? ClienteId,
    string? Nome,
    int Total,
    string? Pacotes,
    string? Etiquetas,
    string? Envelopes,
    bool SubiuHoje = false)
{
    public bool Vaga => Nome is null;

    public bool Premiada => Numero <= CalculadoraDePremios.TamanhoDoTop;

    public static LinhaDoTelao Vazia(int numero) =>
        new(numero, Formatacao.Posicao(numero), null, null, 0, null, null, null);
}

/// <summary>"CAMPEÕES DE OUTUBRO" com o Top 3 congelado (RN-26, RN-33).</summary>
public sealed record QuadroDeCampeoes(string Titulo, string Mes, IReadOnlyList<LinhaDoTelao> Podio);

/// <summary>
/// Tudo o que o Telão mostra, já calculado e formatado. A janela só posiciona os textos
/// (regra de fronteira 1 do CLAUDE.md).
/// </summary>
public sealed record QuadroDoTelao(
    string Titulo,
    string Mes,
    string Subtitulo,
    IReadOnlyList<LinhaDoTelao> Podio,
    IReadOnlyList<LinhaDoTelao> Lista,
    string? LinhaDeCorte,
    string Rodape,
    QuadroDeCampeoes? Campeoes)
{
    private const int TamanhoDoPodio = CalculadoraDePremios.TamanhoDoPodio;
    /// <summary>RN-24: o Telão mostra até o 15º; só o Top 10 ganha prêmio.</summary>
    public const int TamanhoDoTelao = 15;

    public static QuadroDoTelao Montar(PainelDoRanking painel)
    {
        var linhas = Enumerable.Range(1, TamanhoDoTelao)
            .Select(n => painel.Ranking.FirstOrDefault(p => p.Posicao == n) is { } p ? DaPosicao(p, painel) : LinhaDoTelao.Vazia(n))
            .ToList();

        return new QuadroDoTelao(
            "RANKING DE",
            painel.Competencia.NomeDoMes,
            "DESTAQUES DO MÊS",
            linhas.Take(TamanhoDoPodio).ToList(),
            linhas.Skip(TamanhoDoPodio).ToList(),
            painel.LinhaDeCorte is { } corte ? Formatacao.Numero(corte) : null,
            painel.Configuracao.FraseRodape,
            painel.CampeoesDoMesAnterior is { } resultado ? MontarCampeoes(resultado, painel.Competencia.Anterior) : null);
    }

    private static LinhaDoTelao DaPosicao(PosicaoNoRanking p, PainelDoRanking painel) => new(
        p.Posicao,
        Formatacao.Posicao(p.Posicao),
        p.Cliente.Id,
        p.Cliente.NomeExibicao,
        p.TotalPacotes,
        Formatacao.Numero(p.TotalPacotes),
        TextoOuNulo(p.Etiquetas),
        TextoOuNulo(p.Envelopes),
        painel.SubiuHoje(p.Cliente.Id));

    private static QuadroDeCampeoes MontarCampeoes(ResultadoFinal resultado, Competencia competencia)
    {
        var podio = Enumerable.Range(1, TamanhoDoPodio)
            .Select(n => resultado.Premiados.FirstOrDefault(p => p.Posicao == n) is { } p
                ? new LinhaDoTelao(n, Formatacao.Posicao(n), p.ClienteId, p.NomeExibicao, p.Pacotes,
                    Formatacao.Numero(p.Pacotes), TextoOuNulo(p.Etiquetas), TextoOuNulo(p.Envelopes))
                : LinhaDoTelao.Vazia(n))
            .ToList();

        return new QuadroDeCampeoes("CAMPEÕES DE", competencia.NomeDoMes, podio);
    }

    private static string? TextoOuNulo(int valor) => valor > 0 ? Formatacao.Numero(valor) : null;
}

/// <summary>Um monitor ligado ao PC, como o Windows informa.</summary>
public sealed record MonitorDisponivel(string Nome, bool Principal, int Largura, int Altura)
{
    public bool Vertical => Altura > Largura;
}

/// <summary>Em qual monitor o Telão abre.</summary>
public static class MonitorDoTelao
{
    /// <summary>
    /// O configurado, se ainda existir; senão o primeiro que não é o principal, preferindo um na
    /// vertical. <c>null</c> se só houver o monitor principal (o Telão abre como janela de prévia).
    /// </summary>
    public static MonitorDisponivel? Escolher(IReadOnlyList<MonitorDisponivel> monitores, string? configurado) =>
        monitores.FirstOrDefault(m => configurado is not null && string.Equals(m.Nome, configurado, StringComparison.OrdinalIgnoreCase))
        ?? monitores.Where(m => !m.Principal).OrderByDescending(m => m.Vertical).FirstOrDefault();
}
