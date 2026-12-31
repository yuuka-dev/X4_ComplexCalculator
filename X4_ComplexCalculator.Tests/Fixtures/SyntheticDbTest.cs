using System;
using X4_ComplexCalculator.DB;
using X4_ComplexCalculator.DB.X4DB.Interfaces;
using Xunit;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 架空の DB が製品の読み込み処理を通ることを確かめる
/// </summary>
[Collection("X4Database")]
public class SyntheticDbTest
{
    private readonly X4DatabaseFixture _fixture;


    public SyntheticDbTest(X4DatabaseFixture fixture) => _fixture = fixture;


    [Fact]
    public void SyntheticDb_LoadsWaresAndModules()
    {
        var ware = X4Database.Instance.Ware;
        Assert.Equal(0, ware.Get(SyntheticDb.Ore).WareGroup.Tier);
        Assert.Equal(2, ware.Get(SyntheticDb.Plate).WareGroup.Tier);
        Assert.Equal(16, ware.Get(SyntheticDb.Energy).AvgPrice);
        var plateModule = ware.Get<IX4Module>(SyntheticDb.ModPlate);
        Assert.Equal(200, plateModule.MaxWorkers);
        Assert.Equal(250, ware.Get<IX4Module>(SyntheticDb.ModHab).WorkersCapacity);
    }


    [Fact]
    public void OpenForTests_SamePathTwice_IsNoOp_OtherPath_Throws()
    {
        var before = X4Database.Instance;

        X4Database.OpenForTests(_fixture.DbPath);   // 2 回目．何も起きない

        Assert.Same(before, X4Database.Instance);
        Assert.Throws<InvalidOperationException>(() => X4Database.OpenForTests(_fixture.DbPath + ".other"));
    }
}
