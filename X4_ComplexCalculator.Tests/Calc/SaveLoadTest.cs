using System;
using System.IO;
using System.Linq;
using X4_ComplexCalculator.Main.WorkArea.SaveDataReader;
using X4_ComplexCalculator.Main.WorkArea.SaveDataWriter;
using X4_ComplexCalculator.Main.WorkArea.UI.BuildResourcesGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.ProductsGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.StorageAssign;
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


    /// <summary>
    /// 労働者の設定，単価，「購入しない」「販売しない」，保管庫割当も保存して読み込める
    /// </summary>
    [Theory]
    [InlineData(false, 123)]    // 実数を指定する
    [InlineData(true, 500)]     // 「常に最大」は収容人数になる
    public void SaveThenLoad_KeepsWorkforcePricesAndAssign(bool alwaysMaximum, long actual) => Sta.Run(() =>
    {
        var path = Path.Combine(Path.GetTempPath(), $"X4_ComplexCalculator.Tests_{Guid.NewGuid():N}.x4");
        try
        {
            using var saved = new TestStation();
            saved.AddModule(SyntheticDb.ModPlate, 3);
            saved.AddModule(SyntheticDb.ModHab, 2);
            saved.AddModule(SyntheticDb.ModStor);

            saved.Data.Settings.Workforce.AlwaysMaximum = alwaysMaximum;
            if (!alwaysMaximum)
            {
                saved.Data.Settings.Workforce.Actual = actual;
            }

            var savedPlate = Product(saved, SyntheticDb.Plate);
            savedPlate.UnitPrice = 290;                             // 既定は 225
            savedPlate.NoSell = true;
            Product(saved, SyntheticDb.Energy).NoBuy = true;

            var savedResource = Resource(saved, SyntheticDb.Plate);
            savedResource.UnitPrice = 160;                          // 既定は 225
            Resource(saved, SyntheticDb.Energy).NoBuy = true;

            Assign(saved, SyntheticDb.Plate).AllocCount = 77;

            var writer = new SQLiteSaveDataWriter(saved.MessageBox) { SaveFilePath = path };
            Assert.True(writer.Save(saved));

            using var loaded = new TestStation();
            var reader = SaveDataReaderFactory.CreateSaveDataReader(path, loaded);
            Assert.True(reader.Load(new Progress<int>()));

            Assert.Equal(alwaysMaximum, loaded.Data.Settings.Workforce.AlwaysMaximum);
            Assert.Equal(actual, loaded.Data.Settings.Workforce.Actual);

            var plate = Product(loaded, SyntheticDb.Plate);
            Assert.Equal(290, plate.UnitPrice);
            Assert.True(plate.NoSell);
            Assert.False(plate.NoBuy);

            var energy = Product(loaded, SyntheticDb.Energy);
            Assert.Equal(16, energy.UnitPrice);
            Assert.True(energy.NoBuy);
            Assert.False(energy.NoSell);

            Assert.Equal(160, Resource(loaded, SyntheticDb.Plate).UnitPrice);
            Assert.False(Resource(loaded, SyntheticDb.Plate).NoBuy);
            Assert.True(Resource(loaded, SyntheticDb.Energy).NoBuy);

            Assert.Equal(77, Assign(loaded, SyntheticDb.Plate).AllocCount);
            Assert.Equal(0, Assign(loaded, SyntheticDb.Energy).AllocCount);
        }
        finally
        {
            File.Delete(path);
        }
    });


    private static ProductsGridItem Product(TestStation station, string wareId)
        => station.Data.ProductsInfo.Products.Single(x => x.Ware.ID == wareId);


    private static BuildResourcesGridItem Resource(TestStation station, string wareId)
        => station.Data.BuildResourcesInfo.BuildResources.Single(x => x.Ware.ID == wareId);


    private static StorageAssignGridItem Assign(TestStation station, string wareId)
        => station.Data.StorageAssignInfo.StorageAssign.Single(x => x.WareID == wareId);
}
