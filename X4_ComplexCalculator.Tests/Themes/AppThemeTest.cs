using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// テーマの一覧と切り替えのテスト
/// </summary>
public sealed class AppThemeTest
{
    [Theory]
    [InlineData("dark", "dark", true)]
    [InlineData("white", "white", true)]
    [InlineData("menhera-pink", "menhera-pink", true)]
    [InlineData("JIRAI", "jirai", true)]
    [InlineData("neon", "dark", false)]
    [InlineData("", "dark", false)]
    [InlineData(null, "dark", false)]
    public void Find_ReturnsTheThemeOrTheDefault(string? id, string expected, bool isKnown) => Sta.Run(() =>
    {
        Assert.Equal(expected, AppTheme.Find(id).Id);
        Assert.Equal(isKnown, AppTheme.IsKnown(id));
    });


    [Fact]
    public void All_IsInDisplayOrder() => Sta.Run(() =>
    {
        Assert.Equal(new[] { "dark", "white", "menhera-pink", "jirai" }, AppTheme.All.Select(x => x.Id));
        Assert.Equal(
            new[] { "Lang:Theme_Dark", "Lang:Theme_White", "Lang:Theme_MenheraPink", "Lang:Theme_Jirai" },
            AppTheme.All.Select(x => x.TitleKey));
        Assert.Equal(AppTheme.DefaultId, AppTheme.Default.Id);
    });


    [Fact]
    public void Apply_Null_Throws() => Sta.Run(() =>
    {
        Assert.Throws<ArgumentNullException>(() => AppTheme.Apply(null!));
    });


    [Fact]
    public void Apply_SwitchesLiveScreens_AndLaterOnes() => Sta.Run(() =>
    {
        try
        {
            AppTheme.Apply(AppTheme.Default);
            var first = CreateBorder();
            using var firstHost = new ViewHost(first, 100, 100);

            AssertColors(first, "dark");

            AppTheme.Apply(AppTheme.Find("jirai"));
            firstHost.Flush();

            Assert.Equal("jirai", AppTheme.Current.Id);
            AssertColors(first, "jirai");

            var second = CreateBorder();
            using var secondHost = new ViewHost(second, 100, 100);

            AssertColors(second, "jirai");

            AppTheme.Apply(AppTheme.Find("white"));
            firstHost.Flush();
            secondHost.Flush();

            AssertColors(first, "white");
            AssertColors(second, "white");

            // 前の色の一覧が残っていない
            var themeColors = Assert.Single(FindThemeColors(Application.Current.Resources));
            Assert.Single(themeColors.MergedDictionaries);
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
        }
    });


    private static Border CreateBorder()
    {
        var border = new Border { BorderThickness = new Thickness(1) };
        border.SetResourceReference(Border.BackgroundProperty, "BgBrush");
        border.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return border;
    }


    private static void AssertColors(Border border, string themeId)
    {
        var expected = AppTheme.Load(AppTheme.Find(themeId));

        Assert.Equal(((SolidColorBrush)expected["BgBrush"]).Color, ((SolidColorBrush)border.Background).Color);
        Assert.Equal(((SolidColorBrush)expected["LineBrush"]).Color, ((SolidColorBrush)border.BorderBrush).Color);
    }


    private static IEnumerable<ThemeColors> FindThemeColors(ResourceDictionary dictionary)
    {
        foreach (var merged in dictionary.MergedDictionaries)
        {
            if (merged is ThemeColors colors)
            {
                yield return colors;
                continue;
            }

            foreach (var found in FindThemeColors(merged))
            {
                yield return found;
            }
        }
    }
}
