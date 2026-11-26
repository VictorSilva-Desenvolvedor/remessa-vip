namespace RemessaVip.Core.Dominio;

/// <summary>Quem traz pacotes. Vínculo sempre pelo <see cref="Id"/>, nunca pelo nome (RN-43).</summary>
public sealed record Cliente(Guid Id, string NomeExibicao, bool Ativo, string Observacao);

/// <summary>Uma entrega de pacotes. Nunca é apagado; cancelar só marca (INV-02).</summary>
public sealed record Lancamento(
    Guid Id,
    Guid ClienteId,
    int Pacotes,
    DateTimeOffset DataHora,
    bool Cancelado,
    DateTimeOffset? CanceladoEm);
