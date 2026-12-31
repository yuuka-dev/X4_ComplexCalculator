using System.Linq;
using System.Threading.Tasks;
using X4_ComplexCalculator.Common.Dialog.MessageBoxes;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Calc;

/// <summary>
/// モジュールの自動追加の今の動きを固定する
/// </summary>
[Collection("X4Database")]
public class AutoAddTest
{
    [Fact]
    public void AutoAdd_FillsTier1Shortage_ButNotTier0() => Sta.Run(() =>
    {
        using var station = new TestStation();
        station.AddModule(SyntheticDb.ModPlate);

        station.Products.AutoAddModule();

        Assert.True(station.Amount(SyntheticDb.Energy) >= 0);
        Assert.Equal(-2400, station.Amount(SyntheticDb.Ore));           // 階級 0 は追わない
        Assert.Contains(station.Data.ModulesInfo.Modules, m => m.Module.ID == SyntheticDb.ModEnergy && m.ModuleCount == 1);
    });


    [Fact]
    public void AutoAdd_AnswerNo_AddsNothing() => Sta.Run(() =>
    {
        using var station = new TestStation();
        station.AddModule(SyntheticDb.ModPlate);
        station.MessageBox.Answer = LocalizedMessageBoxResult.No;

        station.Products.AutoAddModule();

        Assert.Equal(1, station.MessageBox.Calls);
        Assert.Equal(SyntheticDb.ModPlate, Assert.Single(station.Data.ModulesInfo.Modules).Module.ID);
        Assert.Equal(-1200, station.Amount(SyntheticDb.Energy));
    });


    // 既存の不具合: 日光 0 では AutoAddModule が戻らない．ProductCalculator.CalcNeedModules が，生産数が 0 の
    // モジュールも「0 個追加」として返し続けるので，ProductsGridModel.AutoAddModule の while (true) を抜けられない．
    // 直したら Skip を外す．
    [Fact(Timeout = 10000, Skip = "既存の不具合: 日光 0 で AutoAddModule が終わらない")]
    public async Task AutoAdd_SunlightZero_Terminates()
    {
        using var station = new TestStation();
        station.Data.Settings.Sunlight = 0;
        station.AddModule(SyntheticDb.ModPlate);

        // UI スレッドを塞がないように，別のスレッドで呼ぶ
        await Task.Run(() => station.Products.AutoAddModule());
    }
}
