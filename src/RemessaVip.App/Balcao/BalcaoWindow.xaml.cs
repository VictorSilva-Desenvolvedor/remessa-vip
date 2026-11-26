using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace RemessaVip.App.Balcao;

public partial class BalcaoWindow : Window
{
    public BalcaoWindow(BalcaoViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Infra.BarraDeTitulo.Escurecer(this);
    }

    private BalcaoViewModel ViewModel => (BalcaoViewModel)DataContext;

    /// <summary>
    /// Falso só no <c>--renderizar</c>: a janela nunca é mostrada e não pode abrir a pergunta
    /// "Fechar o Remessa VIP?" ao encerrar (ela apareceria do nada na tela de quem estiver usando).
    /// </summary>
    internal bool PerguntarAoFechar { get; set; } = true;

    /// <summary>
    /// Ctrl+Z desfaz o último lançamento (RN-13) em qualquer campo da aba Lançar — por isso é tratado
    /// antes do TextBox, que usaria o atalho para desfazer a digitação.
    /// </summary>
    private void AoTeclar(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Z || Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        // Digitando numa caixa de texto de outra aba (Clientes: nome, observação, busca), Ctrl+Z é do texto.
        // Antes, corrigir uma letra ali cancelava em silêncio o último lançamento e trocava de aba.
        if (Abas.SelectedIndex != 0 && Keyboard.FocusedElement is TextBoxBase)
        {
            return;
        }

        e.Handled = true;

        // Segurar Ctrl+Z repete a tecla: cada repetição cancelaria mais um lançamento.
        if (e.IsRepeat)
        {
            return;
        }

        Abas.SelectedIndex = 0;
        ViewModel.DesfazerCommand.Execute(null);
    }

    private void AoFechar(object? sender, CancelEventArgs e)
    {
        if (!PerguntarAoFechar)
        {
            return;
        }

        var pendente = ViewModel.Configuracoes.TemMudancas
            ? "\n\nAtenção: há mudanças na aba Configurações que NÃO foram salvas e serão perdidas."
            : "";
        var fechar = Infra.Dialogo.Perguntar(
            this,
            "Sair do Remessa VIP",
            $"Fechar o Remessa VIP?\n\nO ranking e o Telão param de atualizar até você abrir o programa de novo.{pendente}",
            sim: "Fechar",
            nao: "Continuar aberto",
            tipo: pendente.Length > 0 ? Infra.TipoDeDialogo.Aviso : Infra.TipoDeDialogo.Pergunta,
            simEhPerigoso: true);
        e.Cancel = !fechar;
    }
}
