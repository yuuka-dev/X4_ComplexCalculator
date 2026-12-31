# 1 段目: 土台 実装計画

> **実装する人へ:** `superpowers:subagent-driven-development`（勧め）か `superpowers:executing-plans` で，Task ごとに進める．手順はチェックボックス（`- [ ]`）で追う．

**ゴール:** 画面を触る前に，.NET 11 でビルドでき，今の計算結果がテストで固定され，自動更新が止まっている状態にする．

**作り方:** 上流 master（v3.1.11）の上で，製品のコードはほぼ触らない．テスト用に，架空の品目とモジュールだけの小さな `x4.db` をテストのコードが作り，既存の計算モデルをその上で動かして結果を固定する．自動更新は，部品ごと取り除く．

**技術:** C# / WPF / .NET 11（`net11.0-windows`），xUnit，SQLite（System.Data.SQLite.Core）．

**設計書:** `docs/superpowers/specs/2027-01-01-ui-redesign-design.md`（10 章「1 土台」，9 章「テスト」，8 章「既存機能の扱い」）

**issue:** #2（親は #1）．ブランチは `feature/2-foundation`（dev から切った）．

## 全体の決まり

- 対象は `net11.0-windows`．
- **計算の式は変えない．** `Main/WorkArea` の計算の結果が変わる変更は，Task 5 の不具合修正だけ．
- **ゲームのデータをリポジトリに入れない．** テストの DB は架空の ID（`t_` で始まる）だけで作る．本人の `x4.db` は，リポジトリの外に置いたまま使う．
- コメントと docstring は日本語．句読点は「，」「．」．
- 既存のファイルは，文字コードと改行をそのまま保つ（多くは UTF-8 BOM・CRLF）．新しい `.cs` も同じにする．
- コミットは Task ごと．形は `<型>(スコープ): タイトル`，日本語．`Co-Authored-By` などの行は付けない．
- PR と issue は必ず `--repo yuuka-dev/X4_ComplexCalculator` を付ける（fork なので，付けないと上流が宛先になりうる）．
- `master` と `upstream-dev` のブランチは触らない．
- 仕様と違う動きや，手で計算した値と合わない結果を見つけたら，黙って合わせずに報告する．
- この計画のコード例にあるプロパティやメソッドの名前が実物と違えば，実物に合わせる．確かめる値は変えない．

## 見落としやすい点（テストで押さえる）

1. 個数 0 の行がある計画．計算に数えられず，落ちない → Task 3 `ModuleCountZero_ContributesNothing`．
2. 日光 0% で「自動追加」．終わらないループにならない → Task 3 `AutoAdd_SunlightZero_Terminates`．
3. 保存して開き直す．モジュール・個数・設定が同じ → Task 3 `SaveThenLoad_KeepsModulesAndSettings`．
4. 古い `App.config.json` に `CheckUpdateAtLaunch` が残っている．起動時に落ちない → Task 4 `Configuration_LeftoverCheckUpdateKey_IsIgnored`．
5. 個数 0 の行が複数あるときの並べ替え．落ちない → Task 5 `Reorder_WithMultipleZeroCountRows_DoesNotThrow`．

---

### Task 1: .NET 11 へ更新（軽）

**Files:**
- Modify: `LibX4/LibX4.csproj`，`LibX4.Tests/LibX4.Tests.csproj`，`X4_ComplexCalculator/X4_ComplexCalculator.csproj`，`X4_ComplexCalculator_CustomControlLibrary/X4_ComplexCalculator_CustomControlLibrary.csproj`，`X4_DataExporterWPF/X4_DataExporterWPF.csproj`，`X4_DataExporterWPF.Tests/X4_DataExporterWPF.Tests.csproj`
- Modify: `.github/workflows/build.yml`，`.github/workflows/release.yml`，`.gitignore`

**Interfaces:**
- Produces: 全プロジェクトが `net11.0-windows`．後の Task はこの前提でビルドする．

- [ ] **Step 1: 変える前の状態を記録する**

