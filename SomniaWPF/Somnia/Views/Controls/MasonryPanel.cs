// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Windows;
using System.Windows.Controls;

namespace SomniaWPF.Somnia.Views.Controls;

// Google Keep tarzı duyarlı Masonry düzeni: kartları en kısa sütuna yerleştirerek boşlukları yok eder.
// Responsive Google-Keep-style Masonry panel placing each card into the shortest column to eliminate vertical gaps.
public sealed class MasonryPanel : Panel
{
    public static readonly DependencyProperty MinColumnWidthProperty =
        DependencyProperty.Register(
            nameof(MinColumnWidth),
            typeof(double),
            typeof(MasonryPanel),
            new FrameworkPropertyMetadata(235.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty MaxColumnsProperty =
        DependencyProperty.Register(
            nameof(MaxColumns),
            typeof(int),
            typeof(MasonryPanel),
            new FrameworkPropertyMetadata(3, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(
            nameof(Spacing),
            typeof(double),
            typeof(MasonryPanel),
            new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double MinColumnWidth
    {
        get => (double)GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public int MaxColumns
    {
        get => (int)GetValue(MaxColumnsProperty);
        set => SetValue(MaxColumnsProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (InternalChildren.Count == 0)
        {
            return new Size(0, 0);
        }

        double width = double.IsInfinity(availableSize.Width) || availableSize.Width <= 0
            ? Math.Max(MinColumnWidth, 720.0)
            : availableSize.Width;

        (int columns, double columnWidth) = ComputeColumns(width);
        double[] columnHeights = new double[columns];
        double gap = Math.Max(0, Spacing);

        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            child.Measure(new Size(columnWidth, double.PositiveInfinity));
            int targetColumn = FindShortestColumn(columnHeights);
            if (columnHeights[targetColumn] > 0)
            {
                columnHeights[targetColumn] += gap;
            }

            columnHeights[targetColumn] += child.DesiredSize.Height;
        }

        double maxHeight = columnHeights.Length > 0 ? columnHeights.Max() : 0;
        return new Size(width, maxHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (InternalChildren.Count == 0)
        {
            return finalSize;
        }

        double width = Math.Max(finalSize.Width, MinColumnWidth);
        (int columns, double columnWidth) = ComputeColumns(width);
        double[] columnHeights = new double[columns];
        double gap = Math.Max(0, Spacing);

        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            int targetColumn = FindShortestColumn(columnHeights);
            double x = targetColumn * (columnWidth + gap);
            double y = columnHeights[targetColumn] > 0 ? columnHeights[targetColumn] + gap : 0;
            double h = child.DesiredSize.Height;

            child.Arrange(new Rect(x, y, columnWidth, h));
            columnHeights[targetColumn] = y + h;
        }

        double maxHeight = columnHeights.Length > 0 ? columnHeights.Max() : 0;
        return new Size(finalSize.Width, Math.Max(finalSize.Height, maxHeight));
    }

    private (int Columns, double ColumnWidth) ComputeColumns(double availableWidth)
    {
        double gap = Math.Max(0, Spacing);
        double minCol = Math.Max(140.0, MinColumnWidth);
        int maxCols = Math.Max(1, MaxColumns);
        int columns = Math.Clamp((int)Math.Floor((availableWidth + gap) / (minCol + gap)), 1, maxCols);
        double columnWidth = Math.Max(100.0, (availableWidth - gap * (columns - 1)) / columns);
        return (columns, columnWidth);
    }

    private static int FindShortestColumn(double[] heights)
    {
        int shortestIndex = 0;
        double shortestHeight = heights[0];
        for (int i = 1; i < heights.Length; i++)
        {
            if (heights[i] < shortestHeight - 0.5)
            {
                shortestHeight = heights[i];
                shortestIndex = i;
            }
        }

        return shortestIndex;
    }
}
