using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Calc;

/// <summary>
/// 労働者の今の計算結果を固定する
/// </summary>
[Collection("X4Database")]
public class WorkforceTest
{
    [Fact]
    public void Workforce_FullyStaffed_RaisesOutput() => Sta.Run(() =>
    {
        using var station = new TestStation();
        station.AddModule(SyntheticDb.ModPlate);
        station.AddModule(SyntheticDb.ModHab);

        station.Data.Settings.Workforce.AlwaysMaximum = true;

        Assert.Equal(2250, station.Amount(SyntheticDb.Plate));      // 1500 × 1.5
        Assert.Equal(-1200, station.Amount(SyntheticDb.Energy));    // 消費量は変わらない
    });


    [Fact]
    public void Workforce_NeedAndCapacity() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModPlate);
        station.AddModule(SyntheticDb.ModFood);
        station.AddModule(SyntheticDb.ModHab);

        // 式から出した値 (必要 200 + 50 = 250，収容 250) と実際の値は一致した
        Assert.Equal(250, station.Data.Settings.Workforce.Need);
        Assert.Equal(250, station.Data.Settings.Workforce.Capacity);
    });
}
