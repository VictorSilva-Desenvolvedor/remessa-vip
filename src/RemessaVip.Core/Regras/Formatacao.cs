using System.Globalization;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Servicos;

namespace RemessaVip.Core.Regras;

/// <summary>Textos e números como o atendente e o cliente leem (RN-50). A UI só exibe o que sai daqui.</summary>
public static class Formatacao
{
    public static CultureInfo Cultura { get; } = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>"5.178" (RN-50).</summary>
    public static string Numero(int numero) => numero.ToString("N0", Cultura);

    /// <summary>"Outubro de 2026" (listas do Balcão).</summary>
    public static string Mes(Competencia competencia)
    {
        var nome = competencia.NomeDoMes;
        return $"{nome[0]}{nome[1..].ToLower(Cultura)} de {competencia.Ano}";
    }

    /// <summary>"4º".</summary>
    public static string Posicao(int posicao) => $"{posicao}º";

    /// <summary>"✓ +200 para Loja da Moda — total 3.200 — agora em 4º (subiu 2)".</summary>
    public static string MensagemDeLancamento(ResultadoDoLancamento r)
    {
        var onde = r switch
        {
            { PosicaoAnterior: null } => $"entrou em {Posicao(r.Posicao)}",
            { Subiu: { } subiu } => $"agora em {Posicao(r.Posicao)} (subiu {subiu})",
            _ => $"segue em {Posicao(r.Posicao)}",
        };

        return $"✓ +{Numero(r.Lancamento.Pacotes)} para {r.Cliente.NomeExibicao} — total {Numero(r.TotalDoMes)} — {onde}";
    }

    /// <summary>"↶ Desfeito: +200 para Loja da Moda" (RN-13).</summary>
    public static string MensagemDeDesfeito(Lancamento lancamento, string nomeDoCliente) =>
        $"↶ Desfeito: +{Numero(lancamento.Pacotes)} para {nomeDoCliente}";
}

/// <summary>Quanto falta para passar o colocado de cima (aba Ranking do Balcão).</summary>
public static class Distancia
{
    /// <summary>
    /// Pacotes necessários para ultrapassar quem está logo acima. Empatar não basta, porque no
    /// empate fica na frente quem chegou primeiro (RN-23). <c>null</c> para o 1º.
    /// </summary>
    public static int? ParaPassar(IReadOnlyList<PosicaoNoRanking> ranking, int posicao) =>
        posicao <= 1 || posicao > ranking.Count
            ? null
            : ranking[posicao - 2].TotalPacotes - ranking[posicao - 1].TotalPacotes + 1;
}
