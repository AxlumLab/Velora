// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Controls.Primitives;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

public static class ContextMenuService
{
    public static readonly DependencyProperty ContextMenuProperty =
        DependencyProperty.RegisterAttached(
            "ContextMenu", // Name
            typeof(ContextMenu), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.None));

    public static readonly DependencyProperty HorizontalOffsetProperty =
        DependencyProperty.RegisterAttached("HorizontalOffset", // Name
            typeof(double), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(0d)); // Default Value

    public static readonly DependencyProperty VerticalOffsetProperty =
        DependencyProperty.RegisterAttached("VerticalOffset", // Name
            typeof(double), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(0d)); // Default Value

    public static readonly DependencyProperty HasDropShadowProperty =
        DependencyProperty.RegisterAttached("HasDropShadow", // Name
            typeof(bool), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox)); //Default Value

    public static readonly DependencyProperty PlacementTargetProperty =
        DependencyProperty.RegisterAttached("PlacementTarget", // Name
            typeof(UIElement), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata((UIElement)null)); // Default Value

    public static readonly DependencyProperty PlacementRectangleProperty =
        DependencyProperty.RegisterAttached("PlacementRectangle", // Name
            typeof(Rect), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(Rect.Empty)); // Default Value

    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.RegisterAttached("Placement", // Name
            typeof(PlacementMode), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(PlacementMode.MousePoint)); // Default Value

    public static readonly DependencyProperty ShowOnDisabledProperty =
        DependencyProperty.RegisterAttached("ShowOnDisabled", // Name
            typeof(bool), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox)); // Default Value

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached("IsEnabled", // Name
            typeof(bool), // Type
            typeof(ContextMenuService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox)); // Default Value


    public static readonly RoutedEvent ContextMenuOpeningEvent =
        EventManager.RegisterRoutedEvent("ContextMenuOpening",
            RoutingStrategy.Bubble,
            typeof(ContextMenuEventHandler),
            typeof(ContextMenuService));

    public static readonly RoutedEvent ContextMenuClosingEvent =
        EventManager.RegisterRoutedEvent("ContextMenuClosing",
            RoutingStrategy.Bubble,
            typeof(ContextMenuEventHandler),
            typeof(ContextMenuService));

    static ContextMenuService()
    {
        EventManager.RegisterClassHandler(typeof(UIElement), ContextMenuOpeningEvent,
            new ContextMenuEventHandler(OnContextMenuOpening));
        EventManager.RegisterClassHandler(typeof(ContentElement), ContextMenuOpeningEvent,
            new ContextMenuEventHandler(OnContextMenuOpening));
        EventManager.RegisterClassHandler(typeof(UIElement3D), ContextMenuOpeningEvent,
            new ContextMenuEventHandler(OnContextMenuOpening));
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ContextMenu GetContextMenu(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var cm = (ContextMenu)element.GetValue(ContextMenuProperty);

        if (cm != null && element.Dispatcher != cm.Dispatcher)
            throw new ArgumentException(SR.ContextMenuInDifferentDispatcher);

        return cm;
    }

    public static void SetContextMenu(DependencyObject element, ContextMenu value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ContextMenuProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static double GetHorizontalOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(HorizontalOffsetProperty);
    }

    public static void SetHorizontalOffset(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HorizontalOffsetProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static double GetVerticalOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(VerticalOffsetProperty);
    }

    public static void SetVerticalOffset(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(VerticalOffsetProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetHasDropShadow(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(HasDropShadowProperty);
    }

    public static void SetHasDropShadow(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HasDropShadowProperty, BooleanBoxes.Box(value));
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static UIElement GetPlacementTarget(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (UIElement)element.GetValue(PlacementTargetProperty);
    }

    public static void SetPlacementTarget(DependencyObject element, UIElement value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementTargetProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static Rect GetPlacementRectangle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Rect)element.GetValue(PlacementRectangleProperty);
    }

    public static void SetPlacementRectangle(DependencyObject element, Rect value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementRectangleProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static PlacementMode GetPlacement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (PlacementMode)element.GetValue(PlacementProperty);
    }

    public static void SetPlacement(DependencyObject element, PlacementMode value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PlacementProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetShowOnDisabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(ShowOnDisabledProperty);
    }

    public static void SetShowOnDisabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowOnDisabledProperty, BooleanBoxes.Box(value));
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsEnabledProperty);
    }

    public static void SetIsEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsEnabledProperty, BooleanBoxes.Box(value));
    }

    public static void AddContextMenuOpeningHandler(DependencyObject element, ContextMenuEventHandler handler)
    {
        UIElement.AddHandler(element, ContextMenuOpeningEvent, handler);
    }

    public static void RemoveContextMenuOpeningHandler(DependencyObject element, ContextMenuEventHandler handler)
    {
        UIElement.RemoveHandler(element, ContextMenuOpeningEvent, handler);
    }

    public static void AddContextMenuClosingHandler(DependencyObject element, ContextMenuEventHandler handler)
    {
        UIElement.AddHandler(element, ContextMenuClosingEvent, handler);
    }

    public static void RemoveContextMenuClosingHandler(DependencyObject element, ContextMenuEventHandler handler)
    {
        UIElement.RemoveHandler(element, ContextMenuClosingEvent, handler);
    }

    private static void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (e.TargetElement == null)
            if (sender is DependencyObject o)
                if (ContextMenuIsEnabled(o))
                    // Store for later
                    e.TargetElement = o;
    }


    internal static bool ContextMenuIsEnabled(DependencyObject o)
    {
        var contextMenuIsEnabled = false;
        object menu = GetContextMenu(o);
        if (menu != null && GetIsEnabled(o))
            if (PopupControlService.IsElementEnabled(o) || GetShowOnDisabled(o))
                contextMenuIsEnabled = true;

        return contextMenuIsEnabled;
    }
}

public delegate void ContextMenuEventHandler(object sender, ContextMenuEventArgs e);

public sealed class ContextMenuEventArgs : RoutedEventArgs
{
    internal ContextMenuEventArgs(object source, bool opening)
        : this(source, opening, -1.0, -1.0)
    {
    }

    internal ContextMenuEventArgs(object source, bool opening, double left, double top)
    {
        CursorLeft = left;
        CursorTop = top;
        RoutedEvent = opening ? ContextMenuService.ContextMenuOpeningEvent : ContextMenuService.ContextMenuClosingEvent;
        Source = source;
    }

    public double CursorLeft { get; }

    public double CursorTop { get; }

    internal DependencyObject TargetElement { get; set; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (ContextMenuEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}