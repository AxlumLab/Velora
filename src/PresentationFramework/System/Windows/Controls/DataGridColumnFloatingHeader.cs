// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

[TemplatePart(Name = "PART_VisualBrushCanvas", Type = typeof(Canvas))]
internal class DataGridColumnFloatingHeader : Control
{
    private const string VisualBrushCanvasTemplateName = "PART_VisualBrushCanvas";


    private Canvas _visualBrushCanvas;

    static DataGridColumnFloatingHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(DataGridColumnFloatingHeader),
            new FrameworkPropertyMetadata(DataGridColumnHeader.ColumnFloatingHeaderStyleKey));

        WidthProperty.OverrideMetadata(
            typeof(DataGridColumnFloatingHeader),
            new FrameworkPropertyMetadata(OnWidthChanged, OnCoerceWidth));

        HeightProperty.OverrideMetadata(
            typeof(DataGridColumnFloatingHeader),
            new FrameworkPropertyMetadata(OnHeightChanged, OnCoerceHeight));
    }

    internal DataGridColumnHeader ReferenceHeader { get; set; }


    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (DataGridColumnFloatingHeader)d;
        var width = (double)e.NewValue;
        if (header._visualBrushCanvas != null && !double.IsNaN(width))
            if (header._visualBrushCanvas.Background is VisualBrush brush)
            {
                var viewBox = brush.Viewbox;
                brush.Viewbox = new Rect(viewBox.X, viewBox.Y, width - header.GetVisualCanvasMarginX(), viewBox.Height);
            }
    }

    private static object OnCoerceWidth(DependencyObject d, object baseValue)
    {
        var width = (double)baseValue;
        var header = (DataGridColumnFloatingHeader)d;
        if (header.ReferenceHeader != null && double.IsNaN(width))
            return header.ReferenceHeader.ActualWidth + header.GetVisualCanvasMarginX();

        return baseValue;
    }

    private static void OnHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (DataGridColumnFloatingHeader)d;
        var height = (double)e.NewValue;
        if (header._visualBrushCanvas != null && !double.IsNaN(height))
            if (header._visualBrushCanvas.Background is VisualBrush brush)
            {
                var viewBox = brush.Viewbox;
                brush.Viewbox = new Rect(viewBox.X, viewBox.Y, viewBox.Width, height - header.GetVisualCanvasMarginY());
            }
    }

    private static object OnCoerceHeight(DependencyObject d, object baseValue)
    {
        var height = (double)baseValue;
        var header = (DataGridColumnFloatingHeader)d;
        if (header.ReferenceHeader != null && double.IsNaN(height))
            return header.ReferenceHeader.ActualHeight + header.GetVisualCanvasMarginY();

        return baseValue;
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _visualBrushCanvas = GetTemplateChild(VisualBrushCanvasTemplateName) as Canvas;
        UpdateVisualBrush();
    }

    private void UpdateVisualBrush()
    {
        if (ReferenceHeader != null && _visualBrushCanvas != null)
        {
            VisualBrush visualBrush = new(ReferenceHeader)
            {
                ViewboxUnits = BrushMappingMode.Absolute
            };

            var width = Width;
            if (double.IsNaN(width))
                width = ReferenceHeader.ActualWidth;
            else
                width -= GetVisualCanvasMarginX();

            var height = Height;
            if (double.IsNaN(height))
                height = ReferenceHeader.ActualHeight;
            else
                height -= GetVisualCanvasMarginY();

            var offset = VisualTreeHelper.GetOffset(ReferenceHeader);
            visualBrush.Viewbox = new Rect(offset.X, offset.Y, width, height);

            _visualBrushCanvas.Background = visualBrush;
        }
    }

    internal void ClearHeader()
    {
        ReferenceHeader = null;
        _visualBrushCanvas?.Background = null;
    }

    private double GetVisualCanvasMarginX()
    {
        double delta = 0;
        if (_visualBrushCanvas != null)
        {
            var margin = _visualBrushCanvas.Margin;
            delta += margin.Left;
            delta += margin.Right;
        }

        return delta;
    }

    private double GetVisualCanvasMarginY()
    {
        double delta = 0;
        if (_visualBrushCanvas != null)
        {
            var margin = _visualBrushCanvas.Margin;
            delta += margin.Top;
            delta += margin.Bottom;
        }

        return delta;
    }
}