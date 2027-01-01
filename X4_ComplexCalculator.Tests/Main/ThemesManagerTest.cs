using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using WPFLocalizeExtension.Engine;
using X4_ComplexCalculator.Common;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.Menu.Theme;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;

namespace X4_ComplexCalculator.Tests.Main;

/// <summary>
/// テーマのメニューと，保存してあるテーマの適用のテスト
/// </summary>
public sealed class ThemesManagerTest : IDisposable
{
    private readonly string _directory;
    private readonly string _path;


    public ThemesManagerTest()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"X4_ComplexCalculator.Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _path = Path.Combine(_directory, "App.config.json");
    }


    public void Dispose()
    {
        // テーマは UI のスレッドに残るので，既定に戻す
        Sta.Run(() => AppTheme.Apply(AppTheme.Default));

        if (File.Exists(_path))
        {
            File.SetAttributes(_path, FileAttributes.Normal);
        }

        Directory.Delete(_directory, true);
    }


    [Fact]
    public void ApplySaved_AppliesStoredTheme() => Sta.Run(() =>
    {
        var configuration = CreateConfiguration("jirai");

        ThemesManager.ApplySaved(configuration);

        Assert.Equal("jirai", AppTheme.Current.Id);
    });


    [Theory]
    [InlineData("neon")]
    [InlineData(null)]
    public void ApplySaved_UnknownOrMissing_IsDark(string? theme) => Sta.Run(() =>
    {
        var configuration = CreateConfiguration(theme);
        AppTheme.Apply(AppTheme.Find("white"));

        ThemesManager.ApplySaved(configuration);

        Assert.Equal("dark", AppTheme.Current.Id);
    });


    [Fact]
    public void Themes_AreInOrder_AndCurrentIsChecked() => Sta.Run(() =>
    {
        var manager = new ThemesManager(CreateConfiguration(null));

        Assert.Equal(AppTheme.All.Select(x => x.Id), manager.Themes.Select(x => x.Id));
        Assert.Equal(AppTheme.All.Select(x => x.TitleKey), manager.Themes.Select(x => x.Title));
        Assert.Equal(new[] { "dark" }, CheckedIds(manager));
    });


    [Fact]
    public void Select_Applies_Checks_AndSaves() => Sta.Run(() =>
    {
        var manager = new ThemesManager(CreateConfiguration(null));

        manager.Select("jirai");

        Assert.Equal("jirai", AppTheme.Current.Id);
        Assert.Equal(new[] { "jirai" }, CheckedIds(manager));
        Assert.Equal("jirai", SavedTheme());
    });


    [Fact]
    public void Select_RaisesIsCheckedChanged() => Sta.Run(() =>
    {
        var manager = new ThemesManager(CreateConfiguration(null));
        var raised = new List<string>();
        foreach (var item in manager.Themes)
        {
            item.PropertyChanged += (_, e) => raised.Add($"{item.Id}.{e.PropertyName}");
        }

        manager.Select("jirai");

        Assert.Equal(new[] { "dark.IsChecked", "jirai.IsChecked" }, raised.OrderBy(x => x, StringComparer.Ordinal));
    });


    [Fact]
    public void SelectCommand_OfItem_Selects() => Sta.Run(() =>
    {
        var manager = new ThemesManager(CreateConfiguration(null));

        manager.Themes[1].SelectCommand.Execute(null);

        Assert.Equal("white", AppTheme.Current.Id);
        Assert.Equal(new[] { "white" }, CheckedIds(manager));
    });


    [Fact]
    public void Select_Unknown_Throws_AndChangesNothing() => Sta.Run(() =>
    {
        var configuration = CreateConfiguration("white");
        ThemesManager.ApplySaved(configuration);
        var manager = new ThemesManager(configuration);
        var before = File.ReadAllText(_path);

        Assert.Throws<ArgumentException>(() => manager.Select("neon"));

        Assert.Equal("white", AppTheme.Current.Id);
        Assert.Equal(new[] { "white" }, CheckedIds(manager));
        Assert.Equal(before, File.ReadAllText(_path));
    });


    [Fact]
    public void Select_WhenConfigIsReadOnly_StillApplies() => Sta.Run(() =>
    {
        var manager = new ThemesManager(CreateConfiguration(null));
        File.SetAttributes(_path, FileAttributes.ReadOnly);

        manager.Select("white");

        Assert.Equal("white", AppTheme.Current.Id);
        Assert.Equal(new[] { "white" }, CheckedIds(manager));
    });


    /// <summary>
    /// ほかのプログラムが設定ファイルを掴んでいても（IOException），テーマはその回だけ効く
    /// </summary>
    [Fact]
    public void Select_WhenConfigIsLocked_StillApplies() => Sta.Run(() =>
    {
        var manager = new ThemesManager(CreateConfiguration(null));
        using var locked = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None);

        manager.Select("white");

        Assert.Equal("white", AppTheme.Current.Id);
        Assert.Equal(new[] { "white" }, CheckedIds(manager));
    });


    /// <summary>
    /// 設定メニューの文言が，英語と日本語の両方にある
    /// </summary>
    [Theory]
    [InlineData("", "Settings(_S)", "Theme", "Dark", "White", "Menhera Pink", "Jirai")]
    [InlineData("ja-JP", "設定(_S)", "テーマ", "ダーク", "ホワイト", "メンヘラピンク", "地雷系")]
    public void MenuTexts_AreTranslated(string culture, params string[] expected) => Sta.Run(() =>
    {
        var keys = new[] { "Lang:MainWindow_Menu_Settings_Header", "Lang:MainWindow_Menu_Theme_Title" }
            .Concat(AppTheme.All.Select(x => x.TitleKey));

        var actual = keys.Select(x => (string)LocalizeDictionary.Instance.GetLocalizedObject(x, null, CultureInfo.GetCultureInfo(culture)));

        Assert.Equal(expected, actual);
    });


    /// <summary>
    /// 一時フォルダに設定ファイルを作って読み込む
    /// </summary>
    /// <param name="theme">Theme の値．null なら Theme の鍵を書かない</param>
    private Configuration CreateConfiguration(string? theme)
    {
        var settings = new JObject(
            new JProperty("X4DBPath", ".\\db\\x4.db"),
            new JProperty("CommonDBPath", ".\\db\\common.db"),
            new JProperty("Language", "ja-JP"));
        if (theme is not null)
        {
            settings.Add("Theme", theme);
        }

        File.WriteAllText(_path, new JObject(new JProperty("AppSettings", settings)).ToString());

        return new Configuration(_path);
    }


    private string? SavedTheme() => (string?)JObject.Parse(File.ReadAllText(_path)).SelectToken("AppSettings.Theme");


    private static IEnumerable<string> CheckedIds(ThemesManager manager) =>
        manager.Themes.Where(x => x.IsChecked).Select(x => x.Id).ToArray();
}