Run: `dotnet build X4_ComplexCalculator.sln -c Debug -nologo -v q` と `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: ビルドはエラー 0．テストの合格・失敗の数を控える（この数を Step 3 で比べる）．

- [ ] **Step 2: 対象と CI を変える**

6 つの csproj の `<TargetFramework>net8.0-windows7.0</TargetFramework>` を `<TargetFramework>net11.0-windows</TargetFramework>` に．2 つの workflow の `dotnet-version: 8.x.x` を `11.x.x` に．`.gitignore` の末尾に次を足す．

```
# ゲームから抽出したデータ（リポジトリに入れない）
x4.db
common.db
```

`Directory.Build.props` の `LangVersion`（10.0）と，パッケージの版は変えない．ビルドが通らないパッケージだけ，通る最小の版へ上げる．

- [ ] **Step 3: ビルドとテスト**

Run: Step 1 と同じ 2 つ．
Expected: エラー 0．テストの合格・失敗の数が Step 1 と同じ．

- [ ] **Step 4: 起動を確かめる**

`X4_ComplexCalculator/bin/Debug/net11.0-windows/` の下に `db` フォルダを作り，本人の `x4.db` と `common.db`（リポジトリの外．場所は別に渡す）を写す．`X4_ComplexCalculator.exe` を起動し，15 秒後にメインウィンドウの題名が空でないことを確かめてから，自分で起動したそのプロセスだけを閉じる．
Expected: ウィンドウが出る．`git status` に `db` が出ない．

- [ ] **Step 5: Commit**

`chore(build): .NET 11 へ更新`（本文に `Refs #2`）

---

### Task 2: テストの土台（重）

**Files:**
- Create: `X4_ComplexCalculator.Tests/X4_ComplexCalculator.Tests.csproj`
- Create: `X4_ComplexCalculator.Tests/TestData/Schema.sql`
- Create: `X4_ComplexCalculator.Tests/Fixtures/SyntheticDb.cs`，`Fixtures/X4DatabaseFixture.cs`，`Fixtures/FakeMessageBox.cs`，`Fixtures/TestStation.cs`，`Fixtures/Sta.cs`
- Create: `X4_ComplexCalculator.Tests/Fixtures/SyntheticDbTest.cs`
- Modify: `X4_ComplexCalculator/DB/X4Database.cs`，`X4_ComplexCalculator/X4_ComplexCalculator.csproj`，`X4_ComplexCalculator.sln`

**Interfaces:**
- Produces（Task 3〜5 が使う）:
  - `X4Database.OpenForTests(string dbPath)`（`internal static void`）．`_Instance` が空なら，その DB を開いて `Init()` する．同じパスで 2 回目は何もしない．別のパスで呼ばれたら `InvalidOperationException`．メッセージボックスも `Environment.Exit` も使わない．既存の `Open` は変えない．
  - `X4_ComplexCalculator.csproj` に `<InternalsVisibleTo Include="X4_ComplexCalculator.Tests" />`．
  - `SyntheticDb.Create(string directory)`（`internal static string`）．`directory` に `x4.db` を作り，そのパスを返す．ID の定数を持つ（下の表の ID を，`SyntheticDb.Energy` などの名前で）．
  - `X4DatabaseFixture`（xUnit の collection fixture．collection の名前は `"X4Database"`）．一時フォルダに DB を作り，`OpenForTests` を呼ぶ．
  - `FakeMessageBox : ILocalizedMessageBox`．はい／いいえの問いに返す値を `Answer`（既定は Yes）で決め，呼ばれた回数を `Calls` で数える．
  - `TestStation : IDisposable`．`StationData` と，計算モデル一式を持つ．`WorkAreaViewModel` のコンストラクタと同じモデルを，同じ順で組む．
    - `ModulesGridItem AddModule(string moduleId, long count = 1)`
    - `long Amount(string wareId)`（製品の一覧にあるその品目の個数/h．無ければ 0）
    - `IStationData Data { get; }`，`FakeMessageBox MessageBox { get; }`，`ProductsGridModel Products { get; }`
  - `Sta.Run(Action body)`．WPF の型が STA を要るときに，新しい STA のスレッドで本体を動かし，例外をそのまま投げ直す．

**架空の DB の中身**（値はこのとおりにする．Task 3 の期待値がこれに依る）

| 品目 ID | 階級 | 運び方 | 体積 | 価格（最低／平均／最高） | 生産（default） | 材料 | 効果 |
|---|---|---|---|---|---|---|---|
| `t_ore` | 0 | solid | 10 | 40 / 50 / 60 | なし | — | — |
| `t_energy` | 1 | container | 1 | 10 / 16 / 22 | 100 個 / 60 秒 | — | sunlight 1.0，work 0.5 |
| `t_food` | 1 | container | 1 | 20 / 30 / 40 | 200 個 / 120 秒 | `t_energy` 50 | work 0.25 |
| `t_plate` | 2 | container | 12 | 150 / 200 / 250 | 50 個 / 120 秒 | `t_energy` 40，`t_ore` 80 | work 0.5 |
| `workunit_busy` | なし | workunit | 1 | 68 / 68 / 68 | 200 個 / 600 秒 | `t_food` 100 | — |

