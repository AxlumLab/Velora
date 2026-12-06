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

public partial class ContentElement : IAnimatable
{
    private static readonly Type _typeofThis = typeof(ContentElement);


    public static readonly RoutedEvent PreviewMouseDownEvent = Mouse.PreviewMouseDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseDownEvent = Mouse.MouseDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseUpEvent = Mouse.PreviewMouseUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseUpEvent = Mouse.MouseUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseLeftButtonDownEvent =
        UIElement.PreviewMouseLeftButtonDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseLeftButtonDownEvent =
        UIElement.MouseLeftButtonDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseLeftButtonUpEvent =
        UIElement.PreviewMouseLeftButtonUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseLeftButtonUpEvent = UIElement.MouseLeftButtonUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseRightButtonDownEvent =
        UIElement.PreviewMouseRightButtonDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent MouseRightButtonDownEvent =
        UIElement.MouseRightButtonDownEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent PreviewMouseRightButtonUpEvent =
        UIElement.PreviewMouseRightButtonUpEvent.AddOwner(_typeofThis);

    public static readonly RoutedEvent
        MouseRightButtonUpEvent = UIElement.MouseRightButtonUpEvent.AddOwner(_typeofThis);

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

    public static readonly DependencyProperty IsMouseDirectlyOverProperty =
        UIElement.IsMouseDirectlyOverProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsMouseOverProperty = UIElement.IsMouseOverProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsStylusOverProperty =
        UIElement.IsStylusOverProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsKeyboardFocusWithinProperty =
        UIElement.IsKeyboardFocusWithinProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsMouseCapturedProperty =
        UIElement.IsMouseCapturedProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsMouseCaptureWithinProperty =
        UIElement.IsMouseCaptureWithinProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsStylusDirectlyOverProperty =
        UIElement.IsStylusDirectlyOverProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsStylusCapturedProperty =
        UIElement.IsStylusCapturedProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsStylusCaptureWithinProperty =
        UIElement.IsStylusCaptureWithinProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty IsKeyboardFocusedProperty =
        UIElement.IsKeyboardFocusedProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty AreAnyTouchesDirectlyOverProperty =
        UIElement.AreAnyTouchesDirectlyOverProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty AreAnyTouchesOverProperty =
        UIElement.AreAnyTouchesOverProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty AreAnyTouchesCapturedProperty =
        UIElement.AreAnyTouchesCapturedProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty AreAnyTouchesCapturedWithinProperty =
        UIElement.AreAnyTouchesCapturedWithinProperty.AddOwner(_typeofThis);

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

