using System.Windows.Input;
using X4_ComplexCalculator.Common.Dialog.MessageBoxes;

namespace X4_ComplexCalculator.Main;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow
{
    public MainWindow()
    {
        System.Windows.Forms.Application.EnableVisualStyles();

        InitializeComponent();
        DataContext = new MainWindowViewModel(new LocalizedMessageBoxEx(this));
    }


    /// <summary>
    /// 計画を切り替えるキーか．次の計画なら 1（Ctrl+Tab），前の計画なら -1（Ctrl+Shift+Tab），ほかは 0
    /// </summary>
    internal static int PlanSwitchDirection(Key key, ModifierKeys modifiers)
    {
        if (key != Key.Tab)
        {
            return 0;
        }

        return modifiers switch
        {
            ModifierKeys.Control => 1,
            ModifierKeys.Control | ModifierKeys.Shift => -1,
            _ => 0,
        };
    }


    /// <summary>
    /// 表の中にフォーカスがあっても効くように，Preview で受ける
    /// </summary>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var direction = PlanSwitchDirection(e.Key, e.KeyboardDevice.Modifiers);
        if (direction == 0 || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        (direction > 0 ? viewModel.NextPlanCommand : viewModel.PreviousPlanCommand).Execute(null);
        e.Handled = true;
    }
}