`workunit_busy` は，この ID のままにする（`ProductCalculator` が ID で引く）．

| モジュール ID | 種類 | MaxWorkers | WorkersCapacity | 製品 | 保管 | 建造の材料（default，1 個 / 600 秒） | 価格 |
|---|---|---|---|---|---|---|---|
| `t_mod_energy` | production | 100 | 0 | `t_energy` ×1 | — | `t_plate` 100，`t_energy` 200 | 100000 / 120000 / 140000 |
| `t_mod_food` | production | 50 | 0 | `t_food` ×1 | — | `t_plate` 50 | 同上 |
| `t_mod_plate` | production | 200 | 0 | `t_plate` ×1 | — | `t_plate` 300，`t_energy` 500 | 同上 |
| `t_mod_hab` | habitation | 0 | 250 | — | — | `t_plate` 150 | 同上 |
| `t_mod_stor` | storage | 0 | 0 | — | container 10000 | `t_plate` 80 | 同上 |

モジュールは，品目の表にも同じ ID で行を持つ（運び方 container，体積 1，タグ `module`）．所有派閥は，全モジュールが `t_faction`（種族 `t_race`）．階級は品目の群で決まる: `t_raw`（0），`t_basic`（1），`t_refined`（2）．ほかの表（サイズ，装備の種類，効果，モジュールの種類など）は，読み込みが通る最小の行を入れる．

- [ ] **Step 1: 失敗するテストを書く**（`Fixtures/SyntheticDbTest.cs`．collection `"X4Database"`）

```csharp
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
    X4Database.OpenForTests(_fixture.DbPath);   // 2 回目．何も起きない
    Assert.Throws<InvalidOperationException>(() => X4Database.OpenForTests(_fixture.DbPath + ".other"));
}
```

プロパティの名前が実物と違えば，実物に合わせる（確かめる値は変えない）．

- [ ] **Step 2: 落ちるのを見る**

Run: `dotnet test X4_ComplexCalculator.Tests -nologo`
Expected: コンパイルエラー（`OpenForTests`，`SyntheticDb` が無い）．

- [ ] **Step 3: 作る**

- csproj: `net11.0-windows`，`UseWPF` true，`IsPackable` false．パッケージは `LibX4.Tests.csproj` と同じ 4 つを同じ版で．`X4_ComplexCalculator` を参照．`dotnet sln X4_ComplexCalculator.sln add` で足す．
- `Schema.sql`: `X4_DataExporterWPF/Export/` の各クラスにある `CREATE TABLE` 文を写す（`git grep -n "CREATE TABLE" -- X4_DataExporterWPF`）．`Common` 表の `FormatVersion` には `CommonExporter.CURRENT_FORMAT_VERSION` を入れる．テストの出力へコピーする．
- `SyntheticDb`: `Schema.sql` を流し，上の表の行を入れる．どの表にどの列が要るかは `X4_ComplexCalculator/DB/X4DB/Manager/` の SQL を読んで決める．
- `Configuration.Instance` が要るコードを通るなら，`App.config.json` をテストの出力へコピーする．

- [ ] **Step 4: 通るのを見る**

Run: `dotnet test X4_ComplexCalculator.Tests -nologo`
Expected: 2 件合格．`git status` に `.db` が出ない．

- [ ] **Step 5: Commit**

`test(calc): 計算機のテストの土台と架空の DB を追加`（`Refs #2`）

---

### Task 3: 今の計算結果を固定する（重）

**Files:**
- Create: `X4_ComplexCalculator.Tests/Calc/ProductsTest.cs`，`Calc/WorkforceTest.cs`，`Calc/BuildResourcesTest.cs`，`Calc/StoragesTest.cs`，`Calc/AutoAddTest.cs`，`Calc/SaveLoadTest.cs`

**Interfaces:**
- Consumes: Task 2 の `TestStation`，`SyntheticDb`，`FakeMessageBox`，`Sta`，collection `"X4Database"`．
- Produces: なし（後の段が，画面を変えたあとにこのテストを回す）．