        UIElement.RaiseEventImpl(this, e);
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
        add => AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, value, false);
        remove => RemoveHandler(UIElement.PreviewMouseLeftButtonDownEvent, value);
    }

    public event MouseButtonEventHandler MouseLeftButtonDown
    {
        add => AddHandler(UIElement.MouseLeftButtonDownEvent, value, false);
        remove => RemoveHandler(UIElement.MouseLeftButtonDownEvent, value);
    }

    public event MouseButtonEventHandler PreviewMouseLeftButtonUp
    {
        add => AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, value, false);
        remove => RemoveHandler(UIElement.PreviewMouseLeftButtonUpEvent, value);
    }

    public event MouseButtonEventHandler MouseLeftButtonUp
    {
        add => AddHandler(UIElement.MouseLeftButtonUpEvent, value, false);
        remove => RemoveHandler(UIElement.MouseLeftButtonUpEvent, value);
    }

    public event MouseButtonEventHandler PreviewMouseRightButtonDown
    {
        add => AddHandler(UIElement.PreviewMouseRightButtonDownEvent, value, false);
        remove => RemoveHandler(UIElement.PreviewMouseRightButtonDownEvent, value);
    }

    public event MouseButtonEventHandler MouseRightButtonDown
    {
        add => AddHandler(UIElement.MouseRightButtonDownEvent, value, false);
        remove => RemoveHandler(UIElement.MouseRightButtonDownEvent, value);
    }

    public event MouseButtonEventHandler PreviewMouseRightButtonUp
    {
        add => AddHandler(UIElement.PreviewMouseRightButtonUpEvent, value, false);
        remove => RemoveHandler(UIElement.PreviewMouseRightButtonUpEvent, value);
    }

    public event MouseButtonEventHandler MouseRightButtonUp
    {
        add => AddHandler(UIElement.MouseRightButtonUpEvent, value, false);
        remove => RemoveHandler(UIElement.MouseRightButtonUpEvent, value);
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
        UIElement.BuildRouteHelper(this, route, args);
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

            UIElement.RaiseEventImpl(this, args);
        }
    }

    internal void RaiseTrustedEvent(RoutedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Try/finally to ensure that UserInitiated bit is cleared.
        args.MarkAsUserInitiated();

        try
        {
            UIElement.RaiseEventImpl(this, args);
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

        // Get class listeners for this ContentElement
        var classListeners =
            GlobalEventManager.GetDTypedClassListeners(DependencyObjectType, e.RoutedEvent);

        // Add all class listeners for this ContentElement
        while (classListeners != null)
        {
            for (var i = 0; i < classListeners.Handlers.Length; i++)
                route.Add(this, classListeners.Handlers[i].Handler, classListeners.Handlers[i].InvokeHandledEventsToo);

            classListeners = classListeners.Next;
        }

        // Get instance listeners for this ContentElement
        FrugalObjectList<RoutedEventHandlerInfo> instanceListeners = null;
        var store = EventHandlersStore;
        if (store != null)
        {
            instanceListeners = store[e.RoutedEvent];

            // Add all instance listeners for this ContentElement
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


    private static void RegisterProperties()
    {
        UIElement.IsMouseDirectlyOverPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsMouseDirectlyOver_Changed));

        UIElement.IsMouseOverPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.IsStylusOverPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.IsKeyboardFocusWithinPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.IsMouseCapturedPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsMouseCaptured_Changed));

        UIElement.IsMouseCaptureWithinPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.IsStylusDirectlyOverPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsStylusDirectlyOver_Changed));

        UIElement.IsStylusCapturedPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsStylusCaptured_Changed));

        UIElement.IsStylusCaptureWithinPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.IsKeyboardFocusedPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsKeyboardFocused_Changed));

        UIElement.AreAnyTouchesDirectlyOverPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.AreAnyTouchesOverPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.AreAnyTouchesCapturedPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));

        UIElement.AreAnyTouchesCapturedWithinPropertyKey.OverrideMetadata(
            _typeofThis,
            new PropertyMetadata(
                BooleanBoxes.FalseBox));
    }

    public event MouseButtonEventHandler PreviewMouseDown
    {
        add => AddHandler(Mouse.PreviewMouseDownEvent, value, false);
        remove => RemoveHandler(Mouse.PreviewMouseDownEvent, value);
    }

    protected internal virtual void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
    }

    public event MouseButtonEventHandler MouseDown
    {
        add => AddHandler(Mouse.MouseDownEvent, value, false);
        remove => RemoveHandler(Mouse.MouseDownEvent, value);
    }

    protected internal virtual void OnMouseDown(MouseButtonEventArgs e)
    {
    }

    public event MouseButtonEventHandler PreviewMouseUp
    {
        add => AddHandler(Mouse.PreviewMouseUpEvent, value, false);
        remove => RemoveHandler(Mouse.PreviewMouseUpEvent, value);
    }

    protected internal virtual void OnPreviewMouseUp(MouseButtonEventArgs e)
    {
    }

    public event MouseButtonEventHandler MouseUp
    {
        add => AddHandler(Mouse.MouseUpEvent, value, false);
        remove => RemoveHandler(Mouse.MouseUpEvent, value);
    }

    protected internal virtual void OnMouseUp(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewMouseMove(MouseEventArgs e)
    {
    }

    protected internal virtual void OnMouseMove(MouseEventArgs e)
    {
    }

    protected internal virtual void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
    }

    protected internal virtual void OnMouseWheel(MouseWheelEventArgs e)
    {
    }

    protected internal virtual void OnMouseEnter(MouseEventArgs e)
    {
    }

    protected internal virtual void OnMouseLeave(MouseEventArgs e)
    {
    }

    protected internal virtual void OnGotMouseCapture(MouseEventArgs e)
    {
    }

    protected internal virtual void OnLostMouseCapture(MouseEventArgs e)
    {
    }

    public event QueryCursorEventHandler QueryCursor
    {
        add => AddHandler(Mouse.QueryCursorEvent, value, false);
        remove => RemoveHandler(Mouse.QueryCursorEvent, value);
    }

    protected internal virtual void OnQueryCursor(QueryCursorEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusDown(StylusDownEventArgs e)
    {
    }

    protected internal virtual void OnStylusDown(StylusDownEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusUp(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusUp(StylusEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusMove(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusMove(StylusEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusInAirMove(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusInAirMove(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusEnter(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusLeave(StylusEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusInRange(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusInRange(StylusEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusOutOfRange(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusOutOfRange(StylusEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
    }

    protected internal virtual void OnStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
    }

    protected internal virtual void OnGotStylusCapture(StylusEventArgs e)
    {
    }

    protected internal virtual void OnLostStylusCapture(StylusEventArgs e)
    {
    }

    protected internal virtual void OnStylusButtonDown(StylusButtonEventArgs e)
    {
    }

    protected internal virtual void OnStylusButtonUp(StylusButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusButtonDown(StylusButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewStylusButtonUp(StylusButtonEventArgs e)
    {
    }

    protected internal virtual void OnPreviewKeyDown(KeyEventArgs e)
    {
    }

    protected internal virtual void OnKeyDown(KeyEventArgs e)
    {
    }

    protected internal virtual void OnPreviewKeyUp(KeyEventArgs e)
    {
    }

    protected internal virtual void OnKeyUp(KeyEventArgs e)
    {
    }

    protected internal virtual void OnPreviewGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected internal virtual void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected internal virtual void OnPreviewLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected internal virtual void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    protected internal virtual void OnPreviewTextInput(TextCompositionEventArgs e)
    {
    }

    protected internal virtual void OnTextInput(TextCompositionEventArgs e)
    {
    }

    public event QueryContinueDragEventHandler PreviewQueryContinueDrag
    {
        add => AddHandler(DragDrop.PreviewQueryContinueDragEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewQueryContinueDragEvent, value);
    }

    protected internal virtual void OnPreviewQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    public event QueryContinueDragEventHandler QueryContinueDrag
    {
        add => AddHandler(DragDrop.QueryContinueDragEvent, value, false);
        remove => RemoveHandler(DragDrop.QueryContinueDragEvent, value);
    }

    protected internal virtual void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    public event GiveFeedbackEventHandler PreviewGiveFeedback
    {
        add => AddHandler(DragDrop.PreviewGiveFeedbackEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewGiveFeedbackEvent, value);
    }

    protected internal virtual void OnPreviewGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    public event GiveFeedbackEventHandler GiveFeedback
    {
        add => AddHandler(DragDrop.GiveFeedbackEvent, value, false);
        remove => RemoveHandler(DragDrop.GiveFeedbackEvent, value);
    }

    protected internal virtual void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    public event DragEventHandler PreviewDragEnter
    {
        add => AddHandler(DragDrop.PreviewDragEnterEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDragEnterEvent, value);
    }

    protected internal virtual void OnPreviewDragEnter(DragEventArgs e)
    {
    }

    public event DragEventHandler DragEnter
    {
        add => AddHandler(DragDrop.DragEnterEvent, value, false);
        remove => RemoveHandler(DragDrop.DragEnterEvent, value);
    }

    protected internal virtual void OnDragEnter(DragEventArgs e)
    {
    }

    public event DragEventHandler PreviewDragOver
    {
        add => AddHandler(DragDrop.PreviewDragOverEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDragOverEvent, value);
    }

    protected internal virtual void OnPreviewDragOver(DragEventArgs e)
    {
    }

    public event DragEventHandler DragOver
    {
        add => AddHandler(DragDrop.DragOverEvent, value, false);
        remove => RemoveHandler(DragDrop.DragOverEvent, value);
    }

    protected internal virtual void OnDragOver(DragEventArgs e)
    {
    }

    public event DragEventHandler PreviewDragLeave
    {
        add => AddHandler(DragDrop.PreviewDragLeaveEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDragLeaveEvent, value);
    }

    protected internal virtual void OnPreviewDragLeave(DragEventArgs e)
    {
    }

    public event DragEventHandler DragLeave
    {
        add => AddHandler(DragDrop.DragLeaveEvent, value, false);
        remove => RemoveHandler(DragDrop.DragLeaveEvent, value);
    }

    protected internal virtual void OnDragLeave(DragEventArgs e)
    {
    }

    public event DragEventHandler PreviewDrop
    {
        add => AddHandler(DragDrop.PreviewDropEvent, value, false);
        remove => RemoveHandler(DragDrop.PreviewDropEvent, value);
    }

    protected internal virtual void OnPreviewDrop(DragEventArgs e)
    {
    }

    public event DragEventHandler Drop
    {
        add => AddHandler(DragDrop.DropEvent, value, false);
        remove => RemoveHandler(DragDrop.DropEvent, value);
    }

    protected internal virtual void OnDrop(DragEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> PreviewTouchDown
    {
        add => AddHandler(Touch.PreviewTouchDownEvent, value, false);
        remove => RemoveHandler(Touch.PreviewTouchDownEvent, value);
    }

    protected internal virtual void OnPreviewTouchDown(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchDown
    {
        add => AddHandler(Touch.TouchDownEvent, value, false);
        remove => RemoveHandler(Touch.TouchDownEvent, value);
    }

    protected internal virtual void OnTouchDown(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> PreviewTouchMove
    {
        add => AddHandler(Touch.PreviewTouchMoveEvent, value, false);
        remove => RemoveHandler(Touch.PreviewTouchMoveEvent, value);
    }

    protected internal virtual void OnPreviewTouchMove(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchMove
    {
        add => AddHandler(Touch.TouchMoveEvent, value, false);
        remove => RemoveHandler(Touch.TouchMoveEvent, value);
    }

    protected internal virtual void OnTouchMove(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> PreviewTouchUp
    {
        add => AddHandler(Touch.PreviewTouchUpEvent, value, false);
        remove => RemoveHandler(Touch.PreviewTouchUpEvent, value);
    }

    protected internal virtual void OnPreviewTouchUp(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchUp
    {
        add => AddHandler(Touch.TouchUpEvent, value, false);
        remove => RemoveHandler(Touch.TouchUpEvent, value);
    }

    protected internal virtual void OnTouchUp(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> GotTouchCapture
    {
        add => AddHandler(Touch.GotTouchCaptureEvent, value, false);
        remove => RemoveHandler(Touch.GotTouchCaptureEvent, value);
    }

    protected internal virtual void OnGotTouchCapture(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> LostTouchCapture
    {
        add => AddHandler(Touch.LostTouchCaptureEvent, value, false);
        remove => RemoveHandler(Touch.LostTouchCaptureEvent, value);
    }

    protected internal virtual void OnLostTouchCapture(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchEnter
    {
        add => AddHandler(Touch.TouchEnterEvent, value, false);
        remove => RemoveHandler(Touch.TouchEnterEvent, value);
    }

    protected internal virtual void OnTouchEnter(TouchEventArgs e)
    {
    }

    [CustomCategory(nameof(SR.Touch_Category))]
    public event EventHandler<TouchEventArgs> TouchLeave
    {
        add => AddHandler(Touch.TouchLeaveEvent, value, false);
        remove => RemoveHandler(Touch.TouchLeaveEvent, value);
    }

    protected internal virtual void OnTouchLeave(TouchEventArgs e)
    {
    }

    private static void IsMouseDirectlyOver_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ContentElement)d).RaiseIsMouseDirectlyOverChanged(e);
    }

    public event DependencyPropertyChangedEventHandler IsMouseDirectlyOverChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsMouseDirectlyOverChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsMouseDirectlyOverChangedKey, value);
    }

    protected virtual void OnIsMouseDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsMouseDirectlyOverChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsMouseDirectlyOverChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsMouseDirectlyOverChangedKey, args);
    }

    public event DependencyPropertyChangedEventHandler IsKeyboardFocusWithinChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsKeyboardFocusWithinChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsKeyboardFocusWithinChangedKey, value);
    }

    protected virtual void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void RaiseIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsKeyboardFocusWithinChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsKeyboardFocusWithinChangedKey, args);
    }

    private static void IsMouseCaptured_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ContentElement)d).RaiseIsMouseCapturedChanged(e);
    }

    public event DependencyPropertyChangedEventHandler IsMouseCapturedChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsMouseCapturedChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsMouseCapturedChangedKey, value);
    }

    protected virtual void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsMouseCapturedChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsMouseCapturedChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsMouseCapturedChangedKey, args);
    }

    public event DependencyPropertyChangedEventHandler IsMouseCaptureWithinChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsMouseCaptureWithinChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsMouseCaptureWithinChangedKey, value);
    }

    protected virtual void OnIsMouseCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void RaiseIsMouseCaptureWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsMouseCaptureWithinChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsMouseCaptureWithinChangedKey, args);
    }

    private static void IsStylusDirectlyOver_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ContentElement)d).RaiseIsStylusDirectlyOverChanged(e);
    }

    public event DependencyPropertyChangedEventHandler IsStylusDirectlyOverChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsStylusDirectlyOverChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsStylusDirectlyOverChangedKey, value);
    }

    protected virtual void OnIsStylusDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsStylusDirectlyOverChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsStylusDirectlyOverChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsStylusDirectlyOverChangedKey, args);
    }

    private static void IsStylusCaptured_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ContentElement)d).RaiseIsStylusCapturedChanged(e);
    }

    public event DependencyPropertyChangedEventHandler IsStylusCapturedChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsStylusCapturedChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsStylusCapturedChangedKey, value);
    }

    protected virtual void OnIsStylusCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsStylusCapturedChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsStylusCapturedChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsStylusCapturedChangedKey, args);
    }

    public event DependencyPropertyChangedEventHandler IsStylusCaptureWithinChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsStylusCaptureWithinChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsStylusCaptureWithinChangedKey, value);
    }

    protected virtual void OnIsStylusCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    internal void RaiseIsStylusCaptureWithinChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsStylusCaptureWithinChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsStylusCaptureWithinChangedKey, args);
    }

    private static void IsKeyboardFocused_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ContentElement)d).RaiseIsKeyboardFocusedChanged(e);
    }

    public event DependencyPropertyChangedEventHandler IsKeyboardFocusedChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsKeyboardFocusedChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsKeyboardFocusedChangedKey, value);
    }

    protected virtual void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    private void RaiseIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs args)
    {
        // Call the virtual method first.
        OnIsKeyboardFocusedChanged(args);

        // Raise the public event second.
        RaiseDependencyPropertyChanged(UIElement.IsKeyboardFocusedChangedKey, args);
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