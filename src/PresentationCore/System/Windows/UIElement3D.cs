// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Automation;
using MS.Internal.PresentationCore;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Internal.Interop;
using MS.Internal.KnownBoxes;

namespace System.Windows;

public abstract partial class UIElement3D : Visual3D, IInputElement
{
    public static readonly DependencyProperty AllowDropProperty =
        UIElement.AllowDropProperty.AddOwner(
            typeof(UIElement3D),
            new PropertyMetadata(BooleanBoxes.FalseBox));

    [CommonDependencyProperty] public static readonly DependencyProperty VisibilityProperty =
        UIElement.VisibilityProperty.AddOwner(
            typeof(UIElement3D),
            new PropertyMetadata(
                VisibilityBoxes.VisibleBox,
                OnVisibilityChanged));

    public static readonly RoutedEvent GotFocusEvent = FocusManager.GotFocusEvent.AddOwner(typeof(UIElement3D));

    public static readonly RoutedEvent LostFocusEvent = FocusManager.LostFocusEvent.AddOwner(typeof(UIElement3D));

    public static readonly DependencyProperty IsFocusedProperty;


    [CommonDependencyProperty] public static readonly DependencyProperty IsEnabledProperty =
        UIElement.IsEnabledProperty.AddOwner(
            typeof(UIElement3D),
            new UIPropertyMetadata(
                BooleanBoxes.TrueBox, // default value
                OnIsEnabledChanged,
                CoerceIsEnabled));


    public static readonly DependencyProperty IsHitTestVisibleProperty =
        UIElement.IsHitTestVisibleProperty.AddOwner(
            typeof(UIElement3D),
            new UIPropertyMetadata(
                BooleanBoxes.TrueBox, // default value
                OnIsHitTestVisibleChanged,
                CoerceIsHitTestVisible));

    internal static readonly EventPrivateKey IsHitTestVisibleChangedKey = new(); // Used by ContentElement


    // both _isVisibleMetadata and IsVisibileProperty are constructed in UIElement3D's static constructor
    private static readonly PropertyMetadata _isVisibleMetadata;

    public static readonly DependencyProperty IsVisibleProperty;
    internal static readonly EventPrivateKey IsVisibleChangedKey = new(); // Used by ContentElement


