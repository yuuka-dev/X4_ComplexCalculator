using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Calc;

/// <summary>
/// 製品の個数/h と利益の今の計算結果を固定する (労働者 0，日光 100%)
/// </summary>
[Collection("X4Database")]
public class ProductsTest
{
    [Fact]
    public void EnergyModule_Produces6000PerHour() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModEnergy);

        Assert.Equal(6000, station.Amount(SyntheticDb.Energy));
    });


    [Fact]
    public void PlateModule_ProducesAndConsumes() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModPlate);

        Assert.Equal(1500, station.Amount(SyntheticDb.Plate));
        Assert.Equal(-1200, station.Amount(SyntheticDb.Energy));
        Assert.Equal(-2400, station.Amount(SyntheticDb.Ore));
    });


    [Fact]
    public void FoodModule_ProducesAndConsumes() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModFood);

        Assert.Equal(6000, station.Amount(SyntheticDb.Food));
        Assert.Equal(-1500, station.Amount(SyntheticDb.Energy));
    });


    [Fact]
    public void ModuleCount_Multiplies() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModPlate, 2);

        Assert.Equal(3000, station.Amount(SyntheticDb.Plate));
        Assert.Equal(-2400, station.Amount(SyntheticDb.Energy));
        Assert.Equal(-4800, station.Amount(SyntheticDb.Ore));
    });


    [Fact]
    public void TwoModules_NetAmount() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModEnergy);
        station.AddModule(SyntheticDb.ModPlate);

        Assert.Equal(4800, station.Amount(SyntheticDb.Energy));
    });


    [Fact]
    public void Sunlight50_HalvesEnergy() => Sta.Run(() =>
    {
        using var station = new TestStation();
        station.AddModule(SyntheticDb.ModEnergy);

        station.Data.Settings.Sunlight = 50;

        Assert.Equal(3000, station.Amount(SyntheticDb.Energy));
    });


    [Fact]
    public void Habitation_ConsumesFood() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModHab);

        Assert.Equal(-750, station.Amount(SyntheticDb.Food));
    });


    [Fact]
    public void ModuleCountZero_ContributesNothing() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var module = station.AddModule(SyntheticDb.ModPlate);

        module.ModuleCount = 0;

        Assert.Equal(0, station.Amount(SyntheticDb.Plate));
        Assert.Equal(0, station.Amount(SyntheticDb.Energy));
        Assert.Equal(0, station.Amount(SyntheticDb.Ore));
    });


    [Fact]
    public void RemoveModule_RemovesProducts() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var module = station.AddModule(SyntheticDb.ModPlate);
        Assert.NotEmpty(station.Data.ProductsInfo.Products);

        station.Data.ModulesInfo.Modules.Remove(module);

        Assert.Empty(station.Data.ProductsInfo.Products);
    });


    [Fact]
    public void Profit_SumsPrices() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModEnergy);
        station.AddModule(SyntheticDb.ModPlate);

        // 単価の既定は平均価格ではなく，最低価格と最高価格の中間 (板は 225．平均価格は 200)
        // 4800×16 + 1500×225 − 2400×50 = 294300
        Assert.Equal(294300, station.Profit);
    });
}
