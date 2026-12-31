using System;
using System.IO;
using X4_ComplexCalculator.DB;
using Xunit;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 一時フォルダに架空の DB を作り，<see cref="X4Database"/> を開く
/// </summary>
/// <remarks>
/// <see cref="X4Database"/> と <c>ProductCalculator</c> は静的に 1 つなので，DB を使うテストは必ず
/// collection <c>"X4Database"</c> に入れる．fixture は 1 つだけ．
/// </remarks>
public sealed class X4DatabaseFixture : IDisposable
{
    private readonly string _directory;


    /// <summary>
    /// 開いた DB のパス
    /// </summary>
    public string DbPath { get; }


    public X4DatabaseFixture()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"X4_ComplexCalculator.Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        DbPath = SyntheticDb.Create(_directory);
        X4Database.OpenForTests(DbPath);
    }


    public void Dispose()
    {
        // 接続を閉じないと一時ファイルを消せない (読み込んだ内容はメモリに残る)
        X4Database.Instance.Dispose();

        try
        {
            Directory.Delete(_directory, true);
        }
        catch (IOException)
        {
            // 消せなくても，テストの結果には影響しない
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}


/// <summary>
/// <see cref="X4Database"/> はプロセスで 1 つなので，使うテストはこのコレクションにまとめる
/// </summary>
[CollectionDefinition("X4Database")]
public class X4DatabaseCollection : ICollectionFixture<X4DatabaseFixture>
{
}
