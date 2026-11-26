using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace RemessaVip.App.Telao;

public partial class Transportadoras : UserControl
{
    /// <summary>Um reflexo atravessa os quatro selos em sequência a cada 9 s.</summary>
    private static readonly TimeSpan Ciclo = TimeSpan.FromSeconds(9);

    public Transportadoras()
    {
        InitializeComponent();
        if (!AnimacoesDoTelao.Ligadas)
        {
            return;
        }

        Border[] selos = [SeloLoggi, SeloJeT, SeloShopee, SeloTikTok];
        for (var i = 0; i < selos.Length; i++)
        {
            Refletir(selos[i], TimeSpan.FromSeconds(1 + (i * 0.35)));
        }
    }

    private static void Refletir(Border selo, TimeSpan atraso)
    {
        var luz = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0));
        luz.GradientStops.Add(new GradientStop(Color.FromArgb(140, 255, 255, 255), 0.5));
        luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));

        var anda = new TranslateTransform(-60, 0);
        var grupo = new TransformGroup();
        grupo.Children.Add(new SkewTransform(-20, 0));
        grupo.Children.Add(anda);
        var faixa = new Rectangle { Width = 34, Fill = luz, RenderTransform = grupo, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false };

        // O conteúdo de cada selo vira a camada de baixo de uma Grid com o reflexo por cima.
        var conteudo = selo.Child;
        selo.Child = null;
        var camadas = new Grid();
        camadas.Children.Add(conteudo);
        camadas.Children.Add(faixa);
        selo.Child = camadas;

        var passada = new DoubleAnimationUsingKeyFrames { Duration = Ciclo, BeginTime = atraso };
        passada.KeyFrames.Add(new DiscreteDoubleKeyFrame(-60, TimeSpan.Zero));
        passada.KeyFrames.Add(new EasingDoubleKeyFrame(170, TimeSpan.FromSeconds(0.9), new SineEase { EasingMode = EasingMode.EaseInOut }));
        passada.KeyFrames.Add(new DiscreteDoubleKeyFrame(170, Ciclo));
        anda.BeginAnimation(TranslateTransform.XProperty, AnimacoesDoTelao.Enfeite(passada));
    }
}
