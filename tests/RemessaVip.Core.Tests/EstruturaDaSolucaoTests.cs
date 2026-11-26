using RemessaVip.Core.Dominio;

namespace RemessaVip.Core.Tests;

public class EstruturaDaSolucaoTests
{
    [Fact]
    public void Core_e_referenciado_e_nao_depende_de_WPF()
    {
        var assembly = typeof(Competencia).Assembly;

        var referencias = assembly.GetReferencedAssemblies().Select(a => a.Name);

        Assert.Equal("RemessaVip.Core", assembly.GetName().Name);
        Assert.DoesNotContain(referencias, nome =>
            nome is "PresentationFramework" or "PresentationCore" or "WindowsBase");
    }
}
