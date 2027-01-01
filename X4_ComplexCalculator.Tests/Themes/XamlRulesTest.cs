using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// 製品の XAML を字として読んで確かめる決まり
/// </summary>
public sealed class XamlRulesTest
{
    private static readonly string[] _folders =
    {
        "X4_ComplexCalculator",
        "X4_ComplexCalculator_CustomControlLibrary",
        "X4_DataExporterWPF",
    };


    [Fact]
    public void EveryWindow_UsesTheWindowStyle()
    {
        var missing = new List<string>();
        foreach (var (file, text) in Sources())
        {
            var root = Regex.Match(text, @"<(?![?!])[^>]*>", RegexOptions.Singleline).Value;
            if (Regex.IsMatch(root, @"^<Window\s") && !root.Contains("DefaultWindowBackgroundStyle"))
            {
                missing.Add(file);
            }
        }

        Assert.Empty(missing);
    }


    /// <summary>
    /// 型に付く見た目を持つ部品に，画面の側で <c>BasedOn</c> の無いスタイルを付けると，既定の見た目（OS の色）に戻る
    /// </summary>
    [Fact]
    public void LocalStyles_KeepTheAppStyle()
    {
        // 型の一覧は手で並べず，App の資源（Controls.xaml）で型に付く見た目を持つ型から作る
        var names = TypesWithImplicitStyle();
        Assert.Contains("Button", names);
        Assert.Contains("DataGridRow", names);
        var types = string.Join("|", names.Select(Regex.Escape));

        var missing = new List<string>();
        foreach (var (file, text) in Sources())
        {
            foreach (Match match in Regex.Matches(text, @"<Style\s[^>]*>", RegexOptions.Singleline))
            {
                // ライブラリの鍵付きのスタイルは，BasedOn がアプリの見た目に届かないので，色を直に指定している
                if (file.StartsWith("X4_ComplexCalculator_CustomControlLibrary/", StringComparison.Ordinal) && match.Value.Contains("x:Static"))
                {
                    continue;
                }

                var isTarget = Regex.IsMatch(match.Value, $@"TargetType=""(\{{x:Type\s+)?(\w+:)?({types})\}}?""");
                if (isTarget && !match.Value.Contains("BasedOn") && !file.EndsWith("Controls.xaml", StringComparison.Ordinal)
                    && !match.Value.Contains("x:Key=\"CircleButton\""))
                {
                    missing.Add($"{file}: {match.Value}");
                }
            }
        }

        Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
    }


    [Fact]
    public void Colors_AreOnlyInThemeFiles()
    {
        var names = typeof(Colors).GetProperties()
            .Select(x => x.Name)
            .Where(x => x != nameof(Colors.Transparent))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var found = new List<string>();
        foreach (var (file, text) in Sources().Where(x => !IsThemeFile(x.File)))
        {
            // #rgb，#argb，#rrggbb，#aarrggbb
            foreach (Match match in Regex.Matches(text, @"(?<!&)#(?:[0-9A-Fa-f]{8}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{3,4})(?![0-9A-Za-z_])"))
            {
                found.Add($"{file}: {match.Value}");
            }

            // 属性の値，または要素の中身が，丸ごと色の名前
            foreach (Match match in Regex.Matches(text, @"=""(?<name>[A-Za-z]+)""|>\s*(?<name>[A-Za-z]+)\s*<"))
            {
                var name = match.Groups["name"].Value;
                if (names.Contains(name))
                {
                    found.Add($"{file}: {name}");
                }
            }
        }

        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }


    [Fact]
    public void Xaml_ReferencesColorsDynamically()
    {
        Assert.Empty(Sources().Where(x => Regex.IsMatch(x.Text, @"\{StaticResource\s+(ResourceKey=)?\w+Brush\}")).Select(x => x.File));
    }


    [Fact]
    public void Xaml_DoesNotUseSystemColors()
    {
        Assert.Empty(Sources().Where(x => x.Text.Contains("SystemColors.")).Select(x => x.File));
    }


    [Fact]
    public void Xaml_DoesNotUseAvalonDock()
    {
        Assert.Empty(Sources().Where(x => x.Text.Contains("AvalonDock") || x.Text.Contains("avdk:")).Select(x => x.File));

        var project = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "X4_ComplexCalculator", "X4_ComplexCalculator.csproj"));
        Assert.DoesNotContain("AvalonDock", project);
    }


    /// <summary>
    /// App.xaml に直に置いた資源は，テストから見えないので，取り込みだけを書く
    /// </summary>
    [Fact]
    public void AppXaml_OnlyMergesControls()
    {
        var app = Sources().Single(x => x.File == "X4_ComplexCalculator/App.xaml").Text;

        var merged = Assert.Single(Regex.Matches(app, @"<ResourceDictionary\s+Source=""(?<source>[^""]*)""").Cast<Match>());
        Assert.EndsWith("/Themes/Controls.xaml", merged.Groups["source"].Value);
        Assert.DoesNotContain("x:Key", app);
    }


    private static bool IsThemeFile(string file) =>
        AppTheme.All.Any(x => file == $"X4_ComplexCalculator/Themes/{x.ResourceName}.xaml");


    /// <summary>
    /// 製品の XAML の名前と，コメントを除いた中身
    /// </summary>
    /// <remarks>
    /// 1 件も見つからないフォルダがあれば落とす（何も調べずに，決まりのテストが通ってしまわないように）
    /// </remarks>
    private static IReadOnlyList<(string File, string Text)> Sources()
    {
        var sources = new List<(string File, string Text)>();
        foreach (var folder in _folders)
        {
            var root = Path.Combine(RepositoryPaths.Root, folder);
            var found = Directory.EnumerateFiles(root, "*.xaml", SearchOption.AllDirectories)
                .Select(x => (Path: x, Relative: Path.GetRelativePath(RepositoryPaths.Root, x).Replace('\\', '/')))
                .Where(x => !x.Relative.Contains("/bin/") && !x.Relative.Contains("/obj/"))
                .Select(x => (x.Relative, Regex.Replace(File.ReadAllText(x.Path), "<!--.*?-->", "", RegexOptions.Singleline)))
                .ToArray();

            Assert.NotEmpty(found);
            sources.AddRange(found);
        }

        return sources;
    }


    /// <summary>
    /// App の資源で，型に付く見た目を持つ型の名前
    /// </summary>
    private static IReadOnlyList<string> TypesWithImplicitStyle() =>
        Sta.Run(() => ImplicitStyleTypes(Application.Current.Resources).Distinct().ToArray());


    private static IEnumerable<string> ImplicitStyleTypes(ResourceDictionary dictionary)
    {
        foreach (var key in dictionary.Keys)
        {
            if (key is Type type && dictionary[key] is Style)
            {
                yield return type.Name;
            }
        }

        foreach (var name in dictionary.MergedDictionaries.SelectMany(ImplicitStyleTypes))
        {
            yield return name;
        }
    }
}
