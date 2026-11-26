using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace RemessaVip.App.Telao;

/// <summary>
/// Medalha do pódio em vetor: disco de metal com aro, coroa em cima e ramos de louro dos lados
/// (ouro, prata, bronze). Um reflexo passa pelo disco de tempos em tempos e a do 1º "respira".
/// Vaga: só o contorno, louro apagado.
/// </summary>
public sealed class Medalha : Canvas
{
    public static readonly DependencyProperty NumeroProperty = DependencyProperty.Register(
        nameof(Numero), typeof(int), typeof(Medalha), new PropertyMetadata(1, (d, _) => ((Medalha)d).Refazer()));

    public static readonly DependencyProperty VagaProperty = DependencyProperty.Register(
        nameof(Vaga), typeof(bool), typeof(Medalha), new PropertyMetadata(false, (d, _) => ((Medalha)d).Refazer()));

    public static readonly DependencyProperty TextoProperty = DependencyProperty.Register(
        nameof(Texto), typeof(string), typeof(Medalha), new PropertyMetadata("", (d, _) => ((Medalha)d).Refazer()));

    private const double Lado = 150;
    private const double CentroX = 75;
    private const double CentroY = 84;
    private const double RaioDoDisco = 50;
    private const double RaioDoLouro = 60;
    private const int ParesDeFolhas = 6;

    private static readonly Geometry Folha = Geometry.Parse("M 0,-13 C 7,-7 7,7 0,13 C -7,7 -7,-7 0,-13 Z");

    private readonly ScaleTransform _respira = new();

    /// <summary>Algo mudou e o desenho tem que ser refeito na próxima medição (já dentro da tela, com os recursos ao alcance).</summary>
    private bool _sujo = true;

    public Medalha()
    {
        Width = Lado;
        Height = Lado;
        RenderTransformOrigin = new Point(0.5, 0.55);
        RenderTransform = _respira;
    }

    public int Numero
    {
        get => (int)GetValue(NumeroProperty);
        set => SetValue(NumeroProperty, value);
    }

    public bool Vaga
    {
        get => (bool)GetValue(VagaProperty);
        set => SetValue(VagaProperty, value);
    }

    public string Texto
    {
        get => (string)GetValue(TextoProperty);
        set => SetValue(TextoProperty, value);
    }

    private void Refazer()
    {
        _sujo = true;
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (_sujo)
        {
            _sujo = false;
            Montar();
        }

        return base.MeasureOverride(constraint);
    }

