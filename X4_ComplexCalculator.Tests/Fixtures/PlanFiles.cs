using System;
using System.IO;
using X4_ComplexCalculator.Main.WorkArea.SaveDataWriter;
using Xunit;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// テストで使う計画のファイル（.x4）を作る
/// </summary>
internal static class PlanFiles
{
    /// <summary>
    /// 指定したモジュールを持つ計画を <paramref name="path"/> に書く．保存ダイアログは出ない
    /// </summary>
    public static void Save(string path, params (string moduleId, long count)[] modules) => Sta.Run(() =>
    {
        using var station = new TestStation();
        foreach (var (moduleId, count) in modules)
        {
            station.AddModule(moduleId, count);
        }

        // 保存先を先に入れておくと，保存ダイアログは出ない
        var writer = new SQLiteSaveDataWriter(station.MessageBox) { SaveFilePath = path };
        Assert.True(writer.Save(station));
    });


    /// <summary>
    /// 一時フォルダを作る．使い終わったら <see cref="DeleteDirectory"/> で消す
    /// </summary>
    public static string CreateDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"X4_ComplexCalculator.Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }


    /// <summary>
    /// 一時フォルダを消す．消せなくてもテストの結果には影響させない
    /// </summary>
    public static void DeleteDirectory(string directory)
    {
        try
        {
            Directory.Delete(directory, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
