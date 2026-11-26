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

    public static bool Ligado()
    {
        using var run = Registry.CurrentUser.OpenSubKey(Chave);
        return run?.GetValue(Nome) is string;
    }

    public static void Aplicar(bool ligar)
    {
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
