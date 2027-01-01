# 2 段目: 枠 実装計画

> **実装する人へ:** `superpowers:subagent-driven-development`（勧め）か `superpowers:executing-plans` で，Task ごとに進める．手順はチェックボックス（`- [ ]`）で追う．

**ゴール:** メイン画面を「計画のタブ＋上の帯＋左右 2 列」の 1 画面にし，4 つのテーマと Meiryo UI がアプリ全体に効く状態にする．中身の表は既存のものを並べるだけで，計算には触らない．

**作り方:** 色の値は `Themes/{Dark,White,MenheraPink,Jirai}.xaml` にだけ書き，部品の見た目は `Themes/Controls.xaml` 1 つにまとめて `App.xaml` で 1 回だけ取り込む．切り替えは Factory Planner と同じ `AppTheme`／`ThemeColors`（色の一覧の中身を入れ替える．画面は作り直さない）．計画の切り替えは，`WorkAreaManager` が「いま見ている計画」を 1 か所で持ち，タブの帯と計画の入れ物はそれを映すだけにする．計画ごとに `WorkArea` の画面を 1 つ作って残し，見ている計画のものだけを出す（表の並べ替えや選択が，切り替えで消えないように）．AvalonDock は全部外す．

**技術:** C# 10 / WPF / .NET 11（`net11.0-windows`），Prism（`BindableBase`，`DelegateCommand`），ReactiveProperty，WPFLocalizeExtension（CSV），gong-wpf-dragdrop，xUnit．

**設計書:** `docs/superpowers/specs/2027-01-01-ui-redesign-design.md`（5 章「画面」，6 章「テーマとフォント」，7 章「外す部品」，10 章「2 枠」）

**issue:** #7（親は #1）．ブランチは `feature/7-frame`（dev から切った）．

## 設計書から変えたところ（本体の判断．設計書にも追記した）

1. **テーマは App 全体に掛ける．** 既存の共通スタイルは `App.xaml` にあり，各画面が `StaticResource` で引いている．メイン画面だけに掛けると，共通スタイルを 2 組持つことになる．その結果，別ウィンドウの色とフォントも 2 段目で変わる．6 段目は仕上げだけになる．
2. **AvalonDock は，残りの 3 ウィンドウ（DB ビューア，帝国概要，モジュール選択）からも外す．** AvalonDock の既定の見た目は，選択中のタブの地が白で固定で，字の色は窓から受け継ぐ．ダーク系のテーマでは字が読めなくなる．3 つとも，並びは同じまま，動かせない区切り（`Grid`＋`GridSplitter`，`TabControl`，`GroupBox`）に替える．
3. **「概要」の中身は，5 段目まで「設定」タブの下に置く．** 建造費の内訳と労働者の内訳を各タブへ移すのは 5 段目．
4. **ファイルを開いたら，開いた計画（複数なら最後の 1 つ）を見ている計画にする．** インポートも同じ．起動時に前回のファイルを開き直したときだけ，先頭を見ている計画にする（元アプリと同じ）．
5. **左右の境目の幅と，右列で選んでいるタブは，全部の計画で共有する．** 計画ごとに画面を持つので，共有しないと計画を替えるたびに境目が動く．元アプリも，レイアウトは全部の計画に同じものを掛けていた．アプリを閉じると既定に戻る（保存しない）．
6. **Ctrl+Tab／Ctrl+Shift+Tab で，次／前の計画へ移る．** 元は AvalonDock の機能だった．

## 全体の決まり

- 対象は `net11.0-windows`．**C# は 10**（`Directory.Build.props`）．コレクション式 `[...]`，primary constructor，`Lock` 型は使えない．Factory Planner から写すときは書き直す．
- **計算の式と保存の形式は変えない．** `Main/WorkArea/WorkAreaData`，`ProductCalculator`，`SaveDataReader`／`SaveDataWriter` の中身に触らない．
- **ゲームのデータをリポジトリに入れない．** テストは 1 段目の作り物の DB（`SyntheticDb`）だけを使う．
- **色の値（`#rrggbb` と色の名前）は，4 つのテーマのファイルにだけ書く．** 画面と `Controls.xaml` は `{DynamicResource 鍵}` で引く．`{StaticResource …Brush}` と `SystemColors` は使わない．`Transparent` は書いてよい．
- テーマの ID は `dark`（既定）／`white`／`menhera-pink`／`jirai`．保存先は `App.config.json` の `AppSettings.Theme`．知らない値と，鍵が無い場合は `dark`．
- フォントは `Meiryo UI`（鍵は `AppFont`）．字の大きさは変えない．
- `TextBlock` に型で付く既定のスタイルを，App の資源に置かない（部品の中の字まで巻き込むため）．
- 新しい文言は `Localization/Lang.csv`（英語）と `Localization/Lang.ja-JP.csv`（日本語）の両方に足す．形は `鍵;文言`，UTF-8 BOM・CRLF．XAML に文言を直に書かない．
- コメントと docstring は日本語．句読点は「，」「．」．
- 既存のファイルは，文字コードと改行をそのまま保つ（多くは UTF-8 BOM・CRLF）．新しい `.cs` と `.xaml` も同じにする．
- コミットは Task ごと．形は `<型>(スコープ): タイトル`，日本語．`Co-Authored-By` などの行は付けない．
- push，PR，issue の操作は本体がやる．`master` と `upstream-dev` のブランチは触らない．
- **してはいけないこと:** ビルドしたアプリ（`X4_ComplexCalculator.exe`）を起動しない（本人が同じ PC で作業中で，窓が前に出る．起動の確認は本体が最後に 1 回だけやる）．プロセスを名前で止めない．リポジトリの外のフォルダに書かない（テストの一時ファイルは `%TEMP%` の下だけ）．
- **画面の確認は，テストの画面外レンダリングで行う．** テストが出す窓は `Left = -32000`，`ShowActivated = false`，`ShowInTaskbar = false`．PNG は `%TEMP%\X4_ComplexCalculator.Tests\shots\` に書く．実装する人は，書かれた PNG を Read で開いて，字が読めるか・白いままの部品が無いかを自分の目で確かめる．
- **アプリ全体の資源は，全部 `Themes/Controls.xaml`（と，それが取り込むファイル）に置く．`App.xaml` には取り込みだけを書く．** 製品の `App` クラスは，テストでは作れない（`StartupUri` があり，作るとメイン画面が開いて本物の DB を読みに行く）．テストの土台は，素の `Application` に `Controls.xaml` を取り込む．`App.xaml` に直に置いた資源は，テストから見えない．
- WPF の型（部品，`Application.Current`，資源，`AppTheme`）に触るテストは，既存のテストと同じく `Sta.Run(() => …)` の中で動かす．
- テーマを替えるテストは，`finally` で `AppTheme.Apply(AppTheme.Default)` に戻す（UI のスレッドは全テストで 1 本で，テーマはそこに残る）．
- 「重」の Task は，テストを先に書いて，落ちるのを見てから実装する．最初から通ってしまったテストのうち，大事な不変条件だけ，製品のコードを一時的に壊して落ちることを確かめる（1 Task 2 か所まで．壊したコードは必ず戻す）．
- 仕様と違う動きや，計画のコード例にある名前が実物と違うのを見つけたら，黙って合わせずに報告に書く．名前は実物に合わせてよい．確かめる値は変えない．

### ビルドとテスト

- ビルド: `dotnet build X4_ComplexCalculator.sln -c Debug -nologo -v q`（エラー 0）
- テスト: `dotnet test X4_ComplexCalculator.sln -nologo`（始める前は 77 件合格．5 + 42 + 30）
- 1 つのクラスだけ: `dotnet test X4_ComplexCalculator.Tests -nologo --filter "FullyQualifiedName~<クラス名>"`

## 色の表（4 つのテーマのファイルに書く値．26 個）

Factory Planner の値を写し，このアプリで使わない鍵（編集面・線・手動の札）は外した．`DumpBrush` は `CautionBrush`，`DotBrush` は `ThumbBrush` に名前を替えた．`RowAltBrush`（表の縞）と `SelectBrush`（選んだ行）は新しく足した．

| 鍵 | 使いどころ | Dark | White | MenheraPink | Jirai |
|---|---|---|---|---|---|
| `BgBrush` | 窓の地 | `#15181c` | `#eeede8` | `#fbdce9` | `#0b080a` |
| `PanelBrush` | 列・表の地 | `#1e2329` | `#f9f9f7` | `#fff3f8` | `#1b1318` |
| `BarBrush` | メニュー，タブの帯，上の帯，表の見出し | `#1a1e24` | `#f1f0eb` | `#fad1e2` | `#120c10` |
| `CardBrush` | ボタン，札 | `#272d35` | `#ffffff` | `#ffffff` | `#261a21` |
| `Card2Brush` | マウスが乗ったとき，群の見出し | `#313842` | `#ebeae4` | `#fde0ec` | `#33222c` |
| `PopupBrush` | メニュー・一覧・ヒントの地 | `#20262d` | `#ffffff` | `#fff8fb` | `#21161c` |
| `FieldBrush` | 入力欄の地 | `#14171b` | `#ffffff` | `#ffffff` | `#120c10` |
| `RowAltBrush` | 表の縞（1 行おき） | `#252b33` | `#f1f0eb` | `#fde8f1` | `#231820` |
| `SelectBrush` | 選んだ行・セルの地 | `#30475b` | `#c9d9ec` | `#f0c8d6` | `#5c2b41` |
| `LineBrush` | 枠線，罫線 | `#3b434e` | `#c3c2b7` | `#e9aecb` | `#4b3140` |
| `TextBrush` | 字 | `#e8ebef` | `#0b0b0b` | `#3a1528` | `#ffeaf3` |
| `MutedBrush` | 控えめな字 | `#b0b9c6` | `#57564f` | `#70425a` | `#c9a8b9` |
| `ThumbBrush` | スクロールバーのつまみ | `#8b95a3` | `#6f6e68` | `#a06f88` | `#a8869a` |
| `AccentBrush` | 選択・フォーカス・つまみ | `#5aa9e6` | `#1f5fae` | `#c2255c` | `#ff5fa2` |
| `OnAccentBrush` | `AccentBrush` の上の字 | `#0d1116` | `#ffffff` | `#ffffff` | `#1b1318` |
| `WarnBrush` | 不足，負の値 | `#ff7a6b` | `#b82a27` | `#b23a06` | `#ff8a4c` |
| `OkBrush` | 余剰，正の値，保存済み | `#62d394` | `#0f6e43` | `#0f6e43` | `#5fd39a` |
| `CautionBrush` | 注意，編集中 | `#d2b55b` | `#7a5c00` | `#7a5c00` | `#d9b85c` |
| `WarnSoftBrush` | 不足の薄い地 | `#29ff7a6b` | `#21b82a27` | `#21b23a06` | `#29ff8a4c` |
| `WarnEdgeBrush` | 不足の縁 | `#80ff7a6b` | `#80b82a27` | `#80b23a06` | `#80ff8a4c` |
| `OkSoftBrush` | 余剰の薄い地 | `#2162d394` | `#210f6e43` | `#210f6e43` | `#215fd39a` |
| `OkEdgeBrush` | 余剰の縁 | `#6662d394` | `#660f6e43` | `#660f6e43` | `#665fd39a` |
| `AccentSoftBrush` | 選択の薄い地 | `#215aa9e6` | `#211f5fae` | `#21c2255c` | `#21ff5fa2` |
| `AccentEdgeBrush` | 選択の縁 | `#665aa9e6` | `#661f5fae` | `#66c2255c` | `#66ff5fa2` |
| `CautionSoftBrush` | 注意の薄い地 | `#21d2b55b` | `#217a5c00` | `#217a5c00` | `#21d9b85c` |
| `CautionEdgeBrush` | 注意の縁 | `#66d2b55b` | `#667a5c00` | `#667a5c00` | `#66d9b85c` |

