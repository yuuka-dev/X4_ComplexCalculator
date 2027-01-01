using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using X4_ComplexCalculator.Common.Localize;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Common;

/// <summary>
/// 言語ファイル (CSV) から文言を引く処理のテスト
/// </summary>
/// <remarks>
/// 言語ごとのファイル（<c>名前.en-US.csv</c> など）に無い文言は，既定のファイル（<c>名前.csv</c>）から引く．
/// 既定のファイルをまだ読んでいなくても引けることを，毎回新しい <see cref="CSVLocalizationProvider"/> で確かめる．
/// テスト用の言語ファイルは，テストの出力フォルダの <c>Localization</c> に作り，終わったら消す．
/// </remarks>
public sealed class CSVLocalizationProviderTest : IDisposable
{
    /// <summary>
    /// 専用のファイルを用意する言語
    /// </summary>
    private static readonly CultureInfo _english = CultureInfo.GetCultureInfo("en-US");


    /// <summary>
    /// 専用のファイルを用意しない言語
    /// </summary>
    private static readonly CultureInfo _german = CultureInfo.GetCultureInfo("de-DE");


    private readonly string _directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Localization");


    /// <summary>
    /// テストごとに別の名前にして，製品の言語ファイル（Lang）とも，ほかのテストとも重ならないようにする
    /// </summary>
    private readonly string _dictionary = $"Test_{Guid.NewGuid():N}";


    private readonly List<string> _files = new();


    public void Dispose()
    {
        foreach (var file in _files)
        {
            File.Delete(file);
        }
    }


    [Fact]
    public void LanguageFile_IsUsedBeforeDefaultFile() => Sta.Run(() =>
    {
        Write("", "Title;Default");
        Write("en-US", "Title;English");

        Assert.Equal("English", Get(new CSVLocalizationProvider(), "Title", _english));
    });


    /// <summary>
    /// 英語の環境の CI で落ちた形．既定のファイルを読む前に，専用のファイルがある言語で引く
    /// </summary>
    [Fact]
    public void MissingInLanguageFile_FallsBackToDefaultFile_BeforeDefaultFileWasRead() => Sta.Run(() =>
    {
        Write("", "Title;Default", "OnlyInDefault;FromDefault");
        Write("en-US", "Title;English");

        Assert.Equal("FromDefault", Get(new CSVLocalizationProvider(), "OnlyInDefault", _english));
    });


    [Fact]
    public void EmptyInLanguageFile_FallsBackToDefaultFile() => Sta.Run(() =>
    {
        Write("", "Title;Default");
        Write("en-US", "Title;");

        Assert.Equal("Default", Get(new CSVLocalizationProvider(), "Title", _english));
    });


    [Fact]
    public void FallBack_WorksAlsoAfterDefaultFileWasRead() => Sta.Run(() =>
    {
        Write("", "Title;Default", "OnlyInDefault;FromDefault");
        Write("en-US", "Title;English");
        var provider = new CSVLocalizationProvider();

        Assert.Equal("Default", Get(provider, "Title", CultureInfo.InvariantCulture));
        Assert.Equal("FromDefault", Get(provider, "OnlyInDefault", _english));
        Assert.Equal("English", Get(provider, "Title", _english));
    });


    [Fact]
    public void LanguageWithoutFile_UsesDefaultFile() => Sta.Run(() =>
    {
        Write("", "Title;Default");
        Write("en-US", "Title;English");

        Assert.Equal("Default", Get(new CSVLocalizationProvider(), "Title", _german));
    });


    /// <summary>
    /// どこにも無い文言は，鍵の名前をそのまま返す（例外にしない）
    /// </summary>
    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("")]
    public void UnknownKey_ReturnsKeyName(string culture) => Sta.Run(() =>
    {
        Write("", "Title;Default");
        Write("en-US", "Title;English");

        Assert.Equal("NoSuchKey", Get(new CSVLocalizationProvider(), "NoSuchKey", CultureInfo.GetCultureInfo(culture)));
    });


    /// <summary>
    /// 既定のファイルが無くても，専用のファイルにある文言は引ける．無い文言は鍵の名前になる
    /// </summary>
    [Fact]
    public void NoDefaultFile_DoesNotThrow() => Sta.Run(() =>
    {
        Write("en-US", "Title;English");
        var provider = new CSVLocalizationProvider();

        Assert.Equal("English", Get(provider, "Title", _english));
        Assert.Equal("NoSuchKey", Get(provider, "NoSuchKey", _english));
    });


    /// <summary>
    /// 製品の言語ファイルで確かめる．英語のファイル（Lang.en-US.csv）には，ほとんどの文言が無い
    /// </summary>
    [Fact]
    public void ProductFiles_EnglishFirst_ReadsDefaultFile() => Sta.Run(() =>
    {
        const string Key = "Lang:MainWindow_Title";
        var expected = (string)new CSVLocalizationProvider().GetLocalizedObject(Key, null!, CultureInfo.InvariantCulture);

        var actual = (string)new CSVLocalizationProvider().GetLocalizedObject(Key, null!, _english);

        Assert.NotEqual("MainWindow_Title", expected);
        Assert.Equal(expected, actual);
    });


    /// <summary>
    /// テスト用の言語ファイルを書く
    /// </summary>
    /// <param name="culture">言語の名前．空なら既定のファイル</param>
    /// <param name="lines">「鍵;文言」の行</param>
    private void Write(string culture, params string[] lines)
    {
        var name = culture.Length == 0 ? $"{_dictionary}.csv" : $"{_dictionary}.{culture}.csv";
        var path = Path.Combine(_directory, name);

        Directory.CreateDirectory(_directory);
        File.WriteAllLines(path, lines);
        _files.Add(path);
    }


    private string Get(CSVLocalizationProvider provider, string key, CultureInfo culture)
        => (string)provider.GetLocalizedObject($"{_dictionary}:{key}", null!, culture);
}
