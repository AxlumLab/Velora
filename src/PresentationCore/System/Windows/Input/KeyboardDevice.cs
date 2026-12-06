// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Input;

public abstract class KeyboardDevice : InputDevice
{
    // TextServicesManager handles KeyDown -> IME composition conversion.
    private readonly DependencyPropertyChangedEventHandler _focusableChangedEventHandler;

    private readonly InputManager _inputManager;

    private readonly DependencyPropertyChangedEventHandler _isEnabledChangedEventHandler;
    private readonly DependencyPropertyChangedEventHandler _isVisibleChangedEventHandler;
    private readonly DispatcherOperationCallback _reevaluateFocusCallback;
    private readonly object _tagKey = new();

    // Data tags for information we pass around the staging area.
    private readonly object _tagNonRedundantActions = new();
    private readonly object _tagScanCode = new();

    // TextCompositionManager handles KeyDown -> Unicode conversion.
    private PresentationSource _activeSource;

    private DependencyObject _focus;
    private DependencyObject _focusRootVisual;
    private DeferredElementTreeState _focusTreeState;
    private DependencyObject _forceTarget;
    private Key _previousKey;
    private DispatcherOperation _reevaluateFocusOperation;

    protected KeyboardDevice(InputManager inputManager)
    {
        _inputManager = inputManager;
        _inputManager.PreProcessInput += PreProcessInput;
        _inputManager.PreNotifyInput += PreNotifyInput;
        _inputManager.PostProcessInput += PostProcessInput;

        _isEnabledChangedEventHandler = OnIsEnabledChanged;
        _isVisibleChangedEventHandler = OnIsVisibleChanged;
        _focusableChangedEventHandler = OnFocusableChanged;

        _reevaluateFocusCallback = ReevaluateFocusCallback;
        _reevaluateFocusOperation = null;

        // Consider moving this elsewhere
        // The TextServicesManager must be created before the TextCompositionManager
        // so that TIP/IME listeners get precedence.
        TextServicesManager = new TextServicesManager(inputManager);
        TextCompositionManager = new TextCompositionManager(inputManager);
    }

    public override IInputElement Target
    {
        get
        {
            //VerifyAccess();
            if (null != ForceTarget)
                return ForceTarget;

            return FocusedElement;
        }
    }

    internal IInputElement ForceTarget
    {
        get => (IInputElement)_forceTarget;
        set => _forceTarget = value as DependencyObject;
    }

    public override PresentationSource ActiveSource => _activeSource;

    public RestoreFocusMode DefaultRestoreFocusMode { get; set; }

    public IInputElement FocusedElement => (IInputElement)_focus;

    public ModifierKeys Modifiers
    {
        get
        {
            //                 VerifyAccess();

            var modifiers = ModifierKeys.None;
            if (IsKeyDown_private(Key.LeftAlt) || IsKeyDown_private(Key.RightAlt)) modifiers |= ModifierKeys.Alt;
            if (IsKeyDown_private(Key.LeftCtrl) || IsKeyDown_private(Key.RightCtrl)) modifiers |= ModifierKeys.Control;
            if (IsKeyDown_private(Key.LeftShift) || IsKeyDown_private(Key.RightShift)) modifiers |= ModifierKeys.Shift;

            return modifiers;
        }
    }

    internal TextServicesManager TextServicesManager { get; }


    internal TextCompositionManager TextCompositionManager { get; }

    internal bool IsActive => _activeSource is not null;

    private DeferredElementTreeState FocusTreeState
    {
        get
        {
            _focusTreeState ??= new DeferredElementTreeState();

            return _focusTreeState;
        }
    }

    protected abstract KeyStates GetKeyStatesFromSystem(Key key);

    public void ClearFocus()
    {
        Focus(null, false, false, false);
    }

    public IInputElement Focus(IInputElement element)
    {
        DependencyObject oFocus = null;
        var forceToNullIfFailed = false;

        // Validate that elt is either a UIElement, a ContentElement or a UIElement3D.
        if (element != null)
        {
            if (!InputElement.IsValid(element))
                throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, element.GetType()));

