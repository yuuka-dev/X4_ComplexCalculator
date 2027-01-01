using System;
using System.Collections.Generic;
using System.Windows;
using X4_ComplexCalculator.Common.Dialog.MessageBoxes;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 画面を出さないメッセージボックス
/// </summary>
internal sealed class FakeMessageBox : ILocalizedMessageBox
{
    /// <summary>
    /// はい／いいえの問いに返す値
    /// </summary>
    public LocalizedMessageBoxResult Answer { get; set; } = LocalizedMessageBoxResult.Yes;


    /// <summary>
    /// はい／いいえの問いが呼ばれた回数
    /// </summary>
    public int Calls { get; private set; }


    /// <summary>
    /// 複数の選択肢の問いに返すボタンの番号．null なら既定のボタン
    /// </summary>
    public int? Choice { get; set; }


    /// <summary>
    /// 複数の選択肢の問いが呼ばれた回数
    /// </summary>
    public int ChoiceCalls { get; private set; }


    /// <summary>
    /// 複数の選択肢の問いが出ている間に呼ぶ処理（聞かれた時点の画面の状態を調べる）
    /// </summary>
    public Action? Asking { get; set; }


    public void Ok(string messageKey, string titleKey, params object[] vs)
    {
    }


    public void Warn(string messageKey, string titleKey, params object[] vs)
    {
    }


    public void Error(string messageKey, string titleKey, params object[] vs)
    {
    }


    public LocalizedMessageBoxResult YesNo(string messageKey, string titleKey, LocalizedMessageBoxResult defaultButton, params object[] vs) => Ask();


    public LocalizedMessageBoxResult YesNoCancel(string messageKey, string titleKey, LocalizedMessageBoxResult defaultButton, params object[] vs) => Ask();


    public LocalizedMessageBoxResult YesNoWarn(string messageKey, string titleKey, LocalizedMessageBoxResult defaultButton, params object[] vs) => Ask();


    public int MultiChoiceInfo(string messageKey, string titleKey, IEnumerable<(string textKey, string? descriptionKey)> buttonsKey, int defaultButtonIndex, params object[] vs)
    {
        ChoiceCalls++;
        Asking?.Invoke();
        return Choice ?? defaultButtonIndex;
    }


    public void SetOwner(Window? window)
    {
    }


    public ILocalizedMessageBox Clone() => this;


    private LocalizedMessageBoxResult Ask()
    {
        Calls++;
        return Answer;
    }
}