この値で，下の「字が地から読める」の条件を全部満たすことは計算で確かめてある（Task 1 のテストがもう一度確かめる）．

## 見落としやすい点（テストで押さえる）

1. 設定ファイルに `Theme` が無い・知らない値・書き込めない（読み取り専用）．Dark で起動し，落ちない．切り替えはその回だけ効く → Task 1 `Theme_Missing_IsNull_AndFileIsNotRewritten`，`Find_ReturnsTheThemeOrTheDefault`，Task 2 `Select_WhenConfigIsReadOnly_StillApplies`．
2. 未保存の計画のタブを閉じようとして「キャンセル」．タブも，見ている計画も変わらない → Task 5 `Close_Unsaved_Cancel_ChangesNothing`．
3. 最後の 1 枚を閉じる．案内が出て，保存やエクスポートを押しても落ちない．新規で戻れる → Task 5 `Close_OnlyPlan_LeavesNoActive`，`SaveCommand_WithNoPlan_DoesNothing`，Task 6 `EmptyHint_ShowsOnlyWhenNoPlans`．
4. 計画を切り替えて戻る．表の並べ替えが残っている（画面を作り直していない） → Task 6 `SwitchingPlans_KeepsEachViewAlive`．
5. テーマを替える．見ていない計画の画面も含めて，その場で色が替わる → Task 1 `Apply_SwitchesLiveScreens_AndLaterOnes`，Task 6 `ThemeSwitch_RecolorsOpenPlans`．

---

### Task 1: テーマの色と切り替え（重）

**Files:**
- Create: `X4_ComplexCalculator/Themes/Dark.xaml`，`White.xaml`，`MenheraPink.xaml`，`Jirai.xaml`，`X4_ComplexCalculator/Themes/AppTheme.cs`，`X4_ComplexCalculator/Themes/Controls.xaml`
- Modify: `X4_ComplexCalculator/App.xaml`，`X4_ComplexCalculator/Common/Configuration.cs`
- Test: `X4_ComplexCalculator.Tests/Themes/ThemeFilesTest.cs`，`X4_ComplexCalculator.Tests/Themes/AppThemeTest.cs`，`X4_ComplexCalculator.Tests/Common/ConfigurationTest.cs`（追記）
- Test の土台: `X4_ComplexCalculator.Tests/Fixtures/Sta.cs`（変更），`Fixtures/ViewHost.cs`，`Fixtures/TestSetup.cs`（新規）

**Interfaces:**
- Produces:

```csharp
namespace X4_ComplexCalculator.Themes;

internal sealed record ThemeInfo(string Id, string ResourceName, string TitleKey);

internal static class AppTheme
{
    public const string DefaultId = "dark";
    public static IReadOnlyList<ThemeInfo> All { get; }     // 画面に出す順: dark, white, menhera-pink, jirai
    public static ThemeInfo Default { get; }                // All[0]
    public static ThemeInfo Current { get; }
    public static bool IsKnown(string? id);                 // 大文字・小文字は区別しない
    public static ThemeInfo Find(string? id);               // 知らない ID と null は Default
    public static void Apply(ThemeInfo theme);              // null は ArgumentNullException
    public static ResourceDictionary Load(ThemeInfo theme); // /X4_ComplexCalculator;component/Themes/{ResourceName}.xaml
}

public sealed class ThemeColors : ResourceDictionary { }    // Controls.xaml が取り込む

// Common/Configuration.cs に足す
public string? Theme { get; set; }  // AppSettings.Theme をそのまま読む（無い・空白は null）．書くときは，鍵が無ければ足す
```

`All` の中身は `("dark", "Dark", "Lang:Theme_Dark")`，`("white", "White", "Lang:Theme_White")`，`("menhera-pink", "MenheraPink", "Lang:Theme_MenheraPink")`，`("jirai", "Jirai", "Lang:Theme_Jirai")`．

- [ ] **Step 1: テストの土台を直す**

`Sta.Start()` で，いまの素の `Application` を作ったあと，製品と同じ資源を用意する（製品の `App` クラスは作らない．「全体の決まり」）:

```csharp
// 1. Controls.xaml を読んで，App の資源に足す（App.xaml がやっているのと同じこと）
app.Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(
    new Uri("/X4_ComplexCalculator;component/Themes/Controls.xaml", UriKind.Relative)));
// 2. 文言の読み込み．製品では，窓の XAML（lex:LocalizeDictionary.DefaultProvider）と LanguagesManager がやっている
var provider = (CSVLocalizationProvider)app.FindResource("CSVLocalizationProvider");
provider.FileName = "Lang";
LocalizeDictionary.Instance.DefaultProvider = provider;
```

`Fixtures/ViewHost.cs` は，`C:\Dev\repo\public\factory-planner\tests\YuukaDev.FactoryPlanner.App.Tests\ViewHost.cs` を写す（画面の外の窓に部品を載せて出す．`Flush()` で結び付け・配置・描画を済ませる）．
`Fixtures/TestSetup.cs` に `[assembly: CollectionBehavior(DisableTestParallelization = true)]` を書く（テーマと App の資源はプロセスで 1 つなので，テストのクラスを並べて動かさない）．

- [ ] **Step 2: 落ちるテストを書く**

`ThemeFilesTest`（DB は使わない）:

```csharp
// 表は，この計画の「色の表」の 26 行 × 4 テーマをそのまま写す
[Fact] EveryTheme_HasExactlyTheKeys_Frozen   // どのテーマも 26 個の鍵だけを持ち，全部 SolidColorBrush で IsFrozen
[Fact] Colors_MatchTheTable                   // 4 テーマ × 26 鍵の色が，表の値と同じ
[Fact] EveryTheme_IsReadable                  // WCAG のコントラスト比．下の条件
[Fact] Controls_HasAppFont                    // Application.Current.FindResource("AppFont") が FontFamily で，Source == "Meiryo UI"
[Fact] Controls_HasSharedResources            // BoolNegativeConverter，FormatStringConverter，LongUpDownConverter，DoubleUpDownConverter，
                                              // CSVLocalizationProvider が Application.Current.TryFindResource で取れる
```

`EveryTheme_IsReadable` の条件（`鍵` の `Brush` は略）:

| 字 | 地 | 比 |
|---|---|---|
| `Text` | `Bg` `Panel` `Bar` `Card` `Card2` `Popup` `Field` `RowAlt` `Select` | 7 以上 |
| `Muted` | `Bg` `Panel` `Bar` `Card` `Card2` `Popup` `Field` `RowAlt` | 5.5 以上 |
| `Muted` | `Select` | 4.5 以上 |
| `Accent` `Warn` `Ok` `Caution` | `Panel` `Card` `Popup` `RowAlt` | 4.5 以上 |
| `OnAccent` | `Accent` | 4.5 以上 |
| `Thumb` | `Bg` `Panel` | 3 以上 |

コントラスト比の計算は，`C:\Dev\repo\public\factory-planner\tests\YuukaDev.FactoryPlanner.App.Tests\Views\ThemeTests.cs` の `Contrast` と同じ式．

`AppThemeTest`:

```csharp
[Theory]  // (渡す ID, 返る ID, IsKnown)
[InlineData("dark", "dark", true)] [InlineData("white", "white", true)] [InlineData("menhera-pink", "menhera-pink", true)]
[InlineData("JIRAI", "jirai", true)] [InlineData("neon", "dark", false)] [InlineData("", "dark", false)] [InlineData(null, "dark", false)]
Find_ReturnsTheThemeOrTheDefault

[Fact] All_IsInDisplayOrder        // ID の並びが dark, white, menhera-pink, jirai
[Fact] Apply_Null_Throws           // ArgumentNullException

[Fact] Apply_SwitchesLiveScreens_AndLaterOnes
// 1. Border を作り，SetResourceReference で Background="BgBrush"，BorderBrush="LineBrush" を引き，ViewHost に載せる
//    → Background の色 == Dark の BgBrush
// 2. AppTheme.Apply(jirai) → AppTheme.Current.Id == "jirai"，Background == Jirai の BgBrush，BorderBrush == Jirai の LineBrush
// 3. あとから作った 2 つ目の Border も Jirai の色
// 4. AppTheme.Apply(white) → 2 つとも White の色
// 5. App の資源の中の ThemeColors は 1 つで，その MergedDictionaries は 1 個（前の色の一覧が残っていない）
```

