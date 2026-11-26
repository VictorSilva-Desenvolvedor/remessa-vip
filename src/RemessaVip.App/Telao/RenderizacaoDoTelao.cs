using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RemessaVip.App.Infra;
using RemessaVip.Core;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Telao;

/// <summary>
/// Desenha o Telão em PNG (1080×1920) sem mostrar janela: serve para revisar o visual sem ocupar
/// a tela de ninguém e para os prints do manual. Lê os dados, mas nunca grava nada.
/// </summary>
internal static class RenderizacaoDoTelao
{
    public static int Gerar(string pastaDados, string pastaSaida)
    {
        try
        {
            var relogio = TimeProvider.System;
            var servico = new ServicoDeRanking(new SomenteLeitura(new RepositorioJson(pastaDados, relogio)), relogio);
            servico.Iniciar();
            var viewModel = new TelaoViewModel(servico, animar: false);

            // A tela de campeões só aparece nos primeiros dias do mês; aqui ela é desenhada sempre.
            var anterior = servico.ResultadoDe(servico.Painel.Competencia.Anterior).ResultadoFinal;
            viewModel.Atualizar(servico.Painel with { CampeoesDoMesAnterior = anterior });

            Directory.CreateDirectory(pastaSaida);
            Salvar(new RankingDoTelaoView { DataContext = viewModel }, Path.Combine(pastaSaida, "telao-ranking.png"));
            Salvar(new CampeoesDoTelaoView { DataContext = viewModel }, Path.Combine(pastaSaida, "telao-campeoes.png"));
            return 0;
        }
        catch (Exception erro) when (erro is DadosInvalidosException or IOException)
        {
            RegistroDeErros.Anotar(pastaSaida, erro);
            return 1;
        }
    }

    private static void Salvar(FrameworkElement tela, string arquivo)
    {
        const int Largura = 1080;
        const int Altura = 1920;

        // Mesmo fundo da janela de verdade.
        var fundo = new System.Windows.Controls.Grid { Width = Largura, Height = Altura };
        fundo.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/RemessaVip.App;component/Telao/TemaTelao.xaml"),
        });
        fundo.SetResourceReference(System.Windows.Controls.Panel.BackgroundProperty, "TFundo");
        fundo.Children.Add(tela);

        fundo.Measure(new Size(Largura, Altura));
        fundo.Arrange(new Rect(0, 0, Largura, Altura));
        fundo.UpdateLayout();

        var bitmap = new RenderTargetBitmap(Largura, Altura, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(fundo);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var arquivoPng = File.Create(arquivo);
        png.Save(arquivoPng);
    }

    /// <summary>Repositório que lê de verdade e ignora gravações (a renderização não muda dados).</summary>
    private sealed class SomenteLeitura(IRepositorio real) : IRepositorio
    {
        public IReadOnlyList<Core.Dominio.Cliente> CarregarClientes() => real.CarregarClientes();
        public void SalvarClientes(IReadOnlyList<Core.Dominio.Cliente> clientes) { }
        public Core.Dominio.MesDeLancamentos CarregarMes(Core.Dominio.Competencia competencia) => real.CarregarMes(competencia);
        public void SalvarMes(Core.Dominio.MesDeLancamentos mes) { }
        public IReadOnlyList<Core.Dominio.Competencia> CompetenciasGravadas() => real.CompetenciasGravadas();
        public Core.Dominio.ConfiguracaoApp CarregarConfiguracao() => real.CarregarConfiguracao();
        public void SalvarConfiguracao(Core.Dominio.ConfiguracaoApp configuracao) { }
        public string SalvarExportacao(string nomeDoArquivo, string conteudo) => nomeDoArquivo;
    }
}
