using Avalonia;
using Avalonia.Controls;

namespace Cursor_Installer_Creator.Views.Controls;

public sealed class AdaptiveGridPanel : Panel
{
    public static readonly StyledProperty<double> MinItemWidthProperty =
        AvaloniaProperty.Register<AdaptiveGridPanel, double>(nameof(MinItemWidth), defaultValue: 270);

    public static readonly StyledProperty<double> ColumnSpacingProperty =
        AvaloniaProperty.Register<AdaptiveGridPanel, double>(nameof(ColumnSpacing), defaultValue: 8);

    public static readonly StyledProperty<double> RowSpacingProperty =
        AvaloniaProperty.Register<AdaptiveGridPanel, double>(nameof(RowSpacing), defaultValue: 8);

    static AdaptiveGridPanel()
    {
        AffectsMeasure<AdaptiveGridPanel>(MinItemWidthProperty, ColumnSpacingProperty, RowSpacingProperty);
    }

    public double MinItemWidth
    {
        get => GetValue(MinItemWidthProperty);
        set => SetValue(MinItemWidthProperty, value);
    }

    public double ColumnSpacing
    {
        get => GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? MinItemWidth : availableSize.Width;
        var columns = GetColumnCount(width);
        var itemConstraint = new Size(GetItemWidth(width, columns), double.PositiveInfinity);
        var children = GetVisibleChildren();

        foreach (var child in children)
            child.Measure(itemConstraint);

        var height = 0d;
        for (var rowStart = 0; rowStart < children.Count; rowStart += columns)
            height += GetRowHeight(children, rowStart, columns) + (rowStart > 0 ? RowSpacing : 0);

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = GetColumnCount(finalSize.Width);
        var itemWidth = GetItemWidth(finalSize.Width, columns);
        var children = GetVisibleChildren();

        var y = 0d;
        for (var rowStart = 0; rowStart < children.Count; rowStart += columns)
        {
            var rowHeight = GetRowHeight(children, rowStart, columns);
            var rowEnd = Math.Min(rowStart + columns, children.Count);
            for (var index = rowStart; index < rowEnd; index++)
            {
                var x = (index - rowStart) * (itemWidth + ColumnSpacing);
                children[index].Arrange(new Rect(x, y, itemWidth, rowHeight));
            }

            y += rowHeight + RowSpacing;
        }

        return finalSize;
    }

    private List<Control> GetVisibleChildren() => [.. Children.Where(child => child.IsVisible)];

    private int GetColumnCount(double width)
        => Math.Max(1, (int)((width + ColumnSpacing) / (MinItemWidth + ColumnSpacing)));

    private double GetItemWidth(double width, int columns)
        => Math.Max(0, (width - ColumnSpacing * (columns - 1)) / columns);

    private static double GetRowHeight(List<Control> children, int rowStart, int columns)
    {
        var rowEnd = Math.Min(rowStart + columns, children.Count);
        var height = 0d;
        for (var index = rowStart; index < rowEnd; index++)
            height = Math.Max(height, children[index].DesiredSize.Height);

        return height;
    }
}
