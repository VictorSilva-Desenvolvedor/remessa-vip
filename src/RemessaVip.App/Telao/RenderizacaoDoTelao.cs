using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RemessaVip.App.Infra;
using RemessaVip.Core;
using RemessaVip.Core.Dominio;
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
        // Fechar as janelas desenhadas escondidas não pode encerrar o programa no meio do trabalho.
        Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Imagem parada e igual toda vez: sem animação contínua (fundo, brilhos) nem entrada em cascata.
        AnimacoesDoTelao.Ligadas = false;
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
            var escolhido = servico.Configuracao.Telao.Fundo;
            Salvar(new RankingDoTelaoView { DataContext = viewModel }, escolhido, Path.Combine(pastaSaida, "telao-ranking.png"));
            Salvar(new CampeoesDoTelaoView { DataContext = viewModel }, escolhido, Path.Combine(pastaSaida, "telao-campeoes.png"));

            // RN-53: o ranking em cada um dos quatro fundos, para comparar.
            foreach (var fundo in Enum.GetValues<FundoDoTelao>())
            {
                Salvar(new RankingDoTelaoView { DataContext = viewModel }, fundo, Path.Combine(pastaSaida, $"telao-fundo-{fundo}.png"));
            }

            SalvarBalcao(servico, relogio, pastaDados, viewModel, pastaSaida);
            return 0;
        }
        catch (Exception erro) when (erro is DadosInvalidosException or IOException)
        {
            RegistroDeErros.Anotar(pastaSaida, erro);
            return 1;
        }
    }

    private static void Salvar(FrameworkElement tela, FundoDoTelao fundo, string arquivo)
    {
        const int Largura = 1080;
        const int Altura = 1920;

        // Mesma montagem da janela de verdade: tema, paleta do fundo, fundo (parado) e a tela por cima.
        var superficie = new System.Windows.Controls.Grid { Width = Largura, Height = Altura };
        superficie.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Telao/TemaTelao.xaml"),
        });
        PaletasDoTelao.Aplicar(superficie, fundo);
        superficie.Children.Add(new FundoAnimado());
        superficie.Children.Add(tela);

        superficie.Measure(new Size(Largura, Altura));
        superficie.Arrange(new Rect(0, 0, Largura, Altura));
        superficie.UpdateLayout();

        // Dá vez às ligações de dados pendentes antes de desenhar.
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
        superficie.UpdateLayout();

        var bitmap = new RenderTargetBitmap(Largura, Altura, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(superficie);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var arquivoPng = File.Create(arquivo);
        png.Save(arquivoPng);
    }

    /// <summary>
    /// Cada aba do Balcão em 1280×800 (o tamanho em que a janela abre), sem mostrar janela: o conteúdo
    /// da janela é desenhado sozinho, com a mesma fonte e cor que a janela passaria por herança.
    /// </summary>
    private static void SalvarBalcao(ServicoDeRanking servico, TimeProvider relogio, string pastaDados, TelaoViewModel telao, string pastaSaida)
    {
        const int Largura = 1280;
        const int Altura = 800;

        var vm = new Balcao.BalcaoViewModel(servico, relogio, pastaDados, new ControleDoTelao(servico, telao));
        var janela = new Balcao.BalcaoWindow(vm) { PerguntarAoFechar = false };
        var conteudo = (UIElement)janela.Content;
        janela.Content = null;

        var moldura = new System.Windows.Controls.Border { Width = Largura, Height = Altura, Child = conteudo, DataContext = vm };
        moldura.SetValue(System.Windows.Controls.Border.BackgroundProperty, janela.Background);
        moldura.SetValue(TextElement.ForegroundProperty, janela.Foreground);
        moldura.SetValue(TextElement.FontFamilyProperty, janela.FontFamily);
        moldura.SetValue(TextElement.FontSizeProperty, janela.FontSize);

        var abas = janela.Abas;
        string[] nomes = ["1-lancar", "2-ranking", "3-clientes", "4-meses", "5-configuracoes"];
        for (var i = 0; i < nomes.Length; i++)
        {
            abas.SelectedIndex = i;
            if (i == 2 && vm.Clientes.Lista.Count > 0)
            {
                vm.Clientes.Selecionado = vm.Clientes.Lista[0];
            }

            Desenhar(moldura, Largura, Altura, Path.Combine(pastaSaida, $"balcao-{nomes[i]}.png"));
        }

        // Estado mais comum do dia: digitando o nome, com sugestões abertas e a última mensagem na tela.
        abas.SelectedIndex = 0;
        vm.Lancar.Busca = "Mod";
        vm.Lancar.MostrarParaRenderizar("✓ +200 para Loja da Moda — total 5.378 — segue em 1º");
        Desenhar(moldura, Largura, Altura, Path.Combine(pastaSaida, "balcao-1b-lancar-digitando.png"));

        moldura.Child = null;
        janela.Close();

        SalvarDialogo(
            Infra.Dialogo.Criar(null, "Sair do Remessa VIP",
                "Fechar o Remessa VIP?\n\nO ranking e o Telão param de atualizar até você abrir o programa de novo.",
                Infra.TipoDeDialogo.Pergunta, "Fechar", "Continuar aberto", principalEhPerigoso: true),
            Path.Combine(pastaSaida, "dialogo-sair.png"));
        SalvarDialogo(
            Infra.Dialogo.Criar(null, "Arquivo com problema",
                "Um arquivo de dados está com problema e o programa não consegue abrir.\n\n"
                + "O arquivo \"meses\\2026-11.json\" está com problema: formato inválido perto da linha 12.\n\n"
                + "Posso voltar para a cópia de segurança de 26/11/2026?",
                Infra.TipoDeDialogo.Aviso, "Voltar a cópia", "Fechar sem mexer", principalEhPerigoso: false),
            Path.Combine(pastaSaida, "dialogo-backup.png"));
        SalvarDialogo(
            Infra.Dialogo.Criar(null, "Erro inesperado",
                "Aconteceu um erro inesperado, mas o programa continua aberto.",
                Infra.TipoDeDialogo.Erro, "OK", null, principalEhPerigoso: false),
            Path.Combine(pastaSaida, "dialogo-erro.png"));
    }

    /// <summary>A caixa de diálogo desenhada sozinha (fundo transparente, com a sombra).</summary>
    private static void SalvarDialogo(Infra.DialogoWindow dialogo, string arquivo)
    {
        var conteudo = (FrameworkElement)dialogo.Content;
        dialogo.Content = null;
        var moldura = new System.Windows.Controls.Border { Width = dialogo.Width, Child = conteudo };
        moldura.SetValue(TextElement.ForegroundProperty, dialogo.Foreground);
        moldura.SetValue(TextElement.FontFamilyProperty, dialogo.FontFamily);
        moldura.SetValue(TextElement.FontSizeProperty, dialogo.FontSize);
        moldura.Measure(new Size(dialogo.Width, double.PositiveInfinity));
        var altura = (int)Math.Ceiling(moldura.DesiredSize.Height);
        Desenhar(moldura, (int)dialogo.Width, altura, arquivo);
        dialogo.Close();
    }

    private static void Desenhar(FrameworkElement elemento, int largura, int altura, string arquivo)
    {
        elemento.Measure(new Size(largura, altura));
        elemento.Arrange(new Rect(0, 0, largura, altura));
        elemento.UpdateLayout();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
        elemento.UpdateLayout();

        var bitmap = new RenderTargetBitmap(largura, altura, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(elemento);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var saida = File.Create(arquivo);
        png.Save(saida);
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
