using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace RemessaVip.App.Telao;

/// <summary>
/// Fundo do Telão (RN-53): degradê da paleta, duas luzes passeando devagar e etiquetas caindo, girando e
/// balançando como papel. Tudo em vetor (o equivalente WPF de um SVG animado) e com as cores lidas da
/// paleta por DynamicResource, então trocar o fundo nas Configurações não recria nada.
/// Com <see cref="AnimacoesDoTelao.Ligadas"/> desligado, as etiquetas ficam paradas em posições fixas.
/// </summary>
public sealed class FundoAnimado : Canvas
{
    public const double Largura = 1080;
    public const double Altura = 1920;

    private const int QuantidadeDeEtiquetas = 26;
    private const double LarguraDaEtiqueta = 108;
    private const double AlturaDaEtiqueta = 64;

    // Semente fixa: a "chuva" é sempre a mesma, o que deixa as imagens geradas comparáveis entre versões.
    private const int Semente = 20261126;

    private static readonly string[] CoresDasEtiquetas = ["TEtiquetaA", "TEtiquetaB", "TEtiquetaC"];

    public FundoAnimado()
    {
        Width = Largura;
        Height = Altura;
        ClipToBounds = true;
        IsHitTestVisible = false;

        var pagina = new Rectangle { Width = Largura, Height = Altura };
        pagina.SetResourceReference(Shape.FillProperty, "TFundoPagina");
        Children.Add(pagina);

        Children.Add(Luz("TBrilhoA", 1150, -320, -300, 240, 170, 26));
        Children.Add(Luz("TBrilhoB", 1050, 420, 1150, -280, -220, 33));

        var sorteio = new Random(Semente);
        for (var i = 0; i < QuantidadeDeEtiquetas; i++)
        {
            Children.Add(Etiqueta(sorteio, i));
        }
    }

    private static Ellipse Luz(string pincel, double diametro, double x, double y, double andaX, double andaY, double segundos)
    {
        var deslocamento = new TranslateTransform();
        var luz = new Ellipse { Width = diametro, Height = diametro, RenderTransform = deslocamento };
        luz.SetResourceReference(Shape.FillProperty, pincel);
        SetLeft(luz, x);
        SetTop(luz, y);

        if (AnimacoesDoTelao.Ligadas)
        {
            var suave = new SineEase { EasingMode = EasingMode.EaseInOut };
            var duracao = TimeSpan.FromSeconds(segundos);
            deslocamento.BeginAnimation(TranslateTransform.XProperty, AnimacoesDoTelao.Enfeite(
                new DoubleAnimation(0, andaX, duracao) { AutoReverse = true, EasingFunction = suave }));
            deslocamento.BeginAnimation(TranslateTransform.YProperty, AnimacoesDoTelao.Enfeite(
                new DoubleAnimation(0, andaY, duracao * 1.3) { AutoReverse = true, EasingFunction = suave }));
        }

        return luz;
    }

    /// <summary>
    /// Uma etiqueta: maiores caem mais rápido e mais opacas (estão "mais perto"), o que dá profundidade.
    /// Cai em linha reta, gira devagar, balança de lado e "vira" (escala X), como papel no ar.
    /// </summary>
    private static Canvas Etiqueta(Random sorteio, int indice)
    {
        var escala = 0.45 + (sorteio.NextDouble() * 0.85);
        var x = (sorteio.NextDouble() * (Largura + 120)) - 60;
        var queda = TimeSpan.FromSeconds(36 - (escala * 14) + (sorteio.NextDouble() * 6));
        var giroInicial = sorteio.NextDouble() * 360;
        var giro = (sorteio.Next(2) == 0 ? -1 : 1) * (90 + (sorteio.NextDouble() * 180));
        var balanco = 20 + (sorteio.NextDouble() * 50);
        var periodoDoBalanco = TimeSpan.FromSeconds(3 + (sorteio.NextDouble() * 3));
        var periodoDaVirada = TimeSpan.FromSeconds(2.4 + (sorteio.NextDouble() * 2.6));
        var jaCaiu = sorteio.NextDouble();

        var corpo = new Path();
        corpo.SetResourceReference(Path.DataProperty, "TEtiqueta");
        corpo.SetResourceReference(Shape.FillProperty, CoresDasEtiquetas[indice % CoresDasEtiquetas.Length]);
        var barras = new Path();
        barras.SetResourceReference(Path.DataProperty, "TEtiquetaBarras");
        barras.SetResourceReference(Shape.FillProperty, "TEtiquetaDetalhe");

        var virada = new ScaleTransform(escala, escala);
        var rotacao = new RotateTransform(giroInicial);
        var posicao = new TranslateTransform(x, -AlturaDaEtiqueta);
        var transformacoes = new TransformGroup();
        transformacoes.Children.Add(virada);
        transformacoes.Children.Add(rotacao);
        transformacoes.Children.Add(posicao);

        var etiqueta = new Canvas
        {
            Width = LarguraDaEtiqueta,
            Height = AlturaDaEtiqueta,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = transformacoes,
            Opacity = 0.55 + (escala * 0.35),

            // Cada etiqueta vira uma imagem na placa de vídeo: girar e mover sai quase de graça.
            CacheMode = new BitmapCache { RenderAtScale = 1.5 },
        };
        etiqueta.Children.Add(corpo);
        etiqueta.Children.Add(barras);

        const double Topo = -160;
        const double Chao = Altura + 160;
        if (!AnimacoesDoTelao.Ligadas)
        {
            posicao.Y = Topo + (jaCaiu * (Chao - Topo));
            return etiqueta;
        }

        // BeginTime negativo: cada etiqueta começa no meio da queda, então a tela já abre cheia.
        posicao.BeginAnimation(TranslateTransform.YProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(Topo, Chao, queda) { BeginTime = -(queda * jaCaiu) }));
        rotacao.BeginAnimation(RotateTransform.AngleProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(giroInicial, giroInicial + giro, queda) { BeginTime = -(queda * jaCaiu) }));
        posicao.BeginAnimation(TranslateTransform.XProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(x - balanco, x + balanco, periodoDoBalanco)
            {
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                BeginTime = -(periodoDoBalanco * jaCaiu),
            }));
        virada.BeginAnimation(ScaleTransform.ScaleXProperty, AnimacoesDoTelao.Enfeite(
            new DoubleAnimation(escala, escala * 0.3, periodoDaVirada)
            {
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                BeginTime = -(periodoDaVirada * jaCaiu),
            }));
        return etiqueta;
    }
}
