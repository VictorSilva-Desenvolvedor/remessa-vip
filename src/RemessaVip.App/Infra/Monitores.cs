using System.Runtime.InteropServices;
using RemessaVip.Core.Regras;

namespace RemessaVip.App.Infra;

/// <summary>
/// Lista os monitores e posiciona janelas por pixel físico (Win32). O WPF não enumera monitores e
/// trabalha em DIPs; com escalas diferentes por monitor, posicionar em pixels é o que funciona.
/// </summary>
internal static partial class Monitores
{
    public sealed record Monitor(MonitorDisponivel Dados, int X, int Y);

    public static IReadOnlyList<Monitor> Listar()
    {
        var lista = new List<Monitor>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (handle, _, _, _) =>
        {
            var info = new MonitorInfoEx { Tamanho = Marshal.SizeOf<MonitorInfoEx>() };
            if (GetMonitorInfo(handle, ref info))
            {
                var r = info.Area;
                var principal = (info.Flags & MonitorinfofPrimary) != 0;
                lista.Add(new Monitor(new MonitorDisponivel(info.Dispositivo, principal, r.Direita - r.Esquerda, r.Baixo - r.Topo), r.Esquerda, r.Topo));
            }

            return true;
        }, IntPtr.Zero);
        return lista;
    }

    /// <summary>Ocupa o monitor inteiro, sem roubar o foco do Balcão.</summary>
    public static void OcuparMonitor(IntPtr janela, Monitor monitor) =>
        OcuparRetangulo(janela, monitor.X, monitor.Y, monitor.Dados.Largura, monitor.Dados.Altura);

    /// <summary>Posiciona a janela em pixels físicos (funciona com escala diferente por monitor).</summary>
    public static void OcuparRetangulo(IntPtr janela, int x, int y, int largura, int altura) =>
        SetWindowPos(janela, IntPtr.Zero, x, y, largura, altura, SwpNoZOrder | SwpNoActivate | SwpFrameChanged);

    /// <summary>
    /// Janela que nunca recebe foco nem aparece no Alt+Tab: clicar no Telão sem querer não tira o
    /// teclado do Balcão (regra de fronteira 5).
    /// </summary>
    public static void NuncaAtivar(IntPtr janela)
    {
        var estilo = GetWindowLongPtr(janela, GwlExstyle);
        SetWindowLongPtr(janela, GwlExstyle, estilo | WsExNoactivate | WsExToolwindow);
    }

    private const int GwlExstyle = -20;
    private const nint WsExNoactivate = 0x08000000;
    private const nint WsExToolwindow = 0x00000080;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const uint MonitorinfofPrimary = 1;

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr retangulo, IntPtr dado);

    [StructLayout(LayoutKind.Sequential)]
    private struct Retangulo
    {
        public int Esquerda;
        public int Topo;
        public int Direita;
        public int Baixo;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int Tamanho;
        public Retangulo Area;
        public Retangulo AreaDeTrabalho;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Dispositivo;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr dado);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfoEx info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr janela, IntPtr depoisDe, int x, int y, int largura, int altura, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(IntPtr janela, int indice);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(IntPtr janela, int indice, nint valor);
}
