using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using X4_ComplexCalculator.Common.Controls.DataGridFilter.List;
using X4_ComplexCalculator.Common.Controls.DataGridFilter.MultiList;
using X4_ComplexCalculator.Common.Controls.DataGridFilter.Numerical;
using X4_ComplexCalculator.Common.Controls.DataGridFilter.Text;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// 部品を並べた板が，4 つのテーマの色だけで描かれることのテスト
/// </summary>
public sealed class ControlGalleryTest
{
    [Theory]
    [InlineData("dark")]
    [InlineData("white")]
    [InlineData("menhera-pink")]
    [InlineData("jirai")]
    public void Gallery_UsesOnlyThemeColors(string id) => Sta.Run(() =>
    {
        try
        {
            AppTheme.Apply(AppTheme.Find(id));
            var board = ControlGallery.Build();
            using var host = new ViewHost(board, 900, 700);
            host.Flush();

            WindowShot.Save(board, $"gallery-{id}");

            var leaks = ThemeLeaks.Find(board);
            Assert.True(leaks.Count == 0, string.Join(Environment.NewLine, leaks));
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
        }
    });


    [Theory]
    [InlineData("dark")]
    [InlineData("jirai")]
    public void Gallery_HasNoUnthemedBlocks_InDarkThemes(string id) => Sta.Run(() =>
    {
        try
        {
            AppTheme.Apply(AppTheme.Find(id));
            var board = ControlGallery.Build();
            using var host = new ViewHost(board, 900, 700);
            host.Flush();

            var blocks = LightBlocks.Find(board);
            Assert.True(blocks.Count == 0, string.Join(" ", blocks.Select(x => $"({x.X},{x.Y})")));
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
        }
    });


    /// <summary>
    /// 列の絞り込みのポップアップの中身．ポップアップは開かず，中身を取り出して画面の外の窓に載せる
    /// </summary>
    [Theory]
    [InlineData("dark")]
    [InlineData("white")]
    [InlineData("menhera-pink")]
    [InlineData("jirai")]
    public void FilterPopups_UseOnlyThemeColors(string id) => Sta.Run(() =>
    {
        try
        {
            AppTheme.Apply(AppTheme.Find(id));
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(TakePopupContent(new TextFilter(), "Popup"));
            panel.Children.Add(TakePopupContent(new NumericalFilter(), "PART_Popup"));
            panel.Children.Add(TakePopupContent(new ListFilter(), "Popup"));
            panel.Children.Add(TakePopupContent(new MultiListFilter(), "Popup"));
            using var host = new ViewHost(panel, 900, 420);
            host.Flush();

            WindowShot.Save(panel, $"filter-popups-{id}");

            var leaks = ThemeLeaks.Find(panel);
            Assert.True(leaks.Count == 0, string.Join(Environment.NewLine, leaks));
            if (id is "dark" or "jirai")
            {
                Assert.Empty(LightBlocks.Find(panel));
            }
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
        }
    });


    private static FrameworkElement TakePopupContent(Control filter, string popupName)
    {
        filter.ApplyTemplate();

        // テンプレートの中の名前は，一度配置してから引く
        filter.Measure(new Size(100, 100));
        var popup = (Popup)filter.Template.FindName(popupName, filter);
        var content = (FrameworkElement)popup.Child;
        popup.Child = null;
        content.VerticalAlignment = VerticalAlignment.Top;
        content.Margin = new Thickness(4);
        return content;
    }
}
