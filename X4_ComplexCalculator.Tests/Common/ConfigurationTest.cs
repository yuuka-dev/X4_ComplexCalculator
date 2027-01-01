using System;
using System.IO;
using Newtonsoft.Json.Linq;
using X4_ComplexCalculator.Common;
using Xunit;

namespace X4_ComplexCalculator.Tests.Common;

/// <summary>
/// 設定ファイル読み込みのテスト
/// </summary>
public sealed class ConfigurationTest : IDisposable
{
    private readonly string _directory;
    private readonly string _path;


    public ConfigurationTest()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"X4_ComplexCalculator.Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _path = Path.Combine(_directory, "App.config.json");
    }


    public void Dispose() => Directory.Delete(_directory, true);


    /// <summary>
    /// 自動更新をやめる前の版が作った設定ファイル（CheckUpdateAtLaunch が残っている）も読める
    /// </summary>
    [Fact]
    public void Configuration_LeftoverCheckUpdateKey_IsIgnored()
    {
        File.WriteAllText(_path, @"{
  ""AppSettings"": {
    ""X4DBPath"": "".\\db\\x4.db"",
    ""CommonDBPath"": "".\\db\\common.db"",
    ""Language"": ""ja-JP"",
    ""CheckUpdateAtLaunch"": ""True""
  }
}");

        var configuration = new Configuration(_path);

        Assert.Equal("ja-JP", configuration.Language.Name);
        var json = JObject.Parse(File.ReadAllText(_path));
        Assert.Equal("ja-JP", (string?)json.SelectToken("AppSettings.Language"));
    }


    /// <summary>
    /// CheckUpdateAtLaunch の無い設定ファイルは，修復（書き換え）されずにそのまま読める
    /// </summary>
    [Fact]
    public void Configuration_WithoutCheckUpdateKey_IsValid()
    {
        // 修復の書き出し（字下げした形）と違う，1 行に詰めた形にする．書き直されると字面が変わるので分かる
        const string JSON = @"{""AppSettings"":{""X4DBPath"":"".\\db\\x4.db"",""CommonDBPath"":"".\\db\\common.db"",""Language"":""ja-JP""}}";
        File.WriteAllText(_path, JSON);

        var configuration = new Configuration(_path);

        Assert.Equal("ja-JP", configuration.Language.Name);
        Assert.Equal(JSON, File.ReadAllText(_path));
    }


    /// <summary>
    /// Theme の無い有効な設定ファイルは，書き換えない
    /// </summary>
    [Fact]
    public void Theme_Missing_IsNull_AndFileIsNotRewritten()
    {
        // 書き直すと消える鍵も入れておく（修復の書き出しと同じ形だと，書き直しても見分けが付かないため）
        WriteSettings(@"""CheckUpdateAtLaunch"": ""True""");
        var before = File.ReadAllText(_path);

        var configuration = new Configuration(_path);

        Assert.Null(configuration.Theme);
        Assert.Equal(before, File.ReadAllText(_path));
    }


    /// <summary>
    /// 知らない値もそのまま返す（扱いは AppTheme.Find の役目）
    /// </summary>
    [Fact]
    public void Theme_ReadsStoredValue()
    {
        WriteSettings(@"""Theme"": ""neon""");

        Assert.Equal("neon", new Configuration(_path).Theme);
    }


    [Fact]
    public void Theme_Set_AddsKey_KeepsOthers()
    {
        WriteSettings(@"""CheckUpdateAtLaunch"": ""True""");
        var configuration = new Configuration(_path);

        configuration.Theme = "jirai";

        Assert.Equal("jirai", configuration.Theme);

        var json = JObject.Parse(File.ReadAllText(_path));
        Assert.Equal("jirai", (string?)json.SelectToken("AppSettings.Theme"));
        Assert.Equal(".\\db\\x4.db", (string?)json.SelectToken("AppSettings.X4DBPath"));
        Assert.Equal(".\\db\\common.db", (string?)json.SelectToken("AppSettings.CommonDBPath"));
        Assert.Equal("ja-JP", (string?)json.SelectToken("AppSettings.Language"));
        Assert.Equal("True", (string?)json.SelectToken("AppSettings.CheckUpdateAtLaunch"));

        Assert.Equal("jirai", new Configuration(_path).Theme);
    }


    [Fact]
    public void Theme_Set_Overwrites()
    {
        WriteSettings(@"""Theme"": ""white""");

        new Configuration(_path).Theme = "menhera-pink";

        Assert.Equal("menhera-pink", new Configuration(_path).Theme);
    }


    /// <summary>
    /// 手で書いた鍵の大文字・小文字が違っていても，同じ鍵を 2 つ作らない（2 つになると，次の起動で設定が初期化される）
    /// </summary>
    [Fact]
    public void Theme_Set_KeyOfOtherCase_IsNotDuplicated()
    {
        WriteSettings(@"""theme"": ""white""");
        var configuration = new Configuration(_path);

        configuration.Theme = "jirai";

        Assert.Equal("jirai", configuration.Theme);
        var settings = (JObject)JObject.Parse(File.ReadAllText(_path))["AppSettings"]!;
        Assert.Single(settings.Properties(), x => string.Equals(x.Name, "Theme", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("jirai", new Configuration(_path).Theme);
    }


    /// <summary>
    /// 必須の鍵が欠けた設定ファイルを修復しても，テーマは残る
    /// </summary>
    [Fact]
    public void Repair_KeepsTheme()
    {
        File.WriteAllText(_path, @"{
  ""AppSettings"": {
    ""X4DBPath"": "".\\db\\x4.db"",
    ""Theme"": ""jirai""
  }
}");

        var configuration = new Configuration(_path);

        Assert.Equal("jirai", configuration.Theme);
        var json = JObject.Parse(File.ReadAllText(_path));
        Assert.Equal("jirai", (string?)json.SelectToken("AppSettings.Theme"));
        Assert.NotNull(json.SelectToken("AppSettings.X4DBPath"));
        Assert.NotNull(json.SelectToken("AppSettings.CommonDBPath"));
        Assert.NotNull(json.SelectToken("AppSettings.Language"));
    }


    /// <summary>
    /// 必須の 3 つの鍵に，<paramref name="extra"/> の 1 行を足した設定ファイルを書く
    /// </summary>
    private void WriteSettings(string extra) => File.WriteAllText(_path, @"{
  ""AppSettings"": {
    ""X4DBPath"": "".\\db\\x4.db"",
    ""CommonDBPath"": "".\\db\\common.db"",
    ""Language"": ""ja-JP"",
    " + extra + @"
  }
}");
}
