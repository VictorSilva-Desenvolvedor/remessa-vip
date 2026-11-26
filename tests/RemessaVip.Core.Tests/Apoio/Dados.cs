using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Tests.Apoio;

/// <summary>Construtores curtos para os testes. Fuso fixo de Brasília (-03:00).</summary>
internal static class Dados
{
    public static readonly TimeSpan Fuso = TimeSpan.FromHours(-3);

    public static DateTimeOffset Em(int ano, int mes, int dia, int hora = 12, int minuto = 0, int segundo = 0) =>
        new(ano, mes, dia, hora, minuto, segundo, Fuso);

    public static Cliente Cliente(string nome, bool ativo = true) =>
        new(Guid.NewGuid(), nome, ativo, "");

    public static Lancamento Lancamento(Cliente cliente, int pacotes, DateTimeOffset quando, bool cancelado = false) =>
        new(Guid.NewGuid(), cliente.Id, pacotes, quando, cancelado, cancelado ? quando : null);

    public static readonly Competencia Novembro = new(2026, 11);
}
