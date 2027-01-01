using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using X4_ComplexCalculator.Themes;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 見た目の木をたどって，テーマの外の色を持つ部品を探す
/// </summary>
internal static class ThemeLeaks
{
    /// <summary>
    /// テーマの外の色を「要素の型の並び: プロパティ = 色」の形で返す
    /// </summary>
    /// <exception cref="InvalidOperationException">渡した部品が見えていない（何も調べずに「漏れなし」にしないため）</exception>
    public static IReadOnlyList<string> Find(FrameworkElement root)
    {
        if (!root.IsVisible)
        {
            throw new InvalidOperationException($"見えていない部品は調べられません: {root.GetType().Name}");
        }

        var colors = AppTheme.Load(AppTheme.Current).Values
            .OfType<SolidColorBrush>()
            .Select(x => x.Color)
            .ToHashSet();

        var found = new List<string>();
        Walk(root, new List<string>(), colors, found);
        return found.Distinct().ToArray();
    }


    private static void Walk(DependencyObject current, List<string> path, HashSet<Color> colors, List<string> found)
    {
        if (current is UIElement { IsVisible: false })
        {
            return;
        }

        var name = (current as FrameworkElement)?.Name;
        path.Add(string.IsNullOrEmpty(name) ? current.GetType().Name : $"{current.GetType().Name}#{name}");

        if (current.GetType().Namespace == "Microsoft.Windows.Themes")
        {
            found.Add($"{Path(path)}: OS の既定の見た目の部品");
        }

        void Check(DependencyProperty property)
        {
            if (BindingOperations.IsDataBound(current, property))
            {
                return;
            }

            switch (current.GetValue(property))
            {
                case SolidColorBrush solid when solid.Color.A != 0 && !colors.Contains(solid.Color):
                    found.Add($"{Path(path)}: {property.Name} = {solid.Color}");
                    break;

                case GradientBrush:
                    found.Add($"{Path(path)}: {property.Name} = グラデーション");
                    break;
            }
        }

        switch (current)
        {
            case TextBlock text:
                if (!string.IsNullOrEmpty(text.Text) || text.Inlines.Count > 0)
                {
                    Check(TextBlock.ForegroundProperty);
                }

                Check(TextBlock.BackgroundProperty);
                break;

            case Border border:
                Check(Border.BackgroundProperty);
                if (border.BorderThickness != default)
                {
                    Check(Border.BorderBrushProperty);
                }

                break;

            case Panel:
                Check(Panel.BackgroundProperty);
                break;

            case Shape shape:
                Check(Shape.FillProperty);
                if (shape.StrokeThickness > 0)
                {
                    Check(Shape.StrokeProperty);
                }

                break;

            case TextBoxBase:
                Check(Control.ForegroundProperty);
                Check(TextBoxBase.CaretBrushProperty);
                Check(TextBoxBase.SelectionBrushProperty);
                break;

            case DataGrid:
                Check(DataGrid.HorizontalGridLinesBrushProperty);
                Check(DataGrid.VerticalGridLinesBrushProperty);
                break;

            case TickBar:
                Check(TickBar.FillProperty);
                break;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(current); i++)
        {
            Walk(VisualTreeHelper.GetChild(current, i), path, colors, found);
        }

        path.RemoveAt(path.Count - 1);
    }


    private static string Path(List<string> path) => string.Join(" > ", path.Skip(Math.Max(0, path.Count - 6)));
}
