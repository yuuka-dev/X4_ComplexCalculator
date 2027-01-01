using System.Windows;
using X4_ComplexCalculator.Common;
using X4_ComplexCalculator.Main;

namespace X4_ComplexCalculator;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        // 最初の窓（StartupUri）は OnStartup のあとに作られるので，窓を作る前にここでテーマを効かせる
        ThemesManager.ApplySaved(Configuration.Instance);

        base.OnStartup(e);
    }
}
