using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RemessaVip.App.Balcao;

public partial class ConfiguracoesView : UserControl
{
    public ConfiguracoesView()
    {
        InitializeComponent();
        AddHandler(PreviewTextInputEvent, new TextCompositionEventHandler(SoNumerosNosCamposNumericos), handledEventsToo: false);
    }

    private void SoNumerosNosCamposNumericos(object sender, TextCompositionEventArgs e)
    {
        if (e.OriginalSource is TextBox { Style: var estilo } && estilo == FindResource("CampoNumero"))
        {
            e.Handled = !e.Text.All(char.IsAsciiDigit);
        }
    }
}
