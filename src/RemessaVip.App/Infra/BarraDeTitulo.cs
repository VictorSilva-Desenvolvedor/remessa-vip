using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RemessaVip.App.Infra;

/// <summary>
/// Barra de título escura, na cor da barra lateral (#0A0A0C), em vez da clara do Windows. Windows 11
/// aceita cor própria; o Windows 10 (20H1+) só o modo escuro. Em versões sem suporte nada muda.
/// </summary>
internal static class BarraDeTitulo
{
    private const int DwmwaUsarModoEscuro = 20;
    private const int DwmwaCorDaBorda = 34;
    private const int DwmwaCorDaLegenda = 35;
    private const int DwmwaCorDoTexto = 36;

    // COLORREF é 0x00BBGGRR.
    private const int Lateral = 0x000C0A0A;
    private const int Borda = 0x002F2A2A;
    private const int Texto = 0x00E4EBEE;

    /// <summary>Chame no construtor da janela, antes de ela aparecer.</summary>
    public static void Escurecer(Window janela)
    {
        janela.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(janela).Handle;
            Definir(hwnd, DwmwaUsarModoEscuro, 1);
            Definir(hwnd, DwmwaCorDaLegenda, Lateral);
            Definir(hwnd, DwmwaCorDaBorda, Borda);
            Definir(hwnd, DwmwaCorDoTexto, Texto);
        };
    }

    private static void Definir(IntPtr hwnd, int atributo, int valor) =>
        _ = DwmSetWindowAttribute(hwnd, atributo, ref valor, sizeof(int));

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamanho);
}
