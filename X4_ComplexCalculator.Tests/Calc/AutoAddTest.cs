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


    /// <summary>
    /// 日光 0% ではエネルギーセルを作れないが，自動追加は終わり，個数 0 のモジュールも足さない
    /// </summary>
    [Fact(Timeout = 10000)]
    public async Task AutoAdd_SunlightZero_Terminates()
    {
        using var station = new TestStation();
        station.Data.Settings.Sunlight = 0;
        station.AddModule(SyntheticDb.ModPlate);

        // UI スレッドを塞がないように，別のスレッドで呼ぶ
        await Task.Run(() => station.Products.AutoAddModule());

        Assert.DoesNotContain(station.Data.ModulesInfo.Modules, m => m.Module.ID == SyntheticDb.ModEnergy);
    }
}