    [CommonDependencyProperty] public static readonly DependencyProperty FocusableProperty =
        UIElement.FocusableProperty.AddOwner(
            typeof(UIElement3D),
            new UIPropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                OnFocusableChanged));


    // Perf analysis showed we were not using these fields enough to warrant
    // bloating each instance with the field, so storage is created on-demand
    // in the local store.
    internal static readonly UncommonField<EventHandlersStore> EventHandlersStoreField = new();
    internal static readonly UncommonField<InputBindingCollection> InputBindingCollectionField = new();
    internal static readonly UncommonField<CommandBindingCollection> CommandBindingCollectionField = new();
    private static readonly UncommonField<AutomationPeer> AutomationPeerField = new();


    private readonly Visual3DCollection _children;

    private bool _renderRequestPosted;

    static UIElement3D()
    {
        UIElement.RegisterEvents(typeof(UIElement3D));

        // add owner and then override metadata for IsVisibile
        IsVisibleProperty = UIElement.IsVisibleProperty.AddOwner(typeof(UIElement3D));

        _isVisibleMetadata = new ReadOnlyPropertyMetadata(BooleanBoxes.FalseBox,
            GetIsVisible,
            OnIsVisibleChanged);

        IsVisibleProperty.OverrideMetadata(typeof(UIElement3D),
            _isVisibleMetadata,
            UIElement.IsVisiblePropertyKey);

        // add owner and then override metadta for IsFocused
        IsFocusedProperty = UIElement.IsFocusedProperty.AddOwner(typeof(UIElement3D));
        IsFocusedProperty.OverrideMetadata(typeof(UIElement3D),
            new PropertyMetadata(
                BooleanBoxes.FalseBox, // default value
                IsFocused_Changed),
            UIElement.IsFocusedPropertyKey);
    }

    protected UIElement3D()
    {
        _children = new Visual3DCollection(this);

        Initialize();
    }

    public bool AllowDrop
    {
        get => (bool)GetValue(AllowDropProperty);
        set => SetValue(AllowDropProperty, BooleanBoxes.Box(value));
    }

    public bool IsMouseCaptureWithin => ReadFlag(CoreFlags.IsMouseCaptureWithinCache);

    public bool IsStylusCaptureWithin => ReadFlag(CoreFlags.IsStylusCaptureWithinCache);

    public bool IsInputMethodEnabled => (bool)GetValue(InputMethod.IsInputMethodEnabledProperty);

    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public Visibility Visibility
    {
        get => VisibilityCache;
        set => SetValue(VisibilityProperty, VisibilityBoxes.Box(value));
    }

    public bool IsFocused => (bool)GetValue(IsFocusedProperty);

    protected virtual bool IsEnabledCore => true;

    public bool IsHitTestVisible
    {
        get => (bool)GetValue(IsHitTestVisibleProperty);
        set => SetValue(IsHitTestVisibleProperty, BooleanBoxes.Box(value));
    }

    public bool IsVisible => ReadFlag(CoreFlags.IsVisibleCache);

    // Cache for the Visibility property.  Storage is in Visual._nodeProperties.
    private Visibility VisibilityCache
    {
        get
        {
            if (CheckFlagsAnd(VisualFlags.VisibilityCache_Visible)) return Visibility.Visible;

            if (CheckFlagsAnd(VisualFlags.VisibilityCache_TakesSpace)) return Visibility.Hidden;

            return Visibility.Collapsed;
        }
        set
        {
            Debug.Assert(value is Visibility.Visible or Visibility.Hidden or Visibility.Collapsed);

            switch (value)
            {
                case Visibility.Visible:
                    SetFlags(true, VisualFlags.VisibilityCache_Visible);
                    SetFlags(false, VisualFlags.VisibilityCache_TakesSpace);
                    break;

                case Visibility.Hidden:
                    SetFlags(false, VisualFlags.VisibilityCache_Visible);
                    SetFlags(true, VisualFlags.VisibilityCache_TakesSpace);
                    break;

                case Visibility.Collapsed:
                    SetFlags(false, VisualFlags.VisibilityCache_Visible);
                    SetFlags(false, VisualFlags.VisibilityCache_TakesSpace);
                    break;
            }
        }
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
        if (Mouse.Captured == this) Mouse.Capture(null);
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

            // Successfully setting the keyboard focus updated the logical focus as well
            return true;
        }

        if (Focusable && IsEnabled)
        {
            // If we cannot set keyboard focus then set the logical focus only
            // Find element's FocusScope and set its FocusedElement if not already set
            // If FocusedElement is already set we don't want to steal focus for that scope
            var focusScope = FocusManager.GetFocusScope(this);
            if (FocusManager.GetFocusedElement(focusScope) == null) FocusManager.SetFocusedElement(focusScope, this);
        }

        // Return false because current KeyboardFocus is not set on the element - only the logical focus is set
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

    private void Initialize()
    {
        BeginPropertyInitialization();

        VisibilityCache = (Visibility)VisibilityProperty.GetDefaultValue(DependencyObjectType);

        // Note: IsVisibleCache is false by default.

        // to cause the first render to occur
        InvalidateModel();
    }


    private object CallRenderCallback(object o)
    {
        OnUpdateModel();

        _renderRequestPosted = false;

        return null;
    }

    public void InvalidateModel()
    {
        if (!_renderRequestPosted)
        {
            MediaContext.From(Dispatcher).BeginInvokeOnRender(CallRenderCallback, this);
            _renderRequestPosted = true;
        }
    }

    protected virtual void OnUpdateModel()
    {
    }

    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        // Synchronize ForceInherit properties
        if (InternalVisualParent != null)
        {
            var parent = InternalVisualParent;

            if (parent is not UIElement and not UIElement3D)
            {
                var parentAsVisual = parent as Visual;

                if (parentAsVisual != null)
                {
                    // We are being plugged into a non-UIElement visual. This
                    // means that our parent doesn't play by the same rules we
                    // do, so we need to track changes to our ancestors in
                    // order to bridge the gap.
                    parentAsVisual.VisualAncestorChanged += OnVisualAncestorChanged_ForceInherit;
                }
                else
                {
                    var parentAsVisual3D = parent as Visual3D;

                    // We are being plugged into a non-UIElement visual. This
                    // means that our parent doesn't play by the same rules we
                    // do, so we need to track changes to our ancestors in
                    // order to bridge the gap.
                    parentAsVisual3D?.VisualAncestorChanged += OnVisualAncestorChanged_ForceInherit;
                }

                // find a UIElement(3D) ancestor to use for coersion
                parent = InputElement.GetContainingUIElement(parentAsVisual);
            }

            if (parent != null) UIElement.SynchronizeForceInheritProperties(null, null, this, parent);
            // We don't have a UIElement parent or ancestor, so no
            // coersions are necessary at this time.
        }
        else
        {
            var parent = oldParent;

            if (parent is not UIElement and not UIElement3D)
            {
                // We are being unplugged from a non-UIElement visual. This
                // means that our parent didn't play by the same rules we
                // do, so we started track changes to our ancestors in
                // order to bridge the gap.  Now we can stop.
                if (oldParent is Visual)
                    ((Visual)oldParent).VisualAncestorChanged -= OnVisualAncestorChanged_ForceInherit;
                else if (oldParent is Visual3D)
                    ((Visual3D)oldParent).VisualAncestorChanged -= OnVisualAncestorChanged_ForceInherit;

                // Try to find a UIElement ancestor to use for coersion.
                parent = InputElement.GetContainingUIElement(oldParent);
            }

            if (parent != null) UIElement.SynchronizeForceInheritProperties(null, null, this, parent);
            // We don't have a UIElement parent or ancestor, so no
            // coersions are necessary at this time.
        }

        // Synchronize ReverseInheritProperty Flags
        //
        // NOTE: do this AFTER synchronizing force-inherited flags, since
        // they often effect focusability and such.
        SynchronizeReverseInheritPropertyFlags(oldParent, true);
    }

    private void OnVisualAncestorChanged_ForceInherit(object sender, AncestorChangedEventArgs e)
    {
        // NOTE:
        //
        // We are forced to listen to AncestorChanged events because
        // a UIElement may have raw Visuals between it and its nearest
        // UIElement parent.  We only care about changes that happen
        // to the visual tree BETWEEN this UIElement and its nearest
        // UIElement parent.  This is because we can rely on our
        // nearest UIElement parent to notify us when its force-inherit
        // properties change.

        DependencyObject parent = null;
        if (e.OldParent == null)
        {
            // We were plugged into something.

            // Find our nearest UIElement parent.
            parent = InputElement.GetContainingUIElement(InternalVisualParent);

            // See if this parent is a child of the ancestor who's parent changed.
            // If so, we don't care about changes that happen above us.
            if (parent != null && VisualTreeHelper.IsAncestorOf(e.Ancestor, parent)) parent = null;
        }
        else
        {
            // we were unplugged from something.

            // Find our nearest UIElement parent.
            parent = InputElement.GetContainingUIElement(InternalVisualParent);

            if (parent != null)
                // If we found a UIElement parent in our subtree, the
                // break in the visual tree must have been above it,
                // so we don't need to respond.
                parent = null;
            else
                // There was no UIElement parent in our subtree, so we
                // may be detaching from some UIElement parent above
                // the break point in the tree.
                parent = InputElement.GetContainingUIElement(e.OldParent);
        }

        if (parent != null) UIElement.SynchronizeForceInheritProperties(null, null, this, parent);
    }

    internal void OnVisualAncestorChanged(object sender, AncestorChangedEventArgs e)
    {
        if (sender is UIElement3D uie3D)
            PresentationSource.OnVisualAncestorChanged(uie3D, e);
    }

    internal DependencyObject GetUIParent(bool continuePastVisualTree)
    {
        return UIElementHelper.GetUIParent(this, continuePastVisualTree);
    }

    protected internal DependencyObject GetUIParentCore()
    {
        // When we get FrameworkElement3D make this function virtual.  See
        // UIElement for the similar usage.
        return null;
    }


    internal virtual void OnPresentationSourceChanged(bool attached)
    {
        // Reset the FocusedElementProperty in order to get LostFocus event
        if (!attached && FocusManager.GetFocusedElement(this) != null)
            FocusManager.SetFocusedElement(this, null);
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

    protected virtual void OnAccessKey(AccessKeyEventArgs e)
    {
        Focus();
    }

    private static void OnVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement3D)d;

        var newVisibility = (Visibility)e.NewValue;
        uie.VisibilityCache = newVisibility;
        uie.switchVisibilityIfNeeded(newVisibility);

        // The IsVisible property depends on this property.
        uie.UpdateIsVisibleCache();
    }

    private static bool ValidateVisibility(object o)
    {
        var value = (Visibility)o;
        return value is Visibility.Visible or Visibility.Hidden or Visibility.Collapsed;
    }

    private void switchVisibilityIfNeeded(Visibility visibility)
    {
        switch (visibility)
        {
            case Visibility.Visible:
                ensureVisible();
                break;

            case Visibility.Hidden:
                ensureInvisible(false);
                break;

            case Visibility.Collapsed:
                ensureInvisible(true);
                break;
        }
    }

    private void ensureVisible()
    {
        InternalIsVisible = true;
    }

    private void ensureInvisible(bool collapsed)
    {
        InternalIsVisible = false;

        if (!ReadFlag(CoreFlags.IsCollapsed) && collapsed) //Hidden or Visible->Collapsed
            WriteFlag(CoreFlags.IsCollapsed, true);
        else if (ReadFlag(CoreFlags.IsCollapsed) && !collapsed) //Collapsed -> Hidden
            WriteFlag(CoreFlags.IsCollapsed, false);
    }

    // Internal accessor for AccessKeyManager class
    internal void InvokeAccessKey(AccessKeyEventArgs e)
    {
        OnAccessKey(e);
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
        var uiElement3D = (UIElement3D)d;

        if ((bool)e.NewValue)
            uiElement3D.OnGotFocus(new RoutedEventArgs(GotFocusEvent, uiElement3D));
        else
            uiElement3D.OnLostFocus(new RoutedEventArgs(LostFocusEvent, uiElement3D));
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
        var uie = (UIElement3D)d;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.

        if ((bool)value)
        {
            // Our parent can constrain us.  We can be plugged into either
            // a "visual" or "content" tree.  If we are plugged into a
            // "content" tree, the visual tree is just considered a
            // visual representation, and is normally composed of raw
            // visuals, not UIElement3Ds, so we prefer the content tree.
            //
            // The content tree uses the "logical" links.  But not all
            // "logical" links lead to a content tree.
            //
            DependencyObject parent = uie.GetUIParentCore() as ContentElement;
            parent ??= InputElement.GetContainingUIElement(uie.InternalVisualParent);

            if (parent == null || (bool)parent.GetValue(UIElement.IsEnabledProperty))
                return BooleanBoxes.Box(uie.IsEnabledCore);

            return BooleanBoxes.FalseBox;
        }

        return BooleanBoxes.FalseBox;
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement3D)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(UIElement.IsEnabledChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        uie.InvalidateForceInheritPropertyOnChildren(e.Property);

        // The input manager needs to re-hittest because something changed
        // that is involved in the hit-testing we do, so a different result
        // could be returned.
        InputManager.SafeCurrentNotifyHitTestInvalidated();

        //Notify Automation in case it is interested.
        var peer = uie.GetAutomationPeer();
        peer?.InvalidatePeer();
    }

    public event DependencyPropertyChangedEventHandler IsHitTestVisibleChanged
    {
        add => EventHandlersStoreAdd(IsHitTestVisibleChangedKey, value);
        remove => EventHandlersStoreRemove(IsHitTestVisibleChangedKey, value);
    }

    private static object CoerceIsHitTestVisible(DependencyObject d, object value)
    {
        var uie = (UIElement3D)d;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.
        if ((bool)value)
        {
            // Our parent can constrain us.  We can be plugged into either
            // a "visual" or "content" tree.  If we are plugged into a
            // "content" tree, the visual tree is just considered a
            // visual representation, and is normally composed of raw
            // visuals, not UIElements, so we prefer the content tree.
            //
            // The content tree uses the "logical" links.  But not all
            // "logical" links lead to a content tree.
            //
            // However, ContentElements don't understand IsHitTestVisible,
            // so we ignore them.
            //
            var parent = InputElement.GetContainingUIElement(uie.InternalVisualParent);

            if (parent == null || UIElementHelper.IsHitTestVisible(parent)) return BooleanBoxes.TrueBox;

            return BooleanBoxes.FalseBox;
        }

        return BooleanBoxes.FalseBox;
    }

    private static void OnIsHitTestVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement3D)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(IsHitTestVisibleChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        uie.InvalidateForceInheritPropertyOnChildren(e.Property);

        // The input manager needs to re-hittest because something changed
        // that is involved in the hit-testing we do, so a different result
        // could be returned.
        InputManager.SafeCurrentNotifyHitTestInvalidated();
    }

    private static object GetIsVisible(DependencyObject d, out BaseValueSourceInternal source)
    {
        source = BaseValueSourceInternal.Local;
        return ((UIElement3D)d).IsVisible ? BooleanBoxes.TrueBox : BooleanBoxes.FalseBox;
    }

    public event DependencyPropertyChangedEventHandler IsVisibleChanged
    {
        add => EventHandlersStoreAdd(UIElement.IsVisibleChangedKey, value);
        remove => EventHandlersStoreRemove(UIElement.IsVisibleChangedKey, value);
    }

    internal void UpdateIsVisibleCache() // Called from PresentationSource
    {
        // IsVisible is a read-only property.  It derives its "base" value
        // from the Visibility property.
        var isVisible = Visibility == Visibility.Visible;

        // We must be false if our parent is false, but we can be
        // either true or false if our parent is true.
        //
        // Another way of saying this is that we can only be true
        // if our parent is true, but we can always be false.
        if (isVisible)
        {
            var constraintAllowsVisible = false;

            // Our parent can constrain us.  We can be plugged into either
            // a "visual" or "content" tree.  If we are plugged into a
            // "content" tree, the visual tree is just considered a
            // visual representation, and is normally composed of raw
            // visuals, not UIElements, so we prefer the content tree.
            //
            // The content tree uses the "logical" links.  But not all
            // "logical" links lead to a content tree.
            //
            // However, ContentElements don't understand IsVisible,
            // so we ignore them.
            //
            var parent = InputElement.GetContainingUIElement(InternalVisualParent);

            if (parent != null)
            {
                constraintAllowsVisible = UIElementHelper.IsVisible(parent);
            }
            else
            {
                // We cannot be visible if we have no visual parent, unless:
                // 1) We are the root, connected to a PresentationHost.
                var presentationSource = PresentationSource.CriticalFromVisual(this);
                if (presentationSource != null) constraintAllowsVisible = true;
                // What if We are the root of a VisualBrush?  How can we tell?
            }

            if (!constraintAllowsVisible) isVisible = false;
        }

        if (isVisible != IsVisible)
        {
            // Our IsVisible force-inherited property has changed.  Update our
            // cache and raise a change notification.

            WriteFlag(CoreFlags.IsVisibleCache, isVisible);
            NotifyPropertyChange(new DependencyPropertyChangedEventArgs(IsVisibleProperty, _isVisibleMetadata,
                !isVisible, isVisible));
        }
    }

    private static void OnIsVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var uie = (UIElement3D)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(IsVisibleChangedKey, e);

        // Invalidate the children so that they will inherit the new value.
        uie.InvalidateForceInheritPropertyOnChildren(e.Property);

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
        var uie = (UIElement3D)d;

        // Raise the public changed event.
        uie.RaiseDependencyPropertyChanged(UIElement.FocusableChangedKey, e);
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


    // This is called from the force-inherit property changed events.
    internal static void InvalidateForceInheritPropertyOnChildren(Visual3D v, DependencyProperty property)
    {
        var cChildren = v.InternalVisual2DOr3DChildrenCount;
        for (var iChild = 0; iChild < cChildren; iChild++)
        {
            var vChild = v.InternalGet2DOr3DVisualChild(iChild);
            if (vChild != null)
            {
                if (vChild is UIElement3D element3D)
                {
                    if (property == IsVisibleProperty)
                        // For Read-Only force-inherited properties, use
                        // a private update method.
                        element3D.UpdateIsVisibleCache();
                    else
                        // For Read/Write force-inherited properties, use
                        // the standard coersion pattern.
                        element3D.CoerceValue(property);
                }
                else if (vChild is UIElement element)
                {
                    if (property == IsVisibleProperty)
                        // For Read-Only force-inherited properties, use
                        // a private update method.
                        element.UpdateIsVisibleCache();
                    else
                        // For Read/Write force-inherited properties, use
                        // the standard coersion pattern.
                        element.CoerceValue(property);
                }
                else
                {
                    // We have to "walk through" non-UIElement visuals.
                    if (vChild is Visual)
                        ((Visual)vChild).InvalidateForceInheritPropertyOnChildren(property);
                    else
                        ((Visual3D)vChild).InvalidateForceInheritPropertyOnChildren(property);
                }
            }
        }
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