using System.IO;

namespace RemessaVip.App.Infra;

/// <summary>Anota erro inesperado em <c>Documentos\RemessaVip\erros.log</c> para quem for dar suporte.</summary>
internal static class RegistroDeErros
{
    public static void Anotar(string pastaDados, Exception erro)
    {
        try
        {
            Directory.CreateDirectory(pastaDados);
            File.AppendAllText(
                Path.Combine(pastaDados, "erros.log"),
                $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] {erro}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Sem disco para o log: o atendente já viu a mensagem na tela, que é o que importa.
        }
        catch (UnauthorizedAccessException)
        {
            // Idem.
        }
    }
}
