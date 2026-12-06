// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input.Tracing;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Utility;

namespace System.Windows.Input;

public abstract class TouchDevice : InputDevice, IManipulator
{
    [ThreadStatic] private static List<TouchDevice> _activeDevices;


    private readonly InputManager _inputManager;

    private PresentationSource _activeSource;
    private DeferredElementTreeState _capturedWithinTreeState;
    private DeferredElementTreeState _directlyOverTreeState;
    private bool _isDown;
    private bool _isPrimary;

    // Technically only one flag is needed as per current code. But if
    // one of the derived touch devices raise a synchronizing TouchMove event,
    // while raising TouchUp, things would be messed up. Hence using three
    // different flags.
    private bool _lastDownHandled;
    private bool _lastMoveHandled;
    private bool _lastUpHandled;

    private WeakReference _manipulatingElement;
    private Action<DependencyObject, bool> _raiseTouchEnterOrLeaveAction;
    private DispatcherOperation _reevaluateCapture;
    private DispatcherOperation _reevaluateOver;

    protected TouchDevice(int deviceId)
    {
        Id = deviceId;
        _inputManager = InputManager.UnsecureCurrent;


        // If this is instantiated and the derived type is not a StylusTouchDevice then it is a 3rd party
        // custom touch device.
        var stylusLogic = StylusLogic.CurrentStylusLogic;

        if (stylusLogic != null && this is not StylusTouchDeviceBase)
            stylusLogic.Statistics.FeaturesUsed |= StylusTraceLogger.FeatureFlags.CustomTouchDeviceUsed;
    }

    public int Id { get; }

    public bool IsActive { get; private set; }


    public sealed override IInputElement Target => DirectlyOver;

    public sealed override PresentationSource ActiveSource => _activeSource;


    public IInputElement DirectlyOver { get; private set; }


    public IInputElement Captured { get; private set; }

    public CaptureMode CaptureMode { get; private set; }

    private Action<DependencyObject, bool> RaiseTouchEnterOrLeaveAction
    {
        get
        {
            _raiseTouchEnterOrLeaveAction ??= RaiseTouchEnterOrLeave;
            return _raiseTouchEnterOrLeaveAction;
        }
    }

    internal bool PromotingToManipulation { get; private set; }


    int IManipulator.Id => Id;

    Point IManipulator.GetPosition(IInputElement relativeTo)
    {
        return GetTouchPoint(relativeTo).Position;
    }

    public event EventHandler Updated;

    void IManipulator.ManipulationEnded(bool cancel)
    {
        OnManipulationEnded(cancel);
    }

    private void AttachTouchDevice()
    {
        _inputManager.PostProcessInput += PostProcessInput;
        _inputManager.HitTestInvalidatedAsync += OnHitTestInvalidatedAsync;
    }

    private void DetachTouchDevice()
    {
        _inputManager.PostProcessInput -= PostProcessInput;
        _inputManager.HitTestInvalidatedAsync -= OnHitTestInvalidatedAsync;
    }

    public event EventHandler Activated;

    public event EventHandler Deactivated;

    protected void SetActiveSource(PresentationSource activeSource)
    {
        _activeSource = activeSource;
    }

    public abstract TouchPoint GetTouchPoint(IInputElement relativeTo);

