// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: All the Constants that used to be on AutomationElement

using MS.Internal.Automation;
#if EVENT_TRACING_PROPERTY
using Microsoft.Win32.Diagnostics;
#endif

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal sealed class AutomationElementIdentifiers
#else
public static class AutomationElementIdentifiers
#endif
{
    public static readonly object NotSupported = UiaCoreTypesApi.UiaGetReservedNotSupportedValue();

    public static readonly AutomationProperty IsControlElementProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsControlElement,
            "AutomationElementIdentifiers.IsControlElementProperty");

    public static readonly AutomationProperty ControlTypeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ControlType,
            "AutomationElementIdentifiers.ControlTypeProperty");

    public static readonly AutomationProperty IsContentElementProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsContentElement,
            "AutomationElementIdentifiers.IsContentElementProperty");

    public static readonly AutomationProperty LabeledByProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.LabeledBy,
            "AutomationElementIdentifiers.LabeledByProperty");

    public static readonly AutomationProperty NativeWindowHandleProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.NativeWindowHandle,
            "AutomationElementIdentifiers.NativeWindowHandleProperty");

    public static readonly AutomationProperty AutomationIdProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.AutomationId,
            "AutomationElementIdentifiers.AutomationIdProperty");

    public static readonly AutomationProperty ItemTypeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ItemType,
            "AutomationElementIdentifiers.ItemTypeProperty");

    public static readonly AutomationProperty IsPasswordProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsPassword,
            "AutomationElementIdentifiers.IsPasswordProperty");

    public static readonly AutomationProperty LocalizedControlTypeProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.LocalizedControlType,
            "AutomationElementIdentifiers.LocalizedControlTypeProperty");

    public static readonly AutomationProperty NameProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.Name,
            "AutomationElementIdentifiers.NameProperty");

    public static readonly AutomationProperty AcceleratorKeyProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.AcceleratorKey,
            "AutomationElementIdentifiers.AcceleratorKeyProperty");

    public static readonly AutomationProperty AccessKeyProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.AccessKey,
            "AutomationElementIdentifiers.AccessKeyProperty");

    public static readonly AutomationProperty HasKeyboardFocusProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.HasKeyboardFocus,
            "AutomationElementIdentifiers.HasKeyboardFocusProperty");

    public static readonly AutomationProperty IsKeyboardFocusableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsKeyboardFocusable,
            "AutomationElementIdentifiers.IsKeyboardFocusableProperty");

    public static readonly AutomationProperty IsEnabledProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsEnabled,
            "AutomationElementIdentifiers.IsEnabledProperty");

    public static readonly AutomationProperty BoundingRectangleProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.BoundingRectangle,
            "AutomationElementIdentifiers.BoundingRectangleProperty");

    public static readonly AutomationProperty ProcessIdProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ProcessId,
            "AutomationElementIdentifiers.ProcessIdProperty");

    public static readonly AutomationProperty RuntimeIdProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.RuntimeId,
            "AutomationElementIdentifiers.RuntimeIdProperty");

    public static readonly AutomationProperty ClassNameProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ClassName,
            "AutomationElementIdentifiers.ClassNameProperty");

    public static readonly AutomationProperty HelpTextProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.HelpText,
            "AutomationElementIdentifiers.HelpTextProperty");

    public static readonly AutomationProperty ClickablePointProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ClickablePoint,
            "AutomationElementIdentifiers.ClickablePointProperty");

    public static readonly AutomationProperty CultureProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.Culture,
            "AutomationElementIdentifiers.CultureProperty");

    public static readonly AutomationProperty IsOffscreenProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsOffscreen,
            "AutomationElementIdentifiers.IsOffscreenProperty");

    public static readonly AutomationProperty OrientationProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.Orientation,
            "AutomationElementIdentifiers.OrientationProperty");

    public static readonly AutomationProperty FrameworkIdProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.FrameworkId,
            "AutomationElementIdentifiers.FrameworkIdProperty");

    public static readonly AutomationProperty HeadingLevelProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.HeadingLevel,
            "AutomationElementIdentifiers.HeadingLevelProperty");

    public static readonly AutomationProperty IsDialogProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsDialog,
            "AutomationElementIdentifiers.IsDialogProperty");

    public static readonly AutomationProperty IsRequiredForFormProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsRequiredForForm,
            "AutomationElementIdentifiers.IsRequiredForFormProperty");

    public static readonly AutomationProperty ItemStatusProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ItemStatus,
            "AutomationElementIdentifiers.ItemStatusProperty");

    public static readonly AutomationProperty LiveSettingProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.LiveSetting,
            "AutomationElementIdentifiers.LiveSettingProperty");

    public static readonly AutomationProperty ControllerForProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.ControllerFor,
            "AutomationElementIdentifiers.ControllerForProperty");

    public static readonly AutomationProperty SizeOfSetProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.SizeOfSet,
            "AutomationElementIdentifiers.SizeOfSetProperty");

    public static readonly AutomationProperty PositionInSetProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.PositionInSet,
            "AutomationElementIdentifiers.PositionInSetProperty");

    public static readonly AutomationProperty IsDockPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsDockPatternAvailable,
            "AutomationElementIdentifiers.IsDockPatternAvailableProperty");

    public static readonly AutomationProperty IsExpandCollapsePatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsExpandCollapsePatternAvailable,
            "AutomationElementIdentifiers.IsExpandCollapsePatternAvailableProperty");

    public static readonly AutomationProperty IsGridItemPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsGridItemPatternAvailable,
            "AutomationElementIdentifiers.IsGridItemPatternAvailableProperty");

    public static readonly AutomationProperty IsGridPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsGridPatternAvailable,
            "AutomationElementIdentifiers.IsGridPatternAvailableProperty");

    public static readonly AutomationProperty IsInvokePatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsInvokePatternAvailable,
            "AutomationElementIdentifiers.IsInvokePatternAvailableProperty");

    public static readonly AutomationProperty IsMultipleViewPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsMultipleViewPatternAvailable,
            "AutomationElementIdentifiers.IsMultipleViewPatternAvailableProperty");

    public static readonly AutomationProperty IsRangeValuePatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsRangeValuePatternAvailable,
            "AutomationElementIdentifiers.IsRangeValuePatternAvailableProperty");

    public static readonly AutomationProperty IsSelectionItemPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsSelectionItemPatternAvailable,
            "AutomationElementIdentifiers.IsSelectionItemPatternAvailableProperty");

    public static readonly AutomationProperty IsSelectionPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsSelectionPatternAvailable,
            "AutomationElementIdentifiers.IsSelectionPatternAvailableProperty");

    public static readonly AutomationProperty IsScrollPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsScrollPatternAvailable,
            "AutomationElementIdentifiers.IsScrollPatternAvailableProperty");

    public static readonly AutomationProperty IsScrollItemPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsScrollItemPatternAvailable,
            "AutomationElementIdentifiers.IsScrollItemPatternAvailableProperty");

    public static readonly AutomationProperty IsSynchronizedInputPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsSynchronizedInputPatternAvailable,
            "AutomationElementIdentifiers.IsSynchronizedInputPatternAvailableProperty");

    public static readonly AutomationProperty IsVirtualizedItemPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsVirtualizedItemPatternAvailable,
            "AutomationElementIdentifiers.IsVirtualizedItemPatternAvailableProperty");

    public static readonly AutomationProperty IsItemContainerPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsItemContainerPatternAvailable,
            "AutomationElementIdentifiers.IsItemContainerPatternAvailableProperty");

    public static readonly AutomationProperty IsTablePatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsTablePatternAvailable,
            "AutomationElementIdentifiers.IsTablePatternAvailableProperty");

    public static readonly AutomationProperty IsTableItemPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsTableItemPatternAvailable,
            "AutomationElementIdentifiers.IsTableItemPatternAvailableProperty");

    public static readonly AutomationProperty IsTextPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsTextPatternAvailable,
            "AutomationElementIdentifiers.IsTextPatternAvailableProperty");

    public static readonly AutomationProperty IsTogglePatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsTogglePatternAvailable,
            "AutomationElementIdentifiers.IsTogglePatternAvailableProperty");

    public static readonly AutomationProperty IsTransformPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsTransformPatternAvailable,
            "AutomationElementIdentifiers.IsTransformPatternAvailableProperty");

    public static readonly AutomationProperty IsValuePatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsValuePatternAvailable,
            "AutomationElementIdentifiers.IsValuePatternAvailableProperty");

    public static readonly AutomationProperty IsWindowPatternAvailableProperty =
        AutomationProperty.Register(AutomationIdentifierConstants.Properties.IsWindowPatternAvailable,
            "AutomationElementIdentifiers.IsWindowPatternAvailableProperty");


    public static readonly AutomationEvent ToolTipOpenedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.ToolTipOpened, "AutomationElementIdentifiers.ToolTipOpenedEvent");

    public static readonly AutomationEvent ToolTipClosedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.ToolTipClosed, "AutomationElementIdentifiers.ToolTipClosedEvent");

    public static readonly AutomationEvent StructureChangedEvent = AutomationEvent.Register(
        AutomationIdentifierConstants.Events.StructureChanged, "AutomationElementIdentifiers.StructureChangedEvent");

    public static readonly AutomationEvent MenuOpenedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.MenuOpened,
            "AutomationElementIdentifiers.MenuOpenedEvent");

    public static readonly AutomationEvent AutomationPropertyChangedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.AutomationPropertyChanged,
            "AutomationElementIdentifiers.AutomationPropertyChangedEvent");

    public static readonly AutomationEvent AutomationFocusChangedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.AutomationFocusChanged,
            "AutomationElementIdentifiers.AutomationFocusChangedEvent");

    public static readonly AutomationEvent AsyncContentLoadedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.AsyncContentLoaded,
            "AutomationElementIdentifiers.AsyncContentLoadedEvent");

    public static readonly AutomationEvent MenuClosedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.MenuClosed,
            "AutomationElementIdentifiers.MenuClosedEvent");

    public static readonly AutomationEvent LayoutInvalidatedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.LayoutInvalidated,
            "AutomationElementIdentifiers.LayoutInvalidatedEvent");

    public static readonly AutomationEvent LiveRegionChangedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.LiveRegionChanged,
            "AutomationElementIdentifiers.LiveRegionChangedEvent");

    public static readonly AutomationEvent NotificationEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.Notification,
            "AutomationElementIdentifiers.NotificationEvent");

    public static readonly AutomationEvent ActiveTextPositionChangedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.ActiveTextPositionChanged,
            "AutomationElementIdentifiers.ActiveTextPositionChangedEvent");
}