using System.Linq;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Calc;

/// <summary>
/// 保管庫と保管庫割当の今の計算結果を固定する
/// </summary>
[Collection("X4Database")]
public class StoragesTest
{
    [Fact]
    public void Storages_SumsCapacityByType() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModStor, 2);

        var storage = Assert.Single(station.Data.StoragesInfo.Storages);
        Assert.Equal("container", storage.TransportType.TransportTypeID);
        Assert.Equal(20000, storage.Capacity);
    });


    [Fact]
    public void StorageAssign_AfterOneHour() => Sta.Run(() =>
    {
        using var station = new TestStation();

        station.AddModule(SyntheticDb.ModEnergy);
        station.AddModule(SyntheticDb.ModStor);

        // 式から出した値 (1 時間後 6000 × 1 = 6000 個，容量 10000 ÷ 体積 1) と実際の値は一致した
        var assign = Assert.Single(station.Data.StorageAssignInfo.StorageAssign);
        Assert.Equal(SyntheticDb.Energy, assign.WareID);
        Assert.Equal(1, assign.Hour);
        Assert.Equal(6000, assign.ProductPerHour);
        Assert.Equal(6000, assign.AfterCount);
        Assert.Equal(0, assign.AllocCount);             // 割当は自動では入らない
        Assert.Equal(1, assign.StorageStatus);          // 指定時間後の個数が割当を超える
        Assert.Equal(10000, assign.CapacityInfo.TotalCapacity);
        Assert.Equal(10000, assign.AllocableCount);
        Assert.Equal(10000, assign.MaxAllocableCount);
    });
}
