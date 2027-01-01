using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 画面の部品の木をたどる
/// </summary>
internal static class Tree
{
    /// <summary>
    /// 見た目の木の下にある <typeparamref name="T"/> を，上から順に返す
    /// </summary>
    public static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (var descendant in Descendants<T>(child))
            {
                yield return descendant;
            }
        }
    }


    /// <summary>
    /// 論理の木の下にある <typeparamref name="T"/> を返す（出していないタブの中身もたどれる）
    /// </summary>
    public static IEnumerable<T> LogicalDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is T found)
            {
                yield return found;
            }

            foreach (var descendant in LogicalDescendants<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
