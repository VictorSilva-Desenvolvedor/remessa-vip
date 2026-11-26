using System.Text.Json.Serialization;

namespace RemessaVip.Core.Dominio;

/// <summary>Como as etiquetas são calculadas (RN-30).</summary>
public enum ModoEtiquetas
{
    /// <summary>Total arredondado para baixo na centena (INV-05).</summary>
    Centena,

    /// <summary>Igual ao total de pacotes.</summary>
    Exato,
}

/// <summary>Modo das etiquetas por faixa: Top 3 e 4º–10º (RN-30).</summary>
public sealed record RegraEtiquetas(ModoEtiquetas Top3, ModoEtiquetas Demais);

/// <summary>
/// Prêmios editáveis (RN-30, RN-31). Só afetam o mês aberto (INV-08). No arquivo, os envelopes
/// continuam com a chave antiga "sacosPorPosicao" (eram "sacos de segurança") para os dados já gravados abrirem.
/// </summary>
public sealed record ConfiguracaoPremios(
    RegraEtiquetas Etiquetas,
    [property: JsonPropertyName("sacosPorPosicao")] IReadOnlyList<int> EnvelopesPorPosicao)
{
    public static ConfiguracaoPremios Padrao { get; } =
        new(new RegraEtiquetas(ModoEtiquetas.Centena, ModoEtiquetas.Centena), [1000, 700, 500]);
}

/// <summary>Fundo animado do Telão (RN-53): três escuros e um claro, todos com etiquetas caindo.</summary>
public enum FundoDoTelao
{
    PretoDourado,
    VerdeJasmine,
    RosaNoturno,
    Claro,
}

/// <summary>
/// Onde e como o Telão abre. <see cref="Monitor"/> é o nome do dispositivo do Windows. <see cref="Fundo"/>
/// tem padrão porque os arquivos gravados antes dele não têm a chave.
/// </summary>
public sealed record ConfiguracaoTelao(string? Monitor, bool AbrirAoIniciar, FundoDoTelao Fundo = FundoDoTelao.PretoDourado);

/// <summary>Tudo o que o dono ajusta na aba Configurações.</summary>
public sealed record ConfiguracaoApp(
    ConfiguracaoTelao Telao,
    ConfiguracaoPremios Premios,
    string FraseRodape,
    bool MostrarLinhaDeCorte,
    int DiasCampeoesMesAnterior,
    bool IniciarComWindows)
{
    public const string FraseRodapePadrao = "Seu resultado constrói nossa parceria. Continue evoluindo!";

    public static ConfiguracaoApp Padrao { get; } = new(
        new ConfiguracaoTelao(Monitor: null, AbrirAoIniciar: true),
        ConfiguracaoPremios.Padrao,
        FraseRodapePadrao,
        MostrarLinhaDeCorte: true,
        DiasCampeoesMesAnterior: 3,
        IniciarComWindows: true);
}
