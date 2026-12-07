// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes
{
    public sealed class BulletChrome : FrameworkElement
    {
        private const double GlyphSize = 13.0;

        static BulletChrome()
        {
            IsEnabledProperty.OverrideMetadata(
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));
        }

        public static readonly DependencyProperty BackgroundProperty =
            Control.BackgroundProperty.AddOwner(
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush Background
        {
            get => (Brush)GetValue(BackgroundProperty);
            set => SetValue(BackgroundProperty, value);
        }

        public static readonly DependencyProperty BorderBrushProperty =
            Border.BorderBrushProperty.AddOwner(
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush BorderBrush
        {
            get => (Brush)GetValue(BorderBrushProperty);
            set => SetValue(BorderBrushProperty, value);
        }

        public static readonly DependencyProperty BorderThicknessProperty =
            Border.BorderThicknessProperty.AddOwner(
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(new Thickness(1.0), FrameworkPropertyMetadataOptions.AffectsRender));

        public Thickness BorderThickness
        {
            get => (Thickness)GetValue(BorderThicknessProperty);
            set => SetValue(BorderThicknessProperty, value);
        }

        public static readonly DependencyProperty RenderMouseOverProperty =
            DependencyProperty.Register(
                nameof(RenderMouseOver),
                typeof(bool),
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool RenderMouseOver
        {
            get => (bool)GetValue(RenderMouseOverProperty);
            set => SetValue(RenderMouseOverProperty, value);
        }

        public static readonly DependencyProperty RenderPressedProperty =
            DependencyProperty.Register(
                nameof(RenderPressed),
                typeof(bool),
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool RenderPressed
        {
            get => (bool)GetValue(RenderPressedProperty);
            set => SetValue(RenderPressedProperty, value);
        }

        public static readonly DependencyProperty IsCheckedProperty =
            DependencyProperty.Register(
                nameof(IsChecked),
                typeof(bool?),
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool? IsChecked
        {
            get => (bool?)GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        public static readonly DependencyProperty IsRoundProperty =
            DependencyProperty.Register(
                nameof(IsRound),
                typeof(bool),
                typeof(BulletChrome),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool IsRound
        {
            get => (bool)GetValue(IsRoundProperty);
            set => SetValue(IsRoundProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(GlyphSize, GlyphSize);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            Rect bounds = new Rect(0.0, 0.0, GlyphSize, GlyphSize);
            Brush fill = Background ?? Brushes.White;
            Brush stroke = BorderBrush ?? Brushes.Gray;
            Pen pen = new Pen(stroke, Math.Max(1.0, BorderThickness.Left));

            if (IsRound)
            {
                Point center = new Point(GlyphSize * 0.5, GlyphSize * 0.5);
                double radius = (GlyphSize - pen.Thickness) * 0.5;
                drawingContext.DrawEllipse(fill, pen, center, radius, radius);
                if (IsChecked == true)
                {
                    drawingContext.DrawEllipse(Brushes.Black, null, center, 2.5, 2.5);
                }
            }
            else
            {
                drawingContext.DrawRectangle(fill, pen, bounds);
                if (IsChecked == true)
                {
                    Pen checkPen = new Pen(Brushes.Black, 1.5);
                    drawingContext.DrawLine(checkPen, new Point(3.0, 6.5), new Point(5.5, 9.5));
                    drawingContext.DrawLine(checkPen, new Point(5.5, 9.5), new Point(10.0, 3.5));
                }
                else if (IsChecked == null)
                {
                    drawingContext.DrawRectangle(Brushes.Black, null, new Rect(3.5, 3.5, 6.0, 6.0));
                }
            }
        }
    }
}
