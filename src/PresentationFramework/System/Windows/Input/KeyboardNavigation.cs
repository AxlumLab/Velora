// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Input;

public enum KeyboardNavigationMode
{
    Continue,

    Once,

    Cycle,

    None,

    Contained,

    Local

    // NOTE: if you add or remove any values in this enum, be sure to update KeyboardNavigation.IsValidKeyNavigationMode()
}

public sealed class KeyboardNavigation
{
    private const double BASELINE_DEFAULT = double.MinValue;


    private static readonly DependencyProperty TabOnceActiveElementProperty
        = DependencyProperty.RegisterAttached("TabOnceActiveElement", typeof(WeakReference),
            typeof(KeyboardNavigation));

    internal static readonly DependencyProperty ControlTabOnceActiveElementProperty
        = DependencyProperty.RegisterAttached("ControlTabOnceActiveElement", typeof(WeakReference),
            typeof(KeyboardNavigation));

    // This internal property is used by GetRectagle method to deflate the bounding box of the element
    // If we expose this in the future - make sure it works with ContentElements too
    internal static readonly DependencyProperty DirectionalNavigationMarginProperty =
        DependencyProperty.RegisterAttached("DirectionalNavigationMargin",
            typeof(Thickness),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(new Thickness()));


    public static readonly DependencyProperty TabIndexProperty =
        DependencyProperty.RegisterAttached(
            "TabIndex",
            typeof(int),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(int.MaxValue));

