using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// テストを動かす環境を，毎回同じにそろえる
/// </summary>
/// <remarks>
/// 製品の <c>Configuration.Instance</c> は，実行フォルダ（テストでは出力フォルダ）の <c>App.config.json</c> を読む．
/// このファイルが無いと言語は OS に合わせて決まり，あると前の回のテストが書いた言語とテーマが残る．
/// どちらでも，動かす場所によって結果が変わってしまう（英語の環境の CI でだけ落ちたことがある）．
/// </remarks>
internal static class TestEnvironment
{
    /// <summary>
    /// テストで使う言語
    /// </summary>
    public const string Language = "ja-JP";


    /// <summary>
    /// テストのコードが動き出す前に，設定ファイルを決まった内容に書き直す
    /// </summary>
    /// <remarks>
    /// <c>Configuration.Instance</c> は，最初に触られたときに 1 回だけファイルを読む．
    /// どのテストが最初に動くかは決まっていないので，モジュールの初期化で書く．
    /// ファイル名は，製品の <c>Configuration.Instance</c> が読む名前に合わせてある．
    /// </remarks>
    [ModuleInitializer]
    internal static void ResetConfiguration()
    {
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App.config.json");

        // DB の場所は，製品が設定ファイルを作り直すときの既定値と同じ．テーマは書かない（既定の Dark になる）
        var text = $@"{{
  ""AppSettings"": {{
    ""X4DBPath"": "".\\db\\x4.db"",
    ""CommonDBPath"": "".\\db\\common.db"",
    ""Language"": ""{Language}""
  }}
}}
";

        File.WriteAllText(path, text);
    }
}