    private void Montar()
    {
        Children.Clear();
        _respira.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        _respira.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        var (disco, aro) = Numero switch
        {
            1 => ("TMedalhaOuro", "TAroOuro"),
            2 => ("TMedalhaPrata", "TAroPrata"),
            _ => ("TMedalhaBronze", "TAroBronze"),
        };
        var pincelDoAro = (Brush)FindResource(aro);

        // Louro: um ramo à esquerda e o mesmo espelhado à direita
        Children.Add(Ramo(pincelDoAro, espelhado: false));
        Children.Add(Ramo(pincelDoAro, espelhado: true));

        var circulo = new Ellipse { Width = RaioDoDisco * 2, Height = RaioDoDisco * 2, StrokeThickness = 7 };
        Posicionar(circulo, CentroX - RaioDoDisco, CentroY - RaioDoDisco);
        var anel = new Ellipse
        {
            Width = (RaioDoDisco - 10) * 2,
            Height = (RaioDoDisco - 10) * 2,
            StrokeThickness = 2,
            Stroke = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)),
        };
        Posicionar(anel, CentroX - RaioDoDisco + 10, CentroY - RaioDoDisco + 10);

        var numero = new TextBlock
        {
            Text = Texto,
            Width = RaioDoDisco * 2,
            TextAlignment = TextAlignment.Center,
            FontSize = (double)FindResource("TTamanhoMedalha"),
            FontFamily = (FontFamily)FindResource("TFonteDisplay"),
        };
        Posicionar(numero, CentroX - RaioDoDisco, CentroY - 31);

        if (Vaga)
        {
            circulo.SetResourceReference(Shape.StrokeProperty, "TVaga");
            circulo.SetResourceReference(Shape.FillProperty, "TFundoCartao");
            anel.Visibility = Visibility.Collapsed;
            numero.SetResourceReference(TextBlock.ForegroundProperty, "TTextoSuave");
            foreach (var ramo in Children.OfType<Canvas>())
            {
                ramo.Opacity = 0.15;
            }

            Children.Add(circulo);
            Children.Add(numero);
            return;
        }

        circulo.Fill = (Brush)FindResource(disco);
        circulo.Stroke = pincelDoAro;
        numero.Foreground = (Brush)FindResource("TTextoMedalha");

        var coroa = new Path
        {
            Data = (Geometry)FindResource("TCoroa"),
            Fill = pincelDoAro,
            Stretch = Stretch.Uniform,
            Width = 46,
            Height = 32,
        };
        Posicionar(coroa, CentroX - 23, CentroY - RaioDoDisco - 34);

        Children.Add(coroa);
        Children.Add(circulo);
        Children.Add(anel);
        Children.Add(Reflexo());
        Children.Add(numero);

        if (Numero == 1 && AnimacoesDoTelao.Ligadas)
        {
            var respira = AnimacoesDoTelao.Enfeite(new DoubleAnimation(1, 1.05, TimeSpan.FromSeconds(1.6))
            {
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            });
            _respira.BeginAnimation(ScaleTransform.ScaleXProperty, respira);
            _respira.BeginAnimation(ScaleTransform.ScaleYProperty, respira);
        }
    }

    /// <summary>Pares de folhas ao longo de um arco, do pé da medalha até a altura da coroa.</summary>
    private static Canvas Ramo(Brush pincel, bool espelhado)
    {
        var ramo = new Canvas { Width = Lado, Height = Lado };
        if (espelhado)
        {
            ramo.RenderTransform = new ScaleTransform(-1, 1, CentroX, 0);
        }

        var caule = new Path
        {
            Stroke = pincel,
            StrokeThickness = 3,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Data = new PathGeometry([new PathFigure(
                PontoNoArco(100, RaioDoLouro),
                [new ArcSegment(PontoNoArco(232, RaioDoLouro), new Size(RaioDoLouro, RaioDoLouro), 0, false, SweepDirection.Clockwise, true)],
                false)]),
        };
        ramo.Children.Add(caule);

        for (var i = 0; i < ParesDeFolhas; i++)
        {
            var angulo = 110 + (i * 22.0);
            var tamanho = 1 - (i * 0.06);

            // Folha de fora inclinada para fora; folha de dentro, para dentro do aro.
            ramo.Children.Add(FolhaEm(pincel, angulo, RaioDoLouro + 8, angulo - 180 - 32, tamanho));
            ramo.Children.Add(FolhaEm(pincel, angulo + 8, RaioDoLouro - 7, angulo - 180 + 30, tamanho * 0.85));
        }

        return ramo;
    }

    private static Path FolhaEm(Brush pincel, double angulo, double raio, double giro, double tamanho)
    {
        var ponto = PontoNoArco(angulo, raio);
        var transformacao = new TransformGroup();
        transformacao.Children.Add(new ScaleTransform(tamanho, tamanho));
        transformacao.Children.Add(new RotateTransform(giro));
        transformacao.Children.Add(new TranslateTransform(ponto.X, ponto.Y));
        return new Path { Data = Folha, Fill = pincel, RenderTransform = transformacao };
    }

    private static Point PontoNoArco(double graus, double raio)
    {
        var radianos = graus * Math.PI / 180;
        return new Point(CentroX + (raio * Math.Cos(radianos)), CentroY + (raio * Math.Sin(radianos)));
    }

    /// <summary>Faixa de luz diagonal que atravessa o disco a cada ~5 s (recortada no círculo).</summary>
    private Canvas Reflexo()
    {
        var caixa = new Canvas
        {
            Width = Lado,
            Height = Lado,
            Clip = new EllipseGeometry(new Point(CentroX, CentroY), RaioDoDisco - 3, RaioDoDisco - 3),
            IsHitTestVisible = false,
        };
        if (!AnimacoesDoTelao.Ligadas)
        {
            return caixa;
        }

        var luz = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0));
        luz.GradientStops.Add(new GradientStop(Color.FromArgb(150, 255, 255, 255), 0.5));
        luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));
        var anda = new TranslateTransform();
        var faixa = new Rectangle { Width = 34, Height = 160, Fill = luz };
        var grupo = new TransformGroup();
        grupo.Children.Add(new RotateTransform(22, 17, 80));
        grupo.Children.Add(anda);
        faixa.RenderTransform = grupo;
        Posicionar(faixa, 0, CentroY - 80);
        caixa.Children.Add(faixa);

        var passada = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(5) };
        passada.KeyFrames.Add(new DiscreteDoubleKeyFrame(-40, TimeSpan.Zero));
        passada.KeyFrames.Add(new EasingDoubleKeyFrame(Lado, TimeSpan.FromSeconds(1.1), new SineEase { EasingMode = EasingMode.EaseInOut }));
        passada.KeyFrames.Add(new DiscreteDoubleKeyFrame(Lado, TimeSpan.FromSeconds(5)));

        // As três medalhas não brilham juntas: 1º, depois 2º, depois 3º.
        passada.BeginTime = TimeSpan.FromSeconds(0.5 * Numero);
        anda.BeginAnimation(TranslateTransform.XProperty, AnimacoesDoTelao.Enfeite(passada));
        return caixa;
    }

    private static void Posicionar(UIElement elemento, double x, double y)
    {
        SetLeft(elemento, x);
        SetTop(elemento, y);
    }
}
