using System;
using System.Linq;
using X4_ComplexCalculator.DB;
using X4_ComplexCalculator.DB.X4DB.Interfaces;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Main.WorkArea.UI.BuildResourcesGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.ModulesGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.ProductsGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.StationSummary.BuildingCost;
using X4_ComplexCalculator.Main.WorkArea.UI.StationSummary.Profit;
using X4_ComplexCalculator.Main.WorkArea.UI.StationSummary.WorkForce.ModuleInfo;
using X4_ComplexCalculator.Main.WorkArea.UI.StationSummary.WorkForce.NeedWareInfo;
using X4_ComplexCalculator.Main.WorkArea.UI.StorageAssign;
using X4_ComplexCalculator.Main.WorkArea.UI.StoragesGrid;
using X4_ComplexCalculator.Main.WorkArea.WorkAreaData;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 画面 (ViewModel) を作らずに，計算モデルだけを <c>WorkAreaViewModel</c> と同じ順で組んだステーション
/// </summary>
internal sealed class TestStation : IWorkArea, IDisposable
{
    #region メンバ
    private readonly WorkForceModuleInfoModel _workForceModuleInfo;
    private readonly NeedWareInfoModel _needWareInfo;
    private readonly ProfitModel _profit;
    private readonly BuildingCostModel _buildingCost;
    private readonly ModulesGridModel _modules;
    private readonly BuildResourcesGridModel _buildResources;
    private readonly StoragesGridModel _storages;
    private readonly StorageAssignModel _storageAssign;
    #endregion


    #region プロパティ
    public IStationData Data { get; }


    public FakeMessageBox MessageBox { get; } = new();


    public ProductsGridModel Products { get; }


    /// <summary>
    /// 利益/h
    /// </summary>
    public long Profit => _profit.Profit;


    /// <summary>
    /// 建造費用の合計
    /// </summary>
    public long BuildingCost => _buildingCost.BuildingCost;


    public string Title { get; set; } = "";


    IStationData IWorkArea.StationData => Data;
    #endregion


    public TestStation()
    {
        Data = Sta.Run(() => new StationData());

        // StationSummaryViewModel
        _workForceModuleInfo = Sta.Run(() => new WorkForceModuleInfoModel(Data.ModulesInfo, Data.Settings));
        _needWareInfo = Sta.Run(() => new NeedWareInfoModel(Data.ModulesInfo, Data.ProductsInfo));
        _profit = Sta.Run(() => new ProfitModel(Data.ProductsInfo));
        _buildingCost = Sta.Run(() => new BuildingCostModel(Data.BuildResourcesInfo));

        // ModulesGridViewModel 以降
        _modules = Sta.Run(() => new ModulesGridModel(Data.ModulesInfo, MessageBox));
        Products = Sta.Run(() => new ProductsGridModel(Data.ModulesInfo, Data.ProductsInfo, Data.Settings, MessageBox));
        _buildResources = Sta.Run(() => new BuildResourcesGridModel(Data.ModulesInfo, Data.BuildResourcesInfo));
        _storages = Sta.Run(() => new StoragesGridModel(Data.ModulesInfo, Data.StoragesInfo));
        _storageAssign = Sta.Run(() => new StorageAssignModel(Data.ProductsInfo, Data.StoragesInfo, Data.StorageAssignInfo));
    }


    /// <summary>
    /// モジュールを追加する
    /// </summary>
    public ModulesGridItem AddModule(string moduleId, long count = 1)
    {
        return Sta.Run(() =>
        {
            var module = X4Database.Instance.Ware.Get<IX4Module>(moduleId);
            var item = new ModulesGridItem(module, null, count);
            Data.ModulesInfo.Modules.AddRange(new[] { item });
            return item;
        });
    }


    /// <summary>
    /// 製品の一覧にある品目の個数/h を返す．無ければ 0
    /// </summary>
    public long Amount(string wareId)
        => Sta.Run(() => Data.ProductsInfo.Products.Where(x => x.Ware.ID == wareId).Sum(x => x.Count));


    public void Dispose()
    {
        Sta.Run(() =>
        {
            _workForceModuleInfo.Dispose();
            _needWareInfo.Dispose();
            _profit.Dispose();
            _buildingCost.Dispose();
            _modules.Dispose();
            Products.Dispose();
            _buildResources.Dispose();
            _storages.Dispose();
            _storageAssign.Dispose();
        });
    }
}
