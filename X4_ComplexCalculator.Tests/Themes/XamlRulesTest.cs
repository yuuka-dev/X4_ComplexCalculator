using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using X4_ComplexCalculator.Tests.Fixtures;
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
        const string types = "Button|ToggleButton|CheckBox|TextBox|ComboBox|Label|MenuItem|ListBoxItem|ListViewItem|" +
                             "DataGridColumnHeader|DataGridCell|ScrollViewer|ScrollBar|ToolTip";
        var missing = new List<string>();
        foreach (var (file, text) in Sources())
        {
            // ProgressBar は，MainWindow で隠すためだけのスタイルがあるので含めない
            foreach (Match match in Regex.Matches(text, @"<Style\s[^>]*>", RegexOptions.Singleline))
            {
                var isTarget = Regex.IsMatch(match.Value, $@"TargetType=""(\{{x:Type )?({types})\}}?""");
                if (isTarget && !match.Value.Contains("BasedOn") && !file.EndsWith("Controls.xaml", StringComparison.Ordinal)
                    && !match.Value.Contains("x:Key=\"CircleButton\""))
                {
                    missing.Add($"{file}: {match.Value}");
                }
            }
        }

        Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
    }


    /// <summary>
    /// 製品の XAML の名前と，コメントを除いた中身
    /// </summary>
    private static IEnumerable<(string File, string Text)> Sources()
    {
        foreach (var folder in _folders)
        {
            var root = Path.Combine(RepositoryPaths.Root, folder);
            foreach (var path in Directory.EnumerateFiles(root, "*.xaml", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(RepositoryPaths.Root, path).Replace('\\', '/');
                if (relative.Contains("/bin/") || relative.Contains("/obj/"))
                {
                    continue;
                }

                yield return (relative, Regex.Replace(File.ReadAllText(path), "<!--.*?-->", "", RegexOptions.Singleline));
            }
        }
    }
}
