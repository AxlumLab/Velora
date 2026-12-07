// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes
{
    public sealed class SystemDropShadowChrome : Decorator
    {
        private const double ShadowDepth = 5.0;

        static SystemDropShadowChrome()
        {
        }

        public static readonly DependencyProperty ColorProperty =
            DependencyProperty.Register(
                nameof(Color),
                typeof(Color),
                typeof(SystemDropShadowChrome),
                new FrameworkPropertyMetadata(
                    Color.FromArgb(0x71, 0x00, 0x00, 0x00),
                    FrameworkPropertyMetadataOptions.AffectsRender,
                    OnClearBrushes));

        public Color Color
        {
            get => (Color)GetValue(ColorProperty);
            set => SetValue(ColorProperty, value);
        }

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(SystemDropShadowChrome),
                new FrameworkPropertyMetadata(
                    default(CornerRadius),
                    FrameworkPropertyMetadataOptions.AffectsRender,
                    OnClearBrushes),
                IsCornerRadiusValid);

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        private static bool IsCornerRadiusValid(object value)
        {
            CornerRadius cr = (CornerRadius)value;
            return !(cr.TopLeft < 0.0 || cr.TopRight < 0.0 || cr.BottomLeft < 0.0 || cr.BottomRight < 0.0) &&
                   !double.IsNaN(cr.TopLeft) && !double.IsNaN(cr.TopRight) &&
                   !double.IsNaN(cr.BottomLeft) && !double.IsNaN(cr.BottomRight) &&
                   !double.IsInfinity(cr.TopLeft) && !double.IsInfinity(cr.TopRight) &&
                   !double.IsInfinity(cr.BottomLeft) && !double.IsInfinity(cr.BottomRight);
        }

        private static void OnClearBrushes(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            ((SystemDropShadowChrome)o)._cachedBrush = null;
        }

        private SolidColorBrush _cachedBrush;

        protected override void OnRender(DrawingContext drawingContext)
        {
            Color color = Color;
            if (RenderSize.Width > 0 && RenderSize.Height > 0 && color.A > 0)
            {
                CornerRadius cornerRadius = CornerRadius;
                double radius = Math.Max(cornerRadius.TopLeft, Math.Max(cornerRadius.TopRight, Math.Max(cornerRadius.BottomLeft, cornerRadius.BottomRight)));
                SolidColorBrush brush = _cachedBrush;
                if (brush == null)
                {
                    Color softShadow = Color.FromArgb((byte)(color.A / 2), color.R, color.G, color.B);
                    brush = new SolidColorBrush(softShadow);
                    brush.Freeze();
                    _cachedBrush = brush;
                }

                Rect shadowRect = new Rect(ShadowDepth, ShadowDepth, RenderSize.Width, RenderSize.Height);
                if (radius > 0)
                {
                    drawingContext.DrawRoundedRectangle(brush, null, shadowRect, radius, radius);
                }
                else
                {
                    drawingContext.DrawRectangle(brush, null, shadowRect);
                }
            }
        }
    }
}
