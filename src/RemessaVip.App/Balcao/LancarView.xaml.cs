using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace RemessaVip.App.Balcao;

/// <summary>Só teclado e foco; toda decisão está no <see cref="LancarViewModel"/>.</summary>
public partial class LancarView : UserControl
{
    public LancarView()
    {
        InitializeComponent();
    }

    private LancarViewModel? ViewModel => DataContext as LancarViewModel;

    private void AoCarregar(object sender, RoutedEventArgs e) => Focar(CampoDoLancamento.Cliente);

    private void AoTrocarContexto(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is LancarViewModel antigo)
        {
            antigo.PedirFoco -= Focar;
        }

        if (e.NewValue is LancarViewModel novo)
        {
            novo.PedirFoco += Focar;
        }
    }

    private void Focar(CampoDoLancamento campo)
    {
        var alvo = campo == CampoDoLancamento.Cliente ? CampoCliente : CampoPacotes;
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            alvo.Focus();
            Keyboard.Focus(alvo);
            alvo.SelectAll();
        });
    }

    private void AoTeclarNoCliente(object sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                vm.MoverSelecao(+1);
                MostrarSugestaoMarcada(vm);
                e.Handled = true;
                break;
            case Key.Up:
                vm.MoverSelecao(-1);
                MostrarSugestaoMarcada(vm);
                e.Handled = true;
                break;
            case Key.Enter:
                if (vm.TemClienteEscolhido)
                {
                    Focar(CampoDoLancamento.Pacotes);
                }
                else
                {
                    vm.EscolherSugestaoCommand.Execute(null);
                }

                e.Handled = true;
                break;
            case Key.Tab when Keyboard.Modifiers == ModifierKeys.None:
                // Tab é o "próximo campo" de qualquer formulário: aceita a sugestão marcada, como o Enter.
                // Antes, ele pulava para Pacotes sem cliente e só reclamava no fim ("Escolha um cliente").
                // Sem nada digitado, Tab segue o caminho normal.
                if (vm.TemClienteEscolhido)
                {
                    Focar(CampoDoLancamento.Pacotes);
                    e.Handled = true;
                }
                else if (vm.Sugestoes.Count > 0)
                {
                    vm.EscolherSugestaoCommand.Execute(null);
                    e.Handled = true;
                }

                break;
            case Key.Escape:
                vm.LimparCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    /// <summary>A lista é rolável (8 sugestões não cabem nos 340 px): a marcada pelas setas não pode ficar escondida.</summary>
    private void MostrarSugestaoMarcada(LancarViewModel vm)
    {
        if (vm.SugestaoSelecionada is { } marcada)
        {
            ListaDeSugestoes.ScrollIntoView(marcada);
        }
    }

    private void AoTeclarNosPacotes(object sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            vm.ConfirmarCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.VoltarCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void SoNumeros(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsAsciiDigit);

    private void AoColar(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(typeof(string)) is not string texto || !texto.Trim().All(char.IsAsciiDigit))
        {
            e.CancelCommand();
        }
    }

    private void AoClicarSugestao(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is { } vm
            && e.OriginalSource is FrameworkElement { DataContext: SugestaoDeCliente sugestao })
        {
            vm.EscolherPeloMouse(sugestao);
            e.Handled = true;
        }
    }
}