`ConfigurationTest` に足す（既存の 2 つと同じく，一時フォルダの `App.config.json` を使う）:

```csharp
[Fact] Theme_Missing_IsNull_AndFileIsNotRewritten  // Theme の無い有効なファイル → Theme == null，ファイルの中身は 1 文字も変わらない
[Fact] Theme_ReadsStoredValue                       // "Theme": "neon" → "neon"（知らない値の扱いは AppTheme.Find の役目）
[Fact] Theme_Set_AddsKey_KeepsOthers                // Theme 無し・CheckUpdateAtLaunch 有りのファイルに Theme = "jirai"
                                                    // → AppSettings.Theme == "jirai"，X4DBPath／CommonDBPath／Language／CheckUpdateAtLaunch は元のまま，
                                                    //    開き直した Configuration の Theme == "jirai"
[Fact] Theme_Set_Overwrites                         // "white" のファイルに "menhera-pink" → 読み直すと "menhera-pink"
[Fact] Repair_KeepsTheme                            // X4DBPath と Theme = "jirai" だけのファイル（修復される） → 修復後も Theme == "jirai"，3 つの必須の鍵がある
```

- [ ] **Step 3: 落ちるのを確かめる**

Run: `dotnet build X4_ComplexCalculator.sln -c Debug -nologo -v q`
Expected: `AppTheme`，`ThemeColors`，`Configuration.Theme` が無いので，ビルドが失敗する．

- [ ] **Step 4: 実装する**

- 4 つのテーマのファイル: 「色の表」の値を，`x:Key` と `po:Freeze="True"` 付きの `SolidColorBrush` で書く．形は `C:\Dev\repo\public\factory-planner\src\YuukaDev.FactoryPlanner.App\Themes\Dark.xaml` と同じ．
- `AppTheme.cs`: `C:\Dev\repo\public\factory-planner\src\YuukaDev.FactoryPlanner.App\Themes\AppTheme.cs` を写す．変えるのは，名前空間，`ThemeInfo` の 3 つ目の名前（`TitleKey`），pack URI のアセンブリ名（`X4_ComplexCalculator`），C# 10 で書けない書き方，`Apply` に null を渡したときの例外．
- `Controls.xaml`: この Task では，`<t:ThemeColors />` の取り込み，`<FontFamily x:Key="AppFont">Meiryo UI</FontFamily>`，`App.xaml` から移す 5 つ（`BoolNegativeConverter`，`FormatStringConverter`，`CSVLocalizationProvider`，`LongUpDownConverter`，`DoubleUpDownConverter`．鍵は変えない）．
- `App.xaml`: 資源は取り込みだけにする．`Controls.xaml` と，既存の 5 つのファイル（Task 3 と Task 6 で消える）．`Source` は全部 `/X4_ComplexCalculator;component/Themes/….xaml` の形にする（いまの `/Themes/….xaml` は，入口のアセンブリが別だと読めない）．`StartupUri` はそのまま．
- `Configuration.cs`: `Theme` を足す．`SetValue` は，鍵が無ければ親（`AppSettings`）に足して書く．`FixSettingFile` は，元のファイルに `Theme` があれば残す．`IsValidSettingFile` の必須の鍵には足さない（`Theme` が無いだけのファイルを書き換えないため）．

- [ ] **Step 5: 通るのを確かめる**

Run: `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: 全部合格（既存の 77 件を含む）．

- [ ] **Step 6: コミット**

`feat(theme): 4 つのテーマの色と切り替えを足す`

---

### Task 2: 設定メニュー（言語／テーマ）（重）

**Files:**
- Create: `X4_ComplexCalculator/Main/Menu/Theme/ThemeMenuItem.cs`，`X4_ComplexCalculator/Main/ThemesManager.cs`
- Modify: `X4_ComplexCalculator/Main/MainWindowViewModel.cs`，`X4_ComplexCalculator/Main/MainWindow.xaml`，`X4_ComplexCalculator/App.xaml.cs`，`X4_ComplexCalculator/Localization/Lang.csv`，`Lang.ja-JP.csv`
- Test: `X4_ComplexCalculator.Tests/Main/ThemesManagerTest.cs`

**Interfaces:**
- Consumes: Task 1 の `AppTheme`，`ThemeInfo`，`Configuration.Theme`．
- Produces:

```csharp
namespace X4_ComplexCalculator.Main.Menu.Theme;
public sealed class ThemeMenuItem : BindableBase
{
    public string Id { get; }
    public string Title { get; }              // 文言の鍵（ThemeInfo.TitleKey）．画面が訳す
    public bool IsChecked { get; }            // 変わったら通知する．書くのは ThemesManager だけ
    public ICommand SelectCommand { get; }
}

namespace X4_ComplexCalculator.Main;
internal sealed class ThemesManager
{
    public static void ApplySaved(Configuration configuration);  // 保存してあるテーマを効かせる: AppTheme.Apply(AppTheme.Find(configuration.Theme))
    public ThemesManager(Configuration configuration);
    public IReadOnlyList<ThemeMenuItem> Themes { get; }   // AppTheme.All の順．作ったときの AppTheme.Current に印
    public void Select(string id);                        // 知らない ID は ArgumentException（何も変えない）
}

// App.xaml.cs: OnStartup で ThemesManager.ApplySaved(Configuration.Instance) を呼んでから base.OnStartup(e)
//              （最初の窓を作る前に効かせる．App.xaml の StartupUri の窓は，OnStartup のあとに作られる）

// MainWindowViewModel に足す
public IReadOnlyList<ThemeMenuItem> Themes { get; }       // new ThemesManager(Configuration.Instance).Themes
```

`Select` の順は，①`AppTheme.Apply` ②印の付け替え ③`configuration.Theme` に書く．③が `IOException` か `UnauthorizedAccessException` で失敗しても，①②は残し，例外は外へ出さない．

足す文言:

| 鍵 | `Lang.csv` | `Lang.ja-JP.csv` |
|---|---|---|
| `MainWindow_Menu_Settings_Header` | `Settings(_S)` | `設定(_S)` |
| `MainWindow_Menu_Theme_Title` | `Theme` | `テーマ` |
| `Theme_Dark` | `Dark` | `ダーク` |
| `Theme_White` | `White` | `ホワイト` |
| `Theme_MenheraPink` | `Menhera Pink` | `メンヘラピンク` |
| `Theme_Jirai` | `Jirai` | `地雷系` |

- [ ] **Step 1: 落ちるテストを書く**

`ThemesManagerTest`（一時フォルダの `App.config.json` から `new Configuration(path)` を作って渡す）:

```csharp
[Fact] ApplySaved_AppliesStoredTheme                // "Theme": "jirai" のファイル → ApplySaved → AppTheme.Current.Id == "jirai"
[Theory] [InlineData("neon")] [InlineData(null)]    // null は，Theme の鍵が無いファイル
ApplySaved_UnknownOrMissing_IsDark                  // 先に AppTheme.Apply(white) しておく → ApplySaved → AppTheme.Current.Id == "dark"
[Fact] Themes_AreInOrder_AndCurrentIsChecked        // ID の並びが AppTheme.All と同じ．印は dark だけ
[Fact] Select_Applies_Checks_AndSaves               // Select("jirai") → AppTheme.Current.Id == "jirai"，印は jirai だけ，
                                                    //    ファイルの AppSettings.Theme == "jirai"
[Fact] Select_RaisesIsCheckedChanged                // 印が変わった 2 つの項目で PropertyChanged(IsChecked) が 1 回ずつ
[Fact] SelectCommand_OfItem_Selects                 // Themes[1].SelectCommand.Execute(null) → AppTheme.Current.Id == "white"
[Fact] Select_Unknown_Throws_AndChangesNothing      // Select("neon") → ArgumentException．AppTheme.Current と印とファイルは元のまま
[Fact] Select_WhenConfigIsReadOnly_StillApplies     // ファイルを読み取り専用にしてから Select("white") → 例外なし，
                                                    //    AppTheme.Current.Id == "white"，印は white．片付けで読み取り専用を外す
```

- [ ] **Step 2: 落ちるのを確かめる**（ビルドが失敗する）

- [ ] **Step 3: 実装する**

`MainWindow.xaml` のメニューは，いまの一番上の「言語」を，「設定」の下に移す．並びは ファイル／表示／レイアウト／**設定**／ヘルプ（レイアウトは Task 6 で消す）．

```xml
<MenuItem Header="{lex:Loc Lang:MainWindow_Menu_Settings_Header}">
    <MenuItem Header="{lex:Loc Lang:MainWindow_Menu_Language_Title}" ItemsSource="{Binding Languages, Mode=OneTime}">
        <!-- ItemContainerStyle は，いまの「言語」のものをそのまま -->
    </MenuItem>
    <MenuItem Header="{lex:Loc Lang:MainWindow_Menu_Theme_Title}" ItemsSource="{Binding Themes, Mode=OneTime}">
        <!-- Header: 「インポート」の項目と同じ lex:TranslateConverter の MultiBinding（Title と Culture）
             IsChecked: {Binding IsChecked, Mode=OneWay}（IsCheckable は付けない．押しても印は自分では変えない）
             Command: {Binding SelectCommand, Mode=OneTime} -->
    </MenuItem>