製品のコードは変えない．テストは最初から通るはず．**下の「式から出した値」と実際の値が合わないときは，実際の値に書き換える前に報告する**（式の読み違いか，既存の不具合かを本体が判定する）．

- [ ] **Step 1: テストを書く**

式から出した値（労働者 0，日光 100%）:

| テスト | 置くモジュール | 確かめる値 |
|---|---|---|
| `EnergyModule_Produces6000PerHour` | `t_mod_energy` ×1 | `t_energy` = 6000 |
| `PlateModule_ProducesAndConsumes` | `t_mod_plate` ×1 | `t_plate` = 1500，`t_energy` = −1200，`t_ore` = −2400 |
| `FoodModule_ProducesAndConsumes` | `t_mod_food` ×1 | `t_food` = 6000，`t_energy` = −1500 |
| `ModuleCount_Multiplies` | `t_mod_plate` ×2 | `t_plate` = 3000，`t_energy` = −2400，`t_ore` = −4800 |
| `TwoModules_NetAmount` | `t_mod_energy` ×1，`t_mod_plate` ×1 | `t_energy` = 4800 |
| `Sunlight50_HalvesEnergy` | `t_mod_energy` ×1，日光 50 | `t_energy` = 3000 |
| `Habitation_ConsumesFood` | `t_mod_hab` ×1 | `t_food` = −750 |
| `ModuleCountZero_ContributesNothing` | `t_mod_plate` ×1 のあと個数を 0 に | `t_plate`，`t_energy`，`t_ore` が 0．例外なし |
| `RemoveModule_RemovesProducts` | `t_mod_plate` ×1 を足して消す | 製品の一覧が空 |
| `Workforce_FullyStaffed_RaisesOutput` | `t_mod_plate` ×1，`t_mod_hab` ×1，労働者「常に最大」 | `t_plate` = 2250（1500 × 1.5），`t_energy` = −1200 |
| `BuildResources_SumsModuleWares` | `t_mod_energy` ×1，`t_mod_plate` ×1 | `t_plate` 400，`t_energy` 700．平均価格での合計 = 400×200 + 700×16 = 91200 |
| `Storages_SumsCapacityByType` | `t_mod_stor` ×2 | container の合計容量 = 20000 |

実際の出力を記録して固定するもの（値は走らせて得る．式から出した値と比べた結果をコメントに 1 行残す）:

| テスト | 中身 |
|---|---|
| `Workforce_NeedAndCapacity` | `t_mod_plate` ×1，`t_mod_food` ×1，`t_mod_hab` ×1 のときの，必要な労働者（式では 250）と収容数（250） |
| `StorageAssign_AfterOneHour` | `t_mod_energy` ×1，`t_mod_stor` ×1 で，割当と「指定時間後の個数」 |
| `Profit_SumsPrices` | `t_mod_energy` ×1，`t_mod_plate` ×1 の利益/h（式では 4800×16 + 1500×200 − 2400×50 = 256800） |

自動追加と保存:

```csharp
[Fact]
public void AutoAdd_FillsTier1Shortage_ButNotTier0()
{
    using var station = new TestStation();
    station.AddModule(SyntheticDb.ModPlate);
    station.Products.AutoAddModule();
    Assert.True(station.Amount(SyntheticDb.Energy) >= 0);
    Assert.Equal(-2400, station.Amount(SyntheticDb.Ore));           // 階級 0 は追わない
    Assert.Contains(station.Data.ModulesInfo.Modules, m => m.Module.ID == SyntheticDb.ModEnergy && m.ModuleCount == 1);
}

[Fact]
public void AutoAdd_AnswerNo_AddsNothing()   // FakeMessageBox.Answer = No のとき，モジュールは 1 行のまま

[Fact(Timeout = 10000)]
public async Task AutoAdd_SunlightZero_Terminates()   // 日光 0 で t_mod_plate ×1．Task.Run の中で AutoAddModule を呼び，10 秒以内に戻る

[Fact]
public void SaveThenLoad_KeepsModulesAndSettings()
// t_mod_plate ×3，t_mod_hab ×0，日光 80，本部 true を一時ファイルへ保存（SQLiteSaveDataWriter）し，
// 新しい TestStation に読み込む（SaveDataReader）．モジュールの ID・個数・順番，日光，本部が同じ
```

保存と読み込みが画面（進捗の表示など）を要るなら，要らない入口だけを使う．どうしても画面が要る部分は，試さずに報告に書く．

- [ ] **Step 2: 回す**

