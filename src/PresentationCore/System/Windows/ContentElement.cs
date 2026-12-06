// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation;
using MS.Internal.PresentationCore;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media.Animation;
using MS.Internal;
using MS.Internal.Interop;
using MS.Internal.KnownBoxes;

namespace System.Windows;

public partial class ContentElement : DependencyObject, IInputElement, IAnimatable
{
    public static readonly RoutedEvent GotFocusEvent = FocusManager.GotFocusEvent.AddOwner(typeof(ContentElement));

    public static readonly RoutedEvent LostFocusEvent = FocusManager.LostFocusEvent.AddOwner(typeof(ContentElement));

    public static readonly DependencyProperty IsFocusedProperty =
        UIElement.IsFocusedProperty.AddOwner(
            typeof(ContentElement));

    public static readonly DependencyProperty IsEnabledProperty =
        UIElement.IsEnabledProperty.AddOwner(
            typeof(ContentElement),
            new UIPropertyMetadata(
                BooleanBoxes.TrueBox, // default value
                OnIsEnabledChanged,
                CoerceIsEnabled));


    [CommonDependencyProperty] public static readonly DependencyProperty FocusableProperty =
        UIElement.FocusableProperty.AddOwner(
            typeof(ContentElement),
            new UIPropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                OnFocusableChanged));


    public static readonly DependencyProperty AllowDropProperty =
        UIElement.AllowDropProperty.AddOwner(
            typeof(ContentElement),
            new PropertyMetadata(BooleanBoxes.FalseBox));

    internal static readonly UncommonField<EventHandlersStore> EventHandlersStoreField =
        UIElement.EventHandlersStoreField;

    internal static readonly UncommonField<InputBindingCollection> InputBindingCollectionField =
        UIElement.InputBindingCollectionField;

    internal static readonly UncommonField<CommandBindingCollection> CommandBindingCollectionField =
        UIElement.CommandBindingCollectionField;

    private static readonly UncommonField<AutomationPeer> AutomationPeerField = new();

    // Caches the ContentElement's DependencyObjectType
    private static DependencyObjectType ContentElementType =
        DependencyObjectType.FromSystemTypeInternal(typeof(ContentElement));


    internal DependencyObject _parent;

    static ContentElement()
    {
        UIElement.RegisterEvents(typeof(ContentElement));
        RegisterProperties();

        UIElement.IsFocusedPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsFocused_Changed));
    }

    internal DependencyObject Parent => _parent;

    public bool IsMouseCaptureWithin => ReadFlag(CoreFlags.IsMouseCaptureWithinCache);

    public bool IsStylusCaptureWithin => ReadFlag(CoreFlags.IsStylusCaptureWithinCache);

    public bool IsFocused => (bool)GetValue(IsFocusedProperty);

    protected virtual bool IsEnabledCore =>
        // As of 1/25/2006, the following controls override this method:
        // Hyperlink.IsEnabledCore: CanExecute
        true;


    public bool IsInputMethodEnabled => (bool)GetValue(InputMethod.IsInputMethodEnabledProperty);

    public bool AllowDrop
    {
        get => (bool)GetValue(AllowDropProperty);
        set => SetValue(AllowDropProperty, BooleanBoxes.Box(value));
    }


    public bool AreAnyTouchesOver => ReadFlag(CoreFlags.TouchesOverCache);

    public bool AreAnyTouchesDirectlyOver => (bool)GetValue(AreAnyTouchesDirectlyOverProperty);

    public bool AreAnyTouchesCapturedWithin => ReadFlag(CoreFlags.TouchesCapturedWithinCache);

    public bool AreAnyTouchesCaptured => (bool)GetValue(AreAnyTouchesCapturedProperty);

    public IEnumerable<TouchDevice> TouchesCaptured => TouchDevice.GetCapturedTouches(this, false);

    public IEnumerable<TouchDevice> TouchesCapturedWithin => TouchDevice.GetCapturedTouches(this, true);

    public IEnumerable<TouchDevice> TouchesOver => TouchDevice.GetTouchesOver(this, true);

    public IEnumerable<TouchDevice> TouchesDirectlyOver => TouchDevice.GetTouchesOver(this, false);


    internal bool HasAutomationPeer
    {
        get => ReadFlag(CoreFlags.HasAutomationPeer);
        set => WriteFlag(CoreFlags.HasAutomationPeer, value);
    }


    public bool IsMouseDirectlyOver =>
        // We do not return the cached value of reverse-inherited seed properties.
        //
        // The cached value is only used internally to detect a "change".
        //
        // More Info:
        // The act of invalidating the seed property of a reverse-inherited property
        // on the first side of the path causes the invalidation of the
        // reverse-inherited properties on both sides.  The input system has not yet
        // invalidated the seed property on the second side, so its cached value can
        // be incorrect.
        //
        IsMouseDirectlyOver_ComputeValue();

    public bool IsMouseOver => ReadFlag(CoreFlags.IsMouseOverCache);

    public bool IsStylusOver => ReadFlag(CoreFlags.IsStylusOverCache);

    public bool IsKeyboardFocusWithin => ReadFlag(CoreFlags.IsKeyboardFocusWithinCache);

    public bool IsMouseCaptured => (bool)GetValue(IsMouseCapturedProperty);

    public bool CaptureMouse()
    {
        return Mouse.Capture(this);
    }

    public void ReleaseMouseCapture()
    {
        Mouse.Capture(null);
    }

    public bool IsStylusDirectlyOver =>
        // We do not return the cached value of reverse-inherited seed properties.
        //
        // The cached value is only used internally to detect a "change".
        //
        // More Info:
        // The act of invalidating the seed property of a reverse-inherited property
        // on the first side of the path causes the invalidation of the
        // reverse-inherited properties on both sides.  The input system has not yet
        // invalidated the seed property on the second side, so its cached value can
        // be incorrect.
        //
        IsStylusDirectlyOver_ComputeValue();

    public bool IsStylusCaptured => (bool)GetValue(IsStylusCapturedProperty);

    public bool CaptureStylus()
    {
        return Stylus.Capture(this);
    }

    public void ReleaseStylusCapture()
    {
        Stylus.Capture(null);
    }

    public bool IsKeyboardFocused =>
        // We do not return the cached value of reverse-inherited seed properties.
        //
        // The cached value is only used internally to detect a "change".
        //
        // More Info:
        // The act of invalidating the seed property of a reverse-inherited property
        // on the first side of the path causes the invalidation of the
        // reverse-inherited properties on both sides.  The input system has not yet
        // invalidated the seed property on the second side, so its cached value can
        // be incorrect.
        //
        IsKeyboardFocused_ComputeValue();

    public bool Focus()
    {
        if (Keyboard.Focus(this) == this)
        {
            // In order to show the touch keyboard we need to prompt the WinRT InputPane API.
            // We only do this when the keyboard focus has changed as the keyboard focus dictates
            // our current input targets for the touch and physical keyboards.
            TipTsfHelper.Show(this);

            return true;
        }

        return false;
    }


    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, BooleanBoxes.Box(value));
    }

    public bool Focusable
    {
        get => (bool)GetValue(FocusableProperty);
        set => SetValue(FocusableProperty, BooleanBoxes.Box(value));
    }


    internal DependencyObject GetUIParent()
    {
        return GetUIParent(false);
    }

    internal DependencyObject GetUIParent(bool continuePastVisualTree)
    {
        DependencyObject e = null;

        // Try to find a UIElement parent in the visual ancestry.
        e = InputElement.GetContainingInputElement(_parent) as DependencyObject;

        // If there was no InputElement parent in the visual ancestry,
        // check along the logical branch.
        if (e == null && continuePastVisualTree)
        {
            var doParent = GetUIParentCore();
            e = InputElement.GetContainingInputElement(doParent) as DependencyObject;
        }

        return e;
    }

    protected internal virtual DependencyObject GetUIParentCore()
    {
        return null;
    }

    internal virtual void OnContentParentChanged(DependencyObject oldParent)
    {
        SynchronizeReverseInheritPropertyFlags(oldParent, true);
    }


    protected virtual AutomationPeer OnCreateAutomationPeer()
    {
        return null;
    }

    internal AutomationPeer CreateAutomationPeer()
    {
        VerifyAccess(); //this will ensure the AP is created in the right context

        AutomationPeer ap = null;

        if (HasAutomationPeer)
        {
            ap = AutomationPeerField.GetValue(this);
        }
        else
        {
            ap = OnCreateAutomationPeer();

            if (ap != null)
            {
                AutomationPeerField.SetValue(this, ap);
                HasAutomationPeer = true;
            }
        }

        return ap;
    }

    internal AutomationPeer GetAutomationPeer()
    {
        VerifyAccess();

        if (HasAutomationPeer)
            return AutomationPeerField.GetValue(this);

        return null;
    }

    // If this element is currently listening to synchronized input, add a pre-opportunity handler to keep track of event routed through this element.
    internal void AddSynchronizedInputPreOpportunityHandler(EventRoute route, RoutedEventArgs args)
    {
        if (InputManager.IsSynchronizedInput)
            if (SynchronizedInputHelper.IsListening(this, args))
            {
                RoutedEventHandler eventHandler = SynchronizedInputPreOpportunityHandler;
                SynchronizedInputHelper.AddHandlerToRoute(this, route, eventHandler, false);
            }
    }

    // If this element is currently listening to synchronized input, add a handler to post process the synchronized input otherwise
    // add a synchronized input pre-opportunity handler from parent if parent is listening.
    internal void AddSynchronizedInputPostOpportunityHandler(EventRoute route, RoutedEventArgs args)
    {
        if (InputManager.IsSynchronizedInput)
        {
            if (SynchronizedInputHelper.IsListening(this, args))
            {
                RoutedEventHandler eventHandler = SynchronizedInputPostOpportunityHandler;
                SynchronizedInputHelper.AddHandlerToRoute(this, route, eventHandler, true);
            }
            else
            {
                // Add a preview handler from the parent.
                SynchronizedInputHelper.AddParentPreOpportunityHandler(this, route, args);
            }
        }
    }

    // This event handler to be called before all the class & instance handlers for this element.
    internal void SynchronizedInputPreOpportunityHandler(object sender, RoutedEventArgs args)
    {
        if (!args.Handled) SynchronizedInputHelper.PreOpportunityHandler(sender, args);
    }

    // This event handler to be called after class & instance handlers for this element.
    internal void SynchronizedInputPostOpportunityHandler(object sender, RoutedEventArgs args)
    {
        if (args.Handled && InputManager.SynchronizedInputState == SynchronizedInputStates.HadOpportunity)
            SynchronizedInputHelper.PostOpportunityHandler(sender, args);
    }


    // Called by automation peer, when called this element will be the listening element for synchronized input.   
    internal bool StartListeningSynchronizedInput(SynchronizedInputType inputType)
    {
        if (InputManager.IsSynchronizedInput) return false;

        InputManager.StartListeningSynchronizedInput(this, inputType);
        return true;
    }

    // When called, input processing will return to normal mode.
    internal void CancelSynchronizedInput()
    {
        InputManager.CancelSynchronizedInput();
    }

    private bool IsMouseDirectlyOver_ComputeValue()
    {
        return Mouse.DirectlyOver == this;
    }

    internal void SynchronizeReverseInheritPropertyFlags(DependencyObject oldParent, bool isCoreParent)
    {
        if (IsKeyboardFocusWithin) Keyboard.PrimaryDevice.ReevaluateFocusAsync(this, oldParent, isCoreParent);

        // Reevelauate the stylus properties first to guarentee that our property change
        // notifications fire before mouse properties.
        if (IsStylusOver) StylusLogic.CurrentStylusLogicReevaluateStylusOver(this, oldParent, isCoreParent);

        if (IsStylusCaptureWithin) StylusLogic.CurrentStylusLogicReevaluateCapture(this, oldParent, isCoreParent);

        if (IsMouseOver) Mouse.PrimaryDevice.ReevaluateMouseOver(this, oldParent, isCoreParent);

        if (IsMouseCaptureWithin) Mouse.PrimaryDevice.ReevaluateCapture(this, oldParent, isCoreParent);

        if (AreAnyTouchesOver) TouchDevice.ReevaluateDirectlyOver(this, oldParent, isCoreParent);

        if (AreAnyTouchesCapturedWithin) TouchDevice.ReevaluateCapturedWithin(this, oldParent, isCoreParent);
    }

    internal virtual bool BlockReverseInheritance()
    {
        return false;
    }

    private bool IsStylusDirectlyOver_ComputeValue()
    {
        return Stylus.DirectlyOver == this;
    }

    private bool IsKeyboardFocused_ComputeValue()
    {
        return Keyboard.FocusedElement == this;
    }

    public virtual bool MoveFocus(TraversalRequest request)
    {
        return false;
    }

    public virtual DependencyObject PredictFocus(FocusNavigationDirection direction)
    {
        return null;
    }

    public event RoutedEventHandler GotFocus
    {
        add => AddHandler(GotFocusEvent, value);
        remove => RemoveHandler(GotFocusEvent, value);
    }

    public event RoutedEventHandler LostFocus
    {
        add => AddHandler(LostFocusEvent, value);
        remove => RemoveHandler(LostFocusEvent, value);
    }

    private static void IsFocused_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ce = (ContentElement)d;

        if ((bool)e.NewValue)
            ce.OnGotFocus(new RoutedEventArgs(GotFocusEvent, ce));
        else
            ce.OnLostFocus(new RoutedEventArgs(LostFocusEvent, ce));
    }

    protected virtual void OnGotFocus(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnLostFocus(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    public event DependencyPropertyChangedEventHandler IsEnabledChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsEnabledChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsEnabledChangedKey, value);
    }

    private static object CoerceIsEnabled(DependencyObject d, object value)
    {
        var ce = (ContentElement)d;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.
        if ((bool)value)
        {
            // Use the "logical" parent.  This is different that UIElement, which
            // uses the visual parent.  But the "content parent" is not a complete
            // tree description (for instance, we don't track "content children"),
            // so the best we can do is use the logical tree for ContentElements.
            //
            // Note: we assume the "logical" parent of a ContentElement is either
            // a UIElement or ContentElement.  We explicitly assume that there
            // is never a raw Visual as the parent.

            var parent = ce.GetUIParentCore();

            if (parent == null || (bool)parent.GetValue(IsEnabledProperty)) return BooleanBoxes.Box(ce.IsEnabledCore);

            return BooleanBoxes.FalseBox;
        }

        return BooleanBoxes.FalseBox;
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ce = (ContentElement)d;

        // Raise the public changed event.
        ce.RaiseDependencyPropertyChanged(UIElement.IsEnabledChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        ce.InvalidateForceInheritPropertyOnChildren(e.Property);

        // The input manager needs to re-hittest because something changed
        // that is involved in the hit-testing we do, so a different result
        // could be returned.
        InputManager.SafeCurrentNotifyHitTestInvalidated();
    }

    public event DependencyPropertyChangedEventHandler FocusableChanged
    {
        add => EventHandlersStoreAdd(UIElement.FocusableChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.FocusableChangedKey, value);
    }

    private static void OnFocusableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ce = (ContentElement)d;

        // Raise the public changed event.
        ce.RaiseDependencyPropertyChanged(UIElement.FocusableChangedKey, e);
    }


    private void RaiseMouseButtonEvent(EventPrivateKey key, MouseButtonEventArgs e)
    {
        var store = EventHandlersStore;
        if (store != null)
        {
            var handler = store.Get(key);
            if (handler != null) ((MouseButtonEventHandler)handler)(this, e);
        }
    }

    // Helper method to retrieve and fire Clr Event handlers for DependencyPropertyChanged event
    private void RaiseDependencyPropertyChanged(EventPrivateKey key, DependencyPropertyChangedEventArgs args)
    {
        var store = EventHandlersStore;
        if (store != null)
        {
            var handler = store.Get(key);
            if (handler != null) ((DependencyPropertyChangedEventHandler)handler)(this, args);
        }
    }


    // This has to be virtual, since there is no concept of "core" content children,
    // so we have no choice by to rely on FrameworkContentElement to use logical
    // children instead.
    internal virtual void InvalidateForceInheritPropertyOnChildren(DependencyProperty property)
    {
    }

    public bool CaptureTouch(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);

        return touchDevice.Capture(this);
    }

    public bool ReleaseTouchCapture(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);

        if (touchDevice.Captured == this)
        {
            touchDevice.Capture(null);
            return true;
        }

        return false;
    }

    public void ReleaseAllTouchCaptures()
    {
        TouchDevice.ReleaseAllCaptures(this);
    }
}