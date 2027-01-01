using System;
using System.Linq;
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
}
