using System;
using System.IO;
using System.Linq;
using X4_ComplexCalculator.Main.WorkArea.SaveDataReader;
using X4_ComplexCalculator.Main.WorkArea.SaveDataWriter;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Calc;

/// <summary>
/// 保存して読み込むと同じステーションになることを固定する
/// </summary>
[Collection("X4Database")]
public class SaveLoadTest
{
    [Fact]
    public void SaveThenLoad_KeepsModulesAndSettings() => Sta.Run(() =>
    {
        var path = Path.Combine(Path.GetTempPath(), $"X4_ComplexCalculator.Tests_{Guid.NewGuid():N}.x4");
        try
        {
            using var saved = new TestStation();
            saved.AddModule(SyntheticDb.ModPlate, 3);
            saved.AddModule(SyntheticDb.ModHab, 0);
            saved.Data.Settings.Sunlight = 80;
            saved.Data.Settings.IsHeadquarters = true;

            // 保存先を先に入れておくと，保存ダイアログは出ない
            var writer = new SQLiteSaveDataWriter(saved.MessageBox) { SaveFilePath = path };
            Assert.True(writer.Save(saved));

            using var loaded = new TestStation();
            var reader = SaveDataReaderFactory.CreateSaveDataReader(path, loaded);
            Assert.True(reader.Load(new Progress<int>()));

            Assert.Equal(
                new[] { (SyntheticDb.ModPlate, 3L), (SyntheticDb.ModHab, 0L) },
                loaded.Data.ModulesInfo.Modules.Select(x => (x.Module.ID, x.ModuleCount)));
            Assert.Equal(80, loaded.Data.Settings.Sunlight);
            Assert.True(loaded.Data.Settings.IsHeadquarters);
        }
        finally
        {
            File.Delete(path);
        }
    });
}
