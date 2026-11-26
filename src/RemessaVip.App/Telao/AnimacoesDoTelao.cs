using System.Windows;
using System.Windows.Media.Animation;
using RemessaVip.Core.Dominio;

namespace RemessaVip.App.Telao;

/// <summary>
/// Chave geral das animações contínuas do Telão (fundo, brilhos, flutuar). Desligada ao desenhar PNG
/// (<see cref="RenderizacaoDoTelao"/>): a imagem sai parada e igual toda vez.
/// </summary>
public static class AnimacoesDoTelao
{
    /// <summary>Enfeites (fundo, reflexos) a 30 quadros por segundo: suave a 3 m e leve para o PC do balcão.</summary>
    public const int QuadrosDosEnfeites = 30;

    public static bool Ligadas { get; set; } = true;

    /// <summary>Uma animação de enfeite: repete para sempre, a 30 quadros, sem segurar nada no fim.</summary>
    public static T Enfeite<T>(T animacao) where T : Timeline
    {
        Timeline.SetDesiredFrameRate(animacao, QuadrosDosEnfeites);
        animacao.RepeatBehavior = RepeatBehavior.Forever;
        return animacao;
    }
}

/// <summary>Troca as cores do Telão conforme o fundo escolhido (RN-53).</summary>
public static class PaletasDoTelao
{
    private const string Pasta = "/Telao/Paletas/";

    public static void Aplicar(FrameworkElement raiz, FundoDoTelao fundo)
    {
        var endereco = new Uri($"pack://application:,,,{Pasta}{fundo}.xaml");
        var dicionarios = raiz.Resources.MergedDictionaries;
        var atual = dicionarios.FirstOrDefault(d => d.Source?.OriginalString.Contains(Pasta, StringComparison.Ordinal) == true);
        if (atual?.Source == endereco)
        {
            return;
        }

        if (atual is not null)
        {
            dicionarios.Remove(atual);
        }

        dicionarios.Add(new ResourceDictionary { Source = endereco });
    }
}