Run: `dotnet test X4_ComplexCalculator.Tests -nologo`
Expected: 全件合格．合わないものは報告（上の太字）．

- [ ] **Step 3: 壊して落ちるのを見る（2 か所だけ）**

1. `ProductCalculator.CalcProductAndResources` の `3600` を `3601` に → `EnergyModule_Produces6000PerHour` が落ちる．戻す．
2. `ProductDetailsListItem.Efficiency` の `/ 100` を `/ 99` に → `Sunlight50_HalvesEnergy` が落ちる．戻す．

Expected: どちらも落ち，戻したあと `git diff -- X4_ComplexCalculator` が空．

- [ ] **Step 4: Commit**

`test(calc): 今の計算結果をテストで固定`（`Refs #2`）

---

### Task 4: 自動更新を止め，fork であることを書く（軽）

**Files:**
- Delete: `X4_ComplexCalculator/Infrastructure/ApplicationUpdater.cs`，`Infrastructure/ZipPackageExtractorEx.cs`，`Main/UpdateDownloadProgressDialog.xaml`，`Main/UpdateDownloadProgressDialog.xaml.cs`，`Main/UpdateDownloadProgressViewModel.cs`
- Modify: `X4_ComplexCalculator/Main/MainWindowViewModel.cs`（`_applicationUpdater`，`CheckUpdateAtLaunch`，`SetCheckUpdateAtLaunchCommand`，`CheckUpdateCommand`，`SetCheckUpdateAtLaunch`，`CheckUpdate`，起動時の呼び出し）
- Modify: `X4_ComplexCalculator/Main/MainWindow.xaml`（ヘルプの「起動時に更新を確認」と「更新を確認」）
- Modify: `X4_ComplexCalculator/Common/Configuration.cs`（`CheckUpdateAtLaunch` と，必須の鍵・既定値の一覧からその鍵）
- Modify: `X4_ComplexCalculator/X4_ComplexCalculator.csproj`（`Onova`）
- Modify: `X4_ComplexCalculator/Localization/Lang.csv`，`Lang.en-US.csv`，`Lang.ja-JP.csv`（`MainWindow_Menu_Help_CheckUpdate*` と `CheckUpdate_*` の行）
- Modify: `readme.md`，`readme.ja.md`
- Test: `X4_ComplexCalculator.Tests/Common/ConfigurationTest.cs`

**Interfaces:**
- Consumes: Task 2 のテストのプロジェクト．
- Produces: `Configuration` のコンストラクタを `internal Configuration(string path)` に（テストから作るため．ほかは変えない）．

- [ ] **Step 1: 取り除く**

上の Files のとおり．ヘルプの「問題を報告」の宛先が上流なら，`https://github.com/yuuka-dev/X4_ComplexCalculator/issues` に変える（`git grep -n -i "ReportIssue"` で探す）．テストのコメントにある上流へのリンク（`LibX4.Tests`，`X4_DataExporterWPF.Tests`）は変えない．

- [ ] **Step 2: テストを書いて回す**

```csharp
[Fact]
public void Configuration_LeftoverCheckUpdateKey_IsIgnored()
// 一時フォルダに，AppSettings に X4DBPath / CommonDBPath / Language / CheckUpdateAtLaunch を持つ json を書き，
// new Configuration(path) が例外を出さず，Language が "ja-JP" で読め，読んだあともファイルの Language が "ja-JP" のまま

[Fact]
public void Configuration_WithoutCheckUpdateKey_IsValid()
// CheckUpdateAtLaunch の無い json も，修復（書き換え）されずにそのまま読める
```

Run: `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: 全件合格．

- [ ] **Step 3: 残っていないことを確かめる**

Run: `git grep -n -i -E "onova|ApplicationUpdater|UpdateDownloadProgress|CheckUpdate" -- X4_ComplexCalculator`
Expected: 何も出ない．`dotnet build X4_ComplexCalculator.sln -c Debug` はエラー 0．

- [ ] **Step 4: README**

`readme.md` と `readme.ja.md` の先頭（題名のすぐ下）に，次の趣旨を足す．既存の本文は消さない．「使用ライブラリ」から Onova を外す．

- これは `Ocelot1210/X4_ComplexCalculator`（v3.1.11）の fork で，画面と操作を作り直している途中であること．上流へのリンク．
- 上流からの変更点: .NET 11，自動更新の停止，計算機のテストの追加．
- ライセンスは上流と同じ Apache License 2.0．

バージョン情報のウィンドウにも，fork であることと上流へのリンクを 1 行足す（文言は `Lang.csv`，`Lang.en-US.csv`，`Lang.ja-JP.csv` に，鍵 `VersionInfo_ForkNotice` で）．

- [ ] **Step 5: 起動を確かめて Commit**

Task 1 の Step 4 と同じ手順で起動を確かめる．ヘルプのメニューに更新の項目が無いこと．
`update(app): 自動更新を止め，fork であることを README に記載`（`Refs #2`）

