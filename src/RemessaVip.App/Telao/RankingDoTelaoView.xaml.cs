using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RemessaVip.App.Telao;

/// <summary>
/// O ranking no Telão. Além do que o XAML desenha, aqui ficam as animações que dependem de onde cada
/// linha está na tela:
/// <list type="bullet">
/// <item>troca de lugar: as posições são fixas e só o conteúdo muda; cada conteúdo novo começa desenhado
/// no lugar antigo e desliza até o novo (quem sobe, devagar e por cima; quem desce, mais rápido);</item>
/// <item>festa: quem chega ao pódio solta etiquetas;</item>
/// <item>entrada em cascata ao abrir, reflexo descendo pela lista e enfeites do título.</item>
/// </list>
/// Nada disso muda dado nem texto: é só desenho (regra de fronteira 1).
/// </summary>
public partial class RankingDoTelaoView : UserControl
{
    /// <summary>Quem sobe 1 posição leva ~1,3 s; cada posição a mais soma um pouco, até 2,2 s.</summary>
    private static readonly TimeSpan SubidaMinima = TimeSpan.FromSeconds(1.3);
    private static readonly TimeSpan SubidaMaxima = TimeSpan.FromSeconds(2.2);
    private static readonly TimeSpan PorPosicaoAMais = TimeSpan.FromSeconds(0.1);
    private static readonly TimeSpan Descida = TimeSpan.FromSeconds(1.0);
    private static readonly TimeSpan AtrasoDaDescida = TimeSpan.FromSeconds(0.12);
    private static readonly TimeSpan IntervaloDaOnda = TimeSpan.FromSeconds(11);

    /// <summary>Curva da viagem: arranca macio, corre no meio e pousa devagar.</summary>
    private static readonly KeySpline CurvaDaViagem = new(0.6, 0, 0.15, 1);

    private static readonly Color[] CoresDaFesta =
    [
        Color.FromRgb(0xEB, 0xBB, 0x4A), Color.FromRgb(0xF2, 0xA9, 0xA0), Color.FromRgb(0xFF, 0xF3, 0xD6), Color.FromRgb(0xE5, 0x8C, 0x84),
    ];

    private readonly Random _sorteio = new(7);
    private readonly DispatcherTimer _onda = new() { Interval = IntervaloDaOnda };
    private TelaoViewModel? _viewModel;

    public RankingDoTelaoView()
    {
        InitializeComponent();
        _onda.Tick += (_, _) => Onda();
        Loaded += (_, _) => AoAbrir();
        Unloaded += (_, _) => AoFechar();
    }

