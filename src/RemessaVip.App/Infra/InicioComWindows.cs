using Microsoft.Win32;

namespace RemessaVip.App.Infra;

/// <summary>
/// "Iniciar com o Windows": um valor em HKCU\...\Run, só do usuário atual (sem administrador).
/// Desligar apaga o valor; nada fica para trás.
/// </summary>
internal static class InicioComWindows
{
    private const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Nome = "RemessaVip";

    /// <summary>
    /// Falso em Debug e com <c>--dados</c> (teste): aí o programa nunca grava no registro do Windows.
    /// Definido pelo App ao abrir.
    /// </summary>
    public static bool Permitido { get; set; }

    public static bool Ligado()
    {
        using var run = Registry.CurrentUser.OpenSubKey(Chave);
        return run?.GetValue(Nome) is string;
    }

    public static void Aplicar(bool ligar)
    {
        if (!Permitido)
        {
            return;
        }

        using var run = Registry.CurrentUser.CreateSubKey(Chave);
        if (ligar && Environment.ProcessPath is { } exe)
        {
            run.SetValue(Nome, $"\"{exe}\"");
        }
        else
        {
            run.DeleteValue(Nome, throwOnMissingValue: false);
        }
    }
}
