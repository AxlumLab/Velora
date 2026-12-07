// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes
{
    public sealed partial class DataGridHeaderBorder : Border
    {
        static DataGridHeaderBorder()
        {
            SnapsToDevicePixelsProperty.OverrideMetadata(typeof(DataGridHeaderBorder), new FrameworkPropertyMetadata(true));
        }

        public static readonly DependencyProperty IsHoveredProperty =
            DependencyProperty.Register(
                nameof(IsHovered),
                typeof(bool),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool IsHovered
        {
            get => (bool)GetValue(IsHoveredProperty);
            set => SetValue(IsHoveredProperty, value);
        }

        public static readonly DependencyProperty IsPressedProperty =
            DependencyProperty.Register(
                nameof(IsPressed),
                typeof(bool),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));

        public bool IsPressed
        {
            get => (bool)GetValue(IsPressedProperty);
            set => SetValue(IsPressedProperty, value);
        }

        public static readonly DependencyProperty IsClickableProperty =
            DependencyProperty.Register(
                nameof(IsClickable),
                typeof(bool),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));

        public bool IsClickable
        {
            get => (bool)GetValue(IsClickableProperty);
            set => SetValue(IsClickableProperty, value);
        }

        public static readonly DependencyProperty SortDirectionProperty =
            DependencyProperty.Register(
                nameof(SortDirection),
                typeof(ListSortDirection?),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public ListSortDirection? SortDirection
        {
            get => (ListSortDirection?)GetValue(SortDirectionProperty);
            set => SetValue(SortDirectionProperty, value);
        }

        public static readonly DependencyProperty IsSelectedProperty =
            DependencyProperty.Register(
                nameof(IsSelected),
                typeof(bool),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public static readonly DependencyProperty OrientationProperty =
            DependencyProperty.Register(
                nameof(Orientation),
                typeof(Orientation),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(Orientation.Vertical, FrameworkPropertyMetadataOptions.AffectsRender));

        public Orientation Orientation
        {
            get => (Orientation)GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        public static readonly DependencyProperty SeparatorBrushProperty =
            DependencyProperty.Register(
                nameof(SeparatorBrush),
                typeof(Brush),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(null));

        public Brush SeparatorBrush
        {
            get => (Brush)GetValue(SeparatorBrushProperty);
            set => SetValue(SeparatorBrushProperty, value);
        }

        public static readonly DependencyProperty SeparatorVisibilityProperty =
            DependencyProperty.Register(
                nameof(SeparatorVisibility),
                typeof(Visibility),
                typeof(DataGridHeaderBorder),
                new FrameworkPropertyMetadata(Visibility.Visible));

        public Visibility SeparatorVisibility
        {
            get => (Visibility)GetValue(SeparatorVisibilityProperty);
            set => SetValue(SeparatorVisibilityProperty, value);
        }

        private bool UsingCustomVisuals => Background != null || BorderBrush != null;

        private Thickness DefaultPadding
        {
            get
            {
                Thickness padding = Padding;
                Thickness? themePadding = ThemeDefaultPadding;
                if (padding == new Thickness())
                {
                    return themePadding ?? new Thickness(3.0);
                }
                return padding;
            }
        }

        protected override Size MeasureOverride(Size constraint)
        {
            if (UsingCustomVisuals)
            {
                return base.MeasureOverride(constraint);
            }

            UIElement child = Child;
            if (child != null)
            {
                Thickness padding = DefaultPadding;
                Size childConstraint = new Size(
                    Max0(constraint.Width - padding.Left - padding.Right),
                    Max0(constraint.Height - padding.Top - padding.Bottom));
                child.Measure(childConstraint);
                Size desired = child.DesiredSize;
                return new Size(desired.Width + padding.Left + padding.Right, desired.Height + padding.Top + padding.Bottom);
            }

            return new Size();
        }

        protected override Size ArrangeOverride(Size arrangeSize)
        {
            if (UsingCustomVisuals)
            {
                return base.ArrangeOverride(arrangeSize);
            }

            UIElement child = Child;
            if (child != null)
            {
                Thickness padding = DefaultPadding;
                Rect childRect = new Rect(
                    padding.Left,
                    padding.Top,
                    Max0(arrangeSize.Width - padding.Left - padding.Right),
                    Max0(arrangeSize.Height - padding.Top - padding.Bottom));
                child.Arrange(childRect);
            }

            return arrangeSize;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (UsingCustomVisuals)
            {
                base.OnRender(dc);
            }
            else
            {
                RenderTheme(dc);
            }
        }

        private static double Max0(double d) => d < 0.0 ? 0.0 : d;

        private static Freezable[] _freezableCache;

        private static void EnsureCache(int size)
        {
            if (_freezableCache == null || _freezableCache.Length < size)
            {
                _freezableCache = new Freezable[size];
            }
        }

        private static void ReleaseCache()
        {
            _freezableCache = null;
        }

        private static Freezable GetCachedFreezable(int index)
        {
            return _freezableCache != null && index >= 0 && index < _freezableCache.Length
                ? _freezableCache[index]
                : null;
        }

        private static void CacheFreezable(Freezable freezable, int index)
        {
            if (_freezableCache != null && index >= 0 && index < _freezableCache.Length)
            {
                _freezableCache[index] = freezable;
            }
        }
    }
}