</MenuItem>
```

- [ ] **Step 4: 通るのを確かめる**（`dotnet test X4_ComplexCalculator.sln -nologo` が全部合格）

- [ ] **Step 5: コミット**

`feat(menu): 設定メニューに言語とテーマをまとめる`

---

### Task 3: 部品の見た目（`Controls.xaml`）とフォント（軽）

**Files:**
- Modify: `X4_ComplexCalculator/Themes/Controls.xaml`，`X4_ComplexCalculator/App.xaml`（取り込みは `Controls.xaml` と `MenuItemThemes.xaml` の 2 つになる）
- Delete: `X4_ComplexCalculator/Themes/DataGridThemes.xaml`，`ListViewThemes.xaml`，`OtherThemes.xaml`，`WindowThemes.xaml`（`MenuItemThemes.xaml` は Task 6 で消す）
- Modify: `X4_ComplexCalculator/Main/Menu/View/DBViewer/DBViewerWindow.xaml`，`X4_DataExporterWPF/ExportWindow/DataExportWindow.xaml`，`X4_DataExporterWPF/ExportWindow/DependencyResolutionFailedWindows/DependencyResolutionFailedWindow.xaml`
- Test: `X4_ComplexCalculator.Tests/Themes/ControlsTest.cs`，`Themes/ControlGalleryTest.cs`，`Themes/XamlRulesTest.cs`
- Test の土台: `Fixtures/WindowShot.cs`，`Fixtures/ThemeLeaks.cs`，`Fixtures/LightBlocks.cs`，`Fixtures/RepositoryPaths.cs`，`Fixtures/ControlGallery.cs`

**Interfaces:**
- Consumes: Task 1 の色の鍵と `AppFont`．
- Produces: App の資源として，下の「残す鍵」と「型に付く既定の見た目」．テストの土台として:

```csharp
internal static class WindowShot   { public static string Folder { get; }                       // %TEMP%\X4_ComplexCalculator.Tests\shots
                                     public static string Save(FrameworkElement element, string name); }
internal static class ThemeLeaks   { public static IReadOnlyList<string> Find(FrameworkElement root); }     // テーマの外の色を持つ部品
internal static class LightBlocks  { public static IReadOnlyList<Int32Rect> Find(FrameworkElement element); }
internal static class RepositoryPaths { public static string Root { get; } }                    // X4_ComplexCalculator.sln のあるフォルダ
internal static class ControlGallery { public static FrameworkElement Build(); }                // 使っている部品を 1 つずつ並べた板
```

`ThemeLeaks.Find` は，見た目の木（`VisualTreeHelper`）を全部たどり，テーマの外の色を「要素の型の並び: プロパティ = 色」の形で返す．どのテーマでも使える．調べるのは，実際に描かれる色だけ:

- `TextBlock` の `Foreground`（字が空でないとき）と `Background`
- `Border` の `Background` と，`BorderBrush`（太さが 0 でないとき）
- `Panel` の `Background`
- `Shape` の `Fill` と，`Stroke`（太さが 0 でないとき）
- `TextBoxBase` の `Foreground`，`CaretBrush`，`SelectionBrush`
- `DataGrid` の `HorizontalGridLinesBrush`，`VerticalGridLinesBrush`
- `TickBar` の `Fill`

外の色とみなすのは 3 つ: ①`SolidColorBrush` で，色が，いまのテーマ（`AppTheme.Current`）の 26 色のどれでもないもの（不透明度 0 の色は除く） ②`GradientBrush` ③型の名前空間が `Microsoft.Windows.Themes` の要素（OS の既定の見た目の部品）．`IsVisible` が false の要素と，`Binding` で入っている色（データの色）は数えない．
これで，ダーク系のテーマで「黒い字が暗い地に乗っている」「既定の見た目のまま」を，絵を見なくても拾える．

`LightBlocks.Find` は，絵のほうから見る網（自前で描く部品は，木からは見えないため）．部品を 96 dpi で絵にして，12 × 12 ピクセルの升目ごとに調べ，升目の全部のピクセルの相対輝度（WCAG の式）が 0.60 以上の升目を返す．ダーク系のテーマでは，テーマの色で 0.60 以上になるのは字の色（`TextBrush`）だけで，字の線は升目を埋めない．返ってくる升目は，テーマの色が付いていない部品．

**`Controls.xaml` に入れるもの:**

1. Factory Planner の `Controls.xaml`（`C:\Dev\repo\public\factory-planner\src\YuukaDev.FactoryPlanner.App\Themes\Controls.xaml`）から写すもの: `AppFocusVisual`，`TextBox`，`CheckBox`，`ComboBox`／`ComboBoxItem`，`Menu`，`MenuItem`，`Separator`，`ContextMenu`（あちらは鍵付きの `AppContextMenu`．こちらは型に付ける），`ToolTip`，`ScrollBar`．`DumpBrush`→`CautionBrush`，`DotBrush`→`ThumbBrush` に読み替える．`IconBox`，`IconConverter`，`Badge`，`PageCard`，型に付く `TextBlock` のスタイルは写さない．字の大きさの指定は写さない．
2. 新しく書く，型に付く既定の見た目: `Button`，`ToggleButton`，`RadioButton`，`Label`，`GroupBox`，`Expander`，`TabControl`，`TabItem`，`Slider`，`ProgressBar`，`GridSplitter`，`ScrollViewer`，`ListView`，`ListViewItem`，`GridViewColumnHeader`，`DataGrid`，`DataGridColumnHeader`，`DataGridRowHeader`，`DataGridRow`，`DataGridCell`．このほかに，製品の XAML で使っている標準の部品があれば足す（`git grep` で確かめる）．既定のテンプレートの中にいる部品（`DataGrid` の左上の全選択ボタン，`GridView` の `GridViewScrollViewerStyleKey`，`ScrollViewer` の右下の角）も，`ThemeLeaks` に出たら差し替える．
3. 残す鍵（既存の画面が `StaticResource` で引いている．名前と働きは変えず，色だけテーマの鍵にする）: `DataGridColumnTextFilter`，`DataGridColumnNumericalFilter`，`DataGridColumnListFilter`，`DataGridColumnMultiListFilter`，`DefaultDataGridColumnHeaderStyle`，`DataGridCellDefaultStyle`，`ReorderbleDataGridRowStyle`，`DefaultDataGridStyle`，`RightAlignedDataGridCell`，`RightAlignedDataGridTexColumnElementStyle`，`Visiblity2NullableConverter`，`Bool2VisiblityConverter`，`SliderValueConverter`，`IsLessThanConverter`，`RowDetailsRowHeaderStyle`，`DataGridDetailsRowStyle`，`DataGridDetailsRowHeaderTemplate`，`EditedItemHighlightRowHeaderStyle`，`EditedItemHighlightRowHeaderStyleWithDetails`，`DetailsDataGridStyle`，`LossEmphasisStyle`，`ListViewItemStretchedStyle`，`DefaultListView`，`NoHighlightListViewItem`，`RightAlignedGridViewColumn`，`DefaultNumericFormat`，`ClickableTextBlockStyle`，`True`，`False`，`DefaultWindowBackgroundStyle`．鍵付きのスタイルは，型に付く新しい見た目を `BasedOn` にする．

**2 つの決まり:**

- **操作できる部品は，`Template` ごと差し替える．** 色の Setter だけでは，マウスが乗ったとき・押したとき・選んだときに，既定のテンプレートの中に書かれた OS の色が出る（この状態は，絵にも木にも写らない）．
- **`Menu`，`ContextMenu`，`ToolTip` は，スタイルで `FontFamily` を `AppFont` にする．** この 3 つは，既定のスタイルが OS のメニュー用のフォント（日本語の Windows では Yu Gothic UI）を入れるので，窓のフォントを受け継がない．

**色の当て方:**

| 部品 | 地 | 字 | 線 | 状態 |
|---|---|---|---|---|
| 窓（`DefaultWindowBackgroundStyle`） | `Bg` | `Text` | | `FontFamily` は `AppFont`．`UseLayoutRounding="True"` |
| `Button`，`ToggleButton` | `Card` | `Text` | `Line` | 乗る: 地 `Card2`／押す・オン: 線 `Accent`／無効: 不透明度 0.5 |
| `CheckBox`，`RadioButton` | 箱は `Field` | `Text` | `Line` | 印は `Accent`／乗る: 線 `Accent`／無効: 0.5 |
| `TextBox` | `Field` | `Text` | `Line` | フォーカス: 線 `Accent`．`CaretBrush` は `Text`，`SelectionBrush` は `Accent` |
| `ComboBox` | `Field`，一覧は `Popup` | `Text` | `Line` | 項目に乗る: `Card2`／選んだ項目: `AccentSoft` |
| `Label` | 透明 | `Text` | | |
| `Menu`，`MenuItem`，`ContextMenu` | 一番上は `Bar`，下は `Popup` | `Text` | `Line` | 乗る: `Card2`／印: `Accent`／無効: `Muted` |
| `ToolTip` | `Popup` | `Text` | `Line` | |
| `ScrollBar` | 透明 | | | つまみ `Thumb` |
| `GroupBox` | 透明 | 見出し `Muted` | `Line` | |
| `Expander` | 透明 | `Text` | | 矢印 `Muted`／見出しに乗る: `Card2` |
| `TabControl`，`TabItem` | 中身 `Panel`，見出しの並び `Bar` | 選択 `Text`，ほか `Muted` | `Line` | 選択: 下に `Accent` の線／乗る: `Card2` |
| `Slider` | 溝 `Line` | | | つまみ `Accent` |
| `ProgressBar` | `Field` | | `Line` | 進んだ分 `Accent` |
| `GridSplitter` | `Line` | | | 乗る: `Accent` |
| `ListView` 一式 | `Panel`，見出し `Bar` | `Text` | `Line` | 選択 `Select`／乗る `Card2`．`NoHighlightListViewItem` は，どちらも付けない |
| `DataGrid` 一式 | `Panel`，縞 `RowAlt`，列見出し・行見出し `Bar` | `Text` | 罫線 `Line` | 選んだ行・セル: 地 `Select`，字 `Text`／いまのセル: 線 `Accent`．選んだセルは，`IsSelected` のトリガーで地・字・線の 3 つとも入れる（入れない項目は，既定のスタイルの青が出る） |
| `ReorderbleDataGridRowStyle` の強調 | `CautionSoft` | | | |
| 行見出しの印（`EditStatus`） | `Edited`: `Caution`／`EditAndSaved`: `Ok` | | | |
| `LossEmphasisStyle` | `WarnSoft` | `Warn`，太字 | | 選んでいる間は付けない（いまと同じ条件） |
| `ClickableTextBlockStyle` | | `Accent`，下線 | | 乗る: 手の形のカーソル（いまと同じ） |

フォーカスの枠は，どの部品も `AppFocusVisual`（既定の黒い点線は，ダーク系で見えない）．

- [ ] **Step 1: テストと土台を書く**

`Fixtures/WindowShot.cs` は `C:\Dev\repo\public\factory-planner\tests\YuukaDev.FactoryPlanner.App.Tests\WindowShot.cs` を写す（フォルダの名前だけ替える）．`ViewHost` の窓には，製品の窓と同じく `DefaultWindowBackgroundStyle` を付ける（地・字の色・フォントが，製品と同じになる）．`ControlGallery.Build()` は，地が `PanelBrush` の板（900 × 700）に，上の 1〜3 の部品を 1 つずつ並べる．状態も入れる: 無効の `Button`，オンの `ToggleButton`／`CheckBox`／`RadioButton`，字の入った `TextBox`，項目を選んだ `ComboBox`，`Value = 40` の `ProgressBar`，開いた `Expander`，タブ 2 つの `TabControl`，3 行の `ListView`（`DefaultListView`），4 行で 2 行目を選んだ `DataGrid`（`DefaultDataGridStyle`）と `DataGrid`（`DetailsDataGridStyle`．行見出しと列見出しの両方を出す），縦と横の両方のスクロールバーが出ている `ScrollViewer`．

```csharp
// ControlsTest
[Fact] Controls_HasEveryKeyAndImplicitStyle   // 上の 3 の鍵が全部 Application.Current.TryFindResource で取れる．
                                              // 上の 1 と 2 の型（と ContextMenu）に，型を鍵にした Style がある
