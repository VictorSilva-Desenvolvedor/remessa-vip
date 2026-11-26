using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace RemessaVip.App.Infra;

/// <summary>Tipo da caixa: muda o ícone e a cor dele.</summary>
public enum TipoDeDialogo
{
    Pergunta,
    Informacao,
    Aviso,
    Erro,
}

/// <summary>
/// Caixa de diálogo no tema escuro (substitui <see cref="MessageBox"/>, que sai clara). Use pelos
/// atalhos de <see cref="Dialogo"/>.
/// </summary>
public partial class DialogoWindow : Window
{
    internal DialogoWindow(string titulo, string mensagem, TipoDeDialogo tipo, string principal, string? secundario, bool principalEhPerigoso)
    {
        InitializeComponent();
        Titulo.Text = titulo;
        Mensagem.Text = mensagem;
        Principal.Content = principal;
        AutomationPropertiesHelper(principal, secundario);

        if (secundario is not null)
        {
            Secundario.Content = secundario;
            Secundario.Visibility = Visibility.Visible;
        }

        var (glifo, cor, fundo) = tipo switch
        {
            TipoDeDialogo.Pergunta => ("", "Acento", "AcentoFundo"),
            TipoDeDialogo.Informacao => ("", "Acento", "AcentoFundo"),
            TipoDeDialogo.Aviso => ("", "Aviso", "AvisoFundo"),
            _ => ("", "Erro", "ErroFundo"),
        };
        Icone.Text = glifo;
        Icone.Foreground = (Brush)FindResource(cor);
        FundoDoIcone.Background = (Brush)FindResource(fundo);

        // Ação que perde algo (fechar, restaurar): o Enter não confirma por engano; o foco vai para o "Não".
        Principal.IsDefault = !principalEhPerigoso;

        Loaded += (_, _) => (secundario is not null && principalEhPerigoso ? Secundario : Principal).Focus();
    }

    /// <summary>Verdadeiro se clicou no botão principal.</summary>
    public bool Confirmado { get; private set; }

    private void AutomationPropertiesHelper(string principal, string? secundario)
    {
        System.Windows.Automation.AutomationProperties.SetName(Principal, principal);
        if (secundario is not null)
        {
            System.Windows.Automation.AutomationProperties.SetName(Secundario, secundario);
        }
    }

    private void AoClicarPrincipal(object sender, RoutedEventArgs e)
    {
        Confirmado = true;
        Close();
    }

    private void AoClicarSecundario(object sender, RoutedEventArgs e) => Close();

    private void AoArrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    /// <summary>Esc sempre cancela (= botão secundário, ou fecha a informação).</summary>
    private void AoTeclar(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }
}

/// <summary>Atalhos para as caixas de diálogo do programa.</summary>
internal static class Dialogo
{
    /// <summary>Pergunta sim/não. Devolve verdadeiro se escolheu <paramref name="sim"/>.</summary>
    public static bool Perguntar(Window? dono, string titulo, string mensagem, string sim = "Sim", string nao = "Não",
        TipoDeDialogo tipo = TipoDeDialogo.Pergunta, bool simEhPerigoso = false)
    {
        var janela = Criar(dono, titulo, mensagem, tipo, sim, nao, simEhPerigoso);
        janela.ShowDialog();
        return janela.Confirmado;
    }

    public static void Mostrar(Window? dono, string titulo, string mensagem, TipoDeDialogo tipo = TipoDeDialogo.Informacao)
    {
        Criar(dono, titulo, mensagem, tipo, "OK", null, principalEhPerigoso: false).ShowDialog();
    }

    /// <summary>Monta sem mostrar (usado também pelo <c>--renderizar</c>).</summary>
    internal static DialogoWindow Criar(Window? dono, string titulo, string mensagem, TipoDeDialogo tipo,
        string principal, string? secundario, bool principalEhPerigoso)
    {
        var janela = new DialogoWindow(titulo, mensagem, tipo, principal, secundario, principalEhPerigoso);
        if (dono is { IsVisible: true })
        {
            janela.Owner = dono;
            janela.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            // Sem janela do programa aberta (erro ao abrir): aparece no meio da tela e na barra de tarefas.
            janela.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            janela.ShowInTaskbar = true;
            janela.Topmost = true;
        }

        return janela;
    }
}