    private void AoAbrir()
    {
        _viewModel = DataContext as TelaoViewModel;
        if (_viewModel is null || !AnimacoesDoTelao.Ligadas)
        {
            return;
        }

        _viewModel.Reordenou += AoReordenar;
        AnimarTitulo();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, Entrada);
        _onda.Start();
    }

    // O ViewModel vive mais que a janela (o Telão abre e fecha): sem largar o evento, a janela velha ficaria presa.
    private void AoFechar()
    {
        _onda.Stop();
        if (_viewModel is not null)
        {
            _viewModel.Reordenou -= AoReordenar;
        }
    }

    private void AoReordenar(IReadOnlyList<MovimentoNoTelao> movimentos) =>

        // Espera as linhas receberem o conteúdo novo antes de medir.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Animar(movimentos));

    private int TotalDePosicoes => _viewModel is null ? 0 : _viewModel.Podio.Count + _viewModel.Lista.Count + _viewModel.QuaseLa.Count;

    private (ItemsControl Lista, FrameworkElement? Recipiente) Lugar(int numero)
    {
        var podio = _viewModel?.Podio.Count ?? 0;
        var premiada = podio + (_viewModel?.Lista.Count ?? 0);
        var (lista, indice) = numero <= podio ? (ListaDoPodio, numero - 1)
            : numero <= premiada ? (ListaPremiada, numero - podio - 1)
            : (ListaQuaseLa, numero - premiada - 1);
        return (lista, lista.ItemContainerGenerator.ContainerFromIndex(indice) as FrameworkElement);
    }

    private Point Centro(FrameworkElement recipiente) =>
        recipiente.TransformToAncestor(Raiz).Transform(new Point(recipiente.ActualWidth / 2, recipiente.ActualHeight / 2));

    private void Animar(IReadOnlyList<MovimentoNoTelao> movimentos)
    {
        // Para o que ainda estiver correndo e mede os lugares sem deslocamento.
        for (var n = 1; n <= TotalDePosicoes; n++)
        {
            if (Lugar(n).Recipiente is { } recipiente)
            {
                Parar(recipiente);
            }
        }

        UpdateLayout();
        var centros = new Dictionary<int, Point>();
        for (var n = 1; n <= TotalDePosicoes; n++)
        {
            if (Lugar(n).Recipiente is { } recipiente)
            {
                centros[n] = Centro(recipiente);
            }
        }

        foreach (var movimento in movimentos.OrderBy(m => m.Subiu))
        {
            var (lista, recipiente) = Lugar(movimento.Para);
            if (recipiente is null || !centros.TryGetValue(movimento.Para, out var destino))
            {
                continue;
            }

            // Quem entra no Telão vem de baixo da tela.
            var origemY = movimento.De is { } de && centros.TryGetValue(de, out var origem) ? origem.Y : ActualHeight + 80;
            var distancia = origemY - destino.Y;
            if (movimento.Subiu)
            {
                var saltos = (movimento.De ?? (TotalDePosicoes + 1)) - movimento.Para;
                var duracao = SubidaMinima + (PorPosicaoAMais * (saltos - 1));
                duracao = duracao > SubidaMaxima ? SubidaMaxima : duracao;
                Subir(lista, recipiente, distancia, duracao, entrando: movimento.De is null);

                if (movimento.Para <= (_viewModel?.Podio.Count ?? 0))
                {
                    var quando = new DispatcherTimer { Interval = duracao * 0.85 };
                    quando.Tick += (_, _) =>
                    {
                        quando.Stop();
                        Estourar(Centro(recipiente), movimento.Para == 1 ? 46 : 28);
                    };
                    quando.Start();
                }
            }
            else
            {
                Descer(recipiente, distancia);
            }
        }
    }

    private static (ScaleTransform Escala, TranslateTransform Desloca) Transformacoes(FrameworkElement recipiente)
    {
        if (recipiente.RenderTransform is TransformGroup { Children: [ScaleTransform escala, TranslateTransform desloca] })
        {
            return (escala, desloca);
        }

        var novaEscala = new ScaleTransform();
        var novoDesloca = new TranslateTransform();
        var grupo = new TransformGroup();
        grupo.Children.Add(novaEscala);
        grupo.Children.Add(novoDesloca);
        recipiente.RenderTransformOrigin = new Point(0.5, 0.5);
        recipiente.RenderTransform = grupo;
        return (novaEscala, novoDesloca);
    }

    private static void Parar(FrameworkElement recipiente)
    {
        var (escala, desloca) = Transformacoes(recipiente);
        desloca.BeginAnimation(TranslateTransform.YProperty, null);
        desloca.BeginAnimation(TranslateTransform.XProperty, null);
        escala.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        escala.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        recipiente.BeginAnimation(OpacityProperty, null);
        desloca.Y = 0;
        desloca.X = 0;
        recipiente.Opacity = 1;
        Panel.SetZIndex(recipiente, 0);
    }

    /// <summary>
    /// Quem subiu: viaja por cima de todos, cresce um pouco no meio do caminho, passa 10 px do lugar e
    /// assenta. Quem entrou agora no Telão também aparece (vem de baixo, ganhando opacidade).
    /// </summary>
    private static void Subir(ItemsControl lista, FrameworkElement recipiente, double distancia, TimeSpan duracao, bool entrando)
    {
        var (escala, desloca) = Transformacoes(recipiente);
        Panel.SetZIndex(recipiente, 10);
        Panel.SetZIndex(lista, 10);

        var viagem = new DoubleAnimationUsingKeyFrames { Duration = duracao };
        viagem.KeyFrames.Add(new DiscreteDoubleKeyFrame(distancia, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        viagem.KeyFrames.Add(new SplineDoubleKeyFrame(-10, KeyTime.FromPercent(0.84), CurvaDaViagem));
        viagem.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1), new SineEase { EasingMode = EasingMode.EaseInOut }));
        viagem.Completed += (_, _) =>
        {
            Panel.SetZIndex(recipiente, 0);
            Panel.SetZIndex(lista, 0);
        };

        var cresce = new DoubleAnimationUsingKeyFrames { Duration = duracao };
        cresce.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromPercent(0)));
        cresce.KeyFrames.Add(new SplineDoubleKeyFrame(1.05, KeyTime.FromPercent(0.35), new KeySpline(0.3, 0, 0.3, 1)));
        cresce.KeyFrames.Add(new SplineDoubleKeyFrame(1, KeyTime.FromPercent(1), new KeySpline(0.4, 0, 0.2, 1)));

        desloca.BeginAnimation(TranslateTransform.YProperty, viagem);
        escala.BeginAnimation(ScaleTransform.ScaleXProperty, cresce);
        escala.BeginAnimation(ScaleTransform.ScaleYProperty, cresce);
        if (entrando)
        {
            recipiente.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duracao * 0.6));
        }
    }

    /// <summary>Quem foi empurrado para baixo: desliza um instante depois, sem chamar atenção.</summary>
    private static void Descer(FrameworkElement recipiente, double distancia)
    {
        var (_, desloca) = Transformacoes(recipiente);
        var viagem = new DoubleAnimationUsingKeyFrames { Duration = AtrasoDaDescida + Descida };
        viagem.KeyFrames.Add(new DiscreteDoubleKeyFrame(distancia, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        viagem.KeyFrames.Add(new DiscreteDoubleKeyFrame(distancia, KeyTime.FromTimeSpan(AtrasoDaDescida)));
        viagem.KeyFrames.Add(new SplineDoubleKeyFrame(0, KeyTime.FromTimeSpan(AtrasoDaDescida + Descida), new KeySpline(0.45, 0, 0.2, 1)));
        desloca.BeginAnimation(TranslateTransform.YProperty, viagem);
    }

    /// <summary>Etiquetas coloridas estouram do cartão e caem com "gravidade", girando.</summary>
    private void Estourar(Point centro, int quantidade)
    {
        var forma = (Geometry)FindResource("TEtiqueta");
        for (var i = 0; i < quantidade; i++)
        {
            var angulo = _sorteio.NextDouble() * Math.PI * 2;
            var forca = 260 + (_sorteio.NextDouble() * 380);
            var dx = Math.Cos(angulo) * forca;
            var sobe = (Math.Sin(angulo) * forca * 0.6) - 220;
            var duracao = TimeSpan.FromSeconds(1.6 + (_sorteio.NextDouble() * 0.6));

            var gira = new RotateTransform(_sorteio.NextDouble() * 360);
            var anda = new TranslateTransform();
            var grupo = new TransformGroup();
            grupo.Children.Add(gira);
            grupo.Children.Add(anda);
            var tamanho = 26 + (_sorteio.NextDouble() * 22);
            var etiqueta = new Path
            {
                Data = forma,
                Fill = new SolidColorBrush(CoresDaFesta[i % CoresDaFesta.Length]),
                Stretch = Stretch.Uniform,
                Width = tamanho,
                Height = tamanho * 0.6,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = grupo,
            };
            Canvas.SetLeft(etiqueta, centro.X - (tamanho / 2));
            Canvas.SetTop(etiqueta, centro.Y - (tamanho * 0.3));
            Festa.Children.Add(etiqueta);

            anda.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, dx, duracao) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            var queda = new DoubleAnimationUsingKeyFrames { Duration = duracao };
            queda.KeyFrames.Add(new EasingDoubleKeyFrame(sobe, KeyTime.FromPercent(0.3), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
            queda.KeyFrames.Add(new EasingDoubleKeyFrame(sobe + 760, KeyTime.FromPercent(1), new QuadraticEase { EasingMode = EasingMode.EaseIn }));
            anda.BeginAnimation(TranslateTransform.YProperty, queda);
            gira.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(gira.Angle, gira.Angle + ((_sorteio.Next(2) == 0 ? -1 : 1) * 540), duracao));

            var some = new DoubleAnimationUsingKeyFrames { Duration = duracao };
            some.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromPercent(0)));
            some.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.65)));
            some.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            some.Completed += (_, _) => Festa.Children.Remove(etiqueta);
            etiqueta.BeginAnimation(OpacityProperty, some);
        }
    }

    /// <summary>Ao abrir o Telão, as linhas entram em cascata, da direita, uma depois da outra.</summary>
    private void Entrada()
    {
        for (var n = 1; n <= TotalDePosicoes; n++)
        {
            if (Lugar(n).Recipiente is not { } recipiente)
            {
                continue;
            }

            var (_, desloca) = Transformacoes(recipiente);
            var atraso = TimeSpan.FromMilliseconds(60 * n);
            var duracao = TimeSpan.FromSeconds(0.7);
            var entra = new DoubleAnimationUsingKeyFrames { Duration = atraso + duracao };
            entra.KeyFrames.Add(new DiscreteDoubleKeyFrame(90, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            entra.KeyFrames.Add(new DiscreteDoubleKeyFrame(90, KeyTime.FromTimeSpan(atraso)));
            entra.KeyFrames.Add(new SplineDoubleKeyFrame(0, KeyTime.FromTimeSpan(atraso + duracao), new KeySpline(0.2, 0.8, 0.2, 1)));
            desloca.BeginAnimation(TranslateTransform.XProperty, entra);

            var aparece = new DoubleAnimationUsingKeyFrames { Duration = atraso + duracao };
            aparece.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            aparece.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(atraso)));
            aparece.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(atraso + duracao)));
            recipiente.BeginAnimation(OpacityProperty, aparece);
        }
    }

    /// <summary>Uma faixa de luz desce pela lista, linha a linha (lembra a quem olha que o ranking está vivo).</summary>
    private void Onda()
    {
        var cor = (Color)FindResource("TCorReflexo");
        for (var n = 1; n <= TotalDePosicoes; n++)
        {
            if (Lugar(n).Recipiente is not ContentPresenter recipiente
                || recipiente.ContentTemplate?.FindName("Reflexo", recipiente) is not Border reflexo)
            {
                continue;
            }

            var anda = new TranslateTransform(-1, 0);
            var luz = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5), RelativeTransform = anda };
            luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, cor.R, cor.G, cor.B), 0.38));
            luz.GradientStops.Add(new GradientStop(Color.FromArgb(0x26, cor.R, cor.G, cor.B), 0.5));
            luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, cor.R, cor.G, cor.B), 0.62));
            reflexo.Background = luz;
            var passa = new DoubleAnimation(-1, 1, TimeSpan.FromSeconds(1.1))
            {
                BeginTime = TimeSpan.FromMilliseconds(70 * n),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Timeline.SetDesiredFrameRate(passa, AnimacoesDoTelao.QuadrosDosEnfeites);
            anda.BeginAnimation(TranslateTransform.XProperty, passa);
        }
    }

    private void AnimarTitulo()
    {
        var suave = new SineEase { EasingMode = EasingMode.EaseInOut };
        FlutuarCoroa.BeginAnimation(TranslateTransform.YProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(0, -7, TimeSpan.FromSeconds(2.2)) { AutoReverse = true, EasingFunction = suave }));
        PularSeta.BeginAnimation(TranslateTransform.YProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(2, -4, TimeSpan.FromSeconds(0.7)) { AutoReverse = true, EasingFunction = suave }));

        var reflexo = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(7) };
        reflexo.KeyFrames.Add(new DiscreteDoubleKeyFrame(-1.2, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        reflexo.KeyFrames.Add(new EasingDoubleKeyFrame(1.2, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.6)), suave));
        reflexo.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.2, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(7))));
        AndarReflexoDoMes.BeginAnimation(TranslateTransform.XProperty, AnimacoesDoTelao.Enfeite(reflexo));
    }
}
