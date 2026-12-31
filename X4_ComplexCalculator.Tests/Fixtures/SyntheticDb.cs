using Dapper;
using System;
using System.IO;
using System.Linq;
using X4_ComplexCalculator.DB;
using X4_DataExporterWPF.Export;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// テスト用の架空の X4 データベースを作る (ゲームから抽出したデータは使わない)
/// </summary>
internal static class SyntheticDb
{
    #region ID
    public const string Ore = "t_ore";
    public const string Energy = "t_energy";
    public const string Food = "t_food";
    public const string Plate = "t_plate";

    /// <summary>
    /// 労働者の消費ウェア．製品のコードがこの ID で引くので，この ID のままにする
    /// </summary>
    public const string WorkUnit = "workunit_busy";

    public const string ModEnergy = "t_mod_energy";
    public const string ModFood = "t_mod_food";
    public const string ModPlate = "t_mod_plate";
    public const string ModHab = "t_mod_hab";
    public const string ModStor = "t_mod_stor";

    /// <summary>
    /// 本部モジュール．<c>WorkForceModuleInfoModel</c> がコンストラクタでこの ID を引くので，この ID の行が要る (中身は架空)
    /// </summary>
    public const string Headquarters = "module_player_prod_hq_01_macro";

    public const string Faction = "t_faction";
    public const string Race = "t_race";
    #endregion


    /// <summary>
    /// <paramref name="directory"/> に x4.db を作る
    /// </summary>
    /// <param name="directory">作る先のフォルダ</param>
    /// <returns>作った DB のパス</returns>
    internal static string Create(string directory)
    {
        var path = Path.Combine(directory, "x4.db");
        var schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Schema.sql"));

        using var db = new DBConnection(path);
        db.BeginTransaction(x =>
        {
            x.Execute(schema);
            InsertMasters(x);
            InsertWares(x);
            InsertModules(x);
        });

        return path;
    }


    /// <summary>
    /// 品目以外の表に行を入れる
    /// </summary>
    private static void InsertMasters(DBConnection db)
    {
        db.Execute("INSERT INTO Common(Item, Value) VALUES('FormatVersion', @Version)", new { Version = CommonExporter.CURRENT_FORMAT_VERSION });

        db.Execute("INSERT INTO Race(RaceID, Name, ShortName, Description) VALUES(@Race, @Race, @Race, '')", new { Race });
        db.Execute("INSERT INTO Faction(FactionID, Name, RaceID, ShortName, Description, Color) VALUES(@Faction, @Faction, @Race, @Faction, '', 0)", new { Faction, Race });

        foreach (var id in new[] { "container", "solid", "workunit" })
        {
            db.Execute("INSERT INTO TransportType(TransportTypeID, Name) VALUES(@id, @id)", new { id });
        }

        foreach (var id in new[] { "sunlight", "work" })
        {
            db.Execute("INSERT INTO Effect(EffectID, Name) VALUES(@id, @id)", new { id });
        }

        foreach (var id in new[] { "production", "habitation", "storage" })
        {
            db.Execute("INSERT INTO ModuleType(ModuleTypeID, Name) VALUES(@id, @id)", new { id });
        }

        foreach (var (id, tier) in new[] { ("t_raw", 0), ("t_basic", 1), ("t_refined", 2) })
        {
            db.Execute("INSERT INTO WareGroup(WareGroupID, Name, Tier) VALUES(@id, @id, @tier)", new { id, tier });
        }

        // 装備の接続は，0 件だと group_concat の列の型が決まらず読み込みが落ちるので 1 件だけ入れる (どのモジュールにも付けない)
        db.Execute("INSERT INTO EquipmentType(EquipmentTypeID, Name) VALUES('t_equipment_type', 't_equipment_type')");
        db.Execute("INSERT INTO WareEquipment(WareID, GroupName, ConnectionName, EquipmentTypeID) VALUES('t_dummy', '', 't_connection', 't_equipment_type')");
        db.Execute("INSERT INTO WareEquipmentTag(WareID, ConnectionName, Tag) VALUES('t_dummy', 't_connection', 't_tag')");
    }


