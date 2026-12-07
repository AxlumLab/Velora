// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Collections.Concurrent;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Velora;

internal static class DefaultStyles
{
    private static readonly ConcurrentDictionary<Type, Style> s_styles = new();

    internal static Style? TryFindThemeStyle(Type? systemType)
    {
        if (systemType is null) return null;

        if (s_styles.TryGetValue(systemType, out var cached)) return cached;

        var created = CreateDefaultStyle(systemType);
        if (created is null) return null;

        created.Seal();
        return s_styles.GetOrAdd(systemType, created);
    }

    private static Style? CreateDefaultStyle(Type systemType)
    {
        if (systemType == typeof(Window)) return CreateWindowStyle();

        if (systemType == typeof(Button)) return CreateButtonStyle();

        if (systemType == typeof(CheckBox)) return CreateToggleStyle(typeof(CheckBox));

        if (systemType == typeof(RadioButton)) return CreateToggleStyle(typeof(RadioButton));

        if (systemType == typeof(ScrollViewer)) return CreateScrollViewerStyle();

        if (systemType == typeof(TextBox)) return CreateTextBoxStyle();

        if (systemType == typeof(ContentControl)) return CreateContentControlStyle();

        return null;
    }

    private static Style CreateWindowStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

        var presenter = CreateContentPresenterFactory();
        border.AppendChild(presenter);

        var template = new ControlTemplate(typeof(Window))
        {
            VisualTree = border
        };
        template.Seal();

        var background = CreateFrozenBrush(255, 255, 255);
        var foreground = CreateFrozenBrush(17, 24, 39);

