using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace RemessaVip.App.Telao;

public partial class LogoJasmine : UserControl
{
    public LogoJasmine()
    {
        InitializeComponent();
        if (!AnimacoesDoTelao.Ligadas)
        {
            return;
        }

        // As pétalas balançam fora de compasso, como tecido; o nome "acende" devagar.
        RotateTransform[] petalas = [P1, P2, P3, P4, P5, P6, P7];
        for (var i = 0; i < petalas.Length; i++)
        {
            var angulo = petalas[i].Angle;
            petalas[i].BeginAnimation(RotateTransform.AngleProperty, AnimacoesDoTelao.Enfeite(
                new DoubleAnimation(angulo - 3, angulo + 3, TimeSpan.FromSeconds(2.2 + (i * 0.17)))
                {
                    AutoReverse = true,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                }));
        }

        Brilho.BeginAnimation(DropShadowEffect.OpacityProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(0.25, 0.8, TimeSpan.FromSeconds(2.6))
            {
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            }));
    }
}
