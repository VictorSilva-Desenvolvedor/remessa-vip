namespace RemessaVip.Core;

/// <summary>Uma regra de negócio impediu a operação. A mensagem é para o atendente (pt-BR simples).</summary>
public sealed class OperacaoInvalidaException(string mensagem) : Exception(mensagem);

/// <summary>Não foi possível gravar no disco; nada mudou no ranking (INV-06).</summary>
public sealed class FalhaAoGravarException(string mensagem, Exception causa) : Exception(mensagem, causa);

/// <summary>Um arquivo de dados está ilegível ou fora do formato esperado.</summary>
public sealed class DadosInvalidosException(string arquivo, string problema, Exception? causa = null)
    : Exception($"O arquivo \"{arquivo}\" está com problema: {problema}", causa)
{
    public string Arquivo { get; } = arquivo;
}
