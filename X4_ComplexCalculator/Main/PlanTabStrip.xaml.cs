using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using X4_ComplexCalculator.Main.WorkArea;

namespace X4_ComplexCalculator.Main;

/// <summary>
/// 計画のタブの帯．DataContext は <c>MainWindowViewModel</c>
/// </summary>
public partial class PlanTabStrip : UserControl
{
    /// <summary>
    /// 車輪の 1 刻みで送る幅
    /// </summary>
    private const double WheelStep = 48;


    /// <summary>
    /// コンストラクタ
    /// </summary>
    public PlanTabStrip()
    {
        InitializeComponent();
        Scroller.PreviewMouseWheel += OnWheel;

        // タブの側の XAML で Checked を配線すると，作る途中の結び付けで付く印に間に合わないので，上で受ける
        TabList.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnTabChecked));
    }


    /// <summary>
    /// 縦の車輪で，横に送る
    /// </summary>
    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset - (e.Delta * WheelStep / Mouse.MouseWheelDeltaForOneLine));
        e.Handled = true;
    }


    /// <summary>
    /// 見ている計画のタブは，見える所へ送る．並べる前に呼ばれることがあるので，並べたあとで
    /// </summary>
    private void OnTabChecked(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(((FrameworkElement)e.OriginalSource).BringIntoView));


    /// <summary>
    /// 中ボタンでも計画を閉じる
    /// </summary>
    private void OnTabMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle
            || sender is not FrameworkElement { DataContext: WorkAreaViewModel plan }
            || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        viewModel.ClosePlanCommand.Execute(plan);
        e.Handled = true;
    }
}