    public abstract TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo);

    private IInputElement CriticalHitTest(Point point, bool isSynchronize)
    {
        IInputElement over = null;

        if (_activeSource != null)
            switch (CaptureMode)
            {
                case CaptureMode.None:
                    // No capture, do a regular hit-test.
                    if (_isDown)
                    {
                        if (isSynchronize)
                            // In a synchronize call, we need to hit-test the window in addition to the element
                            over = GlobalHitTest(point, _activeSource);
                        else
                            // Just hit-test the element
                            over = LocalHitTest(point, _activeSource);

                        EnsureValid(ref over);
                    }

                    break;

                case CaptureMode.Element:
                    // Capture is to a specific element, so the device will always be over that element.
                    over = Captured;
                    break;

                case CaptureMode.SubTree:
                    // Capture is set to an entire subtree. Hit-test to determine the element (and window)
                    // the device is over. If the element is within the captured sub-tree (which can span 
                    // multiple windows), then the device is over that element. If the element is not within 
                    // the sub-tree, then the device is over the captured element.
                {
                    var capture = InputElement.GetContainingInputElement(Captured as DependencyObject);
                    if (capture != null)
                        // We need to re-hit-test to get the "real" UIElement we are over.
                        // This allows us to have our capture-to-subtree span multiple windows.
                        // GlobalHitTest always returns an IInputElement, so we are sure to have one.
                        over = GlobalHitTest(point, _activeSource);

                    EnsureValid(ref over);

                    // Make sure that the element we hit is acutally underneath
                    // our captured element.  Because we did a global hit test, we
                    // could have hit an element in a completely different window.
                    //
                    // Note that we support the child being in a completely different window.
                    // So we use the GetUIParent method instead of just looking at
                    // visual/content parents.
                    if (over != null)
                    {
                        var ieTest = over;
                        while (ieTest != null && ieTest != Captured)
                            if (ieTest is UIElement eTest)
                            {
                                ieTest = InputElement.GetContainingInputElement(eTest.GetUIParent(true));
                            }
                            else
                            {
                                if (ieTest is ContentElement ceTest)
                                {
                                    ieTest = InputElement.GetContainingInputElement(ceTest.GetUIParent(true));
                                }
                                else
                                {
                                    var e3DTest = (UIElement3D)ieTest;
                                    ieTest = InputElement.GetContainingInputElement(e3DTest.GetUIParent(true));
                                }
                            }

                        if (ieTest != Captured)
                            // If we missed the capture point, consider the device over the capture point.
                            over = Captured;
                    }
                    else
                    {
                        // If we didn't hit anything, consider the device over the capture point.
                        over = Captured;
                    }
                }
                    break;
            }

        return over;
    }

    private static void EnsureValid(ref IInputElement element)
    {
        // We understand UIElements, ContentElements and UIElement3Ds.
        // If we are over something else (like a raw visual) find the containing element.
        if (element != null && !InputElement.IsValid(element))
            element = InputElement.GetContainingInputElement(element as DependencyObject);
    }

    private static IInputElement GlobalHitTest(Point pt, PresentationSource inputSource)
    {
        return MouseDevice.GlobalHitTest(false, pt, inputSource);
    }

    private static IInputElement LocalHitTest(Point pt, PresentationSource inputSource)
    {
        return MouseDevice.LocalHitTest(false, pt, inputSource);
    }

    public bool Capture(IInputElement element)
    {
        return Capture(element, CaptureMode.Element);
    }

    public bool Capture(IInputElement element, CaptureMode captureMode)
    {
        VerifyAccess();

        // If the element is null or captureMode is None, ensure
        // that the other parameter is consistent.
        if (element == null || captureMode == CaptureMode.None)
        {
            element = null;
            captureMode = CaptureMode.None;
        }

        CastInputElement(element, out var uiElement, out var contentElement, out var uiElement3D);

        if (element != null && uiElement == null && contentElement == null && uiElement3D == null)
            throw new ArgumentException(SR.Format(SR.Invalid_IInputElement, element.GetType()), nameof(element));

        if (Captured != element)
        {
            // Ensure that the new element is visible and enabled
            if (element == null ||
                (uiElement != null && uiElement.IsVisible && uiElement.IsEnabled) ||
                (contentElement != null && contentElement.IsEnabled) ||
                (uiElement3D != null && uiElement3D.IsVisible && uiElement3D.IsEnabled))
            {
                var oldCapture = Captured;
                Captured = element;
                CaptureMode = captureMode;

                CastInputElement(oldCapture, out var oldUIElement, out var oldContentElement, out var oldUIElement3D);

                if (oldUIElement != null)
                {
                    oldUIElement.IsEnabledChanged -= OnReevaluateCapture;
                    oldUIElement.IsVisibleChanged -= OnReevaluateCapture;
                    oldUIElement.IsHitTestVisibleChanged -= OnReevaluateCapture;
                }
                else if (oldContentElement != null)
                {
                    oldContentElement.IsEnabledChanged -= OnReevaluateCapture;
                }
                else if (oldUIElement3D != null)
                {
                    oldUIElement3D.IsEnabledChanged -= OnReevaluateCapture;
                    oldUIElement3D.IsVisibleChanged -= OnReevaluateCapture;
                    oldUIElement3D.IsHitTestVisibleChanged -= OnReevaluateCapture;
                }

                if (uiElement != null)
                {
                    uiElement.IsEnabledChanged += OnReevaluateCapture;
                    uiElement.IsVisibleChanged += OnReevaluateCapture;
                    uiElement.IsHitTestVisibleChanged += OnReevaluateCapture;
                }
                else if (contentElement != null)
                {
                    contentElement.IsEnabledChanged += OnReevaluateCapture;
                }
                else if (uiElement3D != null)
                {
                    uiElement3D.IsEnabledChanged += OnReevaluateCapture;
                    uiElement3D.IsVisibleChanged += OnReevaluateCapture;
                    uiElement3D.IsHitTestVisibleChanged += OnReevaluateCapture;
                }

                UpdateReverseInheritedProperty(true, oldCapture, Captured);

                if (oldCapture != null)
                {
                    var o = oldCapture as DependencyObject;
                    o.SetValue(UIElement.AreAnyTouchesCapturedPropertyKey,
                        BooleanBoxes.Box(AreAnyTouchesCapturedOrDirectlyOver(oldCapture, true)));
                }

                if (Captured != null)
                {
                    var o = Captured as DependencyObject;
                    o.SetValue(UIElement.AreAnyTouchesCapturedPropertyKey, BooleanBoxes.TrueBox);
                }

                if (oldCapture != null) RaiseLostCapture(oldCapture);
                if (Captured != null) RaiseGotCapture(Captured);

                // Capture successfully moved, notify the subclass.
                OnCapture(element, captureMode);

                Synchronize();
                return true;
            }

            return false;
        }

        return true;
    }

    private void UpdateReverseInheritedProperty(bool capture, IInputElement oldElement, IInputElement newElement)
    {
        // consdier caching the array
        List<DependencyObject> others = null;
        var count = _activeDevices != null ? _activeDevices.Count : 0;
        if (count > 0) others = new List<DependencyObject>(count);
        for (var i = 0; i < count; i++)
        {
            var touchDevice = _activeDevices[i];
            if (touchDevice != this)
            {
                var other = capture
                    ? touchDevice.Captured as DependencyObject
                    : touchDevice.DirectlyOver as DependencyObject;
                if (other != null) others.Add(other);
            }
        }

        var property = capture
            ? UIElement.TouchesCapturedWithinProperty
            : (ReverseInheritProperty)UIElement.TouchesOverProperty;
        var treeState = capture ? _capturedWithinTreeState : _directlyOverTreeState;
        var originChangedAction = capture ? null : RaiseTouchEnterOrLeaveAction;

        property.OnOriginValueChanged(oldElement as DependencyObject, newElement as DependencyObject, others,
            ref treeState, originChangedAction);

        if (capture)
            _capturedWithinTreeState = treeState;
        else
            _directlyOverTreeState = treeState;
    }

    internal static void ReevaluateCapturedWithin(DependencyObject element, DependencyObject oldParent,
        bool isCoreParent)
    {
        var count = _activeDevices != null ? _activeDevices.Count : 0;
        for (var i = 0; i < count; i++)
        {
            var touchDevice = _activeDevices[i];
            touchDevice.ReevaluateCapturedWithinAsync(element, oldParent, isCoreParent);
        }
    }

    private void ReevaluateCapturedWithinAsync(DependencyObject element, DependencyObject oldParent, bool isCoreParent)
    {
        if (element != null)
        {
            _capturedWithinTreeState ??= new DeferredElementTreeState();

            if (isCoreParent)
                _capturedWithinTreeState.SetCoreParent(element, oldParent);
            else
                _capturedWithinTreeState.SetLogicalParent(element, oldParent);
        }

        _reevaluateCapture ??= Dispatcher.BeginInvoke(DispatcherPriority.Input,
            (DispatcherOperationCallback)delegate(object args)
            {
                var thisRef = (TouchDevice)args;
                thisRef._reevaluateCapture = null;
                thisRef.OnReevaluateCapturedWithinAsync();
                return null;
            }, this);
    }

    private void OnReevaluateCapturedWithinAsync()
    {
        if (Captured == null) return;

        var killCapture = false;

        //
        // First, check things like IsEnabled, IsVisible, etc. on a
        // UIElement vs. ContentElement basis.
        //
        CastInputElement(Captured, out var uiElement, out var contentElement, out var uiElement3D);
        if (uiElement != null)
            killCapture = !uiElement.IsEnabled || !uiElement.IsVisible || !uiElement.IsHitTestVisible;
        else if (contentElement != null)
            killCapture = !contentElement.IsEnabled;
        else if (uiElement3D != null)
            killCapture = !uiElement3D.IsEnabled || !uiElement3D.IsVisible || !uiElement3D.IsHitTestVisible;
        else
            killCapture = true;

        //
        // Second, if we still haven't thought of a reason to kill capture, validate
        // it on a Visual basis for things like still being in the right tree.
        //
        if (!killCapture)
        {
            var containingVisual = InputElement.GetContainingVisual(Captured as DependencyObject);
            killCapture = !ValidateVisualForCapture(containingVisual);
        }

        //
        // Lastly, if we found any reason above, kill capture.
        //
        if (killCapture) Capture(null);

        // Refresh AreAnyTouchCapturesWithinProperty so that ReverseInherited flags are updated.
        if (_capturedWithinTreeState != null && !_capturedWithinTreeState.IsEmpty)
            UpdateReverseInheritedProperty(true, Captured, Captured);
    }

    private bool ValidateVisualForCapture(DependencyObject visual)
    {
        if (visual == null)
            return false;

        var presentationSource = PresentationSource.CriticalFromVisual(visual);

        return presentationSource != null && presentationSource == _activeSource;
    }

    private void OnReevaluateCapture(object sender, DependencyPropertyChangedEventArgs e)
    {
        // IsEnabled, IsVisible, and/or IsHitTestVisible became false
        if (!(bool)e.NewValue)
            _reevaluateCapture ??= Dispatcher.BeginInvoke(DispatcherPriority.Input,
                (DispatcherOperationCallback)delegate(object args)
                {
                    var thisRef = (TouchDevice)args;
                    thisRef._reevaluateCapture = null;
                    thisRef.Capture(null);
                    return null;
                }, this);
    }

    private static void CastInputElement(IInputElement element, out UIElement uiElement,
        out ContentElement contentElement, out UIElement3D uiElement3D)
    {
        uiElement = element as UIElement;
        contentElement = uiElement == null ? element as ContentElement : null;
        uiElement3D = uiElement == null && contentElement == null ? element as UIElement3D : null;
    }

    private void RaiseLostCapture(IInputElement oldCapture)
    {
        Debug.Assert(oldCapture != null, "oldCapture should be non-null.");

        var e = CreateEventArgs(Touch.LostTouchCaptureEvent);
        e.Source = oldCapture;
        _inputManager.ProcessInput(e);
    }

    private void RaiseGotCapture(IInputElement captured)
    {
        Debug.Assert(captured != null, "captured should be non-null.");

        var e = CreateEventArgs(Touch.GotTouchCaptureEvent);
        e.Source = captured;
        _inputManager.ProcessInput(e);
    }

    protected virtual void OnCapture(IInputElement element, CaptureMode captureMode)
    {
    }


    protected bool ReportDown()
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordInput | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Info, EventTrace.Event.TouchDownReported, Id);

        _isDown = true;
        UpdateDirectlyOver(false);
        var handled = RaiseTouchDown();
        OnUpdated();

        Touch.ReportFrame();
        return handled;
    }

    protected bool ReportMove()
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordInput | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Info, EventTrace.Event.TouchMoveReported, Id);

        UpdateDirectlyOver(false);
        var handled = RaiseTouchMove();
        OnUpdated();

        Touch.ReportFrame();
        return handled;
    }

    protected bool ReportUp()
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordInput | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Info, EventTrace.Event.TouchUpReported, Id);

        // DevDiv: 971187
        // If there is a hit test pending on the dispatcher queue for this touch device
        // we need to be sure that it is evaluated before we send a touch up.  Otherwise,
        // there may be visual tree changes that have invalidated the over property for
        // this device (such as removing the control we are over from the tree) that will
        // invalidate any touch ups and lead to missing events and other erroneous behavior.
        // This is safe to do as the next touch events for any correct touch device should
        // be constrained to a down or hover/move (if the device is not deactivated).  In 
        // those cases another hit test will occur removing the over selected by this test.
        // Any "old" hit tests still on the queue will run either on deactivated device
        // (which is no issue), or mid-stream with other touch messages.  Since the messages
        // available would be downs or moves/hovers, this should be no issue (as they update
        // the hit test as well).  Hit testing is stateless (without capture) so the results 
        // will also be the same as another hit test run on the same visual tree.  In cases
        // with capture the hit test is triggered already, so this will not change anything.
        if (_reevaluateOver != null)
        {
            _reevaluateOver = null;

            OnHitTestInvalidatedAsync(this, EventArgs.Empty);
        }

        var handled = RaiseTouchUp();
        _isDown = false;
        UpdateDirectlyOver(false);
        OnUpdated();

        Touch.ReportFrame();
        return handled;
    }

    protected void Activate()
    {
        if (IsActive) throw new InvalidOperationException(SR.Touch_DeviceAlreadyActivated);

        PromotingToManipulation = false;
        AddActiveDevice(this);
        AttachTouchDevice();
        Synchronize();

        if (_activeDevices.Count == 1) _isPrimary = true;

        IsActive = true;

        if (Activated != null) Activated(this, EventArgs.Empty);
    }

    protected void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException(SR.Touch_DeviceNotActivated);

        Capture(null);

        DetachTouchDevice();
        RemoveActiveDevice(this);

        IsActive = false;
        _manipulatingElement = null;

        if (Deactivated != null) Deactivated(this, EventArgs.Empty);
    }

    public void Synchronize()
    {
        if (_activeSource != null &&
            _activeSource.CompositionTarget != null &&
            !_activeSource.CompositionTarget.IsDisposed)
            if (UpdateDirectlyOver(true))
            {
                OnUpdated();
                Touch.ReportFrame();
            }
    }

    protected virtual void OnManipulationEnded(bool cancel)
    {
        var manipulatableElement = GetManipulatableElement();
        if (manipulatableElement != null && PromotingToManipulation) Capture(null);
    }

    protected virtual void OnManipulationStarted()
    {
    }

    private void OnHitTestInvalidatedAsync(object sender, EventArgs e)
    {
        // The hit-test result may have changed.
        Synchronize();

        if (_directlyOverTreeState != null && !_directlyOverTreeState.IsEmpty)
            UpdateReverseInheritedProperty(false, DirectlyOver, DirectlyOver);
    }

    private bool UpdateDirectlyOver(bool isSynchronize)
    {
        IInputElement newDirectlyOver = null;

        var touchPoint = GetTouchPoint(null);
        if (touchPoint != null)
        {
            var position = touchPoint.Position;
            newDirectlyOver = CriticalHitTest(position, isSynchronize);
        }

        if (newDirectlyOver != DirectlyOver)
        {
            ChangeDirectlyOver(newDirectlyOver);
            return true;
        }

        return false;
    }

    private void OnReevaluateDirectlyOver(object sender, DependencyPropertyChangedEventArgs e)
    {
        ReevaluateDirectlyOverAsync(null, null, true);
    }

    internal static void ReevaluateDirectlyOver(DependencyObject element, DependencyObject oldParent, bool isCoreParent)
    {
        var count = _activeDevices != null ? _activeDevices.Count : 0;
        for (var i = 0; i < count; i++)
        {
            var touchDevice = _activeDevices[i];
            touchDevice.ReevaluateDirectlyOverAsync(element, oldParent, isCoreParent);
        }
    }

    private void ReevaluateDirectlyOverAsync(DependencyObject element, DependencyObject oldParent, bool isCoreParent)
    {
        if (element != null)
        {
            _directlyOverTreeState ??= new DeferredElementTreeState();

            if (isCoreParent)
                _directlyOverTreeState.SetCoreParent(element, oldParent);
            else
                _directlyOverTreeState.SetLogicalParent(element, oldParent);
        }

        _reevaluateOver ??= Dispatcher.BeginInvoke(DispatcherPriority.Input,
            (DispatcherOperationCallback)delegate(object args)
            {
                var thisRef = (TouchDevice)args;
                thisRef._reevaluateOver = null;
                thisRef.OnHitTestInvalidatedAsync(this, EventArgs.Empty);
                return null;
            }, this);
    }

    private void ChangeDirectlyOver(IInputElement newDirectlyOver)
    {
        Debug.Assert(newDirectlyOver != DirectlyOver,
            "ChangeDirectlyOver called when newDirectlyOver is the same as _directlyOver.");

        var oldDirectlyOver = DirectlyOver;
        DirectlyOver = newDirectlyOver;

        CastInputElement(oldDirectlyOver, out var oldUIElement, out var oldContentElement, out var oldUIElement3D);
        CastInputElement(newDirectlyOver, out var newUIElement, out var newContentElement, out var newUIElement3D);

        if (oldUIElement != null)
        {
            oldUIElement.IsEnabledChanged -= OnReevaluateDirectlyOver;
            oldUIElement.IsVisibleChanged -= OnReevaluateDirectlyOver;
            oldUIElement.IsHitTestVisibleChanged -= OnReevaluateDirectlyOver;
        }
        else if (oldContentElement != null)
        {
            oldContentElement.IsEnabledChanged -= OnReevaluateDirectlyOver;
        }
        else if (oldUIElement3D != null)
        {
            oldUIElement3D.IsEnabledChanged -= OnReevaluateDirectlyOver;
            oldUIElement3D.IsVisibleChanged -= OnReevaluateDirectlyOver;
            oldUIElement3D.IsHitTestVisibleChanged -= OnReevaluateDirectlyOver;
        }

        if (newUIElement != null)
        {
            newUIElement.IsEnabledChanged += OnReevaluateDirectlyOver;
            newUIElement.IsVisibleChanged += OnReevaluateDirectlyOver;
            newUIElement.IsHitTestVisibleChanged += OnReevaluateDirectlyOver;
        }
        else if (newContentElement != null)
        {
            newContentElement.IsEnabledChanged += OnReevaluateDirectlyOver;
        }
        else if (newUIElement3D != null)
        {
            newUIElement3D.IsEnabledChanged += OnReevaluateDirectlyOver;
            newUIElement3D.IsVisibleChanged += OnReevaluateDirectlyOver;
            newUIElement3D.IsHitTestVisibleChanged += OnReevaluateDirectlyOver;
        }

        UpdateReverseInheritedProperty(false, oldDirectlyOver, newDirectlyOver);

        if (oldDirectlyOver != null)
        {
            var o = oldDirectlyOver as DependencyObject;
            o.SetValue(UIElement.AreAnyTouchesDirectlyOverPropertyKey,
                BooleanBoxes.Box(AreAnyTouchesCapturedOrDirectlyOver(oldDirectlyOver, false)));
        }

        if (newDirectlyOver != null)
        {
            var o = newDirectlyOver as DependencyObject;
            o.SetValue(UIElement.AreAnyTouchesDirectlyOverPropertyKey, BooleanBoxes.TrueBox);
        }
    }

    private void RaiseTouchEnterOrLeave(DependencyObject element, bool isLeave)
    {
        Debug.Assert(element != null);
        var touchEventArgs = CreateEventArgs(isLeave ? Touch.TouchLeaveEvent : Touch.TouchEnterEvent);
        touchEventArgs.Source = element;
        _inputManager.ProcessInput(touchEventArgs);
    }

    private TouchEventArgs CreateEventArgs(RoutedEvent routedEvent)
    {
        // review timestamps
        TouchEventArgs touchEventArgs = new(this, Environment.TickCount)
        {
            RoutedEvent = routedEvent
        };
        return touchEventArgs;
    }

    private bool RaiseTouchDown()
    {
        var e = CreateEventArgs(Touch.PreviewTouchDownEvent);
        _lastDownHandled = false;
        _inputManager.ProcessInput(e);

        // We want to return true if either of PreviewTouchDown or TouchDown
        // events are handled. Hence we cannot use e.Handled which is only
        // for preview.
        return _lastDownHandled;
    }

    private bool RaiseTouchMove()
    {
        var e = CreateEventArgs(Touch.PreviewTouchMoveEvent);
        _lastMoveHandled = false;
        _inputManager.ProcessInput(e);

        // We want to return true if either of PreviewTouchMove or TouchMove
        // events are handled. Hence we cannot use e.Handled which is only
        // for preview.
        return _lastMoveHandled;
    }

    private bool RaiseTouchUp()
    {
        var e = CreateEventArgs(Touch.PreviewTouchUpEvent);
        _lastUpHandled = false;
        _inputManager.ProcessInput(e);

        // We want to return true if either of PreviewTouchUp or TouchUp
        // events are handled. Hence we cannot use e.Handled which is only
        // for preview.
        return _lastUpHandled;
    }


    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        var inputEventArgs = e.StagingItem.Input;
        if (inputEventArgs != null && inputEventArgs.Device == this)
        {
            if (inputEventArgs.Handled)
            {
                var routedEvent = inputEventArgs.RoutedEvent;

                if (routedEvent == Touch.PreviewTouchMoveEvent ||
                    routedEvent == Touch.TouchMoveEvent)
                    _lastMoveHandled = true;
                else if (routedEvent == Touch.PreviewTouchDownEvent ||
                         routedEvent == Touch.TouchDownEvent)
                    _lastDownHandled = true;
                else if (routedEvent == Touch.PreviewTouchUpEvent ||
                         routedEvent == Touch.TouchUpEvent)
                    _lastUpHandled = true;
            }
            else
            {
                var promotedTouchEvent = PromotePreviewToMain(inputEventArgs.RoutedEvent, out var forManipulation);
                if (promotedTouchEvent != null)
                {
                    var promotedTouchEventArgs = CreateEventArgs(promotedTouchEvent);
                    e.PushInput(promotedTouchEventArgs, e.StagingItem);
                }
                else if (forManipulation)
                {
                    var manipulatableElement = GetManipulatableElement();
                    if (manipulatableElement != null)
                        PromoteMainToManipulation(manipulatableElement, (TouchEventArgs)inputEventArgs);
                }
            }
        }
    }

    private RoutedEvent PromotePreviewToMain(RoutedEvent routedEvent, out bool forManipulation)
    {
        forManipulation = false;
        if (routedEvent == Touch.PreviewTouchMoveEvent) return Touch.TouchMoveEvent;

        if (routedEvent == Touch.PreviewTouchDownEvent) return Touch.TouchDownEvent;

        if (routedEvent == Touch.PreviewTouchUpEvent) return Touch.TouchUpEvent;

        forManipulation = routedEvent == Touch.TouchMoveEvent ||
                          routedEvent == Touch.TouchDownEvent ||
                          routedEvent == Touch.TouchUpEvent ||
                          routedEvent == Touch.GotTouchCaptureEvent ||
                          routedEvent == Touch.LostTouchCaptureEvent;
        return null;
    }

    private UIElement GetManipulatableElement()
    {
        var element = InputElement.GetContainingUIElement(DirectlyOver as DependencyObject) as UIElement;
        if (element != null) element = Manipulation.FindManipulationParent(element);

        return element;
    }

    private void PromoteMainToManipulation(UIElement manipulatableElement, TouchEventArgs touchEventArgs)
    {
        var routedEvent = touchEventArgs.RoutedEvent;
        if (routedEvent == Touch.TouchDownEvent)
        {
            // When touch goes down or if we're in the middle of a move, capture so that we can
            // start manipulation. We could be in the middle of a move if a device delayed 
            // promotion, such as the StylusTouchDevice, due to other gesture detection.
            Capture(manipulatableElement);
        }
        else if (routedEvent == Touch.TouchUpEvent && PromotingToManipulation)
        {
            // When touch goes up, release capture so that we can stop manipulation.
            Capture(null);
        }
        else if (routedEvent == Touch.GotTouchCaptureEvent && !PromotingToManipulation)
        {
            if (Captured is UIElement element && element.IsManipulationEnabled)
            {
                // When touch gets capture and if the captured element
                // is manipulable, then add it as a manipulator to
                // the captured element.
                _manipulatingElement = new WeakReference(element);
                Manipulation.AddManipulator(element, this);
                PromotingToManipulation = true;
                OnManipulationStarted();
            }
        }
        else if (routedEvent == Touch.LostTouchCaptureEvent && PromotingToManipulation && _manipulatingElement != null)
        {
            var element = _manipulatingElement.Target as UIElement;
            _manipulatingElement = null;
            if (element != null)
            {
                // When touch loses capture, remove it as a manipulator.
                Manipulation.TryRemoveManipulator(element, this);
                PromotingToManipulation = false;
            }
        }
    }


    private static void AddActiveDevice(TouchDevice device)
    {
        _activeDevices ??= new List<TouchDevice>(2);

        _activeDevices.Add(device);
    }

    private static void RemoveActiveDevice(TouchDevice device)
    {
        _activeDevices?.Remove(device);
    }

    internal static TouchPointCollection GetTouchPoints(IInputElement relativeTo)
    {
        TouchPointCollection points = new();
        if (_activeDevices != null)
        {
            var count = _activeDevices.Count;
            for (var i = 0; i < count; i++)
            {
                var device = _activeDevices[i];
                points.Add(device.GetTouchPoint(relativeTo));
            }
        }

        return points;
    }

    internal static TouchPoint GetPrimaryTouchPoint(IInputElement relativeTo)
    {
        if (_activeDevices != null && _activeDevices.Count > 0)
        {
            var device = _activeDevices[0];
            if (device._isPrimary) return device.GetTouchPoint(relativeTo);
        }

        return null;
    }

    internal static void ReleaseAllCaptures(IInputElement element)
    {
        if (_activeDevices != null)
        {
            var count = _activeDevices.Count;
            for (var i = 0; i < count; i++)
            {
                var device = _activeDevices[i];
                if (device.Captured == element) device.Capture(null);
            }
        }
    }

    internal static IEnumerable<TouchDevice> GetCapturedTouches(IInputElement element, bool includeWithin)
    {
        return GetCapturedOrOverTouches(element, includeWithin, true);
    }

    internal static IEnumerable<TouchDevice> GetTouchesOver(IInputElement element, bool includeWithin)
    {
        return GetCapturedOrOverTouches(element, includeWithin, false);
    }

    private static bool IsWithin(IInputElement parent, IInputElement child)
    {
        // We are assuming parent and child are Visual, Visual3D, or ContentElement
        var currentChild = child as DependencyObject;
        while (currentChild != null && currentChild != parent)
            if (currentChild is Visual or Visual3D)
                currentChild = VisualTreeHelper.GetParent(currentChild);
            else
                currentChild = ((ContentElement)currentChild).Parent;

        return currentChild == parent;
    }

    private static IEnumerable<TouchDevice> GetCapturedOrOverTouches(IInputElement element, bool includeWithin,
        bool isCapture)
    {
        List<TouchDevice> touches = new();
        if (_activeDevices != null)
        {
            var count = _activeDevices.Count;
            for (var i = 0; i < count; i++)
            {
                var device = _activeDevices[i];
                var touchElement = isCapture ? device.Captured : device.DirectlyOver;
                if (touchElement != null &&
                    (touchElement == element ||
                     (includeWithin && IsWithin(element, touchElement))))
                    touches.Add(device);
            }
        }

        return touches;
    }

    private static bool AreAnyTouchesCapturedOrDirectlyOver(IInputElement element, bool isCapture)
    {
        if (_activeDevices != null)
        {
            var count = _activeDevices.Count;
            for (var i = 0; i < count; i++)
            {
                var device = _activeDevices[i];
                var touchElement = isCapture ? device.Captured : device.DirectlyOver;
                if (touchElement != null &&
                    touchElement == element)
                    return true;
            }
        }

        return false;
    }

    private void OnUpdated()
    {
        if (Updated != null) Updated(this, EventArgs.Empty);
    }
}