[Fact] Controls_HasNoImplicitTextBlockStyle   // Application.Current.TryFindResource(typeof(TextBlock)) == null
[Fact] Controls_InteractiveStyles_ReplaceTheTemplate
// 次の型に付く Style が，Template の Setter を持つ（BasedOn の先でもよい）: Button，ToggleButton，RadioButton，CheckBox，TextBox，ComboBox，
// ComboBoxItem，Menu，MenuItem，ContextMenu，ToolTip，ScrollBar，ScrollViewer，TabControl，TabItem，Slider，ProgressBar，Expander，GroupBox，
// ListViewItem，GridViewColumnHeader，DataGridColumnHeader，DataGridRowHeader，DataGridCell
[Fact] Controls_MenusAndPopups_UseAppFont     // Menu，ContextMenu，ToolTip に付く Style が，FontFamily の Setter を持つ

// ControlGalleryTest
[Theory] [InlineData("dark")] [InlineData("white")] [InlineData("menhera-pink")] [InlineData("jirai")]
Gallery_UsesOnlyThemeColors                   // テーマを効かせ，板を ViewHost に出して Flush．WindowShot.Save(板, $"gallery-{id}")．
                                              // ThemeLeaks.Find(板) が空（見つけたものは全部並べて出す）
[Theory] [InlineData("dark")] [InlineData("jirai")]
Gallery_HasNoUnthemedBlocks_InDarkThemes      // LightBlocks.Find(板) が空

// XamlRulesTest（製品の *.xaml を字として読む．対象は X4_ComplexCalculator，X4_ComplexCalculator_CustomControlLibrary，
//                X4_DataExporterWPF の 3 フォルダ．bin と obj は除く）
[Fact] EveryWindow_UsesTheWindowStyle         // 一番外が <Window の XAML は，その開始タグに DefaultWindowBackgroundStyle を含む
```

- [ ] **Step 2: 落ちるのを確かめる**

Run: `dotnet test X4_ComplexCalculator.Tests -nologo --filter "FullyQualifiedName~Themes"`
Expected: `Controls_HasEveryKeyAndImplicitStyle`（型に付く見た目が無い），`Gallery_UsesOnlyThemeColors`（既定の色だらけ），`Gallery_HasNoUnthemedBlocks_InDarkThemes`，`EveryWindow_UsesTheWindowStyle`（3 つの窓）が落ちる．

- [ ] **Step 3: 実装する**

`Controls.xaml` を書き，`App.xaml` から消す 4 つのファイルの取り込みを外して，ファイルを消す．窓のスタイルは，`DBViewerWindow.xaml` に `Style="{StaticResource DefaultWindowBackgroundStyle}"`，抽出ツールの 2 つの窓に `Style="{DynamicResource DefaultWindowBackgroundStyle}"` を足す（抽出ツールは別のプロジェクトで，単体で動くときはこの鍵が無い．`DynamicResource` なら，無いときは既定の見た目のまま）．

- [ ] **Step 4: 通るのを確かめ，絵を見る**

Run: `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: 全部合格．
そのあと，`%TEMP%\X4_ComplexCalculator.Tests\shots\gallery-*.png` の 4 枚を Read で開き，どの部品も字が読めること，地と見分けが付くことを確かめる．気になった所は直すか，報告に書く．

- [ ] **Step 5: コミット**

`feat(theme): 部品の見た目を Controls.xaml にまとめ，フォントを Meiryo UI にする`

---

### Task 4: 色の掃き出し（他所の部品，直書きの色，3 つのウィンドウの AvalonDock）（軽）

**Files:**
- Modify: 色を直に書いている XAML 全部（`Main/WorkArea/UI/StationSettings/StationSettings.xaml`，`StationSummary/StationSummary.xaml`，`StorageAssign/StorageAssign.xaml`，`ModulesGrid/SelectModule/SelectModuleWindow.xaml`，`ModulesGrid/EditEquipment/EditEquipmentWindow.xaml` と `EquipmentList` の XAML，`Common/Controls/DataGridFilter/` の 4 つ，`Main/Menu/File/Import/` の 3 つのダイアログ，`Main/Menu/View/DBViewer/` の各表，`Main/Menu/View/EmpireOverview/EmpireOverviewWindow.xaml`，`Themes/MenuItemThemes.xaml`，`X4_ComplexCalculator_CustomControlLibrary/` の `Generic.xaml` 3 つ，`X4_DataExporterWPF/` の XAML．正確な一覧は Step 2 のテストが出す）
- Modify: `X4_ComplexCalculator/Themes/Controls.xaml`（`xctk` の部品の見た目）
- Modify: `DBViewerWindow.xaml`，`EmpireOverviewWindow.xaml`，`SelectModuleWindow.xaml`（AvalonDock を外す）
- Test: `X4_ComplexCalculator.Tests/Themes/XamlRulesTest.cs`（追記），`Themes/ControlGalleryTest.cs`（板に足す），`Themes/WindowShotsTest.cs`（新規）

**Interfaces:**
- Consumes: Task 3 の `Controls.xaml`，`WindowShot`，`ThemeLeaks`，`LightBlocks`，`ControlGallery`．
- Produces: 製品の XAML に色の直書きが無い状態．`xctk:LongUpDown`／`DoubleUpDown`／`IntegerUpDown`／`WatermarkTextBox`／`CheckListBox` の，型に付く見た目．

**色の置き換え:**

| いま | 使いどころ | 替えるもの |
|---|---|---|
| `Background="White"` | 画面・列・`DockingManager` の地 | 属性を消す（窓の地が出る）．表や一覧を載せる板なら `PanelBrush` |
| `Background="Aqua"`＋`Foreground="Black"` | 群の見出し | `Card2Brush`＋`TextBrush` |
| `BorderBrush="Gray"` | 枠 | `LineBrush` |
| `LightPink` | 負の値，不足 | 地 `WarnSoftBrush`，字 `WarnBrush` |
| `LightYellow` | 保管庫が足りない | 地 `CautionSoftBrush`，字 `CautionBrush` |
| 部品ライブラリのグラデーション・灰色 | 入力欄の枠，× ボタン，絞り込みの印 | 枠 `LineBrush`（乗る・フォーカス: `AccentBrush`），地 `FieldBrush`，薄い字 `MutedBrush`，無効: 不透明度 0.5 |

どの行にも当てはまらない色は，意味の近い鍵を選び，報告に 1 行書く．

**`xctk` の部品:** 数値の入力欄 3 種は，地 `Field`・字 `Text`・線 `Line`（フォーカス: `Accent`），上下の小さいボタンは地 `Card`（乗る: `Card2`）・矢印 `Muted`．`WatermarkTextBox` は `TextBox` と同じで，薄い字は `Muted`．`CheckListBox` は地 `Field`・字 `Text`・線 `Line`，項目のチェックは `CheckBox` と同じ見た目．どれも `Template` ごと差し替える（Task 3 の決まりと同じ理由）．働き（値の結び付け，キー操作，`PART_` の名前）は変えない．

**AvalonDock を外す 3 つのウィンドウ（並びは同じ．動かせない区切りにする）:**

- `DBViewerWindow.xaml`: `TabControl` に `TabItem` 4 つ（見出しは，いまの `Title` の鍵．中身は，いまの 4 つの表）．
- `EmpireOverviewWindow.xaml`: 横に 2 つ．左が `GroupBox`（見出し `EmpireOverview_ProductList`），右が `GroupBox`（見出し `EmpireOverview_AggregationTarget`．幅 260）．間に `GridSplitter`．
- `SelectModuleWindow.xaml`: 左の列（幅 280）に `GroupBox` 2 つを縦に（`SelectModuleWindow_ModuleType`，`Common_OwnerFaction`），右に `GroupBox`（`Common_ModuleName`）．間に `GridSplitter`．

中身の部品，名前（`x:Name`），結び付けは変えない．コードビハインドが AvalonDock の型を使っていないことは確かめてある（XAML だけ）．

- [ ] **Step 1: 落ちるテストを書く**