    public static readonly DependencyProperty IsTabStopProperty =
        DependencyProperty.RegisterAttached(
            "IsTabStop",
            typeof(bool),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));


    [CustomCategory("Accessibility")] [Localizability(LocalizationCategory.NeverLocalize)] [CommonDependencyProperty]
    public static readonly DependencyProperty TabNavigationProperty =
        DependencyProperty.RegisterAttached(
            "TabNavigation",
            typeof(KeyboardNavigationMode),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue),
            IsValidKeyNavigationMode);

    [CustomCategory("Accessibility")] [Localizability(LocalizationCategory.NeverLocalize)] [CommonDependencyProperty]
    public static readonly DependencyProperty ControlTabNavigationProperty =
        DependencyProperty.RegisterAttached(
            "ControlTabNavigation",
            typeof(KeyboardNavigationMode),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue),
            IsValidKeyNavigationMode);

    [CustomCategory("Accessibility")] [Localizability(LocalizationCategory.NeverLocalize)] [CommonDependencyProperty]
    public static readonly DependencyProperty DirectionalNavigationProperty =
        DependencyProperty.RegisterAttached(
            "DirectionalNavigation",
            typeof(KeyboardNavigationMode),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue),
            IsValidKeyNavigationMode);

    internal static readonly DependencyProperty ShowKeyboardCuesProperty =
        DependencyProperty.RegisterAttached(
            "ShowKeyboardCues",
            typeof(bool),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.Inherits |
                FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior,
                null /* No PropertyChangedCallback */,
                CoerceShowKeyboardCues));

    public static readonly DependencyProperty AcceptsReturnProperty =
        DependencyProperty.RegisterAttached(
            "AcceptsReturn",
            typeof(bool),
            typeof(KeyboardNavigation),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    private static readonly object _fakeNull = new();
    private readonly Hashtable _containerHashtable = new(10);

    private readonly WeakReferenceList _weakFocusChangedHandlers = new();

    private readonly WeakReferenceList _weakFocusEnterMainFocusScopeHandlers = new();

    private FocusVisualAdorner _focusVisualAdornerCache;
    private double _horizontalBaseline = BASELINE_DEFAULT;

    // Used to track what the last key was pressed so that
    // we can fire the EnterMenuMode event.
    // Will be reset to Key.None when an unmatched KeyUp or other input event happens
    private Key _lastKeyPressed = Key.None;
    private DependencyProperty _navigationProperty;
    private double _verticalBaseline = BASELINE_DEFAULT;

    // List of WeakReferences to delegates to be invoked when EnterMenuMode happens
    private WeakReferenceList _weakEnterMenuModeHandlers;

    // Fix for bug 936302: (JevanSa)
    //     The DefaultWindowProcWorker (windows/core/ntuser/kernel/dwp.c)
    //     listens for ALT down followed by ALT up with nothing in between.
    //     When ALT goes down they set QF_FMENUSTATUS.  When ALT up happens,
    //     if QF_FMENUSTATUS is still set, they open the system menu (or
    //     menu for the window if there is one).  If any keystrokes happen
    //     in between, they clear QF_FMENUSTATUS.
    //
    //     Consider the following sequence:
    //       1) KeyDown(Alt) - neither Win32 nor Avalon respond
    //       2) KeyUp(Alt) - Avalon handles the event, Win32 is skipped
    //       3) KeyDown(Alt) - Avalon handles the event, Win32 is skipped
    //       4) KeyUp(Alt) - Avalon does not respond, Win32 handles the message
    //                       (and enters "Invisible" MenuMode)
    //
    //     Here, from the point of view of the DWP, there was just ALT down
    //     followed by ALT up.  We must fool the DWP somehow so that they
    //     clear clear the QF_FMENUSTATUS bit before #4.
    //
    //     Currently the best way DwayneN and I have come up with is to
    //     mark the event has handled in case #4 so that the DWP
    //     never sees the ALT up in #4.  We set this bit when #2 happens.
    //     If we see an unhandled ALT-up and this bit is set, we mark the
    //     event as handled.  If we see any unhandled key down or mouse up/down
    //     we can clear this bit.
    private bool _win32MenuModeWorkAround;

    internal KeyboardNavigation()
    {
        var inputManager = InputManager.Current;

        inputManager.PostProcessInput += PostProcessInput;
        inputManager.TranslateAccelerator += TranslateAccelerator;
    }

    internal static bool AlwaysShowFocusVisual { get; set; } = SystemParameters.KeyboardCues;

    internal static KeyboardNavigation Current => FrameworkElement.KeyboardNavigation;

    internal static DependencyObject GetTabOnceActiveElement(DependencyObject d)
    {
        var weakRef = (WeakReference)d.GetValue(TabOnceActiveElementProperty);
        if (weakRef != null && weakRef.IsAlive)
        {
            var activeElement = weakRef.Target as DependencyObject;
            // Verify if the element is still in the same visual tree
            if (GetVisualRoot(activeElement) == GetVisualRoot(d))
                return activeElement;
            d.SetValue(TabOnceActiveElementProperty, null);
        }

        return null;
    }

    internal static void SetTabOnceActiveElement(DependencyObject d, DependencyObject value)
    {
        d.SetValue(TabOnceActiveElementProperty, new WeakReference(value));
    }

    private static DependencyObject GetControlTabOnceActiveElement(DependencyObject d)
    {
        var weakRef = (WeakReference)d.GetValue(ControlTabOnceActiveElementProperty);
        if (weakRef != null && weakRef.IsAlive)
        {
            var activeElement = weakRef.Target as DependencyObject;
            // Verify if the element is still in the same visual tree
            if (GetVisualRoot(activeElement) == GetVisualRoot(d))
                return activeElement;
            d.SetValue(ControlTabOnceActiveElementProperty, null);
        }

        return null;
    }

    private static void SetControlTabOnceActiveElement(DependencyObject d, DependencyObject value)
    {
        d.SetValue(ControlTabOnceActiveElementProperty, new WeakReference(value));
    }

    private DependencyObject GetActiveElement(DependencyObject d)
    {
        return _navigationProperty == ControlTabNavigationProperty
            ? GetControlTabOnceActiveElement(d)
            : GetTabOnceActiveElement(d);
    }

    private void SetActiveElement(DependencyObject d, DependencyObject value)
    {
        if (_navigationProperty == TabNavigationProperty)
            SetTabOnceActiveElement(d, value);
        else
            SetControlTabOnceActiveElement(d, value);
    }

    internal static Visual GetVisualRoot(DependencyObject d)
    {
        if (d is Visual or Visual3D)
        {
            var source = PresentationSource.CriticalFromVisual(d);

            if (source != null)
                return source.RootVisual;
        }
        else
        {
            if (d is FrameworkContentElement fce)
                return GetVisualRoot(fce.Parent);
        }

        return null;
    }

    // Coercion for ShowKeyboardCuesProperty
    private static object CoerceShowKeyboardCues(DependencyObject d, object value)
    {
        // Always return true if the user has requested that KeyboardCues always
        // be on (accessibility setting).
        return SystemParameters.KeyboardCues ? BooleanBoxes.TrueBox : value;
    }

    internal event KeyboardFocusChangedEventHandler FocusChanged
    {
        add
        {
            lock (_weakFocusChangedHandlers)
            {
                _weakFocusChangedHandlers.Add(value);
            }
        }
        remove
        {
            lock (_weakFocusChangedHandlers)
            {
                _weakFocusChangedHandlers.Remove(value);
            }
        }
    }

    internal void NotifyFocusChanged(object sender, KeyboardFocusChangedEventArgs e)
    {
        _weakFocusChangedHandlers.Process(
            delegate(object item)
            {
                if (item is KeyboardFocusChangedEventHandler handler) handler(sender, e);
                return false;
            });
    }


    public static void SetTabIndex(DependencyObject element, int index)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TabIndexProperty, index);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static int GetTabIndex(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return GetTabIndexHelper(element);
    }

    public static void SetIsTabStop(DependencyObject element, bool isTabStop)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsTabStopProperty, BooleanBoxes.Box(isTabStop));
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsTabStop(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsTabStopProperty);
    }

    public static void SetTabNavigation(DependencyObject element, KeyboardNavigationMode mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TabNavigationProperty, mode);
    }

    [CustomCategory("Accessibility")]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static KeyboardNavigationMode GetTabNavigation(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (KeyboardNavigationMode)element.GetValue(TabNavigationProperty);
    }

    public static void SetControlTabNavigation(DependencyObject element, KeyboardNavigationMode mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ControlTabNavigationProperty, mode);
    }

    [CustomCategory("Accessibility")]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static KeyboardNavigationMode GetControlTabNavigation(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (KeyboardNavigationMode)element.GetValue(ControlTabNavigationProperty);
    }

    public static void SetDirectionalNavigation(DependencyObject element, KeyboardNavigationMode mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DirectionalNavigationProperty, mode);
    }

    [CustomCategory("Accessibility")]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static KeyboardNavigationMode GetDirectionalNavigation(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (KeyboardNavigationMode)element.GetValue(DirectionalNavigationProperty);
    }

    public static void SetAcceptsReturn(DependencyObject element, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(AcceptsReturnProperty, BooleanBoxes.Box(enabled));
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetAcceptsReturn(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(AcceptsReturnProperty);
    }

    private static bool IsValidKeyNavigationMode(object o)
    {
        var value = (KeyboardNavigationMode)o;
        return value is KeyboardNavigationMode.Contained
            or KeyboardNavigationMode.Continue
            or KeyboardNavigationMode.Cycle
            or KeyboardNavigationMode.None
            or KeyboardNavigationMode.Once
            or KeyboardNavigationMode.Local;
    }

    internal static UIElement GetParentUIElementFromContentElement(ContentElement ce)
    {
        IContentHost ichParent = null;
        return GetParentUIElementFromContentElement(ce, ref ichParent);
    }

    internal static UIElement GetParentUIElementFromContentElement(ContentElement ce, ref IContentHost ichParent)
    {
        if (ce == null)
            return null;

        var ich = ContentHostHelper.FindContentHost(ce);
        ichParent ??= ich;

        if (ich is DependencyObject parent)
        {
            // Case 1: UIElement
            // return the element
            if (parent is UIElement eParent)
                return eParent;

            // Case 2: Visual
            // Walk up the visual tree until we find UIElement
            var visualParent = parent as Visual;
            while (visualParent != null)
            {
                visualParent = VisualTreeHelper.GetParent(visualParent) as Visual;
                if (visualParent is UIElement uielement)
                    return uielement;
            }

            // Case 3: ContentElement
            if (parent is ContentElement ceParent)
                return GetParentUIElementFromContentElement(ceParent, ref ichParent);
        }

        return null;
    }

    internal void HideFocusVisual()
    {
        // Remove the existing focus visual
        if (_focusVisualAdornerCache != null)
        {
            var adornerlayer = VisualTreeHelper.GetParent(_focusVisualAdornerCache) as AdornerLayer;
            adornerlayer?.Remove(_focusVisualAdornerCache);
            _focusVisualAdornerCache = null;
        }
    }

    internal static bool IsKeyboardMostRecentInputDevice()
    {
        return InputManager.Current.MostRecentInputDevice is KeyboardDevice;
    }

    internal static void ShowFocusVisual()
    {
        Current.ShowFocusVisual(Keyboard.FocusedElement as DependencyObject);
    }

    private void ShowFocusVisual(DependencyObject element)
    {
        // Always hide the existing focus visual
        HideFocusVisual();

        // Disable keyboard cues (accesskey underline) if keyboard device is not MostRecentInputDevice
        if (!IsKeyboardMostRecentInputDevice()) EnableKeyboardCues(element, false);

        // Show focus visual if system metric is true or keyboard is used last
        if (AlwaysShowFocusVisual || IsKeyboardMostRecentInputDevice())
        {
            if (element is FrameworkElement fe)
            {
                var adornerlayer = AdornerLayer.GetAdornerLayer(fe);
                if (adornerlayer == null)
                    return;

                var fvs = fe.FocusVisualStyle;

                // WORKAROUND: (Bug 1016350) If FocusVisualStyle is the "default" value
                // then we load the default FocusVisualStyle from ResourceDictionary.
                if (fvs == FrameworkElement.DefaultFocusVisualStyle)
                    fvs = FrameworkElement.FindResourceInternal(fe, null,
                        SystemParameters.FocusVisualStyleKey) as Style;

                if (fvs != null)
                {
                    _focusVisualAdornerCache = new FocusVisualAdorner(fe, fvs);
                    adornerlayer.Add(_focusVisualAdornerCache);
                }
            }
            else // If not FrameworkElement
            {
                if (element is FrameworkContentElement fce)
                {
                    IContentHost parentICH = null;
                    var parentUIElement = GetParentUIElementFromContentElement(fce, ref parentICH);
                    if (parentICH != null && parentUIElement != null)
                    {
                        var adornerlayer = AdornerLayer.GetAdornerLayer(parentUIElement);
                        if (adornerlayer != null)
                        {
                            var fvs = fce.FocusVisualStyle;

                            // WORKAROUND: (Bug 1016350) If FocusVisualStyle is the "default" value
                            // then we load the default FocusVisualStyle from ResourceDictionary.
                            if (fvs == FrameworkElement.DefaultFocusVisualStyle)
                                fvs = FrameworkElement.FindResourceInternal(null, fce,
                                    SystemParameters.FocusVisualStyleKey) as Style;

                            if (fvs != null)
                            {
                                _focusVisualAdornerCache = new FocusVisualAdorner(fce, parentUIElement, parentICH, fvs);
                                adornerlayer.Add(_focusVisualAdornerCache);
                            }
                        }
                    }
                }
            }
        }
    }


    internal static void UpdateFocusedElement(DependencyObject focusTarget)
    {
        var focusScope = FocusManager.GetFocusScope(focusTarget);
        if (focusScope != null && focusScope != focusTarget)
        {
            FocusManager.SetFocusedElement(focusScope, focusTarget as IInputElement);

            // Raise FocusEnterMainFocusScope event
            var visualRoot = GetVisualRoot(focusTarget);
            if (visualRoot != null && focusScope == visualRoot)
                Current.NotifyFocusEnterMainFocusScope(visualRoot, EventArgs.Empty);
        }
    }

    internal void UpdateActiveElement(DependencyObject activeElement)
    {
        // Update TabNavigation = Once groups
        UpdateActiveElement(activeElement, TabNavigationProperty);

        // Update ControlTabNavigation = Once groups
        UpdateActiveElement(activeElement, ControlTabNavigationProperty);
    }

    private void UpdateActiveElement(DependencyObject activeElement, DependencyProperty dp)
    {
        _navigationProperty = dp;
        var container = GetGroupParent(activeElement);
        UpdateActiveElement(container, activeElement, dp);
    }

    internal void UpdateActiveElement(DependencyObject container, DependencyObject activeElement)
    {
        // Update TabNavigation = Once groups
        UpdateActiveElement(container, activeElement, TabNavigationProperty);

        // Update ControlTabNavigation = Once groups
        UpdateActiveElement(container, activeElement, ControlTabNavigationProperty);
    }

    private void UpdateActiveElement(DependencyObject container, DependencyObject activeElement, DependencyProperty dp)
    {
        _navigationProperty = dp;

        if (activeElement == container)
            return;

        // Update ActiveElement only if container has TabNavigation = Once
        if (GetKeyNavigationMode(container) == KeyboardNavigationMode.Once) SetActiveElement(container, activeElement);
    }

    // Called from FrameworkElement.MoveFocus
    internal bool Navigate(DependencyObject currentElement, TraversalRequest request)
    {
        return Navigate(currentElement, request, Keyboard.Modifiers);
    }

    // Navigate needs the extra fromProcessInputTabKey parameter to know if this call is coming directly from a keyboard tab key ProcessInput call
    // so it can return false and let the key message go unhandled, we don't want to do this if Navigate was called by MoveFocus, or recursively.
    private bool Navigate(DependencyObject currentElement, TraversalRequest request, ModifierKeys modifierKeys,
        bool fromProcessInputTabKey = false)
    {
        return Navigate(currentElement, request, modifierKeys, null, fromProcessInputTabKey);
    }

    private bool Navigate(DependencyObject currentElement, TraversalRequest request, ModifierKeys modifierKeys,
        DependencyObject firstElement, bool fromProcessInputTabKey = false)
    {
        Debug.Assert(currentElement != null, "currentElement should not be null");
        DependencyObject nextTab = null;
        IKeyboardInputSink inputSink = null;

        switch (request.FocusNavigationDirection)
        {
            case FocusNavigationDirection.Next:
                _navigationProperty = (modifierKeys & ModifierKeys.Control) == ModifierKeys.Control
                    ? ControlTabNavigationProperty
                    : TabNavigationProperty;
                nextTab = GetNextTab(currentElement, GetGroupParent(currentElement, true /*includeCurrent*/), false);
                break;

            case FocusNavigationDirection.Previous:
                _navigationProperty = (modifierKeys & ModifierKeys.Control) == ModifierKeys.Control
                    ? ControlTabNavigationProperty
                    : TabNavigationProperty;
                nextTab = GetPrevTab(currentElement, null, false);
                break;

            case FocusNavigationDirection.First:
                _navigationProperty = (modifierKeys & ModifierKeys.Control) == ModifierKeys.Control
                    ? ControlTabNavigationProperty
                    : TabNavigationProperty;
                nextTab = GetNextTab(null, currentElement, true);
                break;

            case FocusNavigationDirection.Last:
                _navigationProperty = (modifierKeys & ModifierKeys.Control) == ModifierKeys.Control
                    ? ControlTabNavigationProperty
                    : TabNavigationProperty;
                nextTab = GetPrevTab(null, currentElement, true);
                break;

            case FocusNavigationDirection.Left:
            case FocusNavigationDirection.Right:
            case FocusNavigationDirection.Up:
            case FocusNavigationDirection.Down:
                _navigationProperty = DirectionalNavigationProperty;
                nextTab = GetNextInDirection(currentElement, request.FocusNavigationDirection);
                break;
        }

        // If there are no other tabstops, try to pass focus outside PresentationSource
        if (nextTab == null)
        {
            // If Wrapped is true we should not searach outside this container
            if (request.Wrapped || request.FocusNavigationDirection == FocusNavigationDirection.First ||
                request.FocusNavigationDirection == FocusNavigationDirection.Last)
                return false;

            var shouldCycle = true;
            // Try to navigate outside the PresentationSource
            // Depending on whether this Navigate call came directly from a ProcessInput tab key call,
            // NavigateOutsidePresentationSource may determine that we should not cycle, and instead bubble up the failure to find a next element for focus.
            var navigatedOutside =
                NavigateOutsidePresentationSource(currentElement, request, fromProcessInputTabKey, ref shouldCycle);
            if (navigatedOutside) return true;

            if (shouldCycle && (request.FocusNavigationDirection == FocusNavigationDirection.Next ||
                                request.FocusNavigationDirection == FocusNavigationDirection.Previous))
            {
                // In case focus cannot navigate outside - we should cycle
                var visualRoot = GetVisualRoot(currentElement);
                if (visualRoot != null)
                    return Navigate(visualRoot,
                        new TraversalRequest(request.FocusNavigationDirection == FocusNavigationDirection.Next
                            ? FocusNavigationDirection.First
                            : FocusNavigationDirection.Last));
            }

            return false;
        }

        inputSink = nextTab as IKeyboardInputSink;
        if (inputSink == null)
        {
            // If target element does not support IKeyboardInputSink then we try to set focus
            // In TextBox scenario Focus() return false although the focus is set to TextBox content
            // So we need to verify IsKeyboardFocusWithin property (bugfix 954000)
            var iie = nextTab as IInputElement;
            iie.Focus();

            return iie.IsKeyboardFocusWithin;
        }

        // If target element supports IKeyboardInputSink then we pass the focus there
        var traversed = false;

        if (request.FocusNavigationDirection is FocusNavigationDirection.First or FocusNavigationDirection.Next)
        {
            traversed = inputSink.TabInto(new TraversalRequest(FocusNavigationDirection.First));
        }
        else if (request.FocusNavigationDirection is FocusNavigationDirection.Last or FocusNavigationDirection.Previous)
        {
            traversed = inputSink.TabInto(new TraversalRequest(FocusNavigationDirection.Last));
        }
        else // FocusNavigationDirection
        {
            TraversalRequest tr = new(request.FocusNavigationDirection)
            {
                Wrapped = true
            };
            traversed = inputSink.TabInto(tr);
        }

        // If we fail to navigate into IKeyboardInputSink then move to the next element
        if (!traversed && firstElement != nextTab)
            // Navigate to next element in the tree
            traversed = Navigate(nextTab, request, modifierKeys, firstElement ?? nextTab);

        return traversed;
    }

    private bool NavigateOutsidePresentationSource(DependencyObject currentElement, TraversalRequest request,
        bool fromProcessInput, ref bool shouldCycle)
    {
        if (currentElement is not Visual visual)
        {
            visual = GetParentUIElementFromContentElement(currentElement as ContentElement);
            if (visual == null)
                return false;
        }

        if (PresentationSource.CriticalFromVisual(visual) is IKeyboardInputSink inputSink)
        {
            IKeyboardInputSite ikis = null;
            ikis = inputSink.KeyboardInputSite;

            if (ikis != null && ShouldNavigateOutsidePresentationSource(currentElement, request))
            {
                // Only call into the specialized OnNoMoreTabStops if App context flag is set, 
                // otherwise we call into the regular OnNoMoreTabStops and leave shouldCycle as it is
                if (!AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures)
                    if (ikis is IAvalonAdapter avalonAdapter && fromProcessInput)
                        return avalonAdapter.OnNoMoreTabStops(request, ref shouldCycle);

                return ikis.OnNoMoreTabStops(request);
            }
        }

        return false;
    }

    private bool ShouldNavigateOutsidePresentationSource(DependencyObject currentElement, TraversalRequest request)
    {
        // One should not navigate (directional) outside the
        // presentation source if any of the parent has
        // Contained or Cycle navigation mode.
        if (request.FocusNavigationDirection is FocusNavigationDirection.Left or
            FocusNavigationDirection.Right or
            FocusNavigationDirection.Up or
            FocusNavigationDirection.Down)
        {
            DependencyObject parent = null;

            // The looping should stop as soon as either the GroupParent is
            // null or is currentElement itself.
            while ((parent = GetGroupParent(currentElement)) != null &&
                   parent != currentElement)
            {
                var mode = GetKeyNavigationMode(parent);
                if (mode is KeyboardNavigationMode.Contained or KeyboardNavigationMode.Cycle) return false;
                currentElement = parent;
            }
        }

        return true;
    }

    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        // Call Forwarded
        ProcessInput(e.StagingItem.Input);
    }

    private void TranslateAccelerator(object sender, KeyEventArgs e)
    {
        // Call Forwarded
        ProcessInput(e);
    }

    private void ProcessInput(InputEventArgs inputEventArgs)
    {
        ProcessForMenuMode(inputEventArgs);
        ProcessForUIState(inputEventArgs);

        // Process keyboard navigation for keydown event for Tab,Left,Right,Up,Down keys.
        if (inputEventArgs.RoutedEvent != Keyboard.KeyDownEvent)
            return;

        var keyEventArgs = (KeyEventArgs)inputEventArgs;
        if (keyEventArgs.Handled)
            return;

        var sourceElement = keyEventArgs.OriginalSource as DependencyObject;

        // For Keyboard Interop with Avalon-inside-Avalon via HwndHost.
        // In Keyboard interop, the target (called OriginalSource here) is "forced"
        // to point at the HwndHost containing the Hwnd with focus.  This allows
        // us to tunnel/bubble the keystroke across the outer HwndSource to the
        // child hwnd that has focus.  (see HwndSource.TranslateAccelerator)
        // But this "forced" target is wrong for Tab Navigation; eg. tabbing
        // across an inner avalon under the HwndHost.   For that we need the
        // real original target element, which we happen to find in KeyboardDevice.Target.
        //
        // sourceElement and innerElement I don't expect will ever be different
        // except in this case.  And I added a check that the "forced" target
        // is an HwndHost for good measure.
        if (keyEventArgs.KeyboardDevice.Target is DependencyObject innerElement && sourceElement != innerElement)
            if (sourceElement is HwndHost)
                sourceElement = innerElement;

        // When nothing has focus - we should start from the root of the visual tree
        if (sourceElement == null)
        {
            if (keyEventArgs.UnsafeInputSource is not HwndSource hwndSource)
                return;

            sourceElement = hwndSource.RootVisual;
            if (sourceElement == null)
                return;
        }

        // Focus visual support
        switch (GetRealKey(keyEventArgs))
        {
            case Key.LeftAlt:
            case Key.RightAlt:
                ShowFocusVisual();
                EnableKeyboardCues(sourceElement, true);
                break;
            case Key.Tab:
            case Key.Right:
            case Key.Left:
            case Key.Up:
            case Key.Down:
                ShowFocusVisual();
                break;
        }

        keyEventArgs.Handled = Navigate(sourceElement, keyEventArgs.Key, keyEventArgs.KeyboardDevice.Modifiers, true);
    }

    internal static void EnableKeyboardCues(DependencyObject element, bool enable)
    {
        if (element is not Visual visual)
        {
            visual = GetParentUIElementFromContentElement(element as ContentElement);
            if (visual == null)
                return;
        }

        var rootVisual = GetVisualRoot(visual);
        rootVisual?.SetValue(ShowKeyboardCuesProperty, enable ? BooleanBoxes.TrueBox : BooleanBoxes.FalseBox);
    }

    internal static FocusNavigationDirection KeyToTraversalDirection(Key key)
    {
        return key switch
        {
            Key.Left => FocusNavigationDirection.Left,
            Key.Right => FocusNavigationDirection.Right,
            Key.Up => FocusNavigationDirection.Up,
            Key.Down => FocusNavigationDirection.Down,
            _ => throw new NotSupportedException()
        };
    }

    internal DependencyObject PredictFocusedElement(DependencyObject sourceElement, FocusNavigationDirection direction)
    {
        return PredictFocusedElement(sourceElement, direction, /*treeViewNavigation*/ false);
    }

    internal DependencyObject PredictFocusedElement(DependencyObject sourceElement, FocusNavigationDirection direction,
        bool treeViewNavigation)
    {
        return PredictFocusedElement(sourceElement, direction, treeViewNavigation, true);
    }

    internal DependencyObject PredictFocusedElement(DependencyObject sourceElement,
        FocusNavigationDirection direction,
        bool treeViewNavigation,
        bool considerDescendants)
    {
        if (sourceElement == null) return null;

        _navigationProperty = DirectionalNavigationProperty;
        _verticalBaseline = BASELINE_DEFAULT;
        _horizontalBaseline = BASELINE_DEFAULT;
        return GetNextInDirection(sourceElement, direction, treeViewNavigation, considerDescendants);
    }

    internal DependencyObject PredictFocusedElementAtViewportEdge(
        DependencyObject sourceElement,
        FocusNavigationDirection direction,
        bool treeViewNavigation,
        FrameworkElement viewportBoundsElement,
        DependencyObject container)
    {
        try
        {
            _containerHashtable.Clear();

            return PredictFocusedElementAtViewportEdgeRecursive(
                sourceElement,
                direction,
                treeViewNavigation,
                viewportBoundsElement,
                container);
        }
        finally
        {
            _containerHashtable.Clear();
        }
    }

    private DependencyObject PredictFocusedElementAtViewportEdgeRecursive(
        DependencyObject sourceElement,
        FocusNavigationDirection direction,
        bool treeViewNavigation,
        FrameworkElement viewportBoundsElement,
        DependencyObject container)
    {
        _navigationProperty = DirectionalNavigationProperty;
        _verticalBaseline = BASELINE_DEFAULT;
        _horizontalBaseline = BASELINE_DEFAULT;

        if (container == null)
        {
            container = GetGroupParent(sourceElement);
            Debug.Assert(container != null, "container cannot be null");
        }

        // If we get to the tree root, return null
        if (container == sourceElement)
            return null;

        if (IsEndlessLoop(sourceElement, container))
            return null;

        var result = FindElementAtViewportEdge(sourceElement,
            viewportBoundsElement,
            container,
            direction,
            treeViewNavigation);

        if (result != null)
        {
            if (IsElementEligible(result, treeViewNavigation)) return result;

            var groupResult = result;

            // Try to find focus inside the element
            // result is not TabStop, which means it is a group
            result = PredictFocusedElementAtViewportEdgeRecursive(
                sourceElement,
                direction,
                treeViewNavigation,
                viewportBoundsElement,
                result);
            if (result != null) return result;

            result = PredictFocusedElementAtViewportEdgeRecursive(
                groupResult,
                direction,
                treeViewNavigation,
                viewportBoundsElement,
                null);
        }

        return result;
    }

    internal bool Navigate(DependencyObject sourceElement, Key key, ModifierKeys modifiers,
        bool fromProcessInput = false)
    {
        var success = false;

        switch (key)
        {
            // Logical (Tab) navigation
            case Key.Tab:
                success = Navigate(sourceElement,
                    new TraversalRequest((modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
                        ? FocusNavigationDirection.Previous
                        : FocusNavigationDirection.Next), modifiers, fromProcessInput);
                break;

            case Key.Right:
                success = Navigate(sourceElement, new TraversalRequest(FocusNavigationDirection.Right), modifiers);
                break;

            case Key.Left:
                success = Navigate(sourceElement, new TraversalRequest(FocusNavigationDirection.Left), modifiers);
                break;

            case Key.Up:
                success = Navigate(sourceElement, new TraversalRequest(FocusNavigationDirection.Up), modifiers);
                break;

            case Key.Down:
                success = Navigate(sourceElement, new TraversalRequest(FocusNavigationDirection.Down), modifiers);
                break;
        }

        return success;
    }


    // Filter the visual tree and return true if:
    // 1. visual is visible UIElement
    // 2. visual is visible UIElement3D
    // 3. visual is IContentHost but not UIElementIsland
    // Note: UIElementIsland is a special element that has only one child and should be excluded
    private static bool IsInNavigationTree(DependencyObject visual)
    {
        if (visual is UIElement uiElement && uiElement.IsVisible)
            return true;

        if (visual is IContentHost and not UIElementIsland)
            return true;

        if (visual is UIElement3D uiElement3D && uiElement3D.IsVisible)
            return true;

        return false;
    }

    private DependencyObject GetPreviousSibling(DependencyObject e)
    {
        var parent = GetParent(e);

        // If parent is IContentHost - get next from the enumerator
        if (parent is IContentHost ich)
        {
            IInputElement previousElement = null;
            var enumerator = ich.HostedElements;
            while (enumerator.MoveNext())
            {
                var current = enumerator.Current;
                if (current == e)
                    return previousElement as DependencyObject;

                if (current is UIElement or UIElement3D)
                {
                    previousElement = current;
                }
                else
                {
                    if (current is ContentElement ce && IsTabStop(ce))
                        previousElement = current;
                }
            }

            return null;
        }

        // If parent is UIElement(3D) - return visual sibling
        DependencyObject parentAsUIElement = parent as UIElement;
        parentAsUIElement ??= parent as UIElement3D;
        DependencyObject elementAsVisual = e as Visual;
        elementAsVisual ??= e as Visual3D;

        if (parentAsUIElement != null && elementAsVisual != null)
        {
            var count = VisualTreeHelper.GetChildrenCount(parentAsUIElement);
            DependencyObject prev = null;
            for (var i = 0; i < count; i++)
            {
                var vchild = VisualTreeHelper.GetChild(parentAsUIElement, i);
                if (vchild == elementAsVisual) break;
                if (IsInNavigationTree(vchild))
                    prev = vchild;
            }

            return prev;
        }

        return null;
    }

    private DependencyObject GetNextSibling(DependencyObject e)
    {
        var parent = GetParent(e);

        // If parent is IContentHost - get next from the enumerator
        if (parent is IContentHost ich)
        {
            var enumerator = ich.HostedElements;
            var found = false;
            while (enumerator.MoveNext())
            {
                var current = enumerator.Current;
                if (found)
                {
                    if (current is UIElement or UIElement3D)
                        return current as DependencyObject;
                    if (current is ContentElement ce && IsTabStop(ce))
                        return ce;
                }
                else if (current == e)
                {
                    found = true;
                }
            }
        }
        else
        {
            // If parent is UIElement(3D) - return visual sibling
            DependencyObject parentAsUIElement = parent as UIElement;
            parentAsUIElement ??= parent as UIElement3D;
            DependencyObject elementAsVisual = e as Visual;
            elementAsVisual ??= e as Visual3D;

            if (parentAsUIElement != null && elementAsVisual != null)
            {
                var count = VisualTreeHelper.GetChildrenCount(parentAsUIElement);
                var i = 0;
                //go till itself
                for (; i < count; i++)
                {
                    var vchild = VisualTreeHelper.GetChild(parentAsUIElement, i);
                    if (vchild == elementAsVisual) break;
                }

                i++;
                //search ahead
                for (; i < count; i++)
                {
                    var visual = VisualTreeHelper.GetChild(parentAsUIElement, i);
                    if (IsInNavigationTree(visual))
                        return visual;
                }
            }
        }

        return null;
    }

    // For Control+Tab navigation or TabNavigation when fe is not a FocusScope:
    // Scenarios:
    // 1. UserControl can set its FocusedElement to delegate focus when Tab navigation happens
    // 2. ToolBar or Menu (which have IsFocusScope=true) both have FocusedElement but included only in Control+Tab navigation
    private DependencyObject FocusedElement(DependencyObject e)
    {
        // Focus delegation is enabled only if keyboard focus is outside the container
        if (e is IInputElement iie && !iie.IsKeyboardFocusWithin)
            if (FocusManager.GetFocusedElement(e) is DependencyObject focusedElement)
                if (_navigationProperty == ControlTabNavigationProperty || !IsFocusScope(e))
                {
                    // Verify if focusedElement is a visual descendant of e
                    var visualFocusedElement = focusedElement as Visual;
                    if (visualFocusedElement == null)
                    {
                        if (focusedElement is not Visual3D visual3DFocusedElement)
                        {
                            visualFocusedElement =
                                GetParentUIElementFromContentElement(focusedElement as ContentElement);
                        }
                        else
                        {
                            if (visual3DFocusedElement != e && visual3DFocusedElement.IsDescendantOf(e))
                                return focusedElement;
                        }
                    }

                    if (visualFocusedElement != null && visualFocusedElement != e &&
                        visualFocusedElement.IsDescendantOf(e)) return focusedElement;
                }

        return null;
    }

    // We traverse only UIElement(3D) or ContentElement
    private DependencyObject GetFirstChild(DependencyObject e)
    {
        // If the element has a FocusedElement it should be its first child
        var focusedElement = FocusedElement(e);
        if (focusedElement != null)
            return focusedElement;

        // If the element is IContentHost - return the first child
        if (e is IContentHost ich)
        {
            var enumerator = ich.HostedElements;
            while (enumerator.MoveNext())
            {
                var current = enumerator.Current;
                if (current is UIElement or UIElement3D) return current as DependencyObject;

                if (current is ContentElement ce && IsTabStop(ce))
                    return ce;
            }

            return null;
        }

        // Return the first visible UIElement(3D) or IContentHost
        DependencyObject uiElement = e as UIElement;
        uiElement ??= e as UIElement3D;

        if (uiElement == null ||
            UIElementHelper.IsVisible(uiElement))
        {
            DependencyObject elementAsVisual = e as Visual;
            elementAsVisual ??= e as Visual3D;

            if (elementAsVisual != null)
            {
                var count = VisualTreeHelper.GetChildrenCount(elementAsVisual);
                for (var i = 0; i < count; i++)
                {
                    var visual = VisualTreeHelper.GetChild(elementAsVisual, i);
                    if (IsInNavigationTree(visual))
                        return visual;
                    var firstChild = GetFirstChild(visual);
                    if (firstChild != null)
                        return firstChild;
                }
            }
        }

        // If element is ContentElement for example
        return null;
    }

    private DependencyObject GetLastChild(DependencyObject e)
    {
        // If the element has a FocusedElement it should be its last child
        var focusedElement = FocusedElement(e);
        if (focusedElement != null)
            return focusedElement;

        // If the element is IContentHost - return the last child
        if (e is IContentHost ich)
        {
            var enumerator = ich.HostedElements;
            IInputElement last = null;
            while (enumerator.MoveNext())
            {
                var current = enumerator.Current;
                if (current is UIElement or UIElement3D)
                {
                    last = current;
                }
                else
                {
                    if (current is ContentElement ce && IsTabStop(ce))
                        last = current;
                }
            }

            return last as DependencyObject;
        }

        // Return the last visible UIElement(3D) or IContentHost
        DependencyObject uiElement = e as UIElement;
        uiElement ??= e as UIElement3D;

        if (uiElement == null || UIElementHelper.IsVisible(uiElement))
        {
            DependencyObject elementAsVisual = e as Visual;
            elementAsVisual ??= e as Visual3D;

            if (elementAsVisual != null)
            {
                var count = VisualTreeHelper.GetChildrenCount(elementAsVisual);
                for (var i = count - 1; i >= 0; i--)
                {
                    var visual = VisualTreeHelper.GetChild(elementAsVisual, i);
                    if (IsInNavigationTree(visual))
                        return visual;
                    var lastChild = GetLastChild(visual);
                    if (lastChild != null)
                        return lastChild;
                }
            }
        }

        return null;
    }

    internal static DependencyObject GetParent(DependencyObject e)
    {
        // For Visual - go up the visual parent chain until we find Visual, Visual3D or IContentHost
        if (e is Visual or Visual3D)
        {
            var visual = e;

            while ((visual = VisualTreeHelper.GetParent(visual)) != null)
                // bug here related to movemement when you need to go from a child UI3D
                // and you get a parent Viewport3D
                if (IsInNavigationTree(visual))
                    return visual;
        }
        else
        {
            // For ContentElement - return the host element (which is IContentHost)
            if (e is ContentElement contentElement)
                return ContentHostHelper.FindContentHost(contentElement) as DependencyObject;
        }

        return null;
    }

    /***************************************************************************\
    *
    * GetNextInTree(DependencyObject e, DependencyObject container)
    * Search the subtree with container root; Don't go inside TabGroups
    *
    * Return the next Element in tree in depth order (self-child-sibling).
    *            1
    *           / \
    *          2   5
    *         / \
    *        3   4
    *
    \***************************************************************************/
    private DependencyObject GetNextInTree(DependencyObject e, DependencyObject container)
    {
        Debug.Assert(e != null, "e should not be null");
        Debug.Assert(container != null, "container should not be null");

        DependencyObject result = null;

        if (e == container || !IsGroup(e))
            result = GetFirstChild(e);

        if (result != null || e == container)
            return result;

        var parent = e;
        do
        {
            var sibling = GetNextSibling(parent);
            if (sibling != null)
                return sibling;

            parent = GetParent(parent);
        } while (parent != null && parent != container);

        return null;
    }


    /***************************************************************************\
    *
    * GetPreviousInTree(DependencyObject e, DependencyObject container)
    * Don't go inside TabGroups
    * Return the previous Element in tree in depth order (self-child-sibling).
    *            5
    *           / \
    *          4   1
    *         / \
    *        3   2
    \***************************************************************************/
    private DependencyObject GetPreviousInTree(DependencyObject e, DependencyObject container)
    {
        if (e == container)
            return null;

        var result = GetPreviousSibling(e);

        if (result != null)
        {
            if (IsGroup(result))
                return result;
            return GetLastInTree(result);
        }

        return GetParent(e);
    }

    // Find the last element in the subtree
    private DependencyObject GetLastInTree(DependencyObject container)
    {
        DependencyObject result;
        do
        {
            result = container;
            container = GetLastChild(container);
        } while (container != null && !IsGroup(container));

        if (container != null)
            return container;

        return result;
    }

    private DependencyObject GetGroupParent(DependencyObject e)
    {
        return GetGroupParent(e, false /*includeCurrent*/);
    }

    // Go up thru the parent chain until we find TabNavigation != Continue
    // In case all parents are Continue then return the root
    private DependencyObject GetGroupParent(DependencyObject e, bool includeCurrent)
    {
        Debug.Assert(e != null, "e cannot be null");

        var result = e; // Keep the last non null element

        // If we don't want to include the current element,
        // start at the parent of the element.  If the element
        // is the root, then just return it as the group parent.
        if (!includeCurrent)
        {
            result = e;
            e = GetParent(e);
            if (e == null) return result;
        }

        while (e != null)
        {
            if (IsGroup(e))
                return e;

            result = e;
            e = GetParent(e);
        }

        return result;
    }


    private bool IsTabStop(DependencyObject e)
    {
        if (e is FrameworkElement fe)
            return
                fe.Focusable
                && (bool)fe.GetValue(IsTabStopProperty)
                && fe.IsEnabled
                && fe.IsVisible;

        return e is FrameworkContentElement fce && fce.Focusable && (bool)fce.GetValue(IsTabStopProperty) &&
               fce.IsEnabled;
    }

    private bool IsGroup(DependencyObject e)
    {
        return GetKeyNavigationMode(e) != KeyboardNavigationMode.Continue;
    }

    internal bool IsFocusableInternal(DependencyObject element)
    {
        if (element is UIElement uie) return uie.Focusable && uie.IsEnabled && uie.IsVisible;

        if (element is ContentElement ce) return ce != null && ce.Focusable && ce.IsEnabled;

        return false;
    }

    private bool IsElementEligible(DependencyObject element, bool treeViewNavigation)
    {
        if (treeViewNavigation) return element is TreeViewItem && IsFocusableInternal(element);

        return IsTabStop(element);
    }

    private bool IsGroupElementEligible(DependencyObject element, bool treeViewNavigation)
    {
        if (treeViewNavigation) return element is TreeViewItem && IsFocusableInternal(element);

        return IsTabStopOrGroup(element);
    }

    private KeyboardNavigationMode GetKeyNavigationMode(DependencyObject e)
    {
        return (KeyboardNavigationMode)e.GetValue(_navigationProperty);
    }

    private bool IsTabStopOrGroup(DependencyObject e)
    {
        return IsTabStop(e) || IsGroup(e);
    }

    private static int GetTabIndexHelper(DependencyObject d)
    {
        return (int)d.GetValue(TabIndexProperty);
    }


    // Find the element with highest priority (lowest index) inside the group
    internal DependencyObject GetFirstTabInGroup(DependencyObject container)
    {
        DependencyObject firstTabElement = null;
        var minIndexFirstTab = int.MinValue;

        var currElement = container;
        while ((currElement = GetNextInTree(currElement, container)) != null)
            if (IsTabStopOrGroup(currElement))
            {
                var currPriority = GetTabIndexHelper(currElement);

                if (currPriority < minIndexFirstTab || firstTabElement == null)
                {
                    minIndexFirstTab = currPriority;
                    firstTabElement = currElement;
                }
            }

        return firstTabElement;
    }

    // Find the element with the same TabIndex after the current element
    private DependencyObject GetNextTabWithSameIndex(DependencyObject e, DependencyObject container)
    {
        var elementTabPriority = GetTabIndexHelper(e);
        var currElement = e;
        while ((currElement = GetNextInTree(currElement, container)) != null)
            if (IsTabStopOrGroup(currElement) && GetTabIndexHelper(currElement) == elementTabPriority)
                return currElement;

        return null;
    }

    // Find the element with the next TabIndex after the current element
    private DependencyObject GetNextTabWithNextIndex(DependencyObject e, DependencyObject container,
        KeyboardNavigationMode tabbingType)
    {
        // Find the next min index in the tree
        // min (index>currentTabIndex)
        DependencyObject nextTabElement = null;
        DependencyObject firstTabElement = null;
        var minIndexFirstTab = int.MinValue;
        var minIndex = int.MinValue;
        var elementTabPriority = GetTabIndexHelper(e);

        var currElement = container;
        while ((currElement = GetNextInTree(currElement, container)) != null)
            if (IsTabStopOrGroup(currElement))
            {
                var currPriority = GetTabIndexHelper(currElement);
                if (currPriority > elementTabPriority)
                    if (currPriority < minIndex || nextTabElement == null)
                    {
                        minIndex = currPriority;
                        nextTabElement = currElement;
                    }

                if (currPriority < minIndexFirstTab || firstTabElement == null)
                {
                    minIndexFirstTab = currPriority;
                    firstTabElement = currElement;
                }
            }

        // Cycle groups: if not found - return first element
        if (tabbingType == KeyboardNavigationMode.Cycle && nextTabElement == null)
            nextTabElement = firstTabElement;

        return nextTabElement;
    }

    private DependencyObject GetNextTabInGroup(DependencyObject e, DependencyObject container,
        KeyboardNavigationMode tabbingType)
    {
        // None groups: Tab navigation is not supported
        if (tabbingType == KeyboardNavigationMode.None)
            return null;

        // e == null or e == container -> return the first TabStopOrGroup
        if (e == null || e == container) return GetFirstTabInGroup(container);

        if (tabbingType == KeyboardNavigationMode.Once)
            return null;

        var nextTabElement = GetNextTabWithSameIndex(e, container);
        if (nextTabElement != null)
            return nextTabElement;

        return GetNextTabWithNextIndex(e, container, tabbingType);
    }

    private DependencyObject GetNextTab(DependencyObject e, DependencyObject container, bool goDownOnly)
    {
        Debug.Assert(container != null, "container should not be null");

        var tabbingType = GetKeyNavigationMode(container);

        if (e == null)
        {
            if (IsTabStop(container))
                return container;

            // Using ActiveElement if set
            var activeElement = GetActiveElement(container);
            if (activeElement != null)
                return GetNextTab(null, activeElement, true);
        }
        else
        {
            if (tabbingType is KeyboardNavigationMode.Once or KeyboardNavigationMode.None)
                if (container != e)
                {
                    if (goDownOnly)
                        return null;
                    var parentContainer = GetGroupParent(container);
                    return GetNextTab(container, parentContainer, goDownOnly);
                }
        }

        // All groups
        DependencyObject loopStartElement = null;
        var nextTabElement = e;
        var currentTabbingType = tabbingType;

        // Search down inside the container
        while ((nextTabElement = GetNextTabInGroup(nextTabElement, container, currentTabbingType)) != null)
        {
            Debug.Assert(IsTabStopOrGroup(nextTabElement), "nextTabElement should be IsTabStop or group");

            // Avoid the endless loop here for Cycle groups
            if (loopStartElement == nextTabElement)
                break;
            loopStartElement ??= nextTabElement;

            var firstTabElementInside = GetNextTab(null, nextTabElement, true);
            if (firstTabElementInside != null)
                return firstTabElementInside;

            // If we want to continue searching inside the Once groups, we should change the navigation mode
            if (currentTabbingType == KeyboardNavigationMode.Once)
                currentTabbingType = KeyboardNavigationMode.Contained;
        }

        // If there is no next element in the group (nextTabElement == null)

        // Search up in the tree if allowed
        // consider: Use original tabbingType instead of currentTabbingType
        if (!goDownOnly && currentTabbingType != KeyboardNavigationMode.Contained && GetParent(container) != null)
            return GetNextTab(container, GetGroupParent(container), false);

        return null;
    }


    internal DependencyObject GetLastTabInGroup(DependencyObject container)
    {
        DependencyObject lastTabElement = null;
        var maxIndexFirstTab = int.MaxValue;
        var currElement = GetLastInTree(container);
        while (currElement != null && currElement != container)
        {
            if (IsTabStopOrGroup(currElement))
            {
                var currPriority = GetTabIndexHelper(currElement);

                if (currPriority > maxIndexFirstTab || lastTabElement == null)
                {
                    maxIndexFirstTab = currPriority;
                    lastTabElement = currElement;
                }
            }

            currElement = GetPreviousInTree(currElement, container);
        }

        return lastTabElement;
    }

    // Look for element with the same TabIndex before the current element
    private DependencyObject GetPrevTabWithSameIndex(DependencyObject e, DependencyObject container)
    {
        var elementTabPriority = GetTabIndexHelper(e);
        var currElement = GetPreviousInTree(e, container);
        while (currElement != null)
        {
            if (IsTabStopOrGroup(currElement) && GetTabIndexHelper(currElement) == elementTabPriority &&
                currElement != container) return currElement;
            currElement = GetPreviousInTree(currElement, container);
        }

        return null;
    }

    private DependencyObject GetPrevTabWithPrevIndex(DependencyObject e, DependencyObject container,
        KeyboardNavigationMode tabbingType)
    {
        // Find the next max index in the tree
        // max (index<currentTabIndex)
        DependencyObject lastTabElement = null;
        DependencyObject nextTabElement = null;
        var elementTabPriority = GetTabIndexHelper(e);
        var maxIndexFirstTab = int.MaxValue;
        var maxIndex = int.MaxValue;
        var currElement = GetLastInTree(container);
        while (currElement != null)
        {
            if (IsTabStopOrGroup(currElement) && currElement != container)
            {
                var currPriority = GetTabIndexHelper(currElement);
                if (currPriority < elementTabPriority)
                    if (currPriority > maxIndex || nextTabElement == null)
                    {
                        maxIndex = currPriority;
                        nextTabElement = currElement;
                    }

                if (currPriority > maxIndexFirstTab || lastTabElement == null)
                {
                    maxIndexFirstTab = currPriority;
                    lastTabElement = currElement;
                }
            }

            currElement = GetPreviousInTree(currElement, container);
        }

        // Cycle groups: if not found - return first element
        if (tabbingType == KeyboardNavigationMode.Cycle && nextTabElement == null)
            nextTabElement = lastTabElement;

        return nextTabElement;
    }

    private DependencyObject GetPrevTabInGroup(DependencyObject e, DependencyObject container,
        KeyboardNavigationMode tabbingType)
    {
        // None groups: Tab navigation is not supported
        if (tabbingType == KeyboardNavigationMode.None)
            return null;

        // Search the last index inside the group
        if (e == null) return GetLastTabInGroup(container);

        if (tabbingType == KeyboardNavigationMode.Once)
            return null;

        if (e == container)
            return null;

        var nextTabElement = GetPrevTabWithSameIndex(e, container);
        if (nextTabElement != null)
            return nextTabElement;

        return GetPrevTabWithPrevIndex(e, container, tabbingType);
    }

    private DependencyObject GetPrevTab(DependencyObject e, DependencyObject container, bool goDownOnly)
    {
        Debug.Assert(e != null || container != null, "e or container should not be null");

        container ??= GetGroupParent(e);

        var tabbingType = GetKeyNavigationMode(container);

        if (e == null)
        {
            // Using ActiveElement if set
            var activeElement = GetActiveElement(container);
            if (activeElement != null)
                return GetPrevTab(null, activeElement, true);
            // If we Shift+Tab on a container with KeyboardNavigationMode=Once, and ActiveElement is null
            // then we want to go to the fist item (not last) within the container
            if (tabbingType == KeyboardNavigationMode.Once)
            {
                var firstTabElement = GetNextTabInGroup(null, container, tabbingType);
                if (firstTabElement == null)
                {
                    if (IsTabStop(container))
                        return container;
                    if (goDownOnly)
                        return null;

                    return GetPrevTab(container, null, false);
                }

                return GetPrevTab(null, firstTabElement, true);
            }
        }
        else
        {
            if (tabbingType is KeyboardNavigationMode.Once or KeyboardNavigationMode.None)
            {
                if (goDownOnly || container == e)
                    return null;

                // FocusedElement should not be e otherwise we will delegate focus to the same element
                if (IsTabStop(container))
                    return container;

                return GetPrevTab(container, null, false);
            }
        }

        // All groups (except Once) - continue
        DependencyObject loopStartElement = null;
        var nextTabElement = e;

        // Look for element with the same TabIndex before the current element
        while ((nextTabElement = GetPrevTabInGroup(nextTabElement, container, tabbingType)) != null)
        {
            if (nextTabElement == container && tabbingType == KeyboardNavigationMode.Local)
                break;

            // At this point nextTabElement is TabStop or TabGroup
            // In case it is a TabStop only return the element
            if (IsTabStop(nextTabElement) && !IsGroup(nextTabElement))
                return nextTabElement;

            // Avoid the endless loop here
            if (loopStartElement == nextTabElement)
                break;
            loopStartElement ??= nextTabElement;

            // At this point nextTabElement is TabGroup
            var lastTabElementInside = GetPrevTab(null, nextTabElement, true);
            if (lastTabElementInside != null)
                return lastTabElementInside;
        }

        if (tabbingType == KeyboardNavigationMode.Contained)
            return null;

        if (e != container && IsTabStop(container))
            return container;

        // If end of the subtree is reached or there no other elements above
        if (!goDownOnly && GetParent(container) != null) return GetPrevTab(container, null, false);

        return null;
    }


    internal static Rect GetRectangle(DependencyObject element)
    {
        if (element is UIElement uiElement)
        {
            if (!uiElement.IsArrangeValid)
                // Call UpdateLayout if qualifies.
                uiElement.UpdateLayout();

            var rootVisual = GetVisualRoot(uiElement);

            if (rootVisual != null)
            {
                var transform = uiElement.TransformToAncestor(rootVisual);
                var deflateThickness = (Thickness)uiElement.GetValue(DirectionalNavigationMarginProperty);
                var x = -deflateThickness.Left;
                var y = -deflateThickness.Top;
                var width = uiElement.RenderSize.Width + deflateThickness.Left + deflateThickness.Right;
                var height = uiElement.RenderSize.Height + deflateThickness.Top + deflateThickness.Bottom;
                if (width < 0)
                {
                    x = uiElement.RenderSize.Width * 0.5;
                    width = 0d;
                }

                if (height < 0)
                {
                    y = uiElement.RenderSize.Height * 0.5;
                    height = 0d;
                }

                return transform.TransformBounds(new Rect(x, y, width, height));
            }
        }
        else
        {
            if (element is ContentElement ce)
            {
                IContentHost parentICH = null;
                var parentUIElement = GetParentUIElementFromContentElement(ce, ref parentICH);
                if (parentICH != null && parentICH is Visual parent && parentUIElement != null)
                {
                    var rootVisual = GetVisualRoot(parent);
                    if (rootVisual != null)
                    {
                        if (!parentUIElement.IsMeasureValid)
                            // Call UpdateLayout if qualifies.
                            parentUIElement.UpdateLayout();

                        // Note: Here we consider only the fist rectangle
                        // Do we need to consider all of them as one combined rectangle?
                        var rects = parentICH.GetRectangles(ce);
                        var enumerator = rects.GetEnumerator();
                        if (enumerator.MoveNext())
                        {
                            var transform = parent.TransformToAncestor(rootVisual);
                            var rect = enumerator.Current;
                            return transform.TransformBounds(rect);
                        }
                    }
                }
            }
            else
            {
                if (element is UIElement3D uiElement3D)
                {
                    var rootVisual = GetVisualRoot(uiElement3D);
                    var containingVisual2D = VisualTreeHelper.GetContainingVisual2D(uiElement3D);

                    if (rootVisual != null && containingVisual2D != null)
                    {
                        var rectElement = uiElement3D.Visual2DContentBounds;
                        var transform = containingVisual2D.TransformToAncestor(rootVisual);

                        return transform.TransformBounds(rectElement);
                    }
                }
            }
        }

        return Rect.Empty;
    }

    // return the rectangle representing the given element.  Usually this is
    // just GetRectangle(element).  But a TreeViewItem surrounds its children,
    // which produces wrong results.  Instead use a rectangle that excludes
    // the children in the vertical direction, and extends as much as the
    // TreeViewItem in the horizontal direction.
    private Rect GetRepresentativeRectangle(DependencyObject element)
    {
        var rect = GetRectangle(element);
        if (element is TreeViewItem tvi)
        {
            var itemsHost = tvi.ItemsHost;
            if (itemsHost != null && itemsHost.IsVisible)
            {
                var itemsHostRect = GetRectangle(itemsHost);
                if (itemsHostRect != Rect.Empty)
                {
                    bool? placeBeforeChildren = null;

                    // if there's a header, put the representative Rect on
                    // the same side of the children as the header.
                    var header = tvi.TryGetHeaderElement();
                    if (header != null && header != tvi && header.IsVisible)
                    {
                        var headerRect = GetRectangle(header);
                        if (!headerRect.IsEmpty)
                        {
                            if (DoubleUtil.LessThan(headerRect.Top, itemsHostRect.Top))
                                // header starts before children - put rect before
                                // (this is the most common case, used by the default layout)
                                placeBeforeChildren = true;
                            else if (DoubleUtil.GreaterThan(headerRect.Bottom, itemsHostRect.Bottom))
                                // header ends after children - put rect after
                                placeBeforeChildren = false;
                        }
                    }

                    var before = itemsHostRect.Top - rect.Top;
                    var after = rect.Bottom - itemsHostRect.Bottom;

                    // If there is no header, or if the header doesn't extend
                    // past the children, put the representative Rect on
                    // whichever side of the children has more room.
                    // This handles the case where the TVI's template has
                    // content that's not explicitly marked as "header".
                    placeBeforeChildren ??= DoubleUtil.GreaterThanOrClose(before, after);

                    // adjust the rect according to the placement computed above.
                    // Ensure that its height is non-negative, but no taller than the TVI.
                    if (placeBeforeChildren == true)
                    {
                        rect.Height = Math.Min(Math.Max(before, 0.0d), rect.Height);
                    }
                    else
                    {
                        var height = Math.Min(Math.Max(after, 0.0d), rect.Height);
                        rect.Y = rect.Bottom - height;
                        rect.Height = height;
                    }
                }
            }
        }

        return rect;
    }

    // distance between two points
    private double GetDistance(Point p1, Point p2)
    {
        var deltaX = p1.X - p2.X;
        var deltaY = p1.Y - p2.Y;
        return Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
    }

    private double GetPerpDistance(Rect sourceRect, Rect targetRect, FocusNavigationDirection direction)
    {
        return direction switch
        {
            FocusNavigationDirection.Right => targetRect.Left - sourceRect.Left,
            FocusNavigationDirection.Left => sourceRect.Right - targetRect.Right,
            FocusNavigationDirection.Up => sourceRect.Bottom - targetRect.Bottom,
            FocusNavigationDirection.Down => targetRect.Top - sourceRect.Top,
            _ => throw new InvalidEnumArgumentException("direction", (int)direction, typeof(FocusNavigationDirection))
        };
    }

    // Example when moving down:
    // distance between sourceRect.TopLeft (or Y=vertical baseline)
    // and targetRect.TopLeft
    private double GetDistance(Rect sourceRect, Rect targetRect, FocusNavigationDirection direction)
    {
        Point startPoint;
        Point endPoint;
        switch (direction)
        {
            case FocusNavigationDirection.Right:
                startPoint = sourceRect.TopLeft;
                if (_horizontalBaseline != BASELINE_DEFAULT)
                    startPoint.Y = _horizontalBaseline;
                endPoint = targetRect.TopLeft;
                break;

            case FocusNavigationDirection.Left:
                startPoint = sourceRect.TopRight;
                if (_horizontalBaseline != BASELINE_DEFAULT)
                    startPoint.Y = _horizontalBaseline;
                endPoint = targetRect.TopRight;
                break;

            case FocusNavigationDirection.Up:
                startPoint = sourceRect.BottomLeft;
                if (_verticalBaseline != BASELINE_DEFAULT)
                    startPoint.X = _verticalBaseline;
                endPoint = targetRect.BottomLeft;
                break;

            case FocusNavigationDirection.Down:
                startPoint = sourceRect.TopLeft;
                if (_verticalBaseline != BASELINE_DEFAULT)
                    startPoint.X = _verticalBaseline;
                endPoint = targetRect.TopLeft;
                break;

            default:
                throw new InvalidEnumArgumentException("direction", (int)direction, typeof(FocusNavigationDirection));
        }

        return GetDistance(startPoint, endPoint);
    }

    // Example when moving down:
    // true if the top of the toRect is below the bottom of fromRect
    private bool IsInDirection(Rect fromRect, Rect toRect, FocusNavigationDirection direction)
    {
        return direction switch
        {
            FocusNavigationDirection.Right => DoubleUtil.LessThanOrClose(fromRect.Right, toRect.Left),
            FocusNavigationDirection.Left => DoubleUtil.GreaterThanOrClose(fromRect.Left, toRect.Right),
            FocusNavigationDirection.Up => DoubleUtil.GreaterThanOrClose(fromRect.Top, toRect.Bottom),
            FocusNavigationDirection.Down => DoubleUtil.LessThanOrClose(fromRect.Bottom, toRect.Top),
            _ => throw new InvalidEnumArgumentException("direction", (int)direction, typeof(FocusNavigationDirection))
        };
    }

    // The element is focus scope if IsFocusScope is true or it is the visual tree root
    private bool IsFocusScope(DependencyObject e)
    {
        return FocusManager.GetIsFocusScope(e) || GetParent(e) == null;
    }

    private bool IsAncestorOf(DependencyObject sourceElement, DependencyObject targetElement)
    {
        if (sourceElement is not Visual sourceVisual || targetElement is not Visual targetVisual)
            return false;

        return sourceVisual.IsAncestorOf(targetVisual);
    }

    // this is like the previous method, except it works when targetElement is
    // a ContentElement (e.g. Hyperlink).  "Works" means it gives results consistent
    // with the tree navigation methods GetParent, Get*Child, Get*Sibling.
    // [It might be correct to have only one method - this one - but we need
    // to keep the existing calls to the previous method around for compat.]
    internal bool IsAncestorOfEx(DependencyObject sourceElement, DependencyObject targetElement)
    {
        Debug.Assert(sourceElement != null, "sourceElement must not be null");

        while (targetElement != null && targetElement != sourceElement) targetElement = GetParent(targetElement);

        return targetElement == sourceElement;
    }

    // Example: When moving down:
    // Range is the sourceRect width extended to the vertical baseline
    // targetRect.Top > sourceRect.Top (target is below the source)
    // targetRect.Right > sourceRect.Left || targetRect.Left < sourceRect.Right
    private bool IsInRange(DependencyObject sourceElement, DependencyObject targetElement, Rect sourceRect,
        Rect targetRect, FocusNavigationDirection direction, double startRange, double endRange)
    {
        switch (direction)
        {
            case FocusNavigationDirection.Right:
            case FocusNavigationDirection.Left:
                if (_horizontalBaseline != BASELINE_DEFAULT)
                {
                    startRange = Math.Min(startRange, _horizontalBaseline);
                    endRange = Math.Max(endRange, _horizontalBaseline);
                }

                if (DoubleUtil.GreaterThan(targetRect.Bottom, startRange) &&
                    DoubleUtil.LessThan(targetRect.Top, endRange))
                {
                    // If there is no sourceElement - checking the range is enough
                    if (sourceElement == null)
                        return true;

                    if (direction == FocusNavigationDirection.Right)
                        return DoubleUtil.GreaterThan(targetRect.Left, sourceRect.Left) ||
                               (DoubleUtil.AreClose(targetRect.Left, sourceRect.Left) &&
                                IsAncestorOfEx(sourceElement, targetElement));
                    return DoubleUtil.LessThan(targetRect.Right, sourceRect.Right) ||
                           (DoubleUtil.AreClose(targetRect.Right, sourceRect.Right) &&
                            IsAncestorOfEx(sourceElement, targetElement));
                }

                break;

            case FocusNavigationDirection.Up:
            case FocusNavigationDirection.Down:
                if (_verticalBaseline != BASELINE_DEFAULT)
                {
                    startRange = Math.Min(startRange, _verticalBaseline);
                    endRange = Math.Max(endRange, _verticalBaseline);
                }

                if (DoubleUtil.GreaterThan(targetRect.Right, startRange) &&
                    DoubleUtil.LessThan(targetRect.Left, endRange))
                {
                    // If there is no sourceElement - checking the range is enough
                    if (sourceElement == null)
                        return true;

                    if (direction == FocusNavigationDirection.Down)
                        return DoubleUtil.GreaterThan(targetRect.Top, sourceRect.Top) ||
                               (DoubleUtil.AreClose(targetRect.Top, sourceRect.Top) &&
                                IsAncestorOfEx(sourceElement, targetElement));
                    return DoubleUtil.LessThan(targetRect.Bottom, sourceRect.Bottom) ||
                           (DoubleUtil.AreClose(targetRect.Bottom, sourceRect.Bottom) &&
                            IsAncestorOfEx(sourceElement, targetElement));
                }

                break;

            default:
                throw new InvalidEnumArgumentException("direction", (int)direction, typeof(FocusNavigationDirection));
        }

        return false;
    }

    private DependencyObject GetNextInDirection(DependencyObject sourceElement, FocusNavigationDirection direction)
    {
        return GetNextInDirection(sourceElement, direction, /*treeViewNavigation*/ false);
    }

    private DependencyObject GetNextInDirection(DependencyObject sourceElement, FocusNavigationDirection direction,
        bool treeViewNavigation)
    {
        return GetNextInDirection(sourceElement, direction, treeViewNavigation, true);
    }

    private DependencyObject GetNextInDirection(DependencyObject sourceElement,
        FocusNavigationDirection direction,
        bool treeViewNavigation,
        bool considerDescendants)
    {
        _containerHashtable.Clear();
        var targetElement = MoveNext(sourceElement, null, direction, BASELINE_DEFAULT, BASELINE_DEFAULT,
            treeViewNavigation, considerDescendants);

        if (targetElement != null)
        {
            if (sourceElement is UIElement sourceUIElement)
            {
                sourceUIElement.RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent,
                    new KeyboardFocusChangedEventHandler(_LostFocus));
            }
            else
            {
                var sourceContentElement = sourceElement as ContentElement;
                sourceContentElement?.RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent,
                    new KeyboardFocusChangedEventHandler(_LostFocus));
            }

            if (targetElement is not UIElement targetUIElement)
            {
                targetUIElement = GetParentUIElementFromContentElement(targetElement as ContentElement);
            }
            else
            {
                var targetContentElement = targetElement as ContentElement;
                // When Focus is changed we need to reset the base line
                targetContentElement?.AddHandler(Keyboard.PreviewLostKeyboardFocusEvent,
                    new KeyboardFocusChangedEventHandler(_LostFocus), true);
            }

            if (targetUIElement != null)
            {
                // When layout is changed we need to reset the base line
                // Set up a layout invalidation listener.
                targetUIElement.LayoutUpdated += OnLayoutUpdated;

                // When Focus is changed we need to reset the base line
                if (targetElement == targetUIElement)
                    targetUIElement.AddHandler(Keyboard.PreviewLostKeyboardFocusEvent,
                        new KeyboardFocusChangedEventHandler(_LostFocus), true);
            }
        }

        _containerHashtable.Clear();
        return targetElement;
    }

    // LayoutUpdated handler.
    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        var uiElement = sender as UIElement;
        // Disconnect the layout listener.
        uiElement?.LayoutUpdated -= OnLayoutUpdated;

        _verticalBaseline = BASELINE_DEFAULT;
        _horizontalBaseline = BASELINE_DEFAULT;
    }

    private void _LostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _verticalBaseline = BASELINE_DEFAULT;
        _horizontalBaseline = BASELINE_DEFAULT;

        if (sender is UIElement)
            ((UIElement)sender).RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(_LostFocus));
        else if (sender is ContentElement)
            ((ContentElement)sender).RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(_LostFocus));
    }

    private bool IsEndlessLoop(DependencyObject element, DependencyObject container)
    {
        var elementObject = element != null ? element : _fakeNull;

        // If entry exists then we have endless loop
        if (_containerHashtable[container] is Hashtable elementTable)
        {
            if (elementTable[elementObject] != null)
                return true;
        }
        else
        {
            // Adding the entry to the collection
            elementTable = new Hashtable(10);
            _containerHashtable[container] = elementTable;
        }

        elementTable[elementObject] = BooleanBoxes.TrueBox;
        return false;
    }

    private void ResetBaseLines(double value, bool horizontalDirection)
    {
        if (horizontalDirection)
        {
            _verticalBaseline = BASELINE_DEFAULT;
            if (_horizontalBaseline == BASELINE_DEFAULT)
                _horizontalBaseline = value;
        }
        else // vertical direction
        {
            _horizontalBaseline = BASELINE_DEFAULT;
            if (_verticalBaseline == BASELINE_DEFAULT)
                _verticalBaseline = value;
        }
    }

    private DependencyObject FindNextInDirection(DependencyObject sourceElement,
        Rect sourceRect,
        DependencyObject container,
        FocusNavigationDirection direction,
        double startRange,
        double endRange,
        bool treeViewNavigation,
        bool considerDescendants) // when false, descendants of sourceElement are not candidates
    {
        DependencyObject result = null;
        var resultRect = Rect.Empty;
        var resultScore = 0d;
        var searchInsideContainer = sourceElement == null;
        var currElement = container;
        while ((currElement = GetNextInTree(currElement, container)) != null)
            if (currElement != sourceElement &&
                IsGroupElementEligible(currElement, treeViewNavigation))
            {
                var currentRect = GetRepresentativeRectangle(currElement);

                // Consider the current element as a result candidate only if its layout is valid.
                if (currentRect != Rect.Empty)
                {
                    var isInDirection = IsInDirection(sourceRect, currentRect, direction);
                    var isInRange = IsInRange(sourceElement, currElement, sourceRect, currentRect, direction,
                        startRange, endRange);
                    if (searchInsideContainer || isInDirection || isInRange)
                    {
                        var score = isInRange
                            ? GetPerpDistance(sourceRect, currentRect, direction)
                            : GetDistance(sourceRect, currentRect, direction);

                        if (double.IsNaN(score)) continue;

                        // Keep the first element in the result
                        if (result == null &&
                            (considerDescendants || !IsAncestorOfEx(sourceElement, currElement)))
                        {
                            result = currElement;
                            resultRect = currentRect;
                            resultScore = score;
                        }
                        else if ((DoubleUtil.LessThan(score, resultScore) || (DoubleUtil.AreClose(score, resultScore) &&
                                                                              GetDistance(sourceRect, resultRect,
                                                                                  direction) > GetDistance(sourceRect,
                                                                                  currentRect, direction)))
                                 && (considerDescendants || !IsAncestorOfEx(sourceElement, currElement)))
                        {
                            result = currElement;
                            resultRect = currentRect;
                            resultScore = score;
                        }
                    }
                }
            }

        return result;
    }

    private DependencyObject MoveNext(DependencyObject sourceElement,
        DependencyObject container,
        FocusNavigationDirection direction,
        double startRange,
        double endRange,
        bool treeViewNavigation,
        bool considerDescendants)
    {
        Debug.Assert(!(sourceElement == null && container == null), "Both sourceElement and container cannot be null");

        if (container == null)
        {
            container = GetGroupParent(sourceElement);
            Debug.Assert(container != null, "container cannot be null");
        }

        // If we get to the tree root, return null
        if (container == sourceElement)
            return null;

        if (IsEndlessLoop(sourceElement, container))
            return null;

        var mode = GetKeyNavigationMode(container);
        var searchInsideContainer = sourceElement == null;

        // Don't navigate inside None containers
        if (mode == KeyboardNavigationMode.None && searchInsideContainer)
            return null;

        var sourceRect = searchInsideContainer
            ? GetRectangle(container)
            : GetRepresentativeRectangle(sourceElement);
        var horizontalDirection = direction is FocusNavigationDirection.Right or FocusNavigationDirection.Left;

        // Reset the baseline when we change the direction
        ResetBaseLines(horizontalDirection ? sourceRect.Top : sourceRect.Left, horizontalDirection);

        // If range is not set - use source rect
        if (startRange == BASELINE_DEFAULT || endRange == BASELINE_DEFAULT)
        {
            startRange = horizontalDirection ? sourceRect.Top : sourceRect.Left;
            endRange = horizontalDirection ? sourceRect.Bottom : sourceRect.Right;
        }

        // Navigate outside the container
        if (mode == KeyboardNavigationMode.Once && !searchInsideContainer)
            return MoveNext(container, null, direction, startRange, endRange, treeViewNavigation, true);

        var result = FindNextInDirection(sourceElement, sourceRect, container, direction, startRange, endRange,
            treeViewNavigation, considerDescendants);

        // If there is no next element in current container
        if (result == null)
            return mode switch
            {
                KeyboardNavigationMode.Cycle => MoveNext(null, container, direction, startRange, endRange,
                    treeViewNavigation, true),
                KeyboardNavigationMode.Contained => null,
                // Continue, Once, None, Local - search outside the container
                _ => MoveNext(container, null, direction, startRange, endRange, treeViewNavigation, true)
            };

        if (IsElementEligible(result, treeViewNavigation))
            return result;

        // Using ActiveElement if set
        var activeElement = GetActiveElementChain(result, treeViewNavigation);
        if (activeElement != null)
            return activeElement;

        // Try to find focus inside the element
        // result is not TabStop, which means it is a group
        var insideElement = MoveNext(null, result, direction, startRange, endRange, treeViewNavigation, true);
        if (insideElement != null)
            return insideElement;

        return MoveNext(result, null, direction, startRange, endRange, treeViewNavigation, true);
    }

    private DependencyObject GetActiveElementChain(DependencyObject element, bool treeViewNavigation)
    {
        DependencyObject validActiveElement = null;
        var activeElement = element;
        while ((activeElement = GetActiveElement(activeElement)) != null)
            if (IsElementEligible(activeElement, treeViewNavigation))
                validActiveElement = activeElement;

        return validActiveElement;
    }


    private DependencyObject FindElementAtViewportEdge(
        DependencyObject sourceElement,
        FrameworkElement viewportBoundsElement,
        DependencyObject container,
        FocusNavigationDirection direction,
        bool treeViewNavigation)
    {
        Rect sourceRect = new(0, 0, 0, 0);
        if (sourceElement != null)
        {
            // Find sourceElement's position wrt viewport.
            var sourceElementPosition = ItemsControl.GetElementViewportPosition(viewportBoundsElement,
                ItemsControl.TryGetTreeViewItemHeader(sourceElement) as UIElement,
                direction,
                false /*fullyVisible*/,
                out sourceRect);
            if (sourceElementPosition == ElementViewportPosition.None) sourceRect = new Rect(0, 0, 0, 0);
        }

        DependencyObject result = null;
        var resultDirectionScore = double.NegativeInfinity;
        var resultRangeScore = double.NegativeInfinity;

        DependencyObject partialResult = null;
        var partialResultDirectionScore = double.NegativeInfinity;
        var partialResultRangeScore = double.NegativeInfinity;

        var currElement = container;
        while ((currElement = GetNextInTree(currElement, container)) != null)
            if (IsGroupElementEligible(currElement, treeViewNavigation))
            {
                var currentRectElement = currElement;
                if (treeViewNavigation) currentRectElement = ItemsControl.TryGetTreeViewItemHeader(currElement);

                var currentViewportPosition = ItemsControl.GetElementViewportPosition(
                    viewportBoundsElement,
                    currentRectElement as UIElement,
                    direction,
                    false /*fullyVisible*/,
                    out var currentRect);

                // Compute directionScore of the current element. Higher the
                // directionScore more suitable the element is.
                if (currentViewportPosition is ElementViewportPosition.CompletelyInViewport or
                    ElementViewportPosition.PartiallyInViewport)
                {
                    var directionScore = double.NegativeInfinity;
                    switch (direction)
                    {
                        case FocusNavigationDirection.Up:
                            directionScore = -currentRect.Top;
                            break;
                        case FocusNavigationDirection.Down:
                            directionScore = currentRect.Bottom;
                            break;
                        case FocusNavigationDirection.Left:
                            directionScore = -currentRect.Left;
                            break;
                        case FocusNavigationDirection.Right:
                            directionScore = currentRect.Right;
                            break;
                    }

                    // Compute the rangeScore of the current element with respect to
                    // the starting element. When directionScores of two elements match,
                    // rangeScore is used to resolve the conflict. The one with higher
                    // rangeScore gets chosen.
                    var rangeScore = double.NegativeInfinity;
                    switch (direction)
                    {
                        case FocusNavigationDirection.Up:
                        case FocusNavigationDirection.Down:
                            rangeScore = ComputeRangeScore(sourceRect.Left, sourceRect.Right, currentRect.Left,
                                currentRect.Right);
                            break;
                        case FocusNavigationDirection.Left:
                        case FocusNavigationDirection.Right:
                            rangeScore = ComputeRangeScore(sourceRect.Top, sourceRect.Bottom, currentRect.Top,
                                currentRect.Bottom);
                            break;
                    }

                    if (currentViewportPosition == ElementViewportPosition.CompletelyInViewport)
                    {
                        if (result == null ||
                            DoubleUtil.GreaterThan(directionScore, resultDirectionScore) ||
                            (DoubleUtil.AreClose(directionScore, resultDirectionScore) &&
                             DoubleUtil.GreaterThan(rangeScore, resultRangeScore)))
                        {
                            result = currElement;
                            resultDirectionScore = directionScore;
                            resultRangeScore = rangeScore;
                        }
                    }
                    else // currentViewportPosition == ElementViewportPosition.PartiallyInViewport
                    {
                        if (partialResult == null ||
                            DoubleUtil.GreaterThan(directionScore, partialResultDirectionScore) ||
                            (DoubleUtil.AreClose(directionScore, partialResultDirectionScore) &&
                             DoubleUtil.GreaterThan(rangeScore, partialResultRangeScore)))
                        {
                            partialResult = currElement;
                            partialResultDirectionScore = directionScore;
                            partialResultRangeScore = rangeScore;
                        }
                    }
                }
            }

        return result ?? partialResult;
    }

    private double ComputeRangeScore(double rangeStart1,
        double rangeEnd1,
        double rangeStart2,
        double rangeEnd2)
    {
        Debug.Assert(DoubleUtil.GreaterThanOrClose(rangeEnd1, rangeStart1));
        Debug.Assert(DoubleUtil.GreaterThanOrClose(rangeEnd2, rangeStart2));

        // Ensure that rangeStart1 <= rangeStart2
        if (DoubleUtil.GreaterThan(rangeStart1, rangeStart2))
        {
            var tempValue = rangeStart1;
            rangeStart1 = rangeStart2;
            rangeStart2 = tempValue;
            tempValue = rangeEnd1;
            rangeEnd1 = rangeEnd2;
            rangeEnd2 = tempValue;
        }

        if (DoubleUtil.LessThan(rangeEnd1, rangeEnd2))
            // Computes rangeScore for scenarios where range1
            // does not completely include range2 in itself.
            // This includes cases where the candidate range is
            // partially or totally outside the source range.
            return rangeEnd1 - rangeStart2;

        // Computes rangesScore for scenarios where range1
        // completely includes range2 in itself.
        // This includes cases where either the candidate range is
        // completely within the source range or the source range
        // is completely within the candidate range.
        return rangeEnd2 - rangeStart2;
    }


    // ISSUE: how do we deal with deactivate?

    private void ProcessForMenuMode(InputEventArgs inputEventArgs)
    {
        // When ALT or F10 key up happens we should fire the EnterMenuMode event.
        // We should not fire if:
        // * there were any handled input events in between the key down and corresponding key up.
        // * another unmatched keydown or keyup happened
        // * an unhandled mouse down/up happens

        if (inputEventArgs.RoutedEvent == Keyboard.LostKeyboardFocusEvent)
        {
            var args = inputEventArgs as KeyboardFocusChangedEventArgs;
            if ((args != null && args.NewFocus == null) || inputEventArgs.Handled)
                // Focus went to null, stop tracking the last key down
                _lastKeyPressed = Key.None;
        }
        // If a key is pressed down, remember it until the corresponding
        // key up.  Ignore repeated keydowns.
        else if (inputEventArgs.RoutedEvent == Keyboard.KeyDownEvent)
        {
            if (inputEventArgs.Handled)
            {
                _lastKeyPressed = Key.None;
            }
            else
            {
                var keyEventArgs = inputEventArgs as KeyEventArgs;

                if (!keyEventArgs.IsRepeat)
                {
                    if (_lastKeyPressed == Key.None)
                    {
                        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Windows)) ==
                            ModifierKeys.None) _lastKeyPressed = GetRealKey(keyEventArgs);
                    }
                    else
                    {
                        // Another key was pressed down in between the one that we're tracking, so reset.
                        _lastKeyPressed = Key.None;
                    }

                    // Clear this bit, Win32 will see message and clear QF_FMENUSTATUS.
                    _win32MenuModeWorkAround = false;
                }
            }
        }
        // If a key up is received and matches the last key down
        // and is a key that would cause us to enter menumode,
        // raise the (internal) EnterMenuMode event.
        else if (inputEventArgs.RoutedEvent == Keyboard.KeyUpEvent)
        {
            if (!inputEventArgs.Handled)
            {
                var keyEventArgs = inputEventArgs as KeyEventArgs;
                var realKey = GetRealKey(keyEventArgs);

                if (realKey == _lastKeyPressed && IsMenuKey(realKey))
                {
                    EnableKeyboardCues(keyEventArgs.Source as DependencyObject, true);
                    keyEventArgs.Handled = OnEnterMenuMode(keyEventArgs.Source);
                }

                if (_win32MenuModeWorkAround)
                {
                    if (IsMenuKey(realKey))
                    {
                        _win32MenuModeWorkAround = false;

                        // Mark the event args as handled so that Win32 never
                        // sees this key up and doesn't enter menu-mode.
                        keyEventArgs.Handled = true;
                    }
                }
                // If someone was listening for MenuMode and did something,
                // we need to make sure we don't let Win32 enter menu mode.
                else if (keyEventArgs.Handled)
                {
                    // Set this bit to true, this means that we will handle
                    // the next ALT-up if no one else does.
                    _win32MenuModeWorkAround = true;
                }
            }

            // No matter what we should reset and not track the last key anymore.
            _lastKeyPressed = Key.None;
        }
        // The following input events act to "cancel" the EnterMenuMode event
        else if (inputEventArgs.RoutedEvent == Mouse.MouseDownEvent
                 || inputEventArgs.RoutedEvent == Mouse.MouseUpEvent)
        {
            _lastKeyPressed = Key.None;

            // Win32 will see this message and will set QF_FMENUSTATUS to false.
            _win32MenuModeWorkAround = false;
        }
    }

    private bool IsMenuKey(Key key)
    {
        return key is Key.LeftAlt or Key.RightAlt or Key.F10;
    }

    private Key GetRealKey(KeyEventArgs e)
    {
        return e.Key == Key.System ? e.SystemKey : e.Key;
    }

    private bool OnEnterMenuMode(object eventSource)
    {
        if (_weakEnterMenuModeHandlers == null)
            return false;

        lock (_weakEnterMenuModeHandlers)
        {
            if (_weakEnterMenuModeHandlers.Count == 0) return false;

            // Bug 940610: no way to get PresentationSource of event in PostProcessInput
            // WORKAROUND: For now I will try to get the source of the event with
            //             PresentationSource.FromVisual.  If that fails, try to get the
            //             source of the active window.
            PresentationSource source = null;

            if (eventSource != null)
            {
                source = eventSource is Visual eventSourceVisual
                    ? PresentationSource.CriticalFromVisual(eventSourceVisual)
                    : null;
            }
            else
            {
                // If Keyboard.FocusedElement is null we'll have to fall back here.
                IntPtr activeWindow = MS.Win32.UnsafeNativeMethods.GetActiveWindow();

                if (activeWindow != IntPtr.Zero) source = HwndSource.CriticalFromHwnd(activeWindow);
            }

            // Can't fire the event if the event didn't happen in any source
            if (source == null) return false;

            var e = EventArgs.Empty;
            var handled = false;

            _weakEnterMenuModeHandlers.Process(
                delegate(object obj)
                {
                    if (obj is EnterMenuModeEventHandler currentHandler)
                        if (currentHandler(source, e))
                            handled = true;

                    return handled;
                });

            return handled;
        }
    }

    internal event EnterMenuModeEventHandler EnterMenuMode
    {
        add
        {
            _weakEnterMenuModeHandlers ??= new WeakReferenceList();

            lock (_weakEnterMenuModeHandlers)
            {
                _weakEnterMenuModeHandlers.Add(value);
            }
        }
        remove
        {
            if (_weakEnterMenuModeHandlers != null)
                lock (_weakEnterMenuModeHandlers)
                {
                    _weakEnterMenuModeHandlers.Remove(value);
                }
        }
    }


    private void ProcessForUIState(InputEventArgs inputEventArgs)
    {
        PresentationSource source;
        var report = ExtractRawUIStateInputReport(inputEventArgs, InputManager.InputReportEvent);

        if (report != null && (source = report.InputSource) != null)
            // handle accelerator cue display
            if ((report.Targets & RawUIStateTargets.HideAccelerators) != 0)
            {
                var root = source.RootVisual;
                var enable = report.Action == RawUIStateActions.Clear;

                EnableKeyboardCues(root, enable);
            }
    }

    private RawUIStateInputReport ExtractRawUIStateInputReport(InputEventArgs e, RoutedEvent Event)
    {
        RawUIStateInputReport uiStateInputReport = null;

        if (e is InputReportEventArgs input)
            if (input.Report.Type == InputType.Keyboard && input.RoutedEvent == Event)
                uiStateInputReport = input.Report as RawUIStateInputReport;

        return uiStateInputReport;
    }


    // The event is raised when KeyboardFocus enters the main focus scope (visual tree root)
    // Selector and TreeView listen for this event to update their ActiveSelection property
    internal event EventHandler FocusEnterMainFocusScope
    {
        add
        {
            lock (_weakFocusEnterMainFocusScopeHandlers)
            {
                _weakFocusEnterMainFocusScopeHandlers.Add(value);
            }
        }
        remove
        {
            lock (_weakFocusEnterMainFocusScopeHandlers)
            {
                _weakFocusEnterMainFocusScopeHandlers.Remove(value);
            }
        }
    }

    private void NotifyFocusEnterMainFocusScope(object sender, EventArgs e)
    {
        _weakFocusEnterMainFocusScopeHandlers.Process(
            delegate(object item)
            {
                if (item is EventHandler handler) handler(sender, e);
                return false;
            });
    }


    // This class is used by AdornerLayer which adds it to its visual tree
    // Once AdornerLayer and Adorner are UIElement we can remove this class and
    // apply FrameworkElement.FocusVisualStyle directly to AdornerLayer
    // Note:- This class is sealed because it calls OnVisualChildrenChanged virtual in the
    //              constructor and it does not override it, but derived classes could.
    private sealed class FocusVisualAdorner : Adorner
    {
        private readonly UIElement _adorderChild;
        private readonly ContentElement _adornedContentElement;
        private readonly UIElementCollection _canvasChildren;
        private readonly Style _focusVisualStyle;
        private IContentHost _contentHostParent;
        private ReadOnlyCollection<Rect> _contentRects;

        private GeneralTransform _hostToAdornedElement = Transform.Identity;

        public FocusVisualAdorner(UIElement adornedElement, Style focusVisualStyle) : base(adornedElement)
        {
            Debug.Assert(adornedElement != null, "adornedElement should not be null");
            Debug.Assert(focusVisualStyle != null, "focusVisual should not be null");

            Control control = new()
            {
                Style = focusVisualStyle
            };
            _adorderChild = control;
            IsClipEnabled = true;
            IsHitTestVisible = false;
            IsEnabled = false;
            AddVisualChild(_adorderChild);
        }

        public FocusVisualAdorner(ContentElement adornedElement, UIElement adornedElementParent,
            IContentHost contentHostParent, Style focusVisualStyle)
            : base(adornedElementParent)
        {
            Debug.Assert(adornedElement != null, "adornedElement should not be null");
            Debug.Assert(adornedElementParent != null, "adornedElementParent should not be null");
            Debug.Assert(contentHostParent != null, "contentHostParent should not be null");
            Debug.Assert(contentHostParent is Visual, "contentHostParent should be Visual");
            Debug.Assert(focusVisualStyle != null, "focusVisual should not be null");

            _contentHostParent = contentHostParent;
            _adornedContentElement = adornedElement;
            _focusVisualStyle = focusVisualStyle;

            Canvas canvas = new();
            _canvasChildren = canvas.Children;
            _adorderChild = canvas;
            AddVisualChild(_adorderChild);

            IsClipEnabled = true;
            IsHitTestVisible = false;
            IsEnabled = false;
        }

        protected override int VisualChildrenCount => 1; // _adorderChild created in ctor.

        private IContentHost ContentHost
        {
            get
            {
                // Re-query IContentHost if the old one was disposed
                if (_adornedContentElement != null && (_contentHostParent == null ||
                                                       VisualTreeHelper.GetParent(_contentHostParent as Visual) ==
                                                       null))
                    _contentHostParent = ContentHostHelper.FindContentHost(_adornedContentElement);

                return _contentHostParent;
            }
        }

        protected override Size MeasureOverride(Size constraint)
        {
            Size desiredSize = new();

            // If the focus visual is adorning a content element,
            // the child will be a canvas that doesn't need to be measured.
            if (_adornedContentElement == null)
            {
                desiredSize = AdornedElement.RenderSize;
                constraint = desiredSize;
            }

            // Measure the child
            ((UIElement)GetVisualChild(0)).Measure(constraint);

            return desiredSize;
        }

        protected override Size ArrangeOverride(Size size)
        {
            var finalSize = base.ArrangeOverride(size);

            // In case we adorn ContentElement we have to update the rectangles
            if (_adornedContentElement != null)
            {
                if (_contentRects == null)
                {
                    // Clear rects
                    _canvasChildren.Clear();
                }
                else
                {
                    var contentHost = ContentHost;

                    if (contentHost is not Visual || !AdornedElement.IsAncestorOf((Visual)contentHost))
                    {
                        // Content elements is not in the tree, clear children and give up.
                        _canvasChildren.Clear();
                        return new Size();
                    }

                    var desiredRect = Rect.Empty;

                    var enumerator = _contentRects.GetEnumerator();

                    if (_canvasChildren.Count == _contentRects.Count)
                    {
                        // Reuse the controls and update the controls position
                        for (var i = 0; i < _canvasChildren.Count; i++)
                        {
                            enumerator.MoveNext();
                            var rect = enumerator.Current;

                            rect = _hostToAdornedElement.TransformBounds(rect);

                            var control = (Control)_canvasChildren[i];
                            control.Width = rect.Width;
                            control.Height = rect.Height;
                            Canvas.SetLeft(control, rect.X);
                            Canvas.SetTop(control, rect.Y);
                        }

                        _adorderChild.InvalidateArrange();
                    }
                    else // Rebuild the visual tree to correspond to current bounding rectangles
                    {
                        _canvasChildren.Clear();
                        while (enumerator.MoveNext())
                        {
                            var rect = enumerator.Current;

                            rect = _hostToAdornedElement.TransformBounds(rect);

                            Control control = new()
                            {
                                Style = _focusVisualStyle,
                                Width = rect.Width,
                                Height = rect.Height
                            };
                            Canvas.SetLeft(control, rect.X);
                            Canvas.SetTop(control, rect.Y);
                            _canvasChildren.Add(control);
                        }
                    }
                }
            }

            ((UIElement)GetVisualChild(0)).Arrange(new Rect(new Point(), finalSize));

            return finalSize;
        }

        protected override Visual GetVisualChild(int index)
        {
            if (index == 0) return _adorderChild;

            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        }

        internal override bool NeedsUpdate(Size oldSize)
        {
            if (_adornedContentElement != null)
            {
                var oldRects = _contentRects;
                _contentRects = null;

                var contentHost = ContentHost;
                if (contentHost != null) _contentRects = contentHost.GetRectangles(_adornedContentElement);

                // The positions of the focus rects are dependent on the rects returned from
                // host.GetRectangles and the transform from the host to the adorned element
                var oldTransform = _hostToAdornedElement;

                if (contentHost is Visual && AdornedElement.IsAncestorOf((Visual)contentHost))
                    _hostToAdornedElement = ((Visual)contentHost).TransformToAncestor(AdornedElement);
                else
                    _hostToAdornedElement = Transform.Identity;

                // See if these are the same transform
                if (oldTransform != _hostToAdornedElement)
                    // Allow two identical matrix transforms
                    if (oldTransform is not MatrixTransform ||
                        _hostToAdornedElement is not MatrixTransform ||
                        !Matrix.Equals(((MatrixTransform)oldTransform).Matrix,
                            ((MatrixTransform)_hostToAdornedElement).Matrix))
                        // one is a general transform or the matrices are not equal, need to update
                        return true;

                if (_contentRects != null && oldRects != null && _contentRects.Count == oldRects.Count)
                {
                    for (var i = 0; i < oldRects.Count; i++)
                        if (!DoubleUtil.AreClose(oldRects[i].Size, _contentRects[i].Size))
                            return true;

                    return false;
                }

                return _contentRects != oldRects;
            }

            return !DoubleUtil.AreClose(AdornedElement.RenderSize, oldSize);
        }
    }

    internal delegate bool EnterMenuModeEventHandler(object sender, EventArgs e);


    private class WeakReferenceList : DispatcherObject
    {
        private readonly List<WeakReference> _list = new(1);
        private bool _isCleanupRequested;
        public int Count => _list.Count;

        // add a weak reference to the item
        public void Add(object item)
        {
            // before growing the list, purge it of dead entries.
            // The expense of purging amortizes to O(1) per entry, because
            // the the list doubles its capacity when it grows.
            if (_list.Count == _list.Capacity) Purge();

            _list.Add(new WeakReference(item));
        }

        // remove all references to the target item
        public void Remove(object target)
        {
            var hasDeadEntries = false;
            for (var i = 0; i < _list.Count; ++i)
            {
                var item = _list[i].Target;
                if (item != null)
                {
                    if (item == target)
                    {
                        _list.RemoveAt(i);
                        --i;
                    }
                }
                else
                {
                    hasDeadEntries = true;
                }
            }

            if (hasDeadEntries) Purge();
        }

        // invoke the given action on each item
        public void Process(Func<object, bool> action)
        {
            var hasDeadEntries = false;
            for (var i = 0; i < _list.Count; ++i)
            {
                var item = _list[i].Target;
                if (item != null)
                {
                    if (action(item))
                        break;
                }
                else
                {
                    hasDeadEntries = true;
                }
            }

            if (hasDeadEntries)
                // some actions cause the loop to exit early (often after
                // the first call.  Don't penalize them with a synchronous
                // purge;  instead purge later when there's nothing more
                // important to do.
                ScheduleCleanup();
        }

        // purge the list of dead references
        private void Purge()
        {
            var destIndex = 0;
            var n = _list.Count;

            // move valid entries toward the beginning, into one
            // contiguous block
            for (var i = 0; i < n; ++i)
                if (_list[i].IsAlive)
                    _list[destIndex++] = _list[i];

            // remove the remaining entries and shrink the list
            if (destIndex < n)
            {
                _list.RemoveRange(destIndex, n - destIndex);

                // shrink the list if it would be less than half full otherwise.
                // This is more liberal than List<T>.TrimExcess(), because we're
                // probably in the situation where additions to the list are common.
                var newCapacity = destIndex << 1;
                if (newCapacity < _list.Capacity) _list.Capacity = newCapacity;
            }
        }

        // schedule a cleanup pass
        private void ScheduleCleanup()
        {
            if (!_isCleanupRequested)
            {
                _isCleanupRequested = true;
                Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
                    (DispatcherOperationCallback)delegate
                    {
                        lock (this)
                        {
                            Purge();

                            // cleanup is done
                            _isCleanupRequested = false;
                        }

                        return null;
                    }, null);
            }
        }
    }
}