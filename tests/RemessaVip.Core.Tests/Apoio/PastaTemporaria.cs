namespace RemessaVip.Core.Tests.Apoio;

/// <summary>Pasta de dados descartável para cada teste.</summary>
internal sealed class PastaTemporaria : IDisposable
{
    public PastaTemporaria()
    {
        Caminho = Path.Combine(Path.GetTempPath(), "RemessaVipTestes", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Caminho);
    }

    public string Caminho { get; }

    public string Arquivo(params string[] partes) => Path.Combine([Caminho, .. partes]);

    public void Escrever(string conteudo, params string[] partes)
    {
        var caminho = Arquivo(partes);
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        File.WriteAllText(caminho, conteudo);
    }

    public void Dispose()
    {
        if (Directory.Exists(Caminho))
        {
            Directory.Delete(Caminho, recursive: true);
        }
    }
}