```csharp
// XamlRulesTest に足す（対象とコメントの除き方は EveryWindow_UsesTheWindowStyle と同じ．4 つのテーマのファイルは除く）
[Fact] Colors_AreOnlyInThemeFiles
// ① #rgb，#argb，#rrggbb，#aarrggbb の形の値  ② 属性の値，または要素の中身が，丸ごと System.Windows.Media.Colors の色の名前
//    （Transparent を除く．大文字・小文字は区別しない）
// のどちらも，1 つも無い．見つけたものは「ファイル: 値」で全部並べて出す
[Fact] Xaml_ReferencesColorsDynamically   // {StaticResource 〜Brush} が無い
[Fact] Xaml_DoesNotUseSystemColors        // "SystemColors." が無い

// ControlGallery.Build() の板に足す: xctk:LongUpDown，xctk:DoubleUpDown，xctk:IntegerUpDown，xctk:WatermarkTextBox，
//   xctk:CheckListBox（3 項目．1 つチェック），ClearableWaterMarkTextBox，CrossButton，ClearSortOrderDataGrid（3 行），InlineListView（3 行）
//   → 既存の Gallery_UsesOnlyThemeColors と Gallery_HasNoUnthemedBlocks_InDarkThemes が，足した部品でも通ること

// WindowShotsTest（[Collection("X4Database")]）．窓は WindowStartupLocation = Manual，Left = Top = -32000，ShowActivated = false，
//   ShowInTaskbar = false にしてから Show し，ViewHost.Flush(window) のあと (FrameworkElement)window.Content を写して Close する
//   どの窓も，4 つのテーマで ThemeLeaks.Find(中身) が空．dark と jirai では LightBlocks.Find(中身) も空
[Theory] 4 テーマ  DBViewerWindow_Renders        // new DBViewerWindow()．$"dbviewer-{id}"
[Theory] 4 テーマ  EmpireOverviewWindow_Renders  // new EmpireOverviewWindow(new ObservableCollection<WorkAreaViewModel>())．$"empire-{id}"
[Theory] 4 テーマ  SelectModuleWindow_Renders    // new SelectModuleWindow(new ObservableRangeCollection<ModulesGridItem>())．$"selectmodule-{id}"
```

`SelectModuleWindow` は `SettingDatabase` を使う．テストの出力フォルダの下に設定の DB を作って開く（`SettingDatabase.Open()`．フォルダが無ければ作る．本人の設定には触らない）．3 つのどれかが，作り物の DB では作れない場合は，理由を報告に書いて，その窓のテストだけ外す（本体が，手で見る一覧に回す）．

- [ ] **Step 2: 落ちるのを確かめる**

Run: `dotnet test X4_ComplexCalculator.Tests -nologo --filter "FullyQualifiedName~Themes"`
Expected: `Colors_AreOnlyInThemeFiles` が，直書きの色を全部並べて落ちる．板と窓の `ThemeLeaks`／`LightBlocks` も落ちる．

- [ ] **Step 3: 実装する**（上の 3 つの表のとおり）

- [ ] **Step 4: 通るのを確かめ，絵を見る**

Run: `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: 全部合格．
`shots` の `gallery-*.png`，`dbviewer-*.png`，`empire-*.png`，`selectmodule-*.png` を Read で開き，字が読めること，白いままの部品が無いことを確かめる．

- [ ] **Step 5: コミット**

`feat(theme): 色の直書きをテーマの鍵に替え，3 つのウィンドウから AvalonDock を外す`

---

### Task 5: 計画のタブの状態（重）

**Files:**
- Modify: `X4_ComplexCalculator/Main/WorkAreaManager.cs`，`Main/WorkAreaFileIO.cs`，`Main/ImportExporter.cs`，`Main/MainWindowModel.cs`，`Main/MainWindowViewModel.cs`
- Test: `X4_ComplexCalculator.Tests/Main/WorkAreaManagerTest.cs`，`Main/MainWindowViewModelTest.cs`，`Fixtures/FakeMessageBox.cs`（追記），`Fixtures/PlanFiles.cs`（新規）

**Interfaces:**
- Produces:

```csharp
// WorkAreaManager（BindableBase を継ぐ）
public WorkAreaViewModel? ActiveContent { get; set; }   // 変わったら通知．Documents に無い計画，または計画があるのに null を入れたら ArgumentException
public void Add(WorkAreaViewModel vm);                  // 足して，見ている計画にする
public void AddRange(IReadOnlyList<WorkAreaViewModel> vms);  // 足して，最後の 1 つを見ている計画にする．空なら何もしない
public bool Close(WorkAreaViewModel vm);                // 閉じたら true．閉じなかった（キャンセル，Documents に無い）ら false
public void ActivateNext();                             // 端では先頭へ回る．計画が 1 つ以下なら何もしない
public void ActivatePrevious();

// MainWindowViewModel に足す
public ICommand ActivatePlanCommand { get; }   // DelegateCommand<WorkAreaViewModel>
public ICommand ClosePlanCommand { get; }      // DelegateCommand<WorkAreaViewModel>
public ICommand NextPlanCommand { get; }
public ICommand PreviousPlanCommand { get; }
internal void OpenFiles(IEnumerable<string> paths);   // WorkAreaFileIO.OpenFiles を呼ぶ．Drop はここを通す．テストもここからファイルを開く
// ActiveContent は，WorkAreaManager の通知をそのまま流す（CreateNew／Open の中の RaisePropertyChanged は要らなくなる）

// テストの土台
// FakeMessageBox: public int? Choice { get; set; }   // 入っていれば MultiChoiceInfo はこれを返す（無ければ，いまと同じ既定のボタン）
//                 public int ChoiceCalls { get; }    // MultiChoiceInfo が呼ばれた回数
// PlanFiles.Save(string path, params (string moduleId, long count)[] modules)  // TestStation と SQLiteSaveDataWriter で .x4 を書く（SaveLoadTest と同じやり方）
```

**決まり（`WorkAreaManager` だけが持つ）:**

- 不変条件: `ActiveContent` は，null か `Documents` の要素．`Documents` が空のときだけ null．`Documents` と `ActiveContent` のどの通知の時点でも成り立つ．
- そのため，書き換えの順は，どの操作でも ①中の値（いま見ている計画）を書き換える ②`Documents` に足す・外す ③`ActiveContent` が変わっていれば通知する．`Documents` の通知は ② の中で出るので，①を先にしておかないと，最初の 1 つを足したとき・最後の 1 つを閉じたときに，通知の時点で不変条件が破れる．
- `Close(vm)`: 未保存（`vm.HasChanged`）なら，いまと同じ文言で確かめる（保存する＝0／保存しない＝1／キャンセル＝2）．キャンセル，または「保存する」を選んだのに未保存のまま（保存先を選ぶ画面を取り消した）なら，何も変えずに false．閉じるときは，閉じる計画を見ていたなら，右隣（無ければ左隣，どちらも無ければ null）を見ている計画にして，`Documents` から外す（順は上の決まり）．そのあと `vm.Dispose()`，いまと同じガベコレのタイマーを動かす．見ていない計画を閉じても，見ている計画は変わらない．
- **テストで，ダイアログを開く操作をしない**（本物の窓が出て，止まる）: 保存先の無い計画（新規）を「保存する」（`Choice = 0`，`SaveCommand`）で保存する，計画がある状態の `SaveAsCommand`，`OpenCommand`，インポート，エクスポート，DB の更新．新しい計画を閉じるテストは，`Choice = 1`（保存しない）か `2`（キャンセル）を使う．
- 足す・外すは，`Add`／`AddRange`／`Close` を通す（`WorkAreaFileIO.CreateNew`／`OpenFiles`，`ImportExporter.Import` の `Documents.Add`／`AddRange` を置き換える）．
- `MainWindowModel.Init`: 前回のファイルを開き直したあと，先頭を見ている計画にする．
- **この Task では，古い画面（AvalonDock）の経路を作り替えない．** `DocumentClosing`（タブの × から呼ばれ，後回しで `Documents` から外す），`DocumentClosingCommand`，レイアウトの一式は，そのまま残す（Task 6 で消す）．合わせるのは 2 か所だけ: ①`MainWindowViewModel.ActiveContent` の set は，Task 6 まで，`Documents` にある計画のときだけ `WorkAreaManager` に渡す（AvalonDock が途中で別の値を入れてくるため） ②`DocumentClosing` が後回しで外すとき，外す計画を見ていたなら，外す前に隣（`Close` と同じ選び方）へ付け替える（不変条件を保つため）．

- [ ] **Step 1: 落ちるテストを書く**

計画の作り方（テストの中）: 新しい計画は `new WorkAreaViewModel(-1, messageBox)` で，最初から未保存．`PlanFiles.Save` で書いたファイルを `LoadFile` で開いた計画は，保存済み．そこで `vm.Settings.Sunlight` を変えると，保存先を持ったまま未保存になる．

`WorkAreaManagerTest`（`[Collection("X4Database")]`．a，b，c は保存済みの計画）:

```csharp
[Fact] Add_ActivatesTheNewPlan                 // Add(a); Add(b) → Documents == [a, b]，ActiveContent == b
[Fact] AddRange_ActivatesTheLast               // AddRange([a, b, c]) → ActiveContent == c
[Fact] AddRange_Empty_ChangesNothing           // 通知も出ない
[Fact] ActiveContent_Set_NotifiesOnce          // 別の計画を入れると PropertyChanged(ActiveContent) が 1 回．同じ計画を入れても出ない
[Fact] ActiveContent_SetToForeignPlan_Throws   // Documents に無い計画 → ArgumentException
[Fact] ActiveContent_SetNull_WithPlans_Throws  // 計画があるのに null → ArgumentException
[Fact] Close_ActivePlan_ActivatesRightNeighbor // [a, b, c] で b を見ている → Close(b) == true，Documents == [a, c]，ActiveContent == c
[Fact] Close_LastTab_ActivatesLeftNeighbor     // c を見ている → Close(c) → ActiveContent == b
[Fact] Close_InactivePlan_KeepsActive          // c を見ている → Close(a) → ActiveContent == c，Documents == [b, c]
[Fact] Close_OnlyPlan_LeavesNoActive           // [a] → Close(a) → Documents は空，ActiveContent == null
[Fact] Close_Twice_SecondIsNoOp                // 2 回目の Close(a) は false．例外なし
[Fact] Close_Unchanged_DoesNotAsk              // ChoiceCalls == 0
[Fact] Close_Unsaved_Cancel_ChangesNothing     // Choice = 2 → false．Documents，ActiveContent，vm.HasChanged（true のまま）は変わらない
[Fact] Close_Unsaved_DontSave_Closes           // Choice = 1 → true．Documents から消える．ファイルは書き換わらない（開き直すと元の値）
[Fact] Close_Unsaved_Save_WritesFileAndCloses  // 日光を 100 → 50 に変えた計画．Choice = 0 → true．ファイルを開き直すと日光が 50
[Fact] ActivateNext_Wraps                      // [a, b, c] で c → a
[Fact] ActivatePrevious_Wraps                  // a → c
[Fact] ActivateNext_WithOnePlanOrNone_DoesNothing
[Fact] Invariant_HoldsAtEveryNotification      // Documents.CollectionChanged と PropertyChanged の中で「ActiveContent は null か Documents の要素．
                                               //   Documents が空のときだけ null」を確かめながら，Add ×3 → 真ん中を Close → 見ている計画を Close → 残りを全部 Close
