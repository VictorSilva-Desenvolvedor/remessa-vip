using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Regras;

/// <summary>Fechamento do mês (RN-33) e entrega dos prêmios (RN-34).</summary>
public static class Encerramento
{
    /// <summary>Congela o Top 10 com a configuração de agora. Mês já encerrado volta sem mudança (idempotente).</summary>
    public static MesDeLancamentos Encerrar(
        MesDeLancamentos mes,
        IReadOnlyCollection<Cliente> clientes,
        ConfiguracaoPremios config,
        DateTimeOffset agora)
    {
        if (mes.Encerrada)
        {
            return mes;
        }

        var premiados = CalculadoraDeRanking
            .Calcular(clientes, mes.Lancamentos, mes.Competencia, config)
            .Take(CalculadoraDePremios.TamanhoDoTop)
            .Select(p => new Premiado(p.Posicao, p.Cliente.Id, p.Cliente.NomeExibicao, p.TotalPacotes, p.Etiquetas, p.Envelopes, EntregueEm: null))
            .ToList();

        return mes with
        {
            Encerrada = true,
            ResultadoFinal = new ResultadoFinal(agora, config.Etiquetas, premiados),
        };
    }

    /// <summary>Marca (com a data) ou desmarca (<c>null</c>) a entrega. Única mudança permitida em mês encerrado (INV-03).</summary>
    public static MesDeLancamentos MarcarEntrega(MesDeLancamentos mes, Guid clienteId, DateTimeOffset? entregueEm)
    {
        if (!mes.Encerrada || mes.ResultadoFinal is null)
        {
            throw new OperacaoInvalidaException("O mês ainda está aberto.");
        }

        var premiados = mes.ResultadoFinal.Premiados;
        var indice = premiados.ToList().FindIndex(p => p.ClienteId == clienteId);
        if (indice < 0)
        {
            throw new OperacaoInvalidaException("Esse cliente não está entre os premiados do mês.");
        }

        var atualizados = premiados.ToArray();
        atualizados[indice] = atualizados[indice] with { EntregueEm = entregueEm };

        return mes with { ResultadoFinal = mes.ResultadoFinal with { Premiados = atualizados } };
    }
}
