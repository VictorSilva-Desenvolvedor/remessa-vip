using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Regras;

/// <summary>Etiquetas (RN-30) e envelopes de segurança (RN-31) de uma posição.</summary>
public static class CalculadoraDePremios
{
    public const int TamanhoDoTop = 10;
    public const int TamanhoDoPodio = 3;

    public static int Etiquetas(int totalPacotes, int posicao, ConfiguracaoPremios config)
    {
        if (posicao > TamanhoDoTop || totalPacotes <= 0)
        {
            return 0;
        }

        var modo = posicao <= TamanhoDoPodio ? config.Etiquetas.Top3 : config.Etiquetas.Demais;
        return modo switch
        {
            ModoEtiquetas.Centena => totalPacotes / 100 * 100,
            ModoEtiquetas.Exato => totalPacotes,
            _ => throw new ArgumentOutOfRangeException(nameof(config), modo, "Modo de etiquetas desconhecido."),
        };
    }

    public static int Envelopes(int posicao, ConfiguracaoPremios config) =>
        posicao >= 1 && posicao <= config.EnvelopesPorPosicao.Count ? config.EnvelopesPorPosicao[posicao - 1] : 0;
}
