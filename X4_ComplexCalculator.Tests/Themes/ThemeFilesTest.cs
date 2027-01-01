using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// テーマの色のファイルと，Controls.xaml の共通の資源のテスト
/// </summary>
public sealed class ThemeFilesTest
{
    /// <summary>
    /// 色の表（鍵，dark，white，menhera-pink，jirai）
    /// </summary>
    private static readonly string[][] _table =
    {
        new[] { "BgBrush",          "#15181c",   "#eeede8",   "#fbdce9",   "#0b080a"   },
        new[] { "PanelBrush",       "#1e2329",   "#f9f9f7",   "#fff3f8",   "#1b1318"   },
        new[] { "BarBrush",         "#1a1e24",   "#f1f0eb",   "#fad1e2",   "#120c10"   },
        new[] { "CardBrush",        "#272d35",   "#ffffff",   "#ffffff",   "#261a21"   },
        new[] { "Card2Brush",       "#313842",   "#ebeae4",   "#fde0ec",   "#33222c"   },
        new[] { "PopupBrush",       "#20262d",   "#ffffff",   "#fff8fb",   "#21161c"   },
        new[] { "FieldBrush",       "#14171b",   "#ffffff",   "#ffffff",   "#120c10"   },
        new[] { "RowAltBrush",      "#252b33",   "#f1f0eb",   "#fde8f1",   "#231820"   },
        new[] { "SelectBrush",      "#30475b",   "#c9d9ec",   "#f0c8d6",   "#5c2b41"   },
        new[] { "LineBrush",        "#3b434e",   "#c3c2b7",   "#e9aecb",   "#4b3140"   },
        new[] { "TextBrush",        "#e8ebef",   "#0b0b0b",   "#3a1528",   "#ffeaf3"   },
        new[] { "MutedBrush",       "#b0b9c6",   "#57564f",   "#70425a",   "#c9a8b9"   },
        new[] { "ThumbBrush",       "#8b95a3",   "#6f6e68",   "#a06f88",   "#a8869a"   },
        new[] { "AccentBrush",      "#5aa9e6",   "#1f5fae",   "#c2255c",   "#ff5fa2"   },
        new[] { "OnAccentBrush",    "#0d1116",   "#ffffff",   "#ffffff",   "#1b1318"   },
        new[] { "WarnBrush",        "#ff7a6b",   "#b82a27",   "#b23a06",   "#ff8a4c"   },
        new[] { "OkBrush",          "#62d394",   "#0f6e43",   "#0f6e43",   "#5fd39a"   },
        new[] { "CautionBrush",     "#d2b55b",   "#7a5c00",   "#7a5c00",   "#d9b85c"   },
        new[] { "WarnSoftBrush",    "#29ff7a6b", "#21b82a27", "#21b23a06", "#29ff8a4c" },
        new[] { "WarnEdgeBrush",    "#80ff7a6b", "#80b82a27", "#80b23a06", "#80ff8a4c" },
        new[] { "OkSoftBrush",      "#2162d394", "#210f6e43", "#210f6e43", "#215fd39a" },
        new[] { "OkEdgeBrush",      "#6662d394", "#660f6e43", "#660f6e43", "#665fd39a" },
        new[] { "AccentSoftBrush",  "#215aa9e6", "#211f5fae", "#21c2255c", "#21ff5fa2" },
        new[] { "AccentEdgeBrush",  "#665aa9e6", "#661f5fae", "#66c2255c", "#66ff5fa2" },
        new[] { "CautionSoftBrush", "#21d2b55b", "#217a5c00", "#217a5c00", "#21d9b85c" },
        new[] { "CautionEdgeBrush", "#66d2b55b", "#667a5c00", "#667a5c00", "#66d9b85c" },
    };

    /// <summary>
    /// 表の列の順（1 列目は鍵なので，ID は 2 列目から）
    /// </summary>
    private static readonly string[] _themeIds = { "dark", "white", "menhera-pink", "jirai" };


