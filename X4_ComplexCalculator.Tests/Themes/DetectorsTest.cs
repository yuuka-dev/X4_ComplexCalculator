using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// 色の漏れを探す道具（<see cref="ThemeLeaks"/>，<see cref="LightBlocks"/>）が，漏れを実際に見つけることのテスト．
/// 道具が何も見ていなければ，画面のテストは何があっても通ってしまう
/// </summary>
public sealed class DetectorsTest
{
    [Fact]
    public void Detectors_FindLeaks() => Sta.Run(() =>
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "漏れ", Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x00, 0x00)) });
        panel.Children.Add(new Border { Width = 48, Height = 48, Background = Brushes.White });
        using var host = new ViewHost(panel, 200, 120);

        var leaks = ThemeLeaks.Find(panel);

        Assert.Contains(leaks, x => x.Contains("TextBlock") && x.Contains("Foreground = #FFFF0000"));
        Assert.Contains(leaks, x => x.Contains("Border") && x.Contains("Background = #FFFFFFFF"));
        Assert.NotEmpty(LightBlocks.Find(panel));
    });


    [Fact]
    public void Detectors_OnEmptyElement_FindNothing() => Sta.Run(() =>
    {
        var panel = new StackPanel();
        using var host = new ViewHost(panel, 200, 120);

        Assert.Empty(ThemeLeaks.Find(panel));
        Assert.Empty(LightBlocks.Find(panel));
    });


    /// <summary>
    /// 見えていない部品は何も描かれないので，黙って「漏れなし」にせず，例外にする
    /// </summary>
    [Fact]
    public void Detectors_OnInvisibleElement_Throw() => Sta.Run(() =>
    {
        var panel = new StackPanel { Visibility = Visibility.Collapsed };
        panel.Children.Add(new Border { Width = 48, Height = 48, Background = Brushes.White });
        using var host = new ViewHost(panel, 200, 120);
        var notShown = new StackPanel();

        Assert.Throws<InvalidOperationException>(() => ThemeLeaks.Find(panel));
        Assert.Throws<InvalidOperationException>(() => LightBlocks.Find(panel));
        Assert.Throws<InvalidOperationException>(() => ThemeLeaks.Find(notShown));
        Assert.Throws<InvalidOperationException>(() => LightBlocks.Find(notShown));
    });
}
