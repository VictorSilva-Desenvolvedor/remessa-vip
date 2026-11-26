using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Regras;

/// <summary>Validações puras. Devolvem a mensagem para o atendente ou <c>null</c> se está tudo certo.</summary>
public static class Validacoes
{
    public const int PacotesMinimo = 1;
    public const int PacotesMaximo = 9999;
    public const int TamanhoMaximoDoNome = 24;

    /// <summary>RN-10, INV-07.</summary>
    public static string? Pacotes(int pacotes) =>
        pacotes is < PacotesMinimo or > PacotesMaximo ? "Digite um número de 1 a 9.999." : null;

    /// <summary>RN-11: só hoje ou dias anteriores do mês corrente.</summary>
    public static string? DataDoLancamento(DateTimeOffset data, DateTimeOffset agora)
    {
        if (data > agora)
        {
            return "Não dá para lançar em data futura.";
        }

        return Competencia.De(data) != Competencia.De(agora) ? "Só dá para lançar em dias deste mês." : null;
    }

    public const int TamanhoMaximoDaFrase = 60;

    /// <summary>RN-52: a frase do rodapé cabe em até duas linhas do Telão.</summary>
    public static string? FraseDoRodape(string frase)
    {
        var limpa = frase.Trim();
        if (limpa.Length == 0)
        {
            return "Escreva a frase do rodapé.";
        }

        return limpa.Length > TamanhoMaximoDaFrase ? "A frase pode ter no máximo 60 letras." : null;
    }

    /// <summary>RN-40 (preenchido, até 24 letras) e RN-42 (único entre ativos).</summary>
    public static string? NomeDeCliente(string nome, IEnumerable<Cliente> existentes, Guid? ignorarId)
    {
        var limpo = nome.Trim();
        if (limpo.Length == 0)
        {
            return "Digite o nome do cliente.";
        }

        if (limpo.Length > TamanhoMaximoDoNome)
        {
            return "O nome pode ter no máximo 24 letras.";
        }

        var repetido = existentes.Any(c => c.Ativo && c.Id != ignorarId && Nomes.Iguais(c.NomeExibicao, limpo));
        return repetido ? "Já existe um cliente com esse nome." : null;
    }
}
