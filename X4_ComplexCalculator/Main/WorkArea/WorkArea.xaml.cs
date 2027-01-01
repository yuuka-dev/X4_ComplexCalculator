using System;
using System.Windows;
using System.Windows.Controls;

namespace X4_ComplexCalculator.Main.WorkArea;

/// <summary>
/// WorkArea.xaml の相互作用ロジック
/// </summary>
public partial class WorkArea : UserControl
{
    /// <summary>
    /// 右の列に残す幅（右の列の最小の幅と，境目の幅の合計）
    /// </summary>
    private const double RightSideWidth = 320 + 5;


    /// <summary>
    /// コンストラクタ
    /// </summary>
    public WorkArea()
    {
        InitializeComponent();
    }


    /// <summary>
    /// 左の列が広いまま窓が狭くなっても，右の列と境目が画面の外へ押し出されないようにする．覚えている幅は変えない
    /// </summary>
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged)
        {
            LeftColumn.MaxWidth = Math.Max(LeftColumn.MinWidth, e.NewSize.Width - RightSideWidth);
        }
    }
}