```

`MainWindowViewModelTest`（`[Collection("X4Database")]`．`new MainWindowViewModel(new FakeMessageBox())`．`WindowLoadedCommand` は呼ばない）:

```csharp
[Fact] CreateNewCommand_AddsAndActivates_AndNotifies   // Documents が 1 つ増え，ActiveContent がそれ．VM の PropertyChanged(ActiveContent) が出る
[Fact] ActivatePlanCommand_Activates
[Fact] ClosePlanCommand_ClosesThatPlan                 // OpenFiles で開いた保存済みの計画 2 つ → 1 つ目を渡して実行 → Documents は 2 つ目だけ
[Fact] NextAndPreviousPlanCommand_Move
[Fact] SaveCommand_WithNoPlan_DoesNothing              // 計画が無いとき，SaveCommand と SaveAsCommand を実行しても例外なし
[Fact] OpenFiles_ActivatesTheLastOpened                // 新しい計画を 1 つ作ってから，PlanFiles.Save で書いた 2 つを OpenFiles
                                                       // → Documents は 3 つ，ActiveContent は最後に開いた 1 つ（SaveFilePath で確かめる）
```

- [ ] **Step 2: 落ちるのを確かめる**（ビルドが失敗する）

- [ ] **Step 3: 実装する**

- [ ] **Step 4: 通るのを確かめる**（`dotnet test X4_ComplexCalculator.sln -nologo` が全部合格）

- [ ] **Step 5: コミット**

`feat(plan): 見ている計画の持ち方を WorkAreaManager にまとめる`

---

### Task 6: 1 画面構成（計画のタブ，上の帯，左右 2 列）（重）

**Files:**
- Create: `X4_ComplexCalculator/Main/MainView.xaml`(.cs)，`Main/PlanTabStrip.xaml`(.cs)，`Main/PlanLayoutState.cs`，`Common/ValueConverter/SameObjectConverter.cs`，`Common/ValueConverter/SignConverter.cs`
- Modify: `Main/MainWindow.xaml`(.cs)，`Main/WorkArea/WorkArea.xaml`，`Main/WorkArea/WorkAreaViewModel.cs`，`Main/WorkAreaManager.cs`，`Main/WorkAreaFileIO.cs`，`Main/ImportExporter.cs`，`Main/MainWindowViewModel.cs`，`DB/SettingDatabase.cs`，`X4_ComplexCalculator.csproj`，`Themes/Controls.xaml`，`App.xaml`，`Localization/Lang.csv`，`Lang.ja-JP.csv`
- Delete: `Main/LayoutsManager.cs`，`Main/WorkArea/UI/LayoutManagers/LayoutManager.cs`，`Main/WorkArea/UI/Menu/Tab/VisiblityMenuItem.cs`，`Main/Menu/Layout/LayoutMenuItem.cs`，`Main/OwnerWindowSetter.cs`，`Common/ValueConverter/ActiveDocumentConverter.cs`，`Themes/MenuItemThemes.xaml`
- Test: `X4_ComplexCalculator.Tests/Main/MainViewTest.cs`，`Common/ConverterTest.cs`，`Themes/XamlRulesTest.cs`（追記），`Themes/WindowShotsTest.cs`（追記）．Task 5 のテストは，`WorkAreaViewModel` の作り方だけ直す．

**Interfaces:**
- Consumes: Task 5 の `WorkAreaManager` と 4 つのコマンド，Task 3 の `Controls.xaml`．
- Produces:

```csharp
namespace X4_ComplexCalculator.Main;
public sealed class PlanLayoutState : BindableBase   // 全部の計画で共有する，画面の状態
{
    public GridLength LeftWidth { get; set; }        // 左列の幅．既定 560
    public int RightTabIndex { get; set; }           // 右列で選んでいるタブ．既定 0
}

// WorkAreaManager:    public PlanLayoutState Layout { get; }     // 1 つ作って，全部の計画に渡す
// WorkAreaViewModel:  public WorkAreaViewModel(PlanLayoutState layout, ILocalizedMessageBox messageBox);
//                     public PlanLayoutState Layout { get; }
//                     消す: VisiblityMenuItems，OnLoadedCommand，LayoutManager

namespace X4_ComplexCalculator.Common.ValueConverter;
public sealed class SameObjectConverter : IMultiValueConverter  // 値 2 つが同じ物（ReferenceEquals）か．行き先の型が Visibility なら Visible／Collapsed，ほかは bool
public sealed class SignConverter : IValueConverter             // 数の符号を int の -1／0／1 で返す．数でなければ 0
```

**画面（設計書 5 章）:**

```
MainWindow（窓．1280 × 760，最小 900 × 520．キーの割り当て，Loaded／Closing，Ctrl+Tab）
└ MainView（UserControl．DataContext は MainWindowViewModel．ファイルを落とす先）
   ├ メニュー: ファイル／表示／設定／ヘルプ（「レイアウト」は消す）
   ├ PlanTabStrip: [計画の名前 ×] … [＋]
   ├ 計画の入れ物: 計画ごとに WorkArea を 1 つ．見ている計画のものだけ Visible
   │   （計画が 1 つも無いときは，案内の文言）
   └ 読み込み中の覆い（FileLoadingIsBusy の間）
WorkArea（UserControl．DataContext は WorkAreaViewModel）
├ 上の帯: 利益  +1,204,000 cr/h    労働者  1,200 / 2,400    建造費  12,345,678 cr
└ 左右 2 列（境目は GridSplitter）
   ├ 左: ModulesGrid
   └ 右: TabControl  収支｜建造｜保管庫｜設定
