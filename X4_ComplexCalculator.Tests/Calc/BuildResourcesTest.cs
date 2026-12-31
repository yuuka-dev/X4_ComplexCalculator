using System.Linq;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Calc;

/// <summary>
/// 建造資材の今の計算結果を固定する
/// </summary>
[Collection("X4Database")]
public class BuildResourcesTest
{
    [Fact]
    public void BuildResources_SumsModuleWares() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModEnergy);
        station.AddModule(SyntheticDb.ModPlate);

        var resources = station.Data.BuildResourcesInfo.BuildResources.ToDictionary(x => x.Ware.ID, x => x.Amount);
        Assert.Equal(2, resources.Count);
        Assert.Equal(400, resources[SyntheticDb.Plate]);
        Assert.Equal(700, resources[SyntheticDb.Energy]);
        // 単価は最低価格と最高価格の中間 (板は 225．平均価格は 200)
        Assert.Equal(400 * 225 + 700 * 16, station.BuildingCost);   // 101200
    });
}