    [Fact]
    public void EveryTheme_HasExactlyTheKeys_Frozen() => Sta.Run(() =>
    {
        var expected = _table.Select(row => row[0]).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(26, expected.Length);

        foreach (var id in _themeIds)
        {
            var colors = AppTheme.Load(AppTheme.Find(id));

            var actual = colors.Keys.Cast<string>().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.Equal(expected, actual);
            Assert.Empty(colors.MergedDictionaries);

            foreach (var key in actual)
            {
                var brush = Assert.IsType<SolidColorBrush>(colors[key]);
                Assert.True(brush.IsFrozen, $"{id}: {key} が凍結されていない");
            }
        }
    });


    [Fact]
    public void Colors_MatchTheTable() => Sta.Run(() =>
    {
        var wrong = new List<string>();

        for (var column = 0; column < _themeIds.Length; column++)
        {
            var theme = AppTheme.Find(_themeIds[column]);
            Assert.Equal(_themeIds[column], theme.Id);

            var colors = AppTheme.Load(theme);
            foreach (var row in _table)
            {
                var expected = (Color)ColorConverter.ConvertFromString(row[column + 1]);
                var actual = ColorOf(colors, row[0]);
                if (expected != actual)
                {
                    wrong.Add($"{theme.Id}: {row[0]} = {actual}（{row[column + 1]} にする）");
                }
            }
        }

        Assert.Empty(wrong);
    });


    [Fact]
    public void EveryTheme_IsReadable() => Sta.Run(() =>
    {
        var surfaces = new[] { "Bg", "Panel", "Bar", "Card", "Card2", "Popup", "Field", "RowAlt" };
        var signalGrounds = new[] { "Panel", "Card", "Popup", "RowAlt" };
        var wrong = new List<string>();

        foreach (var theme in AppTheme.All)
        {
            var colors = AppTheme.Load(theme);

            void Check(string text, IEnumerable<string> grounds, double atLeast) => wrong.AddRange(grounds
                .Select(ground => (ground, ratio: Contrast(ColorOf(colors, text + "Brush"), ColorOf(colors, ground + "Brush"))))
                .Where(pair => pair.ratio < atLeast)
                .Select(pair => $"{theme.Id}: {text} / {pair.ground} = {pair.ratio:0.00}（{atLeast} 以上にする）"));

            Check("Text", surfaces.Append("Select"), 7);
            Check("Muted", surfaces, 5.5);
            Check("Muted", new[] { "Select" }, 4.5);
            foreach (var signal in new[] { "Accent", "Warn", "Ok", "Caution" })
            {
                Check(signal, signalGrounds, 4.5);
            }

            Check("OnAccent", new[] { "Accent" }, 4.5);
            Check("Thumb", new[] { "Bg", "Panel" }, 3);
        }

        Assert.Empty(wrong);
    });


    [Fact]
    public void Controls_HasAppFont() => Sta.Run(() =>
    {
        var font = Assert.IsType<FontFamily>(Application.Current.FindResource("AppFont"));

        Assert.Equal("Meiryo UI", font.Source);
    });


    [Fact]
    public void Controls_HasSharedResources() => Sta.Run(() =>
    {
        var keys = new[]
        {
            "BoolNegativeConverter",
            "FormatStringConverter",
            "LongUpDownConverter",
            "DoubleUpDownConverter",
            "CSVLocalizationProvider",
        };

        Assert.All(keys, key => Assert.NotNull(Application.Current.TryFindResource(key)));
    });


    private static Color ColorOf(ResourceDictionary colors, string key) => ((SolidColorBrush)colors[key]).Color;


    /// <summary>
    /// WCAG 2 のコントラスト比（1〜21）
    /// </summary>
    private static double Contrast(Color a, Color b)
    {
        static double Channel(byte value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        static double Luminance(Color color) =>
            (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));

        var (light, dark) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (light + 0.05) / (dark + 0.05);
    }
}
