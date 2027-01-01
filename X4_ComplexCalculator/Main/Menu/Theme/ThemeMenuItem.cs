using System;
using System.Windows.Input;
using Prism.Commands;
using Prism.Mvvm;

namespace X4_ComplexCalculator.Main.Menu.Theme;

/// <summary>
/// テーマメニュー1レコード分
/// </summary>
public sealed class ThemeMenuItem : BindableBase
{
    #region メンバ
    private bool _isChecked;
    #endregion


    #region プロパティ
    /// <summary>
    /// テーマの ID
    /// </summary>
    public string Id { get; }


    /// <summary>
    /// 画面に出す名前の，文言の鍵（画面が訳す）
    /// </summary>
    public string Title { get; }


    /// <summary>
    /// いま効いているテーマか．書くのは <see cref="ThemesManager"/> だけ
    /// </summary>
    public bool IsChecked
    {
        get => _isChecked;
        internal set => SetProperty(ref _isChecked, value);
    }


    /// <summary>
    /// このテーマに替える
    /// </summary>
    public ICommand SelectCommand { get; }
    #endregion


    /// <summary>
    /// コンストラクタ
    /// </summary>
    /// <param name="id">テーマの ID</param>
    /// <param name="title">画面に出す名前の，文言の鍵</param>
    /// <param name="isChecked">いま効いているテーマか</param>
    /// <param name="select">このテーマに替える処理（引数はテーマの ID）</param>
    internal ThemeMenuItem(string id, string title, bool isChecked, Action<string> select)
    {
        Id = id;
        Title = title;
        _isChecked = isChecked;
        SelectCommand = new DelegateCommand(() => select(Id));
    }
}
