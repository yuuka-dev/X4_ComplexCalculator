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
        const string JSON = @"{
  ""AppSettings"": {
    ""X4DBPath"": "".\\db\\x4.db"",
    ""CommonDBPath"": "".\\db\\common.db"",
    ""Language"": ""ja-JP""
  }
}";
        File.WriteAllText(_path, JSON);

        var configuration = new Configuration(_path);

        Assert.Equal("ja-JP", configuration.Language.Name);
        Assert.Equal(JSON, File.ReadAllText(_path));
    }
}
