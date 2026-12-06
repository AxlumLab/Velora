// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Controls.Primitives;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

public static class ToolTipService
{
    public static readonly DependencyProperty ToolTipProperty =
        DependencyProperty.RegisterAttached(
            "ToolTip", // Name
            typeof(object), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata((object)null));

    public static readonly DependencyProperty HorizontalOffsetProperty =
        DependencyProperty.RegisterAttached("HorizontalOffset", // Name
            typeof(double), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(0d)); // Default Value

    public static readonly DependencyProperty VerticalOffsetProperty =
        DependencyProperty.RegisterAttached("VerticalOffset", // Name
            typeof(double), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(0d)); // Default Value

    public static readonly DependencyProperty HasDropShadowProperty =
        DependencyProperty.RegisterAttached("HasDropShadow", // Name
            typeof(bool), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox)); // Default Value

    public static readonly DependencyProperty PlacementTargetProperty =
        DependencyProperty.RegisterAttached("PlacementTarget", // Name
            typeof(UIElement), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata((UIElement)null)); // Default Value

    public static readonly DependencyProperty PlacementRectangleProperty =
        DependencyProperty.RegisterAttached("PlacementRectangle", // Name
            typeof(Rect), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(Rect.Empty)); // Default Value

    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.RegisterAttached("Placement", // Name
            typeof(PlacementMode), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(PlacementMode.Mouse)); // Default Value

    public static readonly DependencyProperty ShowOnDisabledProperty =
        DependencyProperty.RegisterAttached("ShowOnDisabled", // Name
            typeof(bool), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox)); // Default Value

    private static readonly DependencyPropertyKey IsOpenPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly("IsOpen", // Name
            typeof(bool), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox)); // Default Value

    public static readonly DependencyProperty IsOpenProperty = IsOpenPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached("IsEnabled", // Name
            typeof(bool), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox)); // Default Value

    public static readonly DependencyProperty ShowDurationProperty =
        DependencyProperty.RegisterAttached("ShowDuration", // Name
            typeof(int), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(int.MaxValue), // Default Value
            PositiveValueValidation); // Value validation

    public static readonly DependencyProperty InitialShowDelayProperty =
        DependencyProperty.RegisterAttached("InitialShowDelay", // Name
            typeof(int), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(1000), // Default Value
            PositiveValueValidation); // Value validation

    public static readonly DependencyProperty BetweenShowDelayProperty =
        DependencyProperty.RegisterAttached("BetweenShowDelay", // Name
            typeof(int), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(100), // Default Value
            PositiveValueValidation); // Value validation

    public static readonly DependencyProperty ShowsToolTipOnKeyboardFocusProperty =
        DependencyProperty.RegisterAttached("ShowsToolTipOnKeyboardFocus", // Name
            typeof(bool?), // Type
            typeof(ToolTipService), // Owner
            new FrameworkPropertyMetadata(null)); // Default Value


    public static readonly RoutedEvent ToolTipOpeningEvent =
        EventManager.RegisterRoutedEvent("ToolTipOpening",
            RoutingStrategy.Direct,
            typeof(ToolTipEventHandler),
            typeof(ToolTipService));

    public static readonly RoutedEvent ToolTipClosingEvent =
        EventManager.RegisterRoutedEvent("ToolTipClosing",
            RoutingStrategy.Direct,
            typeof(ToolTipEventHandler),
            typeof(ToolTipService));


    internal static readonly RoutedEvent FindToolTipEvent =
        EventManager.RegisterRoutedEvent("FindToolTip",
            RoutingStrategy.Bubble,
            typeof(FindToolTipEventHandler),
            typeof(ToolTipService));

    static ToolTipService()
    {
        EventManager.RegisterClassHandler(typeof(UIElement), FindToolTipEvent,
            new FindToolTipEventHandler(OnFindToolTip));
        EventManager.RegisterClassHandler(typeof(ContentElement), FindToolTipEvent,
            new FindToolTipEventHandler(OnFindToolTip));
        EventManager.RegisterClassHandler(typeof(UIElement3D), FindToolTipEvent,
            new FindToolTipEventHandler(OnFindToolTip));
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static object GetToolTip(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(ToolTipProperty);
    }

    public static void SetToolTip(DependencyObject element, object value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipProperty, value);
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
    public static bool GetIsOpen(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsOpenProperty);
    }

    private static void SetIsOpen(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsOpenPropertyKey, BooleanBoxes.Box(value));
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

    private static bool PositiveValueValidation(object o)
    {
        return (int)o >= 0;
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetShowDuration(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(ShowDurationProperty);
    }

    public static void SetShowDuration(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowDurationProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetInitialShowDelay(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(InitialShowDelayProperty);
    }

    public static void SetInitialShowDelay(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(InitialShowDelayProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetBetweenShowDelay(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(BetweenShowDelayProperty);
    }

    public static void SetBetweenShowDelay(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BetweenShowDelayProperty, value);
    }

    // Setting this property breaks accessibility, so don't expose it through the designer.  
    //[AttachedPropertyBrowsableForType(typeof(DependencyObject))]      
    public static bool? GetShowsToolTipOnKeyboardFocus(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool?)element.GetValue(ShowsToolTipOnKeyboardFocusProperty);
    }

    public static void SetShowsToolTipOnKeyboardFocus(DependencyObject element, bool? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowsToolTipOnKeyboardFocusProperty, BooleanBoxes.Box(value));
    }

    public static void AddToolTipOpeningHandler(DependencyObject element, ToolTipEventHandler handler)
    {
        UIElement.AddHandler(element, ToolTipOpeningEvent, handler);
    }

    public static void RemoveToolTipOpeningHandler(DependencyObject element, ToolTipEventHandler handler)
    {
        UIElement.RemoveHandler(element, ToolTipOpeningEvent, handler);
    }


    public static void AddToolTipClosingHandler(DependencyObject element, ToolTipEventHandler handler)
    {
        UIElement.AddHandler(element, ToolTipClosingEvent, handler);
    }

    public static void RemoveToolTipClosingHandler(DependencyObject element, ToolTipEventHandler handler)
    {
        UIElement.RemoveHandler(element, ToolTipClosingEvent, handler);
    }

    private static void OnFindToolTip(object sender, FindToolTipEventArgs e)
    {
        if (e.TargetElement == null)
            if (sender is DependencyObject o)
                if (ToolTipIsEnabled(o, e.TriggerAction))
                {
                    // Store for later
                    e.TargetElement = o;
                    e.Handled = true;
                }
    }

    internal static bool ToolTipIsEnabled(DependencyObject o, TriggerAction triggerAction)
    {
        var tooltipObject = GetToolTip(o);

        if (tooltipObject != null && GetIsEnabled(o))
        {
            // determine whether tooltip-on-keyboard-focus is enabled
            var enableOnKeyboardFocus = true;
            if (triggerAction == TriggerAction.KeyboardFocus)
            {
                // attached property on owner has first priority
                var propertyValue = GetShowsToolTipOnKeyboardFocus(o);

                // if that doesn't say, get the value from the ToolTip itself (if any)
                if (propertyValue == null)
                    if (tooltipObject is ToolTip tooltip)
                        propertyValue = tooltip.ShowsToolTipOnKeyboardFocus;

                // the behavior is enabled, unless explicitly told otherwise
                enableOnKeyboardFocus = propertyValue != false;
            }

            if ((PopupControlService.IsElementEnabled(o) || GetShowOnDisabled(o)) && enableOnKeyboardFocus) return true;
        }

        return false;
    }

    internal static bool IsFromKeyboard(TriggerAction triggerAction)
    {
        return triggerAction is TriggerAction.KeyboardFocus or
            TriggerAction.KeyboardShortcut;
    }


    internal enum TriggerAction
    {
        Mouse,
        KeyboardFocus,
        KeyboardShortcut
    }
}

public delegate void ToolTipEventHandler(object sender, ToolTipEventArgs e);

public sealed class ToolTipEventArgs : RoutedEventArgs
{
    internal ToolTipEventArgs(bool opening)
    {
        if (opening)
            RoutedEvent = ToolTipService.ToolTipOpeningEvent;
        else
            RoutedEvent = ToolTipService.ToolTipClosingEvent;
    }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (ToolTipEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

internal delegate void FindToolTipEventHandler(object sender, FindToolTipEventArgs e);

internal sealed class FindToolTipEventArgs : RoutedEventArgs
{
    internal FindToolTipEventArgs(ToolTipService.TriggerAction triggerAction)
    {
        RoutedEvent = ToolTipService.FindToolTipEvent;
        TriggerAction = triggerAction;
    }

    internal DependencyObject TargetElement { get; set; }

    internal ToolTipService.TriggerAction TriggerAction { get; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (FindToolTipEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}