            oFocus = (DependencyObject)element;
        }

        // If no element is given for focus, use the root of the active source.
        if (oFocus == null && _activeSource != null)
        {
            oFocus = _activeSource.RootVisual;
            forceToNullIfFailed = true;
        }

        Focus(oFocus, true, true, forceToNullIfFailed);

        return (IInputElement)_focus;
    }

    private void Focus(DependencyObject focus, bool askOld, bool askNew, bool forceToNullIfFailed)
    {
        // Make sure that the element is valid for receiving focus.
        var isValid = true;
        if (focus != null)
        {
            isValid = Keyboard.IsFocusable(focus);

            if (!isValid && forceToNullIfFailed)
            {
                focus = null;
                isValid = true;
            }
        }

        if (isValid)
        {
            // Get the keyboard input provider that provides input for the active source.
            IKeyboardInputProvider keyboardInputProvider = null;
            var containingVisual = InputElement.GetContainingVisual(focus);
            if (containingVisual != null)
            {
                var source = PresentationSource.CriticalFromVisual(containingVisual);
                if (source != null)
                    keyboardInputProvider = (IKeyboardInputProvider)source.GetInputProvider(typeof(KeyboardDevice));
            }

            // Start the focus-change operation.
            TryChangeFocus(focus, keyboardInputProvider, askOld, askNew, forceToNullIfFailed);
        }
    }

    private void Validate_Key(Key key)
    {
        if ((int)key is >= 256 or <= 0)
            throw new InvalidEnumArgumentException("key", (int)key, typeof(Key));
    }

    private bool IsKeyDown_private(Key key)
    {
        return (GetKeyStatesFromSystem(key) & KeyStates.Down) == KeyStates.Down;
    }

    public bool IsKeyDown(Key key)
    {
        //             VerifyAccess();
        Validate_Key(key);
        return IsKeyDown_private(key);
    }

    public bool IsKeyUp(Key key)
    {
        //             VerifyAccess();
        Validate_Key(key);
        return !IsKeyDown_private(key);
    }

    public bool IsKeyToggled(Key key)
    {
        //             VerifyAccess();
        Validate_Key(key);
        return (GetKeyStatesFromSystem(key) & KeyStates.Toggled) == KeyStates.Toggled;
    }

    public KeyStates GetKeyStates(Key key)
    {
        Validate_Key(key);
        return GetKeyStatesFromSystem(key);
    }

    private void TryChangeFocus(DependencyObject newFocus, IKeyboardInputProvider keyboardInputProvider, bool askOld,
        bool askNew, bool forceToNullIfFailed)
    {
        var changeFocus = true;
        var timeStamp = Environment.TickCount;
        var oldFocus = _focus; // This is required, used below to see if focus has been delegated

        if (newFocus != _focus)
        {
            // If requested, and there is currently something with focus
            // Send the PreviewLostKeyboardFocus event to see if the object losing focus want to cancel it.
            // - no need to check "changeFocus" here as it was just previously unconditionally set to true
            if (askOld && _focus != null)
            {
                KeyboardFocusChangedEventArgs previewLostFocus =
                    new(this, timeStamp, (IInputElement)_focus, (IInputElement)newFocus)
                    {
                        RoutedEvent = Keyboard.PreviewLostKeyboardFocusEvent,
                        Source = _focus
                    };
                _inputManager?.ProcessInput(previewLostFocus);

                // is handled the right indication of canceled?
                if (previewLostFocus.Handled) changeFocus = false;
            }

            // If requested, and there is an object to specified to take focus
            // Send the PreviewGotKeyboardFocus event to see if the object gaining focus want to cancel it.
            // - must also check "changeFocus", no point in checking if the "previewLostFocus" event
            //   above already cancelled it
            if (askNew && changeFocus && newFocus != null)
            {
                KeyboardFocusChangedEventArgs previewGotFocus =
                    new(this, timeStamp, (IInputElement)_focus, (IInputElement)newFocus)
                    {
                        RoutedEvent = Keyboard.PreviewGotKeyboardFocusEvent,
                        Source = newFocus
                    };
                _inputManager?.ProcessInput(previewGotFocus);

                // is handled the right indication of canceled?
                if (previewGotFocus.Handled) changeFocus = false;
            }

            // If we are setting the focus to an element, see if the InputProvider
            // can take focus for us.
            if (changeFocus && newFocus != null)
            {
                if (keyboardInputProvider != null && Keyboard.IsFocusable(newFocus))
                {
                    // Tell the element we are about to acquire focus through
                    // the input provider.  The element losing focus and the
                    // element receiving focus have all agreed to the
                    // transaction.  This is used by menus to configure the
                    // behavior of focus changes.
                    KeyboardInputProviderAcquireFocusEventArgs acquireFocus = new(this, timeStamp, changeFocus)
                    {
                        RoutedEvent = Keyboard.PreviewKeyboardInputProviderAcquireFocusEvent,
                        Source = newFocus
                    };
                    _inputManager?.ProcessInput(acquireFocus);

                    // Acquire focus through the input provider.
                    changeFocus = keyboardInputProvider.AcquireFocus(false);

                    // Tell the element whether or not we were able to
                    // acquire focus through the input provider.
                    acquireFocus = new KeyboardInputProviderAcquireFocusEventArgs(this, timeStamp, changeFocus)
                    {
                        RoutedEvent = Keyboard.KeyboardInputProviderAcquireFocusEvent,
                        Source = newFocus
                    };
                    _inputManager?.ProcessInput(acquireFocus);
                }
                else
                {
                    changeFocus = false;
                }
            }

            // If the ChangeFocus operation was cancelled or the AcquireFocus operation failed
            // and the "ForceToNullIfFailed" flag was set, we set focus to null
            if (!changeFocus && forceToNullIfFailed && oldFocus == _focus /* Focus is not delegated */)
                // focus might be delegated (e.g. during PreviewGotKeyboardFocus)
                // without actually changing, if it was already on the delegated
                // element.  We can't test for this directly,
                // but if focus is within the desired element we'll assume this
                // is what happened.
                if (newFocus is not IInputElement newFocusElement || !newFocusElement.IsKeyboardFocusWithin)
                {
                    newFocus = null;
                    changeFocus = true;
                }

            // If both the old and new focus elements allowed it, and the
            // InputProvider has acquired it, go ahead and change our internal
            // sense of focus to the desired element.
            if (changeFocus) ChangeFocus(newFocus, timeStamp);
        }
    }

    private void ChangeFocus(DependencyObject focus, int timestamp)
    {
        DependencyObject o = null;

        if (focus != _focus)
        {
            // Update the critical pieces of data.
            var oldFocus = _focus;
            _focus = focus;
            _focusRootVisual = InputElement.GetRootVisual(focus);

            using (Dispatcher.DisableProcessing()) // Disable reentrancy due to locks taken
            {
                // Adjust the handlers we use to track everything.
                if (oldFocus != null)
                {
                    o = oldFocus;
                    if (o is UIElement uie)
                    {
                        uie.IsEnabledChanged -= _isEnabledChangedEventHandler;
                        uie.IsVisibleChanged -= _isVisibleChangedEventHandler;
                        uie.FocusableChanged -= _focusableChangedEventHandler;
                    }
                    else if (o is ContentElement ce)
                    {
                        ce.IsEnabledChanged -= _isEnabledChangedEventHandler;
                        // NOTE: there is no IsVisible property for ContentElements.
                        ce.FocusableChanged -= _focusableChangedEventHandler;
                    }
                    else if (o is UIElement3D uie3D)
                    {
                        uie3D.IsEnabledChanged -= _isEnabledChangedEventHandler;
                        uie3D.IsVisibleChanged -= _isVisibleChangedEventHandler;
                        uie3D.FocusableChanged -= _focusableChangedEventHandler;
                    }
                    else
                    {
                        throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, o.GetType()));
                    }
                }

                if (_focus != null)
                {
                    o = _focus;
                    if (o is UIElement uie)
                    {
                        uie.IsEnabledChanged += _isEnabledChangedEventHandler;
                        uie.IsVisibleChanged += _isVisibleChangedEventHandler;
                        uie.FocusableChanged += _focusableChangedEventHandler;
                    }
                    else if (o is ContentElement ce)
                    {
                        ce.IsEnabledChanged += _isEnabledChangedEventHandler;
                        // NOTE: there is no IsVisible property for ContentElements.
                        ce.FocusableChanged += _focusableChangedEventHandler;
                    }
                    else if (o is UIElement3D uie3D)
                    {
                        uie3D.IsEnabledChanged += _isEnabledChangedEventHandler;
                        uie3D.IsVisibleChanged += _isVisibleChangedEventHandler;
                        uie3D.FocusableChanged += _focusableChangedEventHandler;
                    }
                    else
                    {
                        throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, o.GetType()));
                    }
                }
            }

            // Oddly enough, update the FocusWithinProperty properties first.  This is
            // so any callbacks will see the more-common FocusWithinProperty properties
            // set correctly.
            UIElement.FocusWithinProperty.OnOriginValueChanged(oldFocus, _focus, ref _focusTreeState);

            // Invalidate the IsKeyboardFocused properties.
            if (oldFocus != null)
            {
                o = oldFocus;
                o.SetValue(UIElement.IsKeyboardFocusedPropertyKey, false); // Same property for ContentElements
            }

            if (_focus != null)
            {
                // Invalidate the IsKeyboardFocused property.
                o = _focus;
                o.SetValue(UIElement.IsKeyboardFocusedPropertyKey, true); // Same property for ContentElements
            }

            // Call TestServicesManager change the focus of the InputMethod is enable/disabled accordingly
            // so it's ready befere the GotKeyboardFocusEvent handler is invoked.
            TextServicesManager?.Focus(_focus);

            // InputLanguageManager checks the preferred input languages.
            // This should before GotEvent because the preferred input language
            // should be set at the event handler.
            InputLanguageManager.Current.Focus(_focus, oldFocus);

            // Send the LostKeyboardFocus and GotKeyboardFocus events.
            if (oldFocus != null)
            {
                KeyboardFocusChangedEventArgs lostFocus =
                    new(this, timestamp, (IInputElement)oldFocus, (IInputElement)focus)
                    {
                        RoutedEvent = Keyboard.LostKeyboardFocusEvent,
                        Source = oldFocus
                    };
                _inputManager?.ProcessInput(lostFocus);
            }

            if (_focus != null)
            {
                KeyboardFocusChangedEventArgs gotFocus =
                    new(this, timestamp, (IInputElement)oldFocus, (IInputElement)_focus)
                    {
                        RoutedEvent = Keyboard.GotKeyboardFocusEvent,
                        Source = _focus
                    };
                _inputManager?.ProcessInput(gotFocus);
            }

            // InputMethod checks the preferred ime state.
            // The preferred input methods should be applied after Cicero TIP gots SetFocus callback.
            InputMethod.Current.GotKeyboardFocus(_focus);

            //Could be also built-in into IsKeyboardFocused_Changed static on UIElement, ContentElement and UIElement3D.
            //However the Automation likes to go immediately back on us so it would be better be last one...
            AutomationPeer.RaiseFocusChangedEventHelper((IInputElement)_focus);
        }
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // The element with focus just became disabled.
        //
        // We can't leave focus on a disabled element, so move it.
        ReevaluateFocusAsync(null, null, false);
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // The element with focus just became non-visible (collapsed or hidden).
        //
        // We can't leave focus on a non-visible element, so move it.
        ReevaluateFocusAsync(null, null, false);
    }

    private void OnFocusableChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // The element with focus just became unfocusable.
        //
        // We can't leave focus on an unfocusable element, so move it.
        ReevaluateFocusAsync(null, null, false);
    }

    internal void ReevaluateFocusAsync(DependencyObject element, DependencyObject oldParent, bool isCoreParent)
    {
        if (element != null)
        {
            if (isCoreParent)
                FocusTreeState.SetCoreParent(element, oldParent);
            else
                FocusTreeState.SetLogicalParent(element, oldParent);
        }

        // It would be best to re-evaluate anything dependent on the hit-test results
        // immediately after layout & rendering are complete.  Unfortunately this can
        // lead to an infinite loop.  Consider the following scenario:
        //
        // If the mouse is over an element, hide it.
        //
        // This never resolves to a "correct" state.  When the mouse moves over the
        // element, the element is hidden, so the mouse is no longer over it, so the
        // element is shown, but that means the mouse is over it again.  Repeat.
        //
        // We push our re-evaluation to a priority lower than input processing so that
        // the user can change the input device to avoid the infinite loops, or close
        // the app if nothing else works.
        //
        _reevaluateFocusOperation ??= Dispatcher.BeginInvoke(DispatcherPriority.Input, _reevaluateFocusCallback, null);
    }

    private object ReevaluateFocusCallback(object arg)
    {
        _reevaluateFocusOperation = null;

        if (_focus == null) return null;

        //
        // Reevaluate the eligability of the focused element to actually
        // have focus.  If that element is no longer focusable, then search
        // for an ancestor that is.
        //
        var element = _focus;
        while (element != null)
        {
            if (Keyboard.IsFocusable(element)) break;

            // Walk the current tree structure.
            element = DeferredElementTreeState.GetCoreParent(element, null);
        }

        // Get the PresentationSource that contains the element to be focused.
        PresentationSource presentationSource = null;
        var visualContainer = InputElement.GetContainingVisual(element);
        if (visualContainer != null) presentationSource = PresentationSource.CriticalFromVisual(visualContainer);

        // The default action is to reset focus to the root element
        // of the active presentation source.
        var moveFocus = true;
        DependencyObject moveFocusTo = null;

        if (presentationSource != null)
            if (presentationSource.GetInputProvider(typeof(KeyboardDevice)) is IKeyboardInputProvider keyboardProvider)
                // Confirm with the keyboard provider for this
                // presentation source that it has acquired focus.
                if (keyboardProvider.AcquireFocus(true))
                {
                    if (element == _focus)
                    {
                        // The focus element is still good.
                        moveFocus = false;
                    }
                    else
                    {
                        // The focus element is no longer focusable, but we found
                        // an ancestor that is, so move focus there.
                        moveFocus = true;
                        moveFocusTo = element;
                    }
                }

        if (moveFocus)
        {
            if (moveFocusTo is null && _activeSource is not null) moveFocusTo = _activeSource.RootVisual;

            Focus(moveFocusTo, false, true, true);
        }
        else
        {
            // Refresh FocusWithinProperty so that ReverseInherited Flags are updated.
            //
            // We only need to do this if there is any information about the old
            // tree structure.
            if (_focusTreeState != null && !_focusTreeState.IsEmpty)
                UIElement.FocusWithinProperty.OnOriginValueChanged(_focus, _focus, ref _focusTreeState);
        }

        return null;
    }

    private void PreProcessInput(object sender, PreProcessInputEventArgs e)
    {
        var keyboardInput = ExtractRawKeyboardInputReport(e, InputManager.PreviewInputReportEvent);
        if (keyboardInput != null)
            // Claim the input for the keyboard.
            e.StagingItem.Input.Device = this;
    }

    private void PreNotifyInput(object sender, NotifyInputEventArgs e)
    {
        var keyboardInput = ExtractRawKeyboardInputReport(e, InputManager.PreviewInputReportEvent);
        if (keyboardInput != null)
        {
            CheckForDisconnectedFocus();

            // Activation
            //
            // MITIGATION: KEYBOARD_STATE_OUT_OF_SYNC
            //
            // It is very important that we allow multiple activate events.
            // This is how we deal with the fact that Win32 sometimes sends
            // us a WM_SETFOCUS message BEFORE it has updated it's internal
            // internal keyboard state information.  When we get the
            // WM_SETFOCUS message, we activate the keyboard with the
            // keyboard state (even though it could be wrong).  Then when
            // we get the first "real" keyboard input event, we activate
            // the keyboard again, since Win32 will have updated the
            // keyboard state correctly by then.
            //
            if ((keyboardInput.Actions & RawKeyboardActions.Activate) == RawKeyboardActions.Activate)
            {
                //if active source is null, no need to do special-case handling
                if (_activeSource == null)
                {
                    // we are now active.
                    _activeSource = keyboardInput.InputSource;
                }
                else if (_activeSource != keyboardInput.InputSource)
                {
                    var toDeactivate = _activeSource.GetInputProvider(typeof(KeyboardDevice)) as IKeyboardInputProvider;

                    // we are now active.
                    _activeSource = keyboardInput.InputSource;

                    toDeactivate?.NotifyDeactivate();
                }
            }

            // Generally, we need to check against redundant actions.
            // We never prevet the raw event from going through, but we
            // will only generate the high-level events for non-redundant
            // actions.  We store the set of non-redundant actions in
            // the dictionary of this event.

            // If the input is reporting a key down, the action is never
            // considered redundant.
            if ((keyboardInput.Actions & RawKeyboardActions.KeyDown) == RawKeyboardActions.KeyDown)
            {
                var actions = GetNonRedundantActions(e);
                actions |= RawKeyboardActions.KeyDown;
                e.StagingItem.SetData(_tagNonRedundantActions, actions);

                // Pass along the key that was pressed, and update our state.
                var key = KeyInterop.KeyFromVirtualKey(keyboardInput.VirtualKey);
                e.StagingItem.SetData(_tagKey, key);
                e.StagingItem.SetData(_tagScanCode, new ScanCode(keyboardInput.ScanCode, keyboardInput.IsExtendedKey));

                // Tell the InputManager that the MostRecentDevice is us.
                _inputManager?.MostRecentInputDevice = this;
            }

            // We are missing detection for redundant ups
            if ((keyboardInput.Actions & RawKeyboardActions.KeyUp) == RawKeyboardActions.KeyUp)
            {
                var actions = GetNonRedundantActions(e);
                actions |= RawKeyboardActions.KeyUp;
                e.StagingItem.SetData(_tagNonRedundantActions, actions);

                // Pass along the key that was pressed, and update our state.
                var key = KeyInterop.KeyFromVirtualKey(keyboardInput.VirtualKey);
                e.StagingItem.SetData(_tagKey, key);
                e.StagingItem.SetData(_tagScanCode, new ScanCode(keyboardInput.ScanCode, keyboardInput.IsExtendedKey));

                // Tell the InputManager that the MostRecentDevice is us.
                _inputManager?.MostRecentInputDevice = this;
            }
        }

        // On KeyDown, we might need to set the Repeat flag

        if (e.StagingItem.Input.RoutedEvent == Keyboard.PreviewKeyDownEvent)
        {
            CheckForDisconnectedFocus();

            var args = (KeyEventArgs)e.StagingItem.Input;

            // Is this the same as the previous key?  (Look at the real key, e.g. TextManager
            // might have changed args.Key it to Key.TextInput.)

            if (_previousKey == args.RealKey)
            {
                // Yes, this is a repeat (we got the keydown for it twice, with no KeyUp in between)
                args.SetRepeat(true);
            }

            // Otherwise, keep this key to check against next time.
            else
            {
                _previousKey = args.RealKey;
                args.SetRepeat(false);
            }
        }

        // On KeyUp, we clear Repeat flag
        else if (e.StagingItem.Input.RoutedEvent == Keyboard.PreviewKeyUpEvent)
        {
            CheckForDisconnectedFocus();

            var args = (KeyEventArgs)e.StagingItem.Input;
            args.SetRepeat(false);

            // Clear _previousKey, so that down/up/down/up doesn't look like a repeat
            _previousKey = Key.None;
        }
    }

    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        // PreviewKeyDown --> KeyDown
        if (e.StagingItem.Input.RoutedEvent == Keyboard.PreviewKeyDownEvent)
        {
            CheckForDisconnectedFocus();

            if (!e.StagingItem.Input.Handled)
            {
                var previewKeyDown = (KeyEventArgs)e.StagingItem.Input;

                // Dig out the real key.
                var isSystemKey = false;
                var isImeProcessed = false;
                var isDeadCharProcessed = false;
                var key = previewKeyDown.Key;
                if (key == Key.System)
                {
                    isSystemKey = true;
                    key = previewKeyDown.RealKey;
                }
                else if (key == Key.ImeProcessed)
                {
                    isImeProcessed = true;
                    key = previewKeyDown.RealKey;
                }
                else if (key == Key.DeadCharProcessed)
                {
                    isDeadCharProcessed = true;
                    key = previewKeyDown.RealKey;
                }

                KeyEventArgs keyDown = new(this, previewKeyDown.UnsafeInputSource, previewKeyDown.Timestamp, key);
                keyDown.SetRepeat(previewKeyDown.IsRepeat);

                // Mark the new event as SystemKey as appropriate.
                if (isSystemKey)
                    keyDown.MarkSystem();
                else if (isImeProcessed)
                    // Mark the new event as ImeProcessed as appropriate.
                    keyDown.MarkImeProcessed();
                else if (isDeadCharProcessed) keyDown.MarkDeadCharProcessed();

                keyDown.RoutedEvent = Keyboard.KeyDownEvent;
                keyDown.ScanCode = previewKeyDown.ScanCode;
                keyDown.IsExtendedKey = previewKeyDown.IsExtendedKey;
                e.PushInput(keyDown, e.StagingItem);
            }
        }

        // PreviewKeyUp --> KeyUp
        if (e.StagingItem.Input.RoutedEvent == Keyboard.PreviewKeyUpEvent)
        {
            CheckForDisconnectedFocus();

            if (!e.StagingItem.Input.Handled)
            {
                var previewKeyUp = (KeyEventArgs)e.StagingItem.Input;

                // Dig out the real key.
                var isSystemKey = false;
                var isImeProcessed = false;
                var isDeadCharProcessed = false;
                var key = previewKeyUp.Key;
                if (key == Key.System)
                {
                    isSystemKey = true;
                    key = previewKeyUp.RealKey;
                }
                else if (key == Key.ImeProcessed)
                {
                    isImeProcessed = true;
                    key = previewKeyUp.RealKey;
                }
                else if (key == Key.DeadCharProcessed)
                {
                    isDeadCharProcessed = true;
                    key = previewKeyUp.RealKey;
                }

                KeyEventArgs keyUp = new(this, previewKeyUp.UnsafeInputSource, previewKeyUp.Timestamp, key);

                // Mark the new event as SystemKey as appropriate.
                if (isSystemKey)
                    keyUp.MarkSystem();
                else if (isImeProcessed)
                    // Mark the new event as ImeProcessed as appropriate.
                    keyUp.MarkImeProcessed();
                else if (isDeadCharProcessed) keyUp.MarkDeadCharProcessed();

                keyUp.RoutedEvent = Keyboard.KeyUpEvent;
                keyUp.ScanCode = previewKeyUp.ScanCode;
                keyUp.IsExtendedKey = previewKeyUp.IsExtendedKey;
                e.PushInput(keyUp, e.StagingItem);
            }
        }

        var keyboardInput = ExtractRawKeyboardInputReport(e, InputManager.InputReportEvent);
        if (keyboardInput != null)
        {
            CheckForDisconnectedFocus();

            if (!e.StagingItem.Input.Handled)
            {
                // In general, this is where we promote the non-redundant
                // reported actions to our premier events.
                var actions = GetNonRedundantActions(e);

                // Raw --> PreviewKeyDown
                if ((actions & RawKeyboardActions.KeyDown) == RawKeyboardActions.KeyDown)
                {
                    var key = (Key)e.StagingItem.GetData(_tagKey);
                    if (key != Key.None)
                    {
                        KeyEventArgs previewKeyDown =
                            new(this, keyboardInput.InputSource, keyboardInput.Timestamp, key);
                        var scanCode = (ScanCode)e.StagingItem.GetData(_tagScanCode);
                        previewKeyDown.ScanCode = scanCode.Code;
                        previewKeyDown.IsExtendedKey = scanCode.IsExtended;
                        if (keyboardInput.IsSystemKey) previewKeyDown.MarkSystem();
                        previewKeyDown.RoutedEvent = Keyboard.PreviewKeyDownEvent;
                        e.PushInput(previewKeyDown, e.StagingItem);
                    }
                }

                // Raw --> PreviewKeyUp
                if ((actions & RawKeyboardActions.KeyUp) == RawKeyboardActions.KeyUp)
                {
                    var key = (Key)e.StagingItem.GetData(_tagKey);
                    if (key != Key.None)
                    {
                        KeyEventArgs previewKeyUp = new(this, keyboardInput.InputSource, keyboardInput.Timestamp, key);
                        var scanCode = (ScanCode)e.StagingItem.GetData(_tagScanCode);
                        previewKeyUp.ScanCode = scanCode.Code;
                        previewKeyUp.IsExtendedKey = scanCode.IsExtended;
                        if (keyboardInput.IsSystemKey) previewKeyUp.MarkSystem();
                        previewKeyUp.RoutedEvent = Keyboard.PreviewKeyUpEvent;
                        e.PushInput(previewKeyUp, e.StagingItem);
                    }
                }
            }

            // Deactivate
            if ((keyboardInput.Actions & RawKeyboardActions.Deactivate) == RawKeyboardActions.Deactivate)
                if (IsActive)
                {
                    _activeSource = null;

                    // Even if handled, a keyboard deactivate results in a lost focus.
                    ChangeFocus(null, e.StagingItem.Input.Timestamp);
                }
        }
    }

    private RawKeyboardInputReport ExtractRawKeyboardInputReport(NotifyInputEventArgs e, RoutedEvent Event)
    {
        RawKeyboardInputReport keyboardInput = null;

        if (e.StagingItem.Input is InputReportEventArgs input)
            if (input.Report.Type == InputType.Keyboard && input.RoutedEvent == Event)
                keyboardInput = input.Report as RawKeyboardInputReport;

        return keyboardInput;
    }

    private RawKeyboardActions GetNonRedundantActions(NotifyInputEventArgs e)
    {
        RawKeyboardActions actions;

        // The CLR throws a null-ref exception if it tries to unbox a
        // null.  So we have to special case that.
        var o = e.StagingItem.GetData(_tagNonRedundantActions);
        if (o != null)
            actions = (RawKeyboardActions)o;
        else
            actions = new RawKeyboardActions();

        return actions;
    }


    // at the moment we don't have a good way of detecting when an
    // element gets deleted from the tree (logical or visual).  The
    // best we can do right now is clear out the focus if we detect
    // that the tree containing the focus was disconnected.
    private bool CheckForDisconnectedFocus()
    {
        var wasDisconnected = false;

        if (InputElement.GetRootVisual(_focus) != _focusRootVisual)
        {
            wasDisconnected = true;
            Focus(null);
        }

        return wasDisconnected;
    }

    private class ScanCode
    {
        internal ScanCode(int code, bool isExtended)
        {
            Code = code;
            IsExtended = isExtended;
        }

        internal int Code { get; }

        internal bool IsExtended { get; }
    }
}