    /// <summary>
    /// モジュール以外の品目を入れる
    /// </summary>
    private static void InsertWares(DBConnection db)
    {
        AddWare(db, Ore, "t_raw", "solid", 10, 40, 50, 60);
        AddWare(db, Energy, "t_basic", "container", 1, 10, 16, 22);
        AddWare(db, Food, "t_basic", "container", 1, 20, 30, 40);
        // 平均価格 (200) と中間の単価 (225) を区別できるように，この品目だけ非対称にする
        AddWare(db, Plate, "t_refined", "container", 12, 150, 200, 300);
        AddWare(db, WorkUnit, null, "workunit", 1, 68, 68, 68);

        AddProduction(db, Energy, 100, 60);
        AddProduction(db, Food, 200, 120, (Energy, 50));
        AddProduction(db, Plate, 50, 120, (Energy, 40), (Ore, 80));
        AddProduction(db, WorkUnit, 200, 600, (Food, 100));

        AddEffect(db, Energy, "sunlight", 1.0);
        AddEffect(db, Energy, "work", 0.5);
        AddEffect(db, Food, "work", 0.25);
        AddEffect(db, Plate, "work", 0.5);
    }


    /// <summary>
    /// モジュールを入れる
    /// </summary>
    private static void InsertModules(DBConnection db)
    {
        AddModule(db, ModEnergy, "production", 100, 0, (Plate, 100), (Energy, 200));
        AddModule(db, ModFood, "production", 50, 0, (Plate, 50));
        AddModule(db, ModPlate, "production", 200, 0, (Plate, 300), (Energy, 500));
        AddModule(db, ModHab, "habitation", 0, 250, (Plate, 150));
        AddModule(db, ModStor, "storage", 0, 0, (Plate, 80));
        AddModule(db, Headquarters, "production", 0, 0);

        foreach (var (module, ware) in new[] { (ModEnergy, Energy), (ModFood, Food), (ModPlate, Plate) })
        {
            db.Execute("INSERT INTO ModuleProduct(ModuleID, WareID, Method, Amount) VALUES(@module, @ware, 'default', 1)", new { module, ware });
        }

        db.Execute("INSERT INTO ModuleStorage(ModuleID, Amount) VALUES(@ModStor, 10000)", new { ModStor });
        db.Execute("INSERT INTO ModuleStorageType(ModuleID, TransportTypeID) VALUES(@ModStor, 'container')", new { ModStor });
    }


    private static void AddWare(DBConnection db, string id, string? group, string transportType, long volume, long min, long avg, long max)
    {
        db.Execute(
            "INSERT INTO Ware(WareID, WareGroupID, TransportTypeID, Name, Description, Volume, MinPrice, AvgPrice, MaxPrice) " +
            "VALUES(@id, @group, @transportType, @id, '', @volume, @min, @avg, @max)",
            new { id, group, transportType, volume, min, avg, max });
    }


    /// <summary>
    /// 生産方式 default の生産量と材料を入れる (モジュールの場合は建造の材料)
    /// </summary>
    private static void AddProduction(DBConnection db, string id, long amount, double time, params (string WareID, long Amount)[] resources)
    {
        db.Execute(
            "INSERT INTO WareProduction(WareID, Method, Name, Amount, Time) VALUES(@id, 'default', 'default', @amount, @time)",
            new { id, amount, time });

        db.Execute(
            "INSERT INTO WareResource(WareID, Method, NeedWareID, Amount) VALUES(@id, 'default', @NeedWareID, @Amount)",
            resources.Select(x => new { id, NeedWareID = x.WareID, x.Amount }));
    }


    private static void AddEffect(DBConnection db, string id, string effectID, double product)
    {
        db.Execute(
            "INSERT INTO WareEffect(WareID, Method, EffectID, Product) VALUES(@id, 'default', @effectID, @product)",
            new { id, effectID, product });
    }


    private static void AddModule(DBConnection db, string id, string moduleType, long maxWorkers, long workersCapacity, params (string WareID, long Amount)[] resources)
    {
        AddWare(db, id, null, "container", 1, 100000, 120000, 140000);
        AddProduction(db, id, 1, 600, resources);
        db.Execute("INSERT INTO WareTags(WareID, Tag) VALUES(@id, 'module')", new { id });
        db.Execute("INSERT INTO WareOwner(WareID, FactionID) VALUES(@id, @Faction)", new { id, Faction });
        db.Execute(
            "INSERT INTO Module(ModuleID, ModuleTypeID, Macro, MaxWorkers, WorkersCapacity, NoBlueprint) " +
            "VALUES(@id, @moduleType, @macro, @maxWorkers, @workersCapacity, 0)",
            new { id, moduleType, macro = $"{id}_t_macro", maxWorkers, workersCapacity });
    }
}
