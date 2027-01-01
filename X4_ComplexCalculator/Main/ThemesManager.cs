using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using X4_ComplexCalculator.Common;
using X4_ComplexCalculator.Main.Menu.Theme;
using X4_ComplexCalculator.Themes;

namespace X4_ComplexCalculator.Main;

/// <summary>
/// テーマ一覧管理用クラス
/// </summary>
internal sealed class ThemesManager
{
    #region フィールド
    /// <summary>
    /// 選んだテーマの保存先
    /// </summary>
    private readonly Configuration _configuration;
    #endregion


    #region プロパティ
    /// <summary>
    /// テーマ一覧（<see cref="AppTheme.All"/> の順）
    /// </summary>
    public IReadOnlyList<ThemeMenuItem> Themes { get; }
    #endregion


    /// <summary>
    /// 保存してあるテーマを効かせる．知らない値と，保存が無い場合は既定のテーマ
    /// </summary>
    /// <param name="configuration">設定</param>
    public static void ApplySaved(Configuration configuration) => AppTheme.Apply(AppTheme.Find(configuration.Theme));


    /// <summary>
    /// コンストラクタ
    /// </summary>
    /// <param name="configuration">選んだテーマの保存先</param>
    public ThemesManager(Configuration configuration)
    {
        _configuration = configuration;

        Themes = AppTheme.All
            .Select(x => new ThemeMenuItem(x.Id, x.TitleKey, x.Id == AppTheme.Current.Id, Select))
            .ToArray();
    }


    /// <summary>
    /// テーマを替えて，設定に保存する．保存できない場合は，今回の起動の間だけ効く
    /// </summary>
    /// <param name="id">テーマの ID</param>
    /// <exception cref="ArgumentException">知らない ID（何も変えない）</exception>
    public void Select(string id)
    {
        if (!AppTheme.IsKnown(id))
        {
            throw new ArgumentException($"Unknown theme: {id}", nameof(id));
        }

        var theme = AppTheme.Find(id);
        AppTheme.Apply(theme);

        foreach (var item in Themes)
        {
            item.IsChecked = item.Id == theme.Id;
        }

        try
        {
            _configuration.Theme = theme.Id;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // 設定ファイルに書けなくても，テーマの切り替えは続ける
        }
    }
}