```

- **メニューと窓の中身を `MainView` に分ける理由:** `MainWindow` は，出すと `Loaded` で本物の DB を開きに行く．テストは `MainView` だけを画面の外の窓に載せる．
- **計画の入れ物:** `ItemsControl`（`ItemsSource="{Binding Documents}"`，パネルは 1 升の `Grid`）．項目の見た目は `WorkArea`．`Visibility` は，`SameObjectConverter` の `MultiBinding`（自分の計画と，`ActiveContent`）．`ListBox` と `TabControl` は使わない（矢印キーで計画が替わる，画面が使い回されて並べ替えが消える）．
- **タブの帯（`PlanTabStrip`）:** 高さは固定（30）．タブは `RadioButton`（`IsChecked` は `SameObjectConverter` の `MultiBinding` を `Mode=OneWay` で．`Command` は `ActivatePlanCommand`，`CommandParameter` はその計画）．中は，名前（`Title`．最大幅 200，はみ出たら `…`．ツールチップは `SaveFilePath`，空なら `Title`）と × ボタン（`ClosePlanCommand`．ツールチップ `MainWindow_ClosePlan_ToolTip`）．マウスの中ボタンでも閉じる．右端のタブのすぐ右に ＋ ボタン（`CreateNewCommand`．ツールチップ `MainWindow_NewPlan_ToolTip`）．収まらないときは，タブだけを横に送り（スクロールバーは出さない．車輪で送る．見ている計画のタブは見える所へ送る），＋ は右端に残す．作りは `C:\Dev\repo\public\factory-planner\src\YuukaDev.FactoryPlanner.App\Views\PlanTabStrip.xaml`(.cs) に倣う（名前の打ち直しと右クリックのメニューは作らない）．要素の名前は，タブの並びが `TabList`，＋ が `AddButton`．
- **上の帯:** 地 `BarBrush`，下に `LineBrush` の線．見出しは `MutedBrush`，値は少し大きい字（15，やや太字，`Typography.NumeralAlignment="Tabular"`）．値の要素の名前と中身:
  - `ProfitText`: `Summary.Profit` を `{0:+#,0;-#,0;0} cr/h` で．色は，正 `OkBrush`／負 `WarnBrush`／0 `TextBrush`（`SignConverter` と `DataTrigger`）
  - `WorkforceText`: `Summary.Workforce.Actual` と `Summary.Workforce.Need` を `{0:N0} / {1:N0}` で
  - `BuildCostText`: `Summary.BuildingCost` を `{0:N0} cr` で
- **左右 2 列:** 左の列の幅は `{Binding Layout.LeftWidth, Mode=TwoWay}`，最小 280．右は残り全部，最小 320．`GridSplitter` は幅 5，`KeyboardIncrement="16"`，名前 `ColumnSplitter`．
- **右のタブ:** `TabControl`（名前 `RightTabs`，`SelectedIndex="{Binding Layout.RightTabIndex, Mode=TwoWay}"`）．

  | 見出し（鍵） | 中身 |
  |---|---|
  | `PlanTab_Balance` | `ProductsGrid`（`Products`） |
  | `PlanArea_BuildResources` | `BuildResourcesGrid`（`Resources`） |
  | `PlanArea_Storages` | 上に `StoragesGrid`（`Storages`），下に `StorageAssign`（`StorageAssign`）．間に `GridSplitter`．それぞれの上に小さい見出し（`PlanArea_Storages`，`PlanArea_StorageAssign`） |
  | `PlanArea_Settings` | 上に `StationSettings`（`Settings`），下に `StationSummary`（`Summary`） |

- **読み込み中の覆い:** `xctk:BusyIndicator` をやめ，窓全体を覆う半透明の板（`BgBrush`，不透明度 0.6）と，中央の札（`MainWindow_LoadingFile`，`LoadingFileName`，`ProgressBar`）にする．`FileLoadingIsBusy` の間だけ出す．名前 `BusyOverlay`．
- **案内:** 計画が 1 つも無いとき，入れ物の中央に `MainWindow_EmptyHint`（`MutedBrush`）．名前 `EmptyHint`．
- **キー:** `MainWindow` の `PreviewKeyDown` で，Ctrl+Tab は `NextPlanCommand`，Ctrl+Shift+Tab は `PreviousPlanCommand`（`Handled = true`．表の中にフォーカスがあっても効くように，Preview で受ける）．

**消すもの:** レイアウトの一式（上の Delete），`WorkAreaManager` の `Init`／`SaveLayout`／`Layouts`／`ActiveLayoutID`／`DocumentClosing`，`MainWindowViewModel` の `SaveLayout`／`Layouts`／`DocumentClosingCommand`／`ActiveContent` の set，`SettingDatabase.GetLastLayoutID`，csproj の `Dirkster.AvalonDock`，`App.xaml` の `MenuItemThemes.xaml` の取り込み．`SettingDatabase` の `WorkAreaLayouts` の表と，その作成・移行のコードは残す（元アプリと同じ設定の DB を使い回せるように）．

**文言:**

| 鍵 | `Lang.csv` | `Lang.ja-JP.csv` |
|---|---|---|
| `MainWindow_NewPlan_ToolTip` | `New plan` | `新しい計画` |
| `MainWindow_ClosePlan_ToolTip` | `Close` | `閉じる` |
| `MainWindow_EmptyHint` | `Press + to create a plan, or drop .x4 files here.` | `＋ で計画を作るか，.x4 ファイルをここへ落としてください．` |
| `PlanBand_Profit` | `Profit` | `利益` |
| `PlanBand_Workforce` | `Workforce` | `労働者` |
| `PlanBand_BuildCost` | `Build cost` | `建造費` |
| `PlanTab_Balance` | `Balance` | `収支` |

使わなくなった鍵（レイアウトのメニューの文言，`PlanArea_Tab`，`PlanArea_Summary`，`PlanArea_Products`）は，`git grep` で参照が無いことを確かめてから，2 つの CSV から消す．

- [ ] **Step 1: 落ちるテストを書く**

`ConverterTest`:

```csharp
[Theory] [InlineData(-5L, -1)] [InlineData(0L, 0)] [InlineData(7L, 1)] [InlineData(-0.5, -1)] [InlineData("x", 0)] [InlineData(null, 0)]
SignConverter_ReturnsSign
[Fact] SameObjectConverter_ComparesReferences   // 同じ物 → true／Visible．別の物（中身が同じ文字列でも別の物）→ false／Collapsed．片方が null → false
```

`MainViewTest`（`[Collection("X4Database")]`．`new MainView { DataContext = new MainWindowViewModel(new FakeMessageBox()) }` を `ViewHost`（1280 × 760）に載せる．計画は `CreateNewCommand` か，`PlanFiles.Save` で書いたファイルを `OpenFiles` で開いて足す．`WindowLoadedCommand` は呼ばない）．
見ていない計画の画面は，1 回見るまで作られない（畳まれた部品は，テンプレートが展開されない）．2 つの計画の画面を比べるテストは，先にそれぞれを 1 回ずつ見ておく:

```csharp
[Fact] Tabs_ShowOnePerPlan_WithTitle          // 計画 2 つ → TabList の中の RadioButton が 2 つ．中の字は，それぞれの Title
[Fact] ActiveTab_IsChecked_AndOnlyItsPlanIsVisible  // IsChecked が true なのは見ている計画のタブだけ．IsVisible が true の WorkArea は 1 つで，その DataContext は ActiveContent
[Fact] Tab_Command_ActivatesThatPlan          // 1 つ目のタブの Command.Execute(CommandParameter) → ActiveContent が 1 つ目．印と見える WorkArea も替わる
[Fact] CloseButton_ClosesItsPlan              // 保存済みの計画 2 つ．1 つ目の × の Command.Execute(CommandParameter) → タブは 1 つ
[Fact] AddButton_CreatesPlan                  // AddButton.Command.Execute(null) → タブが 1 つ増え，それを見ている
[Fact] SwitchingPlans_KeepsEachViewAlive      // A の WorkArea の中の最初の DataGrid の，並べ替えのできる最初の列を昇順にする（SortDirection と Items.SortDescriptions）
                                              // → B へ替えて A に戻る → A の WorkArea は同じ物（ReferenceEquals）で，列の SortDirection は昇順のまま
[Fact] EmptyHint_ShowsOnlyWhenNoPlans         // 計画なし: EmptyHint が Visible → 新規: Collapsed → 閉じる（Choice = 1）: Visible
[Fact] Band_ShowsSummaryValues                // 作り物のモジュールを入れた計画（PlanFiles.Save）．Summary.Profit != 0 を先に確かめる．
                                              // 期待する字は en-US で作る（結び付けの書式は部品の Language で決まり，このアプリは既定の en-US のまま）
                                              // ProfitText.Text == string.Format(enUS, "{0:+#,0;-#,0;0} cr/h", Summary.Profit)
                                              // WorkforceText.Text == string.Format(enUS, "{0:N0} / {1:N0}", Actual, Need)
                                              // BuildCostText.Text == string.Format(enUS, "{0:N0} cr", BuildingCost)
[Fact] Band_ProfitColor_FollowsSign           // ProfitText.Foreground の色 == いまのテーマの OkBrush（利益が正）か WarnBrush（負）
[Fact] RightTabs_AreFour_InOrder              // RightTabs の TabItem は 4 つ．中身に，順に ProductsGrid／BuildResourcesGrid／StoragesGrid と StorageAssign／StationSettings と StationSummary
[Fact] LayoutState_IsSharedAcrossPlans        // 計画 2 つ．Layout.RightTabIndex = 2 → どちらの RightTabs も SelectedIndex == 2．
                                              // 見ている計画の RightTabs.SelectedIndex = 1 → Layout.RightTabIndex == 1，もう片方も 1
[Fact] Splitter_Keyboard_MovesSharedWidth     // 見ている計画の ColumnSplitter に Key.Right の KeyDown を送る → Layout.LeftWidth.Value == 576．
                                              // もう片方の計画の左の列の Width も 576
[Fact] ThemeSwitch_RecolorsOpenPlans          // 計画 2 つ．AppTheme.Apply(jirai) → どちらの WorkArea でも，上の帯の地の色 == Jirai の BarBrush
[Fact] ManyTabs_KeepStripHeight               // 幅 500 の ViewHost に計画 12 個 → PlanTabStrip.ActualHeight == 30．AddButton は帯の幅の中にある
[Fact] Menu_HasFileViewSettingsHelp           // 一番上の MenuItem は 4 つ．3 つ目の下は 2 つで，ItemsSource が順に Languages，Themes
[Fact] MainWindow_Constructs                  // new MainWindow()（出さない）が例外なく作れ，Content は MainView
```

`XamlRulesTest` に足す:

```csharp
[Fact] Xaml_DoesNotUseAvalonDock   // 製品の XAML に "AvalonDock" も "avdk:" も無い．X4_ComplexCalculator.csproj に "AvalonDock" が無い
[Fact] AppXaml_OnlyMergesControls  // App.xaml の資源は Controls.xaml の取り込み 1 つだけ（"ResourceDictionary Source=" が 1 つで Controls.xaml を指し，x:Key が 1 つも無い）
```

`WindowShotsTest` に足す:

```csharp
[Theory] 4 テーマ  MainView_Renders   // 作り物のモジュール 3 種を入れた計画と，新しい計画の 2 つ．右のタブ 4 つを順に選んで，それぞれ写す（$"main-{id}-{タブの番号}"）．
                                      // どの絵でも ThemeLeaks.Find が空．dark と jirai では LightBlocks.Find も空
```

- [ ] **Step 2: 落ちるのを確かめる**（ビルドが失敗する）

- [ ] **Step 3: 実装する**

- [ ] **Step 4: 通るのを確かめ，絵を見る**

Run: `dotnet build X4_ComplexCalculator.sln -c Debug -nologo -v q` と `dotnet test X4_ComplexCalculator.sln -nologo`
Expected: エラー 0，全部合格．
`shots` の `main-*.png`（4 テーマ × 右のタブ 4 つ）を Read で開き，タブの帯・上の帯・左右 2 列・右のタブが設計書 5 章の絵のとおり並んでいること，字が読めることを確かめる．

- [ ] **Step 5: コミット**

`feat(main): ドッキングをやめ，計画のタブと上の帯の 1 画面にする`

---

## 終わったあと（本体がやる）

- 全体のビルドとテスト．`shots` の絵を見る．
- ブランチ全体のレビュー（土台のレビューは Task 4 のあと）．
- ビルドしたアプリを 1 回だけ起動して，落ちずに窓が出ることを確かめる（自分で起こしたプロセスだけを，PID で閉じる）．
- push，`dev` への PR（`--repo yuuka-dev/X4_ComplexCalculator`），issue #7 と #2 の整理．
- 本人に渡す，手で見る確認の一覧（テーマ 4 つの見た目，メニューやツールチップなど絵に写らない部分，フォント，タブの操作，別ウィンドウ，既存の `.x4` を開く）．
