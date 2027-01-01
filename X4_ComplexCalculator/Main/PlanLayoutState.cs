using Prism.Mvvm;
using System.Windows;

namespace X4_ComplexCalculator.Main;

/// <summary>
/// 全部の計画で共有する，画面の状態（計画を切り替えても，列の幅と選んでいるタブを変えない）
/// </summary>
public sealed class PlanLayoutState : BindableBase
{
    private GridLength _leftWidth = new(560);
    private int _rightTabIndex;


    /// <summary>
    /// 左の列の幅
    /// </summary>
    public GridLength LeftWidth
    {
        get => _leftWidth;
        set => SetProperty(ref _leftWidth, value);
    }


    /// <summary>
    /// 右の列で選んでいるタブ
    /// </summary>
    public int RightTabIndex
    {
        get => _rightTabIndex;
        set => SetProperty(ref _rightTabIndex, value);
    }
}
