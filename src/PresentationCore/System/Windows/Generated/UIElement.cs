// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media.Animation;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Utility;

namespace System.Windows;

public partial class UIElement : IAnimatable
{
    private static readonly Type _typeofThis = typeof(UIElement);

    public static readonly RoutedEvent PreviewMouseDownEvent = Mouse.PreviewMouseDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseDownEvent = Mouse.MouseDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseUpEvent = Mouse.PreviewMouseUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseUpEvent = Mouse.MouseUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseLeftButtonDownEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseLeftButtonDown", RoutingStrategy.Direct,
            typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent MouseLeftButtonDownEvent =
        EventManager.RegisterRoutedEvent("MouseLeftButtonDown", RoutingStrategy.Direct, typeof(MouseButtonEventHandler),
            _typeofThis);

    public static readonly RoutedEvent PreviewMouseLeftButtonUpEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseLeftButtonUp", RoutingStrategy.Direct,
            typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent MouseLeftButtonUpEvent = EventManager.RegisterRoutedEvent("MouseLeftButtonUp",
        RoutingStrategy.Direct, typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent PreviewMouseRightButtonDownEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseRightButtonDown", RoutingStrategy.Direct,
            typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent MouseRightButtonDownEvent =
        EventManager.RegisterRoutedEvent("MouseRightButtonDown", RoutingStrategy.Direct,
            typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent PreviewMouseRightButtonUpEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseRightButtonUp", RoutingStrategy.Direct,
            typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent MouseRightButtonUpEvent = EventManager.RegisterRoutedEvent("MouseRightButtonUp",
        RoutingStrategy.Direct, typeof(MouseButtonEventHandler), _typeofThis);

    public static readonly RoutedEvent PreviewMouseMoveEvent = Mouse.PreviewMouseMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseMoveEvent = Mouse.MouseMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseWheelEvent = Mouse.PreviewMouseWheelEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseWheelEvent = Mouse.MouseWheelEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseEnterEvent = Mouse.MouseEnterEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseLeaveEvent = Mouse.MouseLeaveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent GotMouseCaptureEvent = Mouse.GotMouseCaptureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent LostMouseCaptureEvent = Mouse.LostMouseCaptureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent QueryCursorEvent = Mouse.QueryCursorEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusDownEvent = Stylus.PreviewStylusDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusDownEvent = Stylus.StylusDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusUpEvent = Stylus.PreviewStylusUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusUpEvent = Stylus.StylusUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusMoveEvent = Stylus.PreviewStylusMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusMoveEvent = Stylus.StylusMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusInAirMoveEvent =
        Stylus.PreviewStylusInAirMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusInAirMoveEvent = Stylus.StylusInAirMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusEnterEvent = Stylus.StylusEnterEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusLeaveEvent = Stylus.StylusLeaveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusInRangeEvent =
        Stylus.PreviewStylusInRangeEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusInRangeEvent = Stylus.StylusInRangeEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusOutOfRangeEvent =
        Stylus.PreviewStylusOutOfRangeEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusOutOfRangeEvent = Stylus.StylusOutOfRangeEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusSystemGestureEvent =
        Stylus.PreviewStylusSystemGestureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusSystemGestureEvent = Stylus.StylusSystemGestureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent GotStylusCaptureEvent = Stylus.GotStylusCaptureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent LostStylusCaptureEvent = Stylus.LostStylusCaptureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusButtonDownEvent = Stylus.StylusButtonDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent StylusButtonUpEvent = Stylus.StylusButtonUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusButtonDownEvent =
        Stylus.PreviewStylusButtonDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewStylusButtonUpEvent =
        Stylus.PreviewStylusButtonUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewKeyDownEvent = Keyboard.PreviewKeyDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent KeyDownEvent = Keyboard.KeyDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewKeyUpEvent = Keyboard.PreviewKeyUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent KeyUpEvent = Keyboard.KeyUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewGotKeyboardFocusEvent =
        Keyboard.PreviewGotKeyboardFocusEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent GotKeyboardFocusEvent = Keyboard.GotKeyboardFocusEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewLostKeyboardFocusEvent =
        Keyboard.PreviewLostKeyboardFocusEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent LostKeyboardFocusEvent = Keyboard.LostKeyboardFocusEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewTextInputEvent =
        TextCompositionManager.PreviewTextInputEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent TextInputEvent = TextCompositionManager.TextInputEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewQueryContinueDragEvent =
        DragDrop.PreviewQueryContinueDragEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent QueryContinueDragEvent = DragDrop.QueryContinueDragEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewGiveFeedbackEvent =
        DragDrop.PreviewGiveFeedbackEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent GiveFeedbackEvent = DragDrop.GiveFeedbackEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewDragEnterEvent = DragDrop.PreviewDragEnterEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent DragEnterEvent = DragDrop.DragEnterEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewDragOverEvent = DragDrop.PreviewDragOverEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent DragOverEvent = DragDrop.DragOverEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewDragLeaveEvent = DragDrop.PreviewDragLeaveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent DragLeaveEvent = DragDrop.DragLeaveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewDropEvent = DragDrop.PreviewDropEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent DropEvent = DragDrop.DropEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewTouchDownEvent = Touch.PreviewTouchDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent TouchDownEvent = Touch.TouchDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewTouchMoveEvent = Touch.PreviewTouchMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent TouchMoveEvent = Touch.TouchMoveEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewTouchUpEvent = Touch.PreviewTouchUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent TouchUpEvent = Touch.TouchUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent GotTouchCaptureEvent = Touch.GotTouchCaptureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent LostTouchCaptureEvent = Touch.LostTouchCaptureEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent TouchEnterEvent = Touch.TouchEnterEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent TouchLeaveEvent = Touch.TouchLeaveEvent.AddOwner(_typeofThis);

    internal static readonly DependencyPropertyKey IsMouseDirectlyOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsMouseDirectlyOver",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsMouseDirectlyOver_Changed));

    public static readonly DependencyProperty IsMouseDirectlyOverProperty =
        IsMouseDirectlyOverPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsMouseDirectlyOverChangedKey = new();

    internal static readonly DependencyPropertyKey IsMouseOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsMouseOver",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsMouseOverProperty =
        IsMouseOverPropertyKey.DependencyProperty;

    internal static readonly DependencyPropertyKey IsStylusOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsStylusOver",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsStylusOverProperty =
        IsStylusOverPropertyKey.DependencyProperty;

    internal static readonly DependencyPropertyKey IsKeyboardFocusWithinPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsKeyboardFocusWithin",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsKeyboardFocusWithinProperty =
        IsKeyboardFocusWithinPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsKeyboardFocusWithinChangedKey = new();

    internal static readonly DependencyPropertyKey IsMouseCapturedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsMouseCaptured",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsMouseCaptured_Changed));

    public static readonly DependencyProperty IsMouseCapturedProperty =
        IsMouseCapturedPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsMouseCapturedChangedKey = new();

    internal static readonly DependencyPropertyKey IsMouseCaptureWithinPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsMouseCaptureWithin",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsMouseCaptureWithinProperty =
        IsMouseCaptureWithinPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsMouseCaptureWithinChangedKey = new();

    internal static readonly DependencyPropertyKey IsStylusDirectlyOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsStylusDirectlyOver",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsStylusDirectlyOver_Changed));

    public static readonly DependencyProperty IsStylusDirectlyOverProperty =
        IsStylusDirectlyOverPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsStylusDirectlyOverChangedKey = new();

    internal static readonly DependencyPropertyKey IsStylusCapturedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsStylusCaptured",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsStylusCaptured_Changed));

    public static readonly DependencyProperty IsStylusCapturedProperty =
        IsStylusCapturedPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsStylusCapturedChangedKey = new();

    internal static readonly DependencyPropertyKey IsStylusCaptureWithinPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsStylusCaptureWithin",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsStylusCaptureWithinProperty =
        IsStylusCaptureWithinPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsStylusCaptureWithinChangedKey = new();

    internal static readonly DependencyPropertyKey IsKeyboardFocusedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsKeyboardFocused",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsKeyboardFocused_Changed));

    public static readonly DependencyProperty IsKeyboardFocusedProperty =
        IsKeyboardFocusedPropertyKey.DependencyProperty;

    internal static readonly EventPrivateKey IsKeyboardFocusedChangedKey = new();

    internal static readonly DependencyPropertyKey AreAnyTouchesDirectlyOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "AreAnyTouchesDirectlyOver",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty AreAnyTouchesDirectlyOverProperty =
        AreAnyTouchesDirectlyOverPropertyKey.DependencyProperty;

    internal static readonly DependencyPropertyKey AreAnyTouchesOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "AreAnyTouchesOver",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty AreAnyTouchesOverProperty =
        AreAnyTouchesOverPropertyKey.DependencyProperty;

    internal static readonly DependencyPropertyKey AreAnyTouchesCapturedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "AreAnyTouchesCaptured",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty AreAnyTouchesCapturedProperty =
        AreAnyTouchesCapturedPropertyKey.DependencyProperty;

    internal static readonly DependencyPropertyKey AreAnyTouchesCapturedWithinPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "AreAnyTouchesCapturedWithin",
            typeof(bool),
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

    public static readonly DependencyProperty AreAnyTouchesCapturedWithinProperty =
        AreAnyTouchesCapturedWithinPropertyKey.DependencyProperty;

    private CoreFlags _flags;


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public InputBindingCollection InputBindings
    {
        get
        {
            VerifyAccess();
            var bindings = InputBindingCollectionField.GetValue(this);
            if (bindings == null)
            {
                bindings = new InputBindingCollection(this);
                InputBindingCollectionField.SetValue(this, bindings);
            }

            return bindings;
        }
    }

    // Used by CommandManager to avoid instantiating an empty collection
    internal InputBindingCollection InputBindingsInternal
    {
        get
        {
            VerifyAccess();
            return InputBindingCollectionField.GetValue(this);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public CommandBindingCollection CommandBindings
    {
        get
        {
            VerifyAccess();
            var bindings = CommandBindingCollectionField.GetValue(this);
            if (bindings == null)
            {
                bindings = new CommandBindingCollection();
                CommandBindingCollectionField.SetValue(this, bindings);
            }

            return bindings;
        }
    }

    // Used by CommandManager to avoid instantiating an empty collection
    internal CommandBindingCollection CommandBindingsInternal
    {
        get
        {
            VerifyAccess();
            return CommandBindingCollectionField.GetValue(this);
        }
    }

    internal EventHandlersStore EventHandlersStore
    {
        get
        {
            if (!ReadFlag(CoreFlags.ExistsEventHandlersStore)) return null;
            return EventHandlersStoreField.GetValue(this);
        }
    }


    public void ApplyAnimationClock(
        DependencyProperty dp,
        AnimationClock clock)
    {
        ApplyAnimationClock(dp, clock, HandoffBehavior.SnapshotAndReplace);
    }

    public void ApplyAnimationClock(
        DependencyProperty dp,
        AnimationClock clock,
        HandoffBehavior handoffBehavior)
    {
        ArgumentNullException.ThrowIfNull(dp);

        if (!AnimationStorage.IsPropertyAnimatable(this, dp))
            throw new ArgumentException(SR.Format(SR.Animation_DependencyPropertyIsNotAnimatable, dp.Name, GetType()),
                nameof(dp));

        if (clock != null
            && !AnimationStorage.IsAnimationValid(dp, clock.Timeline))
            throw new ArgumentException(
                SR.Format(SR.Animation_AnimationTimelineTypeMismatch, clock.Timeline.GetType(), dp.Name,
                    dp.PropertyType), nameof(clock));

        if (!HandoffBehaviorEnum.IsDefined(handoffBehavior))
            throw new ArgumentException(SR.Animation_UnrecognizedHandoffBehavior);

        if (IsSealed) throw new InvalidOperationException(SR.Format(SR.IAnimatable_CantAnimateSealedDO, dp, GetType()));

        AnimationStorage.ApplyAnimationClock(this, dp, clock, handoffBehavior);
    }

    public void BeginAnimation(DependencyProperty dp, AnimationTimeline animation)
    {
        BeginAnimation(dp, animation, HandoffBehavior.SnapshotAndReplace);
    }

    public void BeginAnimation(DependencyProperty dp, AnimationTimeline animation, HandoffBehavior handoffBehavior)
    {
        ArgumentNullException.ThrowIfNull(dp);

        if (!AnimationStorage.IsPropertyAnimatable(this, dp))
            throw new ArgumentException(SR.Format(SR.Animation_DependencyPropertyIsNotAnimatable, dp.Name, GetType()),
                nameof(dp));

        if (animation != null
            && !AnimationStorage.IsAnimationValid(dp, animation))
            throw new ArgumentException(
                SR.Format(SR.Animation_AnimationTimelineTypeMismatch, animation.GetType(), dp.Name, dp.PropertyType),
                nameof(animation));

        if (!HandoffBehaviorEnum.IsDefined(handoffBehavior))
            throw new ArgumentException(SR.Animation_UnrecognizedHandoffBehavior);

        if (IsSealed) throw new InvalidOperationException(SR.Format(SR.IAnimatable_CantAnimateSealedDO, dp, GetType()));

        AnimationStorage.BeginAnimation(this, dp, animation, handoffBehavior);
    }

    public bool HasAnimatedProperties
    {
        get
        {
            VerifyAccess();

            return IAnimatable_HasAnimatedProperties;
        }
    }

    public object GetAnimationBaseValue(DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(dp);

        return GetValueEntry(
            LookupEntry(dp.GlobalIndex),
            dp,
            null,
            RequestFlags.AnimationBaseValue).Value;
    }

    public void RaiseEvent(RoutedEventArgs e)
    {
        // VerifyAccess();

        ArgumentNullException.ThrowIfNull(e);
        e.ClearUserInitiated();

        RaiseEventImpl(this, e);
    }

    public void AddHandler(RoutedEvent routedEvent, Delegate handler)
    {
        // HandledEventToo defaults to false
        // Call forwarded
        AddHandler(routedEvent, handler, false);
    }

    public void RemoveHandler(RoutedEvent routedEvent, Delegate handler)
    {
        // VerifyAccess();

        ArgumentNullException.ThrowIfNull(routedEvent);

        ArgumentNullException.ThrowIfNull(handler);

        if (!routedEvent.IsLegalHandler(handler)) throw new ArgumentException(SR.HandlerTypeIllegal);

        var store = EventHandlersStore;
        if (store != null)
        {
            store.RemoveRoutedEventHandler(routedEvent, handler);

            OnRemoveHandler(routedEvent, handler);

            if (store.Count == 0)
            {
                // last event handler was removed -- throw away underlying EventHandlersStore
                EventHandlersStoreField.ClearValue(this);
                WriteFlag(CoreFlags.ExistsEventHandlersStore, false);
            }
        }
    }

    public event MouseButtonEventHandler PreviewMouseLeftButtonDown
    {
        add => AddHandler(PreviewMouseLeftButtonDownEvent, value, false);
        remove => RemoveHandler(PreviewMouseLeftButtonDownEvent, value);
    }

    public event MouseButtonEventHandler MouseLeftButtonDown
    {
        add => AddHandler(MouseLeftButtonDownEvent, value, false);
        remove => RemoveHandler(MouseLeftButtonDownEvent, value);
    }

    public event MouseButtonEventHandler PreviewMouseLeftButtonUp
    {
        add => AddHandler(PreviewMouseLeftButtonUpEvent, value, false);
        remove => RemoveHandler(PreviewMouseLeftButtonUpEvent, value);
    }

    public event MouseButtonEventHandler MouseLeftButtonUp
    {
        add => AddHandler(MouseLeftButtonUpEvent, value, false);
        remove => RemoveHandler(MouseLeftButtonUpEvent, value);
    }

    public event MouseButtonEventHandler PreviewMouseRightButtonDown
    {
        add => AddHandler(PreviewMouseRightButtonDownEvent, value, false);
        remove => RemoveHandler(PreviewMouseRightButtonDownEvent, value);
    }

    public event MouseButtonEventHandler MouseRightButtonDown
    {
        add => AddHandler(MouseRightButtonDownEvent, value, false);
        remove => RemoveHandler(MouseRightButtonDownEvent, value);
    }

    public event MouseButtonEventHandler PreviewMouseRightButtonUp
    {
        add => AddHandler(PreviewMouseRightButtonUpEvent, value, false);
        remove => RemoveHandler(PreviewMouseRightButtonUpEvent, value);
    }

    public event MouseButtonEventHandler MouseRightButtonUp
    {
        add => AddHandler(MouseRightButtonUpEvent, value, false);
        remove => RemoveHandler(MouseRightButtonUpEvent, value);
    }

    public event MouseEventHandler PreviewMouseMove
    {
        add => AddHandler(Mouse.PreviewMouseMoveEvent, value, false);
        remove => RemoveHandler(Mouse.PreviewMouseMoveEvent, value);
    }

    public event MouseEventHandler MouseMove
    {
        add => AddHandler(Mouse.MouseMoveEvent, value, false);
        remove => RemoveHandler(Mouse.MouseMoveEvent, value);
    }

    public event MouseWheelEventHandler PreviewMouseWheel
    {
        add => AddHandler(Mouse.PreviewMouseWheelEvent, value, false);
        remove => RemoveHandler(Mouse.PreviewMouseWheelEvent, value);
    }

    public event MouseWheelEventHandler MouseWheel
    {
        add => AddHandler(Mouse.MouseWheelEvent, value, false);
        remove => RemoveHandler(Mouse.MouseWheelEvent, value);
    }

    public event MouseEventHandler MouseEnter
    {
        add => AddHandler(Mouse.MouseEnterEvent, value, false);
        remove => RemoveHandler(Mouse.MouseEnterEvent, value);
    }

    public event MouseEventHandler MouseLeave
    {
        add => AddHandler(Mouse.MouseLeaveEvent, value, false);
        remove => RemoveHandler(Mouse.MouseLeaveEvent, value);
    }

    public event MouseEventHandler GotMouseCapture
    {
        add => AddHandler(Mouse.GotMouseCaptureEvent, value, false);
        remove => RemoveHandler(Mouse.GotMouseCaptureEvent, value);
    }

    public event MouseEventHandler LostMouseCapture
    {
        add => AddHandler(Mouse.LostMouseCaptureEvent, value, false);
        remove => RemoveHandler(Mouse.LostMouseCaptureEvent, value);
    }

    public event StylusDownEventHandler PreviewStylusDown
    {
        add => AddHandler(Stylus.PreviewStylusDownEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusDownEvent, value);
    }

    public event StylusDownEventHandler StylusDown
    {
        add => AddHandler(Stylus.StylusDownEvent, value, false);
        remove => RemoveHandler(Stylus.StylusDownEvent, value);
    }

    public event StylusEventHandler PreviewStylusUp
    {
        add => AddHandler(Stylus.PreviewStylusUpEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusUpEvent, value);
    }

    public event StylusEventHandler StylusUp
    {
        add => AddHandler(Stylus.StylusUpEvent, value, false);
        remove => RemoveHandler(Stylus.StylusUpEvent, value);
    }

    public event StylusEventHandler PreviewStylusMove
    {
        add => AddHandler(Stylus.PreviewStylusMoveEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusMoveEvent, value);
    }

    public event StylusEventHandler StylusMove
    {
        add => AddHandler(Stylus.StylusMoveEvent, value, false);
        remove => RemoveHandler(Stylus.StylusMoveEvent, value);
    }

    public event StylusEventHandler PreviewStylusInAirMove
    {
        add => AddHandler(Stylus.PreviewStylusInAirMoveEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusInAirMoveEvent, value);
    }

    public event StylusEventHandler StylusInAirMove
    {
        add => AddHandler(Stylus.StylusInAirMoveEvent, value, false);
        remove => RemoveHandler(Stylus.StylusInAirMoveEvent, value);
    }

    public event StylusEventHandler StylusEnter
    {
        add => AddHandler(Stylus.StylusEnterEvent, value, false);
        remove => RemoveHandler(Stylus.StylusEnterEvent, value);
    }

    public event StylusEventHandler StylusLeave
    {
        add => AddHandler(Stylus.StylusLeaveEvent, value, false);
        remove => RemoveHandler(Stylus.StylusLeaveEvent, value);
    }

    public event StylusEventHandler PreviewStylusInRange
    {
        add => AddHandler(Stylus.PreviewStylusInRangeEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusInRangeEvent, value);
    }

    public event StylusEventHandler StylusInRange
    {
        add => AddHandler(Stylus.StylusInRangeEvent, value, false);
        remove => RemoveHandler(Stylus.StylusInRangeEvent, value);
    }

    public event StylusEventHandler PreviewStylusOutOfRange
    {
        add => AddHandler(Stylus.PreviewStylusOutOfRangeEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusOutOfRangeEvent, value);
    }

    public event StylusEventHandler StylusOutOfRange
    {
        add => AddHandler(Stylus.StylusOutOfRangeEvent, value, false);
        remove => RemoveHandler(Stylus.StylusOutOfRangeEvent, value);
    }

    public event StylusSystemGestureEventHandler PreviewStylusSystemGesture
    {
        add => AddHandler(Stylus.PreviewStylusSystemGestureEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusSystemGestureEvent, value);
    }

    public event StylusSystemGestureEventHandler StylusSystemGesture
    {
        add => AddHandler(Stylus.StylusSystemGestureEvent, value, false);
        remove => RemoveHandler(Stylus.StylusSystemGestureEvent, value);
    }

    public event StylusEventHandler GotStylusCapture
    {
        add => AddHandler(Stylus.GotStylusCaptureEvent, value, false);
        remove => RemoveHandler(Stylus.GotStylusCaptureEvent, value);
    }

    public event StylusEventHandler LostStylusCapture
    {
        add => AddHandler(Stylus.LostStylusCaptureEvent, value, false);
        remove => RemoveHandler(Stylus.LostStylusCaptureEvent, value);
    }

    public event StylusButtonEventHandler StylusButtonDown
    {
        add => AddHandler(Stylus.StylusButtonDownEvent, value, false);
        remove => RemoveHandler(Stylus.StylusButtonDownEvent, value);
    }

    public event StylusButtonEventHandler StylusButtonUp
    {
        add => AddHandler(Stylus.StylusButtonUpEvent, value, false);
        remove => RemoveHandler(Stylus.StylusButtonUpEvent, value);
    }

    public event StylusButtonEventHandler PreviewStylusButtonDown
    {
        add => AddHandler(Stylus.PreviewStylusButtonDownEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusButtonDownEvent, value);
    }

    public event StylusButtonEventHandler PreviewStylusButtonUp
    {
        add => AddHandler(Stylus.PreviewStylusButtonUpEvent, value, false);
        remove => RemoveHandler(Stylus.PreviewStylusButtonUpEvent, value);
    }

    public event KeyEventHandler PreviewKeyDown
    {
        add => AddHandler(Keyboard.PreviewKeyDownEvent, value, false);
        remove => RemoveHandler(Keyboard.PreviewKeyDownEvent, value);
    }

    public event KeyEventHandler KeyDown
    {
        add => AddHandler(Keyboard.KeyDownEvent, value, false);
        remove => RemoveHandler(Keyboard.KeyDownEvent, value);
    }

    public event KeyEventHandler PreviewKeyUp
    {
        add => AddHandler(Keyboard.PreviewKeyUpEvent, value, false);
        remove => RemoveHandler(Keyboard.PreviewKeyUpEvent, value);
    }

    public event KeyEventHandler KeyUp
    {
        add => AddHandler(Keyboard.KeyUpEvent, value, false);
        remove => RemoveHandler(Keyboard.KeyUpEvent, value);
    }

    public event KeyboardFocusChangedEventHandler PreviewGotKeyboardFocus
    {
        add => AddHandler(Keyboard.PreviewGotKeyboardFocusEvent, value, false);
        remove => RemoveHandler(Keyboard.PreviewGotKeyboardFocusEvent, value);
    }

    public event KeyboardFocusChangedEventHandler GotKeyboardFocus
    {
        add => AddHandler(Keyboard.GotKeyboardFocusEvent, value, false);
        remove => RemoveHandler(Keyboard.GotKeyboardFocusEvent, value);
    }

    public event KeyboardFocusChangedEventHandler PreviewLostKeyboardFocus
    {
        add => AddHandler(Keyboard.PreviewLostKeyboardFocusEvent, value, false);
        remove => RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent, value);
    }

    public event KeyboardFocusChangedEventHandler LostKeyboardFocus
    {
        add => AddHandler(Keyboard.LostKeyboardFocusEvent, value, false);
        remove => RemoveHandler(Keyboard.LostKeyboardFocusEvent, value);
    }

    public event TextCompositionEventHandler PreviewTextInput
    {
        add => AddHandler(TextCompositionManager.PreviewTextInputEvent, value, false);
        remove => RemoveHandler(TextCompositionManager.PreviewTextInputEvent, value);
    }

    public event TextCompositionEventHandler TextInput
    {
        add => AddHandler(TextCompositionManager.TextInputEvent, value, false);
        remove => RemoveHandler(TextCompositionManager.TextInputEvent, value);
    }


    internal sealed override void EvaluateAnimatedValueCore(
        DependencyProperty dp,
        PropertyMetadata metadata,
        ref EffectiveValueEntry entry)
    {
        if (IAnimatable_HasAnimatedProperties)
        {
            var storage = AnimationStorage.GetStorage(this, dp);

            storage?.EvaluateAnimatedValue(metadata, ref entry);
        }
    }

    // for serializer to serialize only when InputBindings is not empty
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInputBindings()
    {
        var bindingCollection = InputBindingCollectionField.GetValue(this);
        if (bindingCollection != null && bindingCollection.Count > 0) return true;

        return false;
    }

    // for serializer to serialize only when CommandBindings is not empty
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeCommandBindings()
    {
        var bindingCollection = CommandBindingCollectionField.GetValue(this);
        if (bindingCollection != null && bindingCollection.Count > 0) return true;

        return false;
    }


    internal virtual bool BuildRouteCore(EventRoute route, RoutedEventArgs args)
    {
        return false;
    }

    internal void BuildRoute(EventRoute route, RoutedEventArgs args)
    {
        BuildRouteHelper(this, route, args);
    }

    internal void RaiseEvent(RoutedEventArgs args, bool trusted)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (trusted)
        {
            RaiseTrustedEvent(args);
        }
        else
        {
            args.ClearUserInitiated();

            RaiseEventImpl(this, args);
        }
    }

    internal void RaiseTrustedEvent(RoutedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Try/finally to ensure that UserInitiated bit is cleared.
        args.MarkAsUserInitiated();

        try
        {
            RaiseEventImpl(this, args);
        }
        finally
        {
            // Clear the bit - just to guarantee it's not used again
            args.ClearUserInitiated();
        }
    }


    internal virtual object AdjustEventSource(RoutedEventArgs args)
    {
        return null;
    }

    public void AddHandler(
        RoutedEvent routedEvent,
        Delegate handler,
        bool handledEventsToo)
    {
        // VerifyAccess();

        ArgumentNullException.ThrowIfNull(routedEvent);

        ArgumentNullException.ThrowIfNull(handler);

        if (!routedEvent.IsLegalHandler(handler)) throw new ArgumentException(SR.HandlerTypeIllegal);

        EnsureEventHandlersStore();
        EventHandlersStore.AddRoutedEventHandler(routedEvent, handler, handledEventsToo);

        OnAddHandler(routedEvent, handler);
    }

    internal virtual void OnAddHandler(
        RoutedEvent routedEvent,
        Delegate handler)
    {
    }

    internal virtual void OnRemoveHandler(
        RoutedEvent routedEvent,
        Delegate handler)
    {
    }

    private void EventHandlersStoreAdd(EventPrivateKey key, Delegate handler)
    {
        EnsureEventHandlersStore();
        EventHandlersStore.Add(key, handler);
    }

    private void EventHandlersStoreRemove(EventPrivateKey key, Delegate handler)
    {
        var store = EventHandlersStore;
        if (store != null)
        {
            store.Remove(key, handler);
            if (store.Count == 0)
            {
                // last event handler was removed -- throw away underlying EventHandlersStore
                EventHandlersStoreField.ClearValue(this);
                WriteFlag(CoreFlags.ExistsEventHandlersStore, false);
            }
        }
    }

    public void AddToEventRoute(EventRoute route, RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(e);

        // Get class listeners for this UIElement
        var classListeners =
            GlobalEventManager.GetDTypedClassListeners(DependencyObjectType, e.RoutedEvent);

        // Add all class listeners for this UIElement
        while (classListeners != null)
        {
            for (var i = 0; i < classListeners.Handlers.Length; i++)
                route.Add(this, classListeners.Handlers[i].Handler, classListeners.Handlers[i].InvokeHandledEventsToo);

            classListeners = classListeners.Next;
        }

        // Get instance listeners for this UIElement
        FrugalObjectList<RoutedEventHandlerInfo> instanceListeners = null;
        var store = EventHandlersStore;
        if (store != null)
        {
            instanceListeners = store[e.RoutedEvent];

            // Add all instance listeners for this UIElement
            if (instanceListeners != null)
                for (var i = 0; i < instanceListeners.Count; i++)
                    route.Add(this, instanceListeners[i].Handler, instanceListeners[i].InvokeHandledEventsToo);
        }

        // Allow Framework to add event handlers in styles
        AddToEventRouteCore(route, e);
    }

    internal virtual void AddToEventRouteCore(EventRoute route, RoutedEventArgs args)
    {
    }

    internal void EnsureEventHandlersStore()
    {
        if (EventHandlersStore == null)
        {
            EventHandlersStoreField.SetValue(this, new EventHandlersStore());
            WriteFlag(CoreFlags.ExistsEventHandlersStore, true);
        }
    }


    internal virtual bool InvalidateAutomationAncestorsCore(Stack<DependencyObject> branchNodeStack,
        out bool continuePastVisualTree)
    {
        continuePastVisualTree = false;
        return true;
    }

    internal static void RegisterEvents(Type type)
    {
        EventManager.RegisterClassHandler(type, Mouse.PreviewMouseDownEvent,
            new MouseButtonEventHandler(OnPreviewMouseDownThunk), true);
        EventManager.RegisterClassHandler(type, Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseDownThunk),
            true);
        EventManager.RegisterClassHandler(type, Mouse.PreviewMouseUpEvent,
            new MouseButtonEventHandler(OnPreviewMouseUpThunk), true);
        EventManager.RegisterClassHandler(type, Mouse.MouseUpEvent, new MouseButtonEventHandler(OnMouseUpThunk), true);
        EventManager.RegisterClassHandler(type, PreviewMouseLeftButtonDownEvent,
            new MouseButtonEventHandler(OnPreviewMouseLeftButtonDownThunk), false);
        EventManager.RegisterClassHandler(type, MouseLeftButtonDownEvent,
            new MouseButtonEventHandler(OnMouseLeftButtonDownThunk), false);
        EventManager.RegisterClassHandler(type, PreviewMouseLeftButtonUpEvent,
            new MouseButtonEventHandler(OnPreviewMouseLeftButtonUpThunk), false);
        EventManager.RegisterClassHandler(type, MouseLeftButtonUpEvent,
            new MouseButtonEventHandler(OnMouseLeftButtonUpThunk), false);
        EventManager.RegisterClassHandler(type, PreviewMouseRightButtonDownEvent,
            new MouseButtonEventHandler(OnPreviewMouseRightButtonDownThunk), false);
        EventManager.RegisterClassHandler(type, MouseRightButtonDownEvent,
            new MouseButtonEventHandler(OnMouseRightButtonDownThunk), false);
        EventManager.RegisterClassHandler(type, PreviewMouseRightButtonUpEvent,
            new MouseButtonEventHandler(OnPreviewMouseRightButtonUpThunk), false);
        EventManager.RegisterClassHandler(type, MouseRightButtonUpEvent,
            new MouseButtonEventHandler(OnMouseRightButtonUpThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.PreviewMouseMoveEvent,
            new MouseEventHandler(OnPreviewMouseMoveThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.MouseMoveEvent, new MouseEventHandler(OnMouseMoveThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(OnPreviewMouseWheelThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.MouseWheelEvent, new MouseWheelEventHandler(OnMouseWheelThunk),
            false);
        EventManager.RegisterClassHandler(type, Mouse.MouseEnterEvent, new MouseEventHandler(OnMouseEnterThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.MouseLeaveEvent, new MouseEventHandler(OnMouseLeaveThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.GotMouseCaptureEvent,
            new MouseEventHandler(OnGotMouseCaptureThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(OnLostMouseCaptureThunk), false);
        EventManager.RegisterClassHandler(type, Mouse.QueryCursorEvent, new QueryCursorEventHandler(OnQueryCursorThunk),
            false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusDownEvent,
            new StylusDownEventHandler(OnPreviewStylusDownThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusDownEvent, new StylusDownEventHandler(OnStylusDownThunk),
            false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusUpEvent,
            new StylusEventHandler(OnPreviewStylusUpThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusUpEvent, new StylusEventHandler(OnStylusUpThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusMoveEvent,
            new StylusEventHandler(OnPreviewStylusMoveThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusMoveEvent, new StylusEventHandler(OnStylusMoveThunk),
            false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusInAirMoveEvent,
            new StylusEventHandler(OnPreviewStylusInAirMoveThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusInAirMoveEvent,
            new StylusEventHandler(OnStylusInAirMoveThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusEnterEvent, new StylusEventHandler(OnStylusEnterThunk),
            false);
        EventManager.RegisterClassHandler(type, Stylus.StylusLeaveEvent, new StylusEventHandler(OnStylusLeaveThunk),
            false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusInRangeEvent,
            new StylusEventHandler(OnPreviewStylusInRangeThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusInRangeEvent, new StylusEventHandler(OnStylusInRangeThunk),
            false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusOutOfRangeEvent,
            new StylusEventHandler(OnPreviewStylusOutOfRangeThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusOutOfRangeEvent,
            new StylusEventHandler(OnStylusOutOfRangeThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusSystemGestureEvent,
            new StylusSystemGestureEventHandler(OnPreviewStylusSystemGestureThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusSystemGestureEvent,
            new StylusSystemGestureEventHandler(OnStylusSystemGestureThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.GotStylusCaptureEvent,
            new StylusEventHandler(OnGotStylusCaptureThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.LostStylusCaptureEvent,
            new StylusEventHandler(OnLostStylusCaptureThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusButtonDownEvent,
            new StylusButtonEventHandler(OnStylusButtonDownThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.StylusButtonUpEvent,
            new StylusButtonEventHandler(OnStylusButtonUpThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusButtonDownEvent,
            new StylusButtonEventHandler(OnPreviewStylusButtonDownThunk), false);
        EventManager.RegisterClassHandler(type, Stylus.PreviewStylusButtonUpEvent,
            new StylusButtonEventHandler(OnPreviewStylusButtonUpThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.PreviewKeyDownEvent,
            new KeyEventHandler(OnPreviewKeyDownThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.KeyDownEvent, new KeyEventHandler(OnKeyDownThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.PreviewKeyUpEvent, new KeyEventHandler(OnPreviewKeyUpThunk),
            false);
        EventManager.RegisterClassHandler(type, Keyboard.KeyUpEvent, new KeyEventHandler(OnKeyUpThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.PreviewGotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnPreviewGotKeyboardFocusThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnGotKeyboardFocusThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.PreviewLostKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnPreviewLostKeyboardFocusThunk), false);
        EventManager.RegisterClassHandler(type, Keyboard.LostKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnLostKeyboardFocusThunk), false);
        EventManager.RegisterClassHandler(type, TextCompositionManager.PreviewTextInputEvent,
            new TextCompositionEventHandler(OnPreviewTextInputThunk), false);
        EventManager.RegisterClassHandler(type, TextCompositionManager.TextInputEvent,
            new TextCompositionEventHandler(OnTextInputThunk), false);
        EventManager.RegisterClassHandler(type, CommandManager.PreviewExecutedEvent,
            new ExecutedRoutedEventHandler(OnPreviewExecutedThunk), false);
        EventManager.RegisterClassHandler(type, CommandManager.ExecutedEvent,
            new ExecutedRoutedEventHandler(OnExecutedThunk), false);
        EventManager.RegisterClassHandler(type, CommandManager.PreviewCanExecuteEvent,
            new CanExecuteRoutedEventHandler(OnPreviewCanExecuteThunk), false);
        EventManager.RegisterClassHandler(type, CommandManager.CanExecuteEvent,
            new CanExecuteRoutedEventHandler(OnCanExecuteThunk), false);
        EventManager.RegisterClassHandler(type, CommandDevice.CommandDeviceEvent,
            new CommandDeviceEventHandler(OnCommandDeviceThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.PreviewQueryContinueDragEvent,
            new QueryContinueDragEventHandler(OnPreviewQueryContinueDragThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.QueryContinueDragEvent,
            new QueryContinueDragEventHandler(OnQueryContinueDragThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.PreviewGiveFeedbackEvent,
            new GiveFeedbackEventHandler(OnPreviewGiveFeedbackThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.GiveFeedbackEvent,
            new GiveFeedbackEventHandler(OnGiveFeedbackThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.PreviewDragEnterEvent,
            new DragEventHandler(OnPreviewDragEnterThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.DragEnterEvent, new DragEventHandler(OnDragEnterThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.PreviewDragOverEvent,
            new DragEventHandler(OnPreviewDragOverThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.DragOverEvent, new DragEventHandler(OnDragOverThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.PreviewDragLeaveEvent,
            new DragEventHandler(OnPreviewDragLeaveThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.DragLeaveEvent, new DragEventHandler(OnDragLeaveThunk), false);
        EventManager.RegisterClassHandler(type, DragDrop.PreviewDropEvent, new DragEventHandler(OnPreviewDropThunk),
            false);
        EventManager.RegisterClassHandler(type, DragDrop.DropEvent, new DragEventHandler(OnDropThunk), false);
        EventManager.RegisterClassHandler(type, Touch.PreviewTouchDownEvent,
            new EventHandler<TouchEventArgs>(OnPreviewTouchDownThunk), false);
        EventManager.RegisterClassHandler(type, Touch.TouchDownEvent,
            new EventHandler<TouchEventArgs>(OnTouchDownThunk), false);
        EventManager.RegisterClassHandler(type, Touch.PreviewTouchMoveEvent,
            new EventHandler<TouchEventArgs>(OnPreviewTouchMoveThunk), false);
        EventManager.RegisterClassHandler(type, Touch.TouchMoveEvent,
            new EventHandler<TouchEventArgs>(OnTouchMoveThunk), false);
        EventManager.RegisterClassHandler(type, Touch.PreviewTouchUpEvent,
            new EventHandler<TouchEventArgs>(OnPreviewTouchUpThunk), false);
        EventManager.RegisterClassHandler(type, Touch.TouchUpEvent, new EventHandler<TouchEventArgs>(OnTouchUpThunk),
            false);
        EventManager.RegisterClassHandler(type, Touch.GotTouchCaptureEvent,
            new EventHandler<TouchEventArgs>(OnGotTouchCaptureThunk), false);
        EventManager.RegisterClassHandler(type, Touch.LostTouchCaptureEvent,
            new EventHandler<TouchEventArgs>(OnLostTouchCaptureThunk), false);
        EventManager.RegisterClassHandler(type, Touch.TouchEnterEvent,
            new EventHandler<TouchEventArgs>(OnTouchEnterThunk), false);
        EventManager.RegisterClassHandler(type, Touch.TouchLeaveEvent,
            new EventHandler<TouchEventArgs>(OnTouchLeaveThunk), false);
    }


    private static void OnPreviewMouseDownThunk(object sender, MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            if (sender is UIElement uie)
            {
                uie.OnPreviewMouseDown(e);
            }
            else
            {
                if (sender is ContentElement ce)
                    ce.OnPreviewMouseDown(e);
                else
                    ((UIElement3D)sender).OnPreviewMouseDown(e);
            }
        }

        // Always raise this "sub-event", but we pass along the handledness.
        CrackMouseButtonEventAndReRaiseEvent((DependencyObject)sender, e);
    }

    private static void OnMouseDownThunk(object sender, MouseButtonEventArgs e)
    {
        if (!e.Handled) CommandManager.TranslateInput((IInputElement)sender, e);

        if (!e.Handled)
        {
            if (sender is UIElement uie)
            {
                uie.OnMouseDown(e);
            }
            else
            {
                if (sender is ContentElement ce)
                    ce.OnMouseDown(e);
                else
                    ((UIElement3D)sender).OnMouseDown(e);
            }
        }

        // Always raise this "sub-event", but we pass along the handledness.
        CrackMouseButtonEventAndReRaiseEvent((DependencyObject)sender, e);
    }

    private static void OnPreviewMouseUpThunk(object sender, MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            if (sender is UIElement uie)
            {
                uie.OnPreviewMouseUp(e);
            }
            else
            {
                if (sender is ContentElement ce)
                    ce.OnPreviewMouseUp(e);
                else
                    ((UIElement3D)sender).OnPreviewMouseUp(e);
            }
        }

        // Always raise this "sub-event", but we pass along the handledness.
        CrackMouseButtonEventAndReRaiseEvent((DependencyObject)sender, e);
    }

    private static void OnMouseUpThunk(object sender, MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            if (sender is UIElement uie)
            {
                uie.OnMouseUp(e);
            }
            else
            {
                if (sender is ContentElement ce)
                    ce.OnMouseUp(e);
                else
                    ((UIElement3D)sender).OnMouseUp(e);
            }
        }

        // Always raise this "sub-event", but we pass along the handledness.
        CrackMouseButtonEventAndReRaiseEvent((DependencyObject)sender, e);
    }

    private static void OnPreviewMouseLeftButtonDownThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewMouseLeftButtonDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewMouseLeftButtonDown(e);
            else
                ((UIElement3D)sender).OnPreviewMouseLeftButtonDown(e);
        }
    }

    private static void OnMouseLeftButtonDownThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseLeftButtonDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseLeftButtonDown(e);
            else
                ((UIElement3D)sender).OnMouseLeftButtonDown(e);
        }
    }

    private static void OnPreviewMouseLeftButtonUpThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewMouseLeftButtonUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewMouseLeftButtonUp(e);
            else
                ((UIElement3D)sender).OnPreviewMouseLeftButtonUp(e);
        }
    }

    private static void OnMouseLeftButtonUpThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseLeftButtonUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseLeftButtonUp(e);
            else
                ((UIElement3D)sender).OnMouseLeftButtonUp(e);
        }
    }

    private static void OnPreviewMouseRightButtonDownThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewMouseRightButtonDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewMouseRightButtonDown(e);
            else
                ((UIElement3D)sender).OnPreviewMouseRightButtonDown(e);
        }
    }

    private static void OnMouseRightButtonDownThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseRightButtonDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseRightButtonDown(e);
            else
                ((UIElement3D)sender).OnMouseRightButtonDown(e);
        }
    }

    private static void OnPreviewMouseRightButtonUpThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewMouseRightButtonUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewMouseRightButtonUp(e);
            else
                ((UIElement3D)sender).OnPreviewMouseRightButtonUp(e);
        }
    }

    private static void OnMouseRightButtonUpThunk(object sender, MouseButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseRightButtonUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseRightButtonUp(e);
            else
                ((UIElement3D)sender).OnMouseRightButtonUp(e);
        }
    }

    private static void OnPreviewMouseMoveThunk(object sender, MouseEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewMouseMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewMouseMove(e);
            else
                ((UIElement3D)sender).OnPreviewMouseMove(e);
        }
    }

    private static void OnMouseMoveThunk(object sender, MouseEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseMove(e);
            else
                ((UIElement3D)sender).OnMouseMove(e);
        }
    }

    private static void OnPreviewMouseWheelThunk(object sender, MouseWheelEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewMouseWheel(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewMouseWheel(e);
            else
                ((UIElement3D)sender).OnPreviewMouseWheel(e);
        }
    }

    private static void OnMouseWheelThunk(object sender, MouseWheelEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        CommandManager.TranslateInput((IInputElement)sender, e);

        if (!e.Handled)
        {
            if (sender is UIElement uie)
            {
                uie.OnMouseWheel(e);
            }
            else
            {
                if (sender is ContentElement ce)
                    ce.OnMouseWheel(e);
                else
                    ((UIElement3D)sender).OnMouseWheel(e);
            }
        }
    }

    private static void OnMouseEnterThunk(object sender, MouseEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseEnter(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseEnter(e);
            else
                ((UIElement3D)sender).OnMouseEnter(e);
        }
    }

    private static void OnMouseLeaveThunk(object sender, MouseEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnMouseLeave(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnMouseLeave(e);
            else
                ((UIElement3D)sender).OnMouseLeave(e);
        }
    }

    private static void OnGotMouseCaptureThunk(object sender, MouseEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnGotMouseCapture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnGotMouseCapture(e);
            else
                ((UIElement3D)sender).OnGotMouseCapture(e);
        }
    }

    private static void OnLostMouseCaptureThunk(object sender, MouseEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnLostMouseCapture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnLostMouseCapture(e);
            else
                ((UIElement3D)sender).OnLostMouseCapture(e);
        }
    }

    private static void OnQueryCursorThunk(object sender, QueryCursorEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnQueryCursor(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnQueryCursor(e);
            else
                ((UIElement3D)sender).OnQueryCursor(e);
        }
    }

    private static void OnPreviewStylusDownThunk(object sender, StylusDownEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusDown(e);
            else
                ((UIElement3D)sender).OnPreviewStylusDown(e);
        }
    }

    private static void OnStylusDownThunk(object sender, StylusDownEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusDown(e);
            else
                ((UIElement3D)sender).OnStylusDown(e);
        }
    }

    private static void OnPreviewStylusUpThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusUp(e);
            else
                ((UIElement3D)sender).OnPreviewStylusUp(e);
        }
    }

    private static void OnStylusUpThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusUp(e);
            else
                ((UIElement3D)sender).OnStylusUp(e);
        }
    }

    private static void OnPreviewStylusMoveThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusMove(e);
            else
                ((UIElement3D)sender).OnPreviewStylusMove(e);
        }
    }

    private static void OnStylusMoveThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusMove(e);
            else
                ((UIElement3D)sender).OnStylusMove(e);
        }
    }

    private static void OnPreviewStylusInAirMoveThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusInAirMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusInAirMove(e);
            else
                ((UIElement3D)sender).OnPreviewStylusInAirMove(e);
        }
    }

    private static void OnStylusInAirMoveThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusInAirMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusInAirMove(e);
            else
                ((UIElement3D)sender).OnStylusInAirMove(e);
        }
    }

    private static void OnStylusEnterThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusEnter(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusEnter(e);
            else
                ((UIElement3D)sender).OnStylusEnter(e);
        }
    }

    private static void OnStylusLeaveThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusLeave(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusLeave(e);
            else
                ((UIElement3D)sender).OnStylusLeave(e);
        }
    }

    private static void OnPreviewStylusInRangeThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusInRange(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusInRange(e);
            else
                ((UIElement3D)sender).OnPreviewStylusInRange(e);
        }
    }

    private static void OnStylusInRangeThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusInRange(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusInRange(e);
            else
                ((UIElement3D)sender).OnStylusInRange(e);
        }
    }

    private static void OnPreviewStylusOutOfRangeThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusOutOfRange(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusOutOfRange(e);
            else
                ((UIElement3D)sender).OnPreviewStylusOutOfRange(e);
        }
    }

    private static void OnStylusOutOfRangeThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusOutOfRange(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusOutOfRange(e);
            else
                ((UIElement3D)sender).OnStylusOutOfRange(e);
        }
    }

    private static void OnPreviewStylusSystemGestureThunk(object sender, StylusSystemGestureEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusSystemGesture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusSystemGesture(e);
            else
                ((UIElement3D)sender).OnPreviewStylusSystemGesture(e);
        }
    }

    private static void OnStylusSystemGestureThunk(object sender, StylusSystemGestureEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusSystemGesture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusSystemGesture(e);
            else
                ((UIElement3D)sender).OnStylusSystemGesture(e);
        }
    }

    private static void OnGotStylusCaptureThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnGotStylusCapture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnGotStylusCapture(e);
            else
                ((UIElement3D)sender).OnGotStylusCapture(e);
        }
    }

    private static void OnLostStylusCaptureThunk(object sender, StylusEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnLostStylusCapture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnLostStylusCapture(e);
            else
                ((UIElement3D)sender).OnLostStylusCapture(e);
        }
    }

    private static void OnStylusButtonDownThunk(object sender, StylusButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusButtonDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusButtonDown(e);
            else
                ((UIElement3D)sender).OnStylusButtonDown(e);
        }
    }

    private static void OnStylusButtonUpThunk(object sender, StylusButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnStylusButtonUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnStylusButtonUp(e);
            else
                ((UIElement3D)sender).OnStylusButtonUp(e);
        }
    }

    private static void OnPreviewStylusButtonDownThunk(object sender, StylusButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusButtonDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusButtonDown(e);
            else
                ((UIElement3D)sender).OnPreviewStylusButtonDown(e);
        }
    }

    private static void OnPreviewStylusButtonUpThunk(object sender, StylusButtonEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewStylusButtonUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewStylusButtonUp(e);
            else
                ((UIElement3D)sender).OnPreviewStylusButtonUp(e);
        }
    }

    private static void OnPreviewKeyDownThunk(object sender, KeyEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewKeyDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewKeyDown(e);
            else
                ((UIElement3D)sender).OnPreviewKeyDown(e);
        }
    }

    private static void OnKeyDownThunk(object sender, KeyEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        CommandManager.TranslateInput((IInputElement)sender, e);

        if (!e.Handled)
        {
            if (sender is UIElement uie)
            {
                uie.OnKeyDown(e);
            }
            else
            {
                if (sender is ContentElement ce)
                    ce.OnKeyDown(e);
                else
                    ((UIElement3D)sender).OnKeyDown(e);
            }
        }
    }

    private static void OnPreviewKeyUpThunk(object sender, KeyEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewKeyUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewKeyUp(e);
            else
                ((UIElement3D)sender).OnPreviewKeyUp(e);
        }
    }

    private static void OnKeyUpThunk(object sender, KeyEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnKeyUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnKeyUp(e);
            else
                ((UIElement3D)sender).OnKeyUp(e);
        }
    }

    private static void OnPreviewGotKeyboardFocusThunk(object sender, KeyboardFocusChangedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewGotKeyboardFocus(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewGotKeyboardFocus(e);
            else
                ((UIElement3D)sender).OnPreviewGotKeyboardFocus(e);
        }
    }

    private static void OnGotKeyboardFocusThunk(object sender, KeyboardFocusChangedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnGotKeyboardFocus(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnGotKeyboardFocus(e);
            else
                ((UIElement3D)sender).OnGotKeyboardFocus(e);
        }
    }

    private static void OnPreviewLostKeyboardFocusThunk(object sender, KeyboardFocusChangedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewLostKeyboardFocus(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewLostKeyboardFocus(e);
            else
                ((UIElement3D)sender).OnPreviewLostKeyboardFocus(e);
        }
    }

    private static void OnLostKeyboardFocusThunk(object sender, KeyboardFocusChangedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnLostKeyboardFocus(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnLostKeyboardFocus(e);
            else
                ((UIElement3D)sender).OnLostKeyboardFocus(e);
        }
    }

    private static void OnPreviewTextInputThunk(object sender, TextCompositionEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewTextInput(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewTextInput(e);
            else
                ((UIElement3D)sender).OnPreviewTextInput(e);
        }
    }

    private static void OnTextInputThunk(object sender, TextCompositionEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnTextInput(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnTextInput(e);
            else
                ((UIElement3D)sender).OnTextInput(e);
        }
    }

    private static void OnPreviewExecutedThunk(object sender, ExecutedRoutedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        // Command Manager will determine if preview or regular event.
        CommandManager.OnExecuted(sender, e);
    }

    private static void OnExecutedThunk(object sender, ExecutedRoutedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        // Command Manager will determine if preview or regular event.
        CommandManager.OnExecuted(sender, e);
    }

    private static void OnPreviewCanExecuteThunk(object sender, CanExecuteRoutedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        // Command Manager will determine if preview or regular event.
        CommandManager.OnCanExecute(sender, e);
    }

    private static void OnCanExecuteThunk(object sender, CanExecuteRoutedEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        // Command Manager will determine if preview or regular event.
        CommandManager.OnCanExecute(sender, e);
    }

    private static void OnCommandDeviceThunk(object sender, CommandDeviceEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");

        // Command Manager will determine if preview or regular event.
        CommandManager.OnCommandDevice(sender, e);
    }

    private static void OnPreviewQueryContinueDragThunk(object sender, QueryContinueDragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewQueryContinueDrag(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewQueryContinueDrag(e);
            else
                ((UIElement3D)sender).OnPreviewQueryContinueDrag(e);
        }
    }

    private static void OnQueryContinueDragThunk(object sender, QueryContinueDragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnQueryContinueDrag(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnQueryContinueDrag(e);
            else
                ((UIElement3D)sender).OnQueryContinueDrag(e);
        }
    }

    private static void OnPreviewGiveFeedbackThunk(object sender, GiveFeedbackEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewGiveFeedback(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewGiveFeedback(e);
            else
                ((UIElement3D)sender).OnPreviewGiveFeedback(e);
        }
    }

    private static void OnGiveFeedbackThunk(object sender, GiveFeedbackEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnGiveFeedback(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnGiveFeedback(e);
            else
                ((UIElement3D)sender).OnGiveFeedback(e);
        }
    }

    private static void OnPreviewDragEnterThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewDragEnter(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewDragEnter(e);
            else
                ((UIElement3D)sender).OnPreviewDragEnter(e);
        }
    }

    private static void OnDragEnterThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnDragEnter(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnDragEnter(e);
            else
                ((UIElement3D)sender).OnDragEnter(e);
        }
    }

    private static void OnPreviewDragOverThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewDragOver(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewDragOver(e);
            else
                ((UIElement3D)sender).OnPreviewDragOver(e);
        }
    }

    private static void OnDragOverThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnDragOver(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnDragOver(e);
            else
                ((UIElement3D)sender).OnDragOver(e);
        }
    }

    private static void OnPreviewDragLeaveThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewDragLeave(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewDragLeave(e);
            else
                ((UIElement3D)sender).OnPreviewDragLeave(e);
        }
    }

    private static void OnDragLeaveThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnDragLeave(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnDragLeave(e);
            else
                ((UIElement3D)sender).OnDragLeave(e);
        }
    }

    private static void OnPreviewDropThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewDrop(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewDrop(e);
            else
                ((UIElement3D)sender).OnPreviewDrop(e);
        }
    }

    private static void OnDropThunk(object sender, DragEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnDrop(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnDrop(e);
            else
                ((UIElement3D)sender).OnDrop(e);
        }
    }

    private static void OnPreviewTouchDownThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewTouchDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewTouchDown(e);
            else
                ((UIElement3D)sender).OnPreviewTouchDown(e);
        }
    }

    private static void OnTouchDownThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnTouchDown(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnTouchDown(e);
            else
                ((UIElement3D)sender).OnTouchDown(e);
        }
    }

    private static void OnPreviewTouchMoveThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewTouchMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewTouchMove(e);
            else
                ((UIElement3D)sender).OnPreviewTouchMove(e);
        }
    }

    private static void OnTouchMoveThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnTouchMove(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnTouchMove(e);
            else
                ((UIElement3D)sender).OnTouchMove(e);
        }
    }

    private static void OnPreviewTouchUpThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnPreviewTouchUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnPreviewTouchUp(e);
            else
                ((UIElement3D)sender).OnPreviewTouchUp(e);
        }
    }

    private static void OnTouchUpThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnTouchUp(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnTouchUp(e);
            else
                ((UIElement3D)sender).OnTouchUp(e);
        }
    }

    private static void OnGotTouchCaptureThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnGotTouchCapture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnGotTouchCapture(e);
            else
                ((UIElement3D)sender).OnGotTouchCapture(e);
        }
    }

    private static void OnLostTouchCaptureThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnLostTouchCapture(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnLostTouchCapture(e);
            else
                ((UIElement3D)sender).OnLostTouchCapture(e);
        }
    }

    private static void OnTouchEnterThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnTouchEnter(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnTouchEnter(e);
            else
                ((UIElement3D)sender).OnTouchEnter(e);
        }
    }

    private static void OnTouchLeaveThunk(object sender, TouchEventArgs e)
    {
        Invariant.Assert(!e.Handled, "Unexpected: Event has already been handled.");


        if (sender is UIElement uie)
        {
            uie.OnTouchLeave(e);
        }
        else
        {
            if (sender is ContentElement ce)
                ce.OnTouchLeave(e);
            else
                ((UIElement3D)sender).OnTouchLeave(e);
        }
    }

    public event MouseButtonEventHandler PreviewMouseDown
    {
        add => AddHandler(Mouse.PreviewMouseDownEvent, value, false);
        remove => RemoveHandler(Mouse.PreviewMouseDownEvent, value);
    }

    protected virtual void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
    }

    public event MouseButtonEventHandler MouseDown
    {
        add => AddHandler(Mouse.MouseDownEvent, value, false);
        remove => RemoveHandler(Mouse.MouseDownEvent, value);
    }

    protected virtual void OnMouseDown(MouseButtonEventArgs e)
    {
    }

    public event MouseButtonEventHandler PreviewMouseUp
    {
        add => AddHandler(Mouse.PreviewMouseUpEvent, value, false);
        remove => RemoveHandler(Mouse.PreviewMouseUpEvent, value);
    }

    protected virtual void OnPreviewMouseUp(MouseButtonEventArgs e)
    {
    }

    public event MouseButtonEventHandler MouseUp
    {
        add => AddHandler(Mouse.MouseUpEvent, value, false);
        remove => RemoveHandler(Mouse.MouseUpEvent, value);
    }

    protected virtual void OnMouseUp(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewMouseMove(MouseEventArgs e)
    {
    }

    protected virtual void OnMouseMove(MouseEventArgs e)
    {
    }

    protected virtual void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
    }

    protected virtual void OnMouseWheel(MouseWheelEventArgs e)
    {
    }

    protected virtual void OnMouseEnter(MouseEventArgs e)
    {
    }

    protected virtual void OnMouseLeave(MouseEventArgs e)
    {
    }

    protected virtual void OnGotMouseCapture(MouseEventArgs e)
    {
    }

    protected virtual void OnLostMouseCapture(MouseEventArgs e)
    {
    }

    public event QueryCursorEventHandler QueryCursor
    {
        add => AddHandler(Mouse.QueryCursorEvent, value, false);
        remove => RemoveHandler(Mouse.QueryCursorEvent, value);
    }

    protected virtual void OnQueryCursor(QueryCursorEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusDown(StylusDownEventArgs e)
    {
    }

    protected virtual void OnStylusDown(StylusDownEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusUp(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusUp(StylusEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusMove(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusMove(StylusEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusInAirMove(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusInAirMove(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusEnter(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusLeave(StylusEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusInRange(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusInRange(StylusEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusOutOfRange(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusOutOfRange(StylusEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
    }

    protected virtual void OnStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
    }

    protected virtual void OnGotStylusCapture(StylusEventArgs e)
    {
    }

    protected virtual void OnLostStylusCapture(StylusEventArgs e)
    {
    }

    protected virtual void OnStylusButtonDown(StylusButtonEventArgs e)
    {
    }

    protected virtual void OnStylusButtonUp(StylusButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusButtonDown(StylusButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewStylusButtonUp(StylusButtonEventArgs e)
    {
    }

    protected virtual void OnPreviewKeyDown(KeyEventArgs e)
    {
    }

    protected virtual void OnKeyDown(KeyEventArgs e)
    {
    }

    protected virtual void OnPreviewKeyUp(KeyEventArgs e)
    {
    }

    protected virtual void OnKeyUp(KeyEventArgs e)
    {
    }

    protected virtual void OnPreviewGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected virtual void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected virtual void OnPreviewLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected virtual void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected virtual void OnPreviewTextInput(TextCompositionEventArgs e)
    {
    }

    protected virtual void OnTextInput(TextCompositionEventArgs e)
    {
    }

    public event QueryContinueDragEventHandler PreviewQueryContinueDrag
    {
        add => AddHandler(DragDrop.PreviewQueryContinueDragEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewQueryContinueDragEvent, value);
    }

    protected virtual void OnPreviewQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    public event QueryContinueDragEventHandler QueryContinueDrag
    {
        add => AddHandler(DragDrop.QueryContinueDragEvent, value, false);
        remove => RemoveHandler(DragDrop.QueryContinueDragEvent, value);
    }

    protected virtual void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    public event GiveFeedbackEventHandler PreviewGiveFeedback
    {
        add => AddHandler(DragDrop.PreviewGiveFeedbackEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewGiveFeedbackEvent, value);
    }

    protected virtual void OnPreviewGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    public event GiveFeedbackEventHandler GiveFeedback
    {
        add => AddHandler(DragDrop.GiveFeedbackEvent, value, false);
        remove => RemoveHandler(DragDrop.GiveFeedbackEvent, value);
    }

    protected virtual void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    public event DragEventHandler PreviewDragEnter
    {
        add => AddHandler(DragDrop.PreviewDragEnterEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDragEnterEvent, value);
    }

    protected virtual void OnPreviewDragEnter(DragEventArgs e)
    {
    }

    public event DragEventHandler DragEnter
    {
        add => AddHandler(DragDrop.DragEnterEvent, value, false);
        remove => RemoveHandler(DragDrop.DragEnterEvent, value);
    }

    protected virtual void OnDragEnter(DragEventArgs e)
    {
    }

    public event DragEventHandler PreviewDragOver
    {
        add => AddHandler(DragDrop.PreviewDragOverEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDragOverEvent, value);
    }

    protected virtual void OnPreviewDragOver(DragEventArgs e)
    {
    }

    public event DragEventHandler DragOver
    {
        add => AddHandler(DragDrop.DragOverEvent, value, false);
        remove => RemoveHandler(DragDrop.DragOverEvent, value);
    }

    protected virtual void OnDragOver(DragEventArgs e)
    {
    }

    public event DragEventHandler PreviewDragLeave
    {
        add => AddHandler(DragDrop.PreviewDragLeaveEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDragLeaveEvent, value);
    }

    protected virtual void OnPreviewDragLeave(DragEventArgs e)
    {
    }

    public event DragEventHandler DragLeave
    {
        add => AddHandler(DragDrop.DragLeaveEvent, value, false);
        remove => RemoveHandler(DragDrop.DragLeaveEvent, value);
    }

    protected virtual void OnDragLeave(DragEventArgs e)
    {
    }

    public event DragEventHandler PreviewDrop
    {
        add => AddHandler(DragDrop.PreviewDropEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDropEvent, value);
    }

    protected virtual void OnPreviewDrop(DragEventArgs e)
    {
    }

    public event DragEventHandler Drop
    {
        add => AddHandler(DragDrop.DropEvent, value, false);
        remove => RemoveHandler(DragDrop.DropEvent, value);
    }

    protected virtual void OnDrop(DragEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> PreviewTouchDown
    {
        add => AddHandler(Touch.PreviewTouchDownEvent, value, false);
        remove => RemoveHandler(Touch.PreviewTouchDownEvent, value);
    }

    protected virtual void OnPreviewTouchDown(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchDown
    {
        add => AddHandler(Touch.TouchDownEvent, value, false);
        remove => RemoveHandler(Touch.TouchDownEvent, value);
    }

    protected virtual void OnTouchDown(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> PreviewTouchMove
    {
        add => AddHandler(Touch.PreviewTouchMoveEvent, value, false);
        remove => RemoveHandler(Touch.PreviewTouchMoveEvent, value);
    }

    protected virtual void OnPreviewTouchMove(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchMove
    {
        add => AddHandler(Touch.TouchMoveEvent, value, false);
        remove => RemoveHandler(Touch.TouchMoveEvent, value);
    }

    protected virtual void OnTouchMove(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> PreviewTouchUp
    {
        add => AddHandler(Touch.PreviewTouchUpEvent, value, false);
        remove => RemoveHandler(Touch.PreviewTouchUpEvent, value);
    }

    protected virtual void OnPreviewTouchUp(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchUp
    {
        add => AddHandler(Touch.TouchUpEvent, value, false);
        remove => RemoveHandler(Touch.TouchUpEvent, value);
    }

    protected virtual void OnTouchUp(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> GotTouchCapture
    {
        add => AddHandler(Touch.GotTouchCaptureEvent, value, false);
        remove => RemoveHandler(Touch.GotTouchCaptureEvent, value);
    }

    protected virtual void OnGotTouchCapture(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> LostTouchCapture
    {
        add => AddHandler(Touch.LostTouchCaptureEvent, value, false);
        remove => RemoveHandler(Touch.LostTouchCaptureEvent, value);
    }

    protected virtual void OnLostTouchCapture(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchEnter
    {
        add => AddHandler(Touch.TouchEnterEvent, value, false);
        remove => RemoveHandler(Touch.TouchEnterEvent, value);
    }

    protected virtual void OnTouchEnter(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchLeave
    {
        add => AddHandler(Touch.TouchLeaveEvent, value, false);
        remove => RemoveHandler(Touch.TouchLeaveEvent, value);
    }

    protected virtual void OnTouchLeave(TouchEventArgs e)
    {
    }

    private static void IsMouseDirectlyOver_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((UIElement)d).RaiseIsMouseDirectlyOverChanged(e);
    }


    public event DependencyPropertyChangedEventHandler IsMouseDirectlyOverChanged
    {
        add => EventHandlersStoreAdd(IsMouseDirectlyOverChangedKey, value);
        remove => EventHandlersStoreRemove(IsMouseDirectlyOverChangedKey, value);
    }

    protected virtual void OnIsMouseDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsMouseDirectlyOverChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsMouseDirectlyOverChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsMouseDirectlyOverChangedKey, args);
    }


    public event DependencyPropertyChangedEventHandler IsKeyboardFocusWithinChanged
    {
        add => EventHandlersStoreAdd(IsKeyboardFocusWithinChangedKey, value);
        remove => EventHandlersStoreRemove(IsKeyboardFocusWithinChangedKey, value);
    }

    protected virtual void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void RaiseIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsKeyboardFocusWithinChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsKeyboardFocusWithinChangedKey, args);
    }

    private static void IsMouseCaptured_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((UIElement)d).RaiseIsMouseCapturedChanged(e);
    }


    public event DependencyPropertyChangedEventHandler IsMouseCapturedChanged
    {
        add => EventHandlersStoreAdd(IsMouseCapturedChangedKey, value);
        remove => EventHandlersStoreRemove(IsMouseCapturedChangedKey, value);
    }

    protected virtual void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsMouseCapturedChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsMouseCapturedChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsMouseCapturedChangedKey, args);
    }


    public event DependencyPropertyChangedEventHandler IsMouseCaptureWithinChanged
    {
        add => EventHandlersStoreAdd(IsMouseCaptureWithinChangedKey, value);
        remove => EventHandlersStoreRemove(IsMouseCaptureWithinChangedKey, value);
    }

    protected virtual void OnIsMouseCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void RaiseIsMouseCaptureWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsMouseCaptureWithinChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsMouseCaptureWithinChangedKey, args);
    }

    private static void IsStylusDirectlyOver_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((UIElement)d).RaiseIsStylusDirectlyOverChanged(e);
    }


    public event DependencyPropertyChangedEventHandler IsStylusDirectlyOverChanged
    {
        add => EventHandlersStoreAdd(IsStylusDirectlyOverChangedKey, value);
        remove => EventHandlersStoreRemove(IsStylusDirectlyOverChangedKey, value);
    }

    protected virtual void OnIsStylusDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsStylusDirectlyOverChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsStylusDirectlyOverChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsStylusDirectlyOverChangedKey, args);
    }

    private static void IsStylusCaptured_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((UIElement)d).RaiseIsStylusCapturedChanged(e);
    }


    public event DependencyPropertyChangedEventHandler IsStylusCapturedChanged
    {
        add => EventHandlersStoreAdd(IsStylusCapturedChangedKey, value);
        remove => EventHandlersStoreRemove(IsStylusCapturedChangedKey, value);
    }

    protected virtual void OnIsStylusCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsStylusCapturedChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsStylusCapturedChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsStylusCapturedChangedKey, args);
    }


    public event DependencyPropertyChangedEventHandler IsStylusCaptureWithinChanged
    {
        add => EventHandlersStoreAdd(IsStylusCaptureWithinChangedKey, value);
        remove => EventHandlersStoreRemove(IsStylusCaptureWithinChangedKey, value);
    }

    protected virtual void OnIsStylusCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void RaiseIsStylusCaptureWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsStylusCaptureWithinChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsStylusCaptureWithinChangedKey, args);
    }

    private static void IsKeyboardFocused_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((UIElement)d).RaiseIsKeyboardFocusedChanged(e);
    }


    public event DependencyPropertyChangedEventHandler IsKeyboardFocusedChanged
    {
        add => EventHandlersStoreAdd(IsKeyboardFocusedChangedKey, value);
        remove => EventHandlersStoreRemove(IsKeyboardFocusedChangedKey, value);
    }

    protected virtual void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsKeyboardFocusedChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(IsKeyboardFocusedChangedKey, args);
    }

    internal bool ReadFlag(CoreFlags field)
    {
        return (_flags & field) != 0;
    }

    internal void WriteFlag(CoreFlags field, bool value)
    {
        if (value)
            _flags |= field;
        else
            _flags &= ~field;
    }
}