---

### Task 5: 上流 dev の不具合修正を取り込めるか試す（重）

**Files:**
- Modify（取り込めた場合）: `X4_ComplexCalculator/Main/WorkArea/UI/StationSummary/WorkForce/ModuleInfo/WorkForceModuleInfoModel.cs` ほか，各コミットが触る箇所に当たる，このブランチのファイル
- Test: `X4_ComplexCalculator.Tests/Regression/UpstreamDevFixesTest.cs`

**Interfaces:**
- Consumes: Task 2 の `TestStation`．
- Produces: なし．

上流 dev（ブランチ `upstream-dev`）は土台が書き直されているので，`git cherry-pick` はしない．コミットを読み，同じ不具合がこのブランチにあるかを確かめ，あれば手で直す．

| 上流のコミット | 中身 | 触るファイル（上流 dev での） |
|---|---|---|
| `4e17b4a` | 個数 0 の行が複数あるとき，並べ替えで落ちる | `WorkForceModuleInfoModel.cs`（12 行） |
| `1169db9` | 計画のインポートで，居住モジュールがあると落ちる | `StationPlanImporter.cs`，`ModulesGridItem.cs` |
| `fb037ac` | 兵装を持つモジュールの，保存ファイル読み込み | `EquipmentsInfo.cs`，`ModulesGridItem.cs` ほか |

- [ ] **Step 1: `4e17b4a` を再現するテストを書く**

```csharp
[Fact]
public void Reorder_WithMultipleZeroCountRows_DoesNotThrow()
// t_mod_plate ×0，t_mod_food ×0，t_mod_hab ×1 を置き，Modules の 1 行目と 3 行目を入れ替える（Move）．例外が出ない．
// そのあとの必要な労働者と収容数が，入れ替える前と同じ
```

Run: `dotnet test X4_ComplexCalculator.Tests --filter Reorder_WithMultipleZeroCountRows_DoesNotThrow`
Expected: このブランチに不具合があれば落ちる．落ちなければ，`git show 4e17b4a` を読んで再現の条件を合わせ直す．それでも落ちなければ「このブランチでは起きない」と記録し，テストは残す．

- [ ] **Step 2: 落ちたら直す**

`git show 4e17b4a` の変更と同じ考え方で，`WorkForceModuleInfoModel.cs` を直す．テストが通り，Task 3 のテストが全件通ること．
Commit: `fix(workforce): 個数 0 の行が複数あるとき並べ替えで落ちるのを修正`（本文に「上流 dev の 4e17b4a と同じ修正」「Refs #2」）

- [ ] **Step 3: `1169db9` と `fb037ac` を調べる**

それぞれ `git show <コミット>` を読み，直している箇所がこのブランチにあるか（同じ処理が同じ形で残っているか）を見る．

- 同じ不具合がある → 架空の DB で再現できるならテストを書いて直す（コミットは 1 件ずつ）．
- 上流 dev の書き直しで入った不具合で，このブランチには無い → 何もしない．
- あるが，架空の DB では再現できない（装備やゲームの計画ファイルが要る）→ 直さない．

どれに当たったかと根拠（ファイルと行）を，報告に書く．

- [ ] **Step 4: 全体を回す**

Run: `dotnet build X4_ComplexCalculator.sln -c Debug -nologo -v q` と `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: エラー 0，全件合格（Task 1 の Step 1 で失敗していたものがあれば，その数は同じ）．

---

## 終わったあと（本体がやる）

- ブランチ全体のレビューを 1 回（Task が 5 つなので，途中のレビューはしない）．
- `feature/2-foundation` を push し，dev 宛ての PR を出す（`--repo yuuka-dev/X4_ComplexCalculator --base dev`，`Closes #2`）．
- Task 5 で取り込まなかった修正は，issue を立てて残す．
- 本人に渡す，手で見る確認: アプリが起動する／手元の計画（`.x4`）が開ける／ヘルプに更新の項目が無い．
