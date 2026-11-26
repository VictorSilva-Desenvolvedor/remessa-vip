using System.Text;
using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Regras;

/// <summary>
/// Resultado final de um mês em CSV (RN-33): separador ";" para abrir direto no Excel em pt-BR.
/// Números sem separador de milhar, para o Excel tratá-los como número.
/// </summary>
public static class ExportacaoCsv
{
    public static string NomeDoArquivo(Competencia competencia) => $"resultado-{competencia}.csv";

    public static string Gerar(MesDeLancamentos mes)
    {
        if (!mes.Encerrada || mes.ResultadoFinal is null)
        {
            throw new OperacaoInvalidaException("Só dá para exportar um mês que já terminou.");
        }

        var csv = new StringBuilder("Posicao;Cliente;Pacotes;Etiquetas;Envelopes;EntregueEm\r\n");
        foreach (var p in mes.ResultadoFinal.Premiados)
        {
            csv.Append(p.Posicao).Append(';')
               .Append(Campo(p.NomeExibicao)).Append(';')
               .Append(p.Pacotes).Append(';')
               .Append(p.Etiquetas).Append(';')
               .Append(p.Envelopes).Append(';')
               .Append(p.EntregueEm?.ToString("dd/MM/yyyy", Formatacao.Cultura))
               .Append("\r\n");
        }

        return csv.ToString();
    }

    private static string Campo(string texto) =>
        texto.IndexOfAny([';', '"', '\r', '\n']) >= 0 ? $"\"{texto.Replace("\"", "\"\"")}\"" : texto;
}