        var style = new Style(typeof(Window));
        style.Setters.Add(new Setter(Control.BackgroundProperty, background));
        style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    private static Style CreateContentControlStyle()
    {
        var presenter = CreateContentPresenterFactory();
        var template = new ControlTemplate(typeof(ContentControl))
        {
            VisualTree = presenter
        };
        template.Seal();

        var style = new Style(typeof(ContentControl));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    private static Style CreateButtonStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border))
        {
            Name = "Chrome"
        };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));

        var presenter = CreateContentPresenterFactory();
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,
            new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,
            new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border.AppendChild(presenter);

        var template = new ControlTemplate(typeof(Button))
        {
            VisualTree = border
        };
        template.Seal();

        var normalBackground = CreateFrozenBrush(229, 231, 235);
        var hoverBackground = CreateFrozenBrush(209, 213, 219);
        var pressedBackground = CreateFrozenBrush(191, 219, 254);
        var disabledBackground = CreateFrozenBrush(243, 244, 246);
        var borderBrush = CreateFrozenBrush(156, 163, 175);
        var foreground = CreateFrozenBrush(17, 24, 39);
        var disabledForeground = CreateFrozenBrush(156, 163, 175);

        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.BackgroundProperty, normalBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, borderBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 6, 12, 6)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));

        var mouseOverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        mouseOverTrigger.Setters.Add(new Setter(Control.BackgroundProperty, hoverBackground));
        style.Triggers.Add(mouseOverTrigger);

        var pressedTrigger = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressedTrigger.Setters.Add(new Setter(Control.BackgroundProperty, pressedBackground));
        style.Triggers.Add(pressedTrigger);

        var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabledTrigger.Setters.Add(new Setter(Control.BackgroundProperty, disabledBackground));
        disabledTrigger.Setters.Add(new Setter(Control.ForegroundProperty, disabledForeground));
        style.Triggers.Add(disabledTrigger);

        return style;
    }

    private static Style CreateToggleStyle(Type targetType)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

        var indicator = new FrameworkElementFactory(typeof(Border))
        {
            Name = "CheckMark"
        };
        indicator.SetValue(FrameworkElement.WidthProperty, 16.0);
        indicator.SetValue(FrameworkElement.HeightProperty, 16.0);
        indicator.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 6, 0));
        indicator.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        indicator.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        indicator.SetValue(Border.BorderBrushProperty, CreateFrozenBrush(107, 114, 128));
        indicator.SetValue(Border.BackgroundProperty, CreateFrozenBrush(255, 255, 255));
        if (targetType == typeof(RadioButton))
            indicator.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        else
            indicator.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));

        var innerGlyph = new FrameworkElementFactory(typeof(Border))
        {
            Name = "CheckMarkGlyph"
        };
        innerGlyph.SetValue(FrameworkElement.WidthProperty, 8.0);
        innerGlyph.SetValue(FrameworkElement.HeightProperty, 8.0);
        innerGlyph.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        innerGlyph.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        innerGlyph.SetValue(Border.BackgroundProperty, CreateFrozenBrush(255, 255, 255));
        innerGlyph.SetValue(Border.CornerRadiusProperty, new CornerRadius(targetType == typeof(RadioButton) ? 4 : 1.5));
        innerGlyph.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        indicator.AppendChild(innerGlyph);

        var presenter = CreateContentPresenterFactory();
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        panel.AppendChild(indicator);
        panel.AppendChild(presenter);
        border.AppendChild(panel);

        var template = new ControlTemplate(targetType)
        {
            VisualTree = border
        };
        var checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, CreateFrozenBrush(37, 99, 235), "CheckMark"));
        checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, CreateFrozenBrush(37, 99, 235), "CheckMark"));
        checkedTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "CheckMarkGlyph"));
        template.Triggers.Add(checkedTrigger);
        template.Seal();

        var transparent = new SolidColorBrush(Colors.Transparent);
        transparent.Freeze();

        var style = new Style(targetType);
        style.Setters.Add(new Setter(Control.BackgroundProperty, transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, CreateFrozenBrush(17, 24, 39)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    private static Style CreateScrollViewerStyle()
    {
        var presenter = new FrameworkElementFactory(typeof(ScrollContentPresenter))
        {
            Name = "PART_ScrollContentPresenter"
        };
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.AppendChild(presenter);

        var template = new ControlTemplate(typeof(ScrollViewer))
        {
            VisualTree = border
        };
        template.Seal();

        var transparent = new SolidColorBrush(Colors.Transparent);
        transparent.Freeze();

        var style = new Style(typeof(ScrollViewer));
        style.Setters.Add(new Setter(Control.BackgroundProperty, transparent));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    private static Style CreateTextBoxStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border))
        {
            Name = "TextBoxBorder"
        };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));

        var host = new FrameworkElementFactory(typeof(ScrollViewer))
        {
            Name = "PART_ContentHost"
        };
        host.SetValue(UIElement.FocusableProperty, false);
        host.SetValue(Control.IsTabStopProperty, false);
        border.AppendChild(host);

        var template = new ControlTemplate(typeof(TextBox))
        {
            VisualTree = border
        };

        var focusTrigger = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focusTrigger.Setters.Add(
            new Setter(Border.BorderBrushProperty, CreateFrozenBrush(37, 99, 235), "TextBoxBorder"));
        template.Triggers.Add(focusTrigger);

        template.Seal();

        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(Control.BackgroundProperty, CreateFrozenBrush(255, 255, 255)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, CreateFrozenBrush(156, 163, 175)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, CreateFrozenBrush(17, 24, 39)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(6, 4, 6, 4)));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    private static FrameworkElementFactory CreateContentPresenterFactory()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.ContentProperty,
            new TemplateBindingExtension(ContentControl.ContentProperty));
        presenter.SetValue(ContentPresenter.ContentTemplateProperty,
            new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        presenter.SetValue(ContentPresenter.ContentTemplateSelectorProperty,
            new TemplateBindingExtension(ContentControl.ContentTemplateSelectorProperty));
        presenter.SetValue(ContentPresenter.ContentStringFormatProperty,
            new TemplateBindingExtension(ContentControl.ContentStringFormatProperty));
        return presenter;
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

#endif