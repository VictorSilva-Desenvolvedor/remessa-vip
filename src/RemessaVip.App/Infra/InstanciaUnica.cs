using System.Threading;

namespace RemessaVip.App.Infra;

/// <summary>
/// Garante um só Remessa VIP aberto (docs/04-arquitetura.md). Quem abre de novo só avisa a
/// instância que já está rodando, que traz o Balcão para a frente.
/// </summary>
internal sealed class InstanciaUnica : IDisposable
{
    private const string NomeMutex = @"Local\RemessaVip.InstanciaUnica";
    private const string NomeSinal = @"Local\RemessaVip.TrazerParaFrente";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _sinal;
    private readonly RegisteredWaitHandle? _espera;

    private InstanciaUnica(Mutex mutex, EventWaitHandle sinal, Action aoPedirParaAparecer)
    {
        _mutex = mutex;
        _sinal = sinal;
        _espera = ThreadPool.RegisterWaitForSingleObject(
            _sinal, (_, _) => aoPedirParaAparecer(), state: null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>
    /// Devolve a instância se este é o primeiro processo; senão sinaliza o primeiro e devolve <c>null</c>.
    /// </summary>
    public static InstanciaUnica? Tentar(Action aoPedirParaAparecer)
    {
        var mutex = new Mutex(initiallyOwned: true, NomeMutex, out var primeiro);
        var sinal = new EventWaitHandle(false, EventResetMode.AutoReset, NomeSinal);
        if (primeiro)
        {
            return new InstanciaUnica(mutex, sinal, aoPedirParaAparecer);
        }

        sinal.Set();
        sinal.Dispose();
        mutex.Dispose();
        return null;
    }

    public void Dispose()
    {
        _espera?.Unregister(null);
        _sinal.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
