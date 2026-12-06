// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Automation;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Input;

public sealed class InputManager : DispatcherObject
{
    internal static readonly RoutedEvent PreviewInputReportEvent =
        GlobalEventManager.RegisterRoutedEvent("PreviewInputReport", RoutingStrategy.Tunnel,
            typeof(InputReportEventHandler), typeof(InputManager));

    internal static readonly RoutedEvent InputReportEvent = GlobalEventManager.RegisterRoutedEvent("InputReport",
        RoutingStrategy.Bubble, typeof(InputReportEventHandler), typeof(InputManager));

    // Synchronized input automation related fields

    // Used to indicate whether any element is currently listening for synchronized input. 

    // Element listening for synchronized input.

    // Input event the element is listening on.

    // Complementary pair of input event the element is listening on.

    // Input type the element is listening on.

    // Used to track state of synchronized input.

    // Used to store the DispatcherOperation that waits until KeyDowns are translated to fire the corresponding AutomationEvent.
    private static DispatcherOperation _synchronizedInputAsyncClearOperation;

    // Lock used to serialize access to synchronized input related static fields.
    private static readonly object _synchronizedInputLock = new();

    private readonly DispatcherOperationCallback _continueProcessingStagingAreaCallback;

    private readonly DispatcherOperationCallback _hitTestInvalidatedAsyncCallback;

    private readonly Hashtable _inputProviders = new();

    // Timer used to synchronize the input devices periodically
    private readonly DispatcherTimer _inputTimer;
    private readonly EventHandler _layoutUpdatedCallback;

    private readonly Stack _stagingArea;
    private bool _continueProcessingStagingArea;
    private DispatcherOperation _hitTestInvalidatedAsyncOperation;

    private int _menuModeCount;

    private NotifyInputEventArgs _notifyInputEventArgs;
    private Tuple<NotifyInputEventHandler, Delegate[]> _postNotifyInput;
    private Tuple<ProcessInputEventHandler, Delegate[]> _postProcessInput;
    private Tuple<NotifyInputEventHandler, Delegate[]> _preNotifyInput;

    // These four events introduced for security purposes. Rather than just store the multicast delegate
    // and have to do GetInvocationList on each invocation (in order to invoke delegates in reverse-registered
    // order), we get the invocation list when the events are updated, and then use that cached list
    // on every invocation.
    private Tuple<PreProcessInputEventHandler, Delegate[]> _preProcessInput;
    private PreProcessInputEventArgs _preProcessInputEventArgs;
    private ProcessInputEventArgs _processInputEventArgs;

    private InputManager()
    {
#if !WPF_XPLAT
        // STA Requirement
        //
        // Avalon doesn't necessarily require STA, but many components do.  Examples
        // include Cicero, OLE, COM, etc.  So we throw an exception here if the
        // thread is not STA.
        if(Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
        {
            throw new InvalidOperationException(SR.RequiresSTA);
        }
#endif

        _stagingArea = new Stack();

        PrimaryKeyboardDevice = new Win32KeyboardDevice(this);
        PrimaryMouseDevice = new Win32MouseDevice(this);
        PrimaryCommandDevice = new CommandDevice(this);

        _continueProcessingStagingAreaCallback = ContinueProcessingStagingArea;

        _hitTestInvalidatedAsyncOperation = null;
        _hitTestInvalidatedAsyncCallback = HitTestInvalidatedAsyncCallback;

        _layoutUpdatedCallback = OnLayoutUpdated; //need to cache it, LM only keeps weak ref
        ContextLayoutManager.From(Dispatcher).LayoutEvents.Add(_layoutUpdatedCallback);

        // Timer used to synchronize the input devices periodically
        _inputTimer = new DispatcherTimer(DispatcherPriority.Background);
        _inputTimer.Tick += ValidateInputDevices;
        _inputTimer.Interval = TimeSpan.FromMilliseconds(125);
    }

    public static InputManager Current => GetCurrentInputManagerImpl();

    internal static InputManager UnsecureCurrent => GetCurrentInputManagerImpl();

    internal static bool IsSynchronizedInput { get; private set; }

    internal static RoutedEvent[] SynchronizedInputEvents { get; private set; }

    internal static RoutedEvent[] PairedSynchronizedInputEvents { get; private set; }

    internal static SynchronizedInputType SynchronizeInputType { get; private set; }

    internal static DependencyObject ListeningElement { get; private set; }

    internal static SynchronizedInputStates SynchronizedInputState { get; set; } =
        SynchronizedInputStates.NoOpportunity;

    public ICollection InputProviders => UnsecureInputProviders;


    internal ICollection UnsecureInputProviders => _inputProviders.Keys;

    public KeyboardDevice PrimaryKeyboardDevice { get; }

    public MouseDevice PrimaryMouseDevice { get; }

    internal StylusLogic StylusLogic => StylusLogic.CurrentStylusLogic;

    internal CommandDevice PrimaryCommandDevice { get; }

    internal bool InDragDrop { get; set; }

    public InputDevice MostRecentInputDevice { get; internal set; }

    public bool IsInMenuMode => _menuModeCount > 0;

    private static InputManager GetCurrentInputManagerImpl()
    {
        InputManager inputManager = null;

        var dispatcher = Dispatcher.CurrentDispatcher;
        inputManager = dispatcher.InputManager as InputManager;

        if (inputManager == null)
        {
            inputManager = new InputManager();
            dispatcher.InputManager = inputManager;
        }

        return inputManager;
    }

    public event PreProcessInputEventHandler PreProcessInput
    {
        add => EventHelper.AddHandler(ref _preProcessInput, value);
        remove => EventHelper.RemoveHandler(ref _preProcessInput, value);
    }

    public event NotifyInputEventHandler PreNotifyInput
    {
        add => EventHelper.AddHandler(ref _preNotifyInput, value);
        remove => EventHelper.RemoveHandler(ref _preNotifyInput, value);
    }

    public event NotifyInputEventHandler PostNotifyInput
    {
        add => EventHelper.AddHandler(ref _postNotifyInput, value);
        remove => EventHelper.RemoveHandler(ref _postNotifyInput, value);
    }

    public event ProcessInputEventHandler PostProcessInput
    {
        add => EventHelper.AddHandler(ref _postProcessInput, value);
        remove => EventHelper.RemoveHandler(ref _postProcessInput, value);
    }

    internal event KeyEventHandler TranslateAccelerator
    {
        add => _translateAccelerator += value;
        remove => _translateAccelerator -= value;
    }

    internal void RaiseTranslateAccelerator(KeyEventArgs e)
    {
        if (_translateAccelerator != null) _translateAccelerator(this, e);
    }

    internal InputProviderSite RegisterInputProvider(IInputProvider inputProvider)
    {
        //             VerifyAccess();


        // Create a site for this provider, and keep track of it.
        InputProviderSite site = new(this, inputProvider);
        _inputProviders[inputProvider] = site;

        return site;
    }

    internal void UnregisterInputProvider(IInputProvider inputProvider)
    {
        _inputProviders.Remove(inputProvider);
    }

    public void PushMenuMode(PresentationSource menuSite)
    {
        ArgumentNullException.ThrowIfNull(menuSite);
        menuSite.VerifyAccess();

        menuSite.PushMenuMode();
        _menuModeCount += 1;

        if (1 == _menuModeCount)
        {
            var enterMenuMode = EnterMenuMode;
            if (null != enterMenuMode) enterMenuMode(null, EventArgs.Empty);
        }
    }

    public void PopMenuMode(PresentationSource menuSite)
    {
        ArgumentNullException.ThrowIfNull(menuSite);
        menuSite.VerifyAccess();

        if (_menuModeCount <= 0) throw new InvalidOperationException();

        menuSite.PopMenuMode();
        _menuModeCount -= 1;

        if (0 == _menuModeCount)
        {
            var leaveMenuMode = LeaveMenuMode;
            if (null != leaveMenuMode) leaveMenuMode(null, EventArgs.Empty);
        }
    }

    public event EventHandler EnterMenuMode;

    public event EventHandler LeaveMenuMode;

    public event EventHandler HitTestInvalidatedAsync;

    internal void NotifyHitTestInvalidated()
    {
        // The HitTest result may have changed for someone somewhere.
        // Raise the HitTestInvalidatedAsync event after the next layout.
        if (_hitTestInvalidatedAsyncOperation == null)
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
            _hitTestInvalidatedAsyncOperation = Dispatcher.BeginInvoke(DispatcherPriority.Input,
                _hitTestInvalidatedAsyncCallback,
                null);
        else if (_hitTestInvalidatedAsyncOperation.Priority == DispatcherPriority.Inactive)
            // This means that we are currently waiting for the timer to expire so
            // that we can promote the current queue item to Input prority. Since
            // we are now being told that we need to re-hittest, we simply stop the
            // timer and promote the queue item right now instead of waiting for expiry.
            ValidateInputDevices(this, EventArgs.Empty);
    }


    internal static void SafeCurrentNotifyHitTestInvalidated()
    {
        UnsecureCurrent.NotifyHitTestInvalidated();
    }

    private object HitTestInvalidatedAsyncCallback(object arg)
    {
        _hitTestInvalidatedAsyncOperation = null;
        if (HitTestInvalidatedAsync != null) HitTestInvalidatedAsync(this, EventArgs.Empty);

        return null;
    }

    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        NotifyHitTestInvalidated();
    }

    internal void InvalidateInputDevices()
    {
        // If there is no pending ansyc hittest operation

        if (_hitTestInvalidatedAsyncOperation == null)
        {
            // Post an inactive item to the queue. When the timer expires
            // we will promote this queue item to Input priority.

            _hitTestInvalidatedAsyncOperation = Dispatcher.BeginInvoke(DispatcherPriority.Inactive,
                _hitTestInvalidatedAsyncCallback,
                null);

            // Start the input timer

            _inputTimer.IsEnabled = true;
        }
    }

    private void ValidateInputDevices(object sender, EventArgs e)
    {
        // It turns out that somehow we get here after the DispatcherOperation has been dispatched and we 
        // need to no-op on that.

        // Promote the pending DispatcherOperation to Input Priority
        _hitTestInvalidatedAsyncOperation?.Priority = DispatcherPriority.Input;

        // Stop the input timer

        _inputTimer.IsEnabled = false;
    }

    public bool ProcessInput(InputEventArgs input)
    {
        //             VerifyAccess();

        ArgumentNullException.ThrowIfNull(input);

        // Push a marker indicating the portion of the staging area
        // that needs to be processed.
        PushMarker();

        // Push the input to be processed onto the staging area.
        PushInput(input, null);

        // Post a work item to continue processing the staging area
        // in case someone pushes a dispatcher frame in the middle
        // of input processing.
        RequestContinueProcessingStagingArea();

        // Now drain the staging area up to the marker we pushed.
        var handled = ProcessStagingArea();
        return handled;
    }

    internal StagingAreaInputItem PushInput(StagingAreaInputItem inputItem)
    {
        _stagingArea.Push(inputItem);
        return inputItem;
    }

    internal StagingAreaInputItem PushInput(InputEventArgs input, StagingAreaInputItem promote)
    {
        StagingAreaInputItem item = new(false);
        item.Reset(input, promote);

        return PushInput(item);
    }

    internal StagingAreaInputItem PushMarker()
    {
        StagingAreaInputItem item = new(true);

        return PushInput(item);
    }

    internal StagingAreaInputItem PopInput()
    {
        object input = null;

        if (_stagingArea.Count > 0) input = _stagingArea.Pop();

        return input as StagingAreaInputItem;
    }


    internal StagingAreaInputItem PeekInput()
    {
        object input = null;

        if (_stagingArea.Count > 0) input = _stagingArea.Peek();

        return input as StagingAreaInputItem;
    }

    internal object ContinueProcessingStagingArea(object unused)
    {
        _continueProcessingStagingArea = false;

        // It is possible that we can be re-entered by a nested
        // dispatcher frame.  Continue processing the staging
        // area if we need to.
        if (_stagingArea.Count > 0)
        {
            // Before we actually start to drain the staging area, we need
            // to post a work item to process more input.  This enables us
            // to process more input if we enter a nested pump.
            RequestContinueProcessingStagingArea();

            // Now synchronously drain the staging area.
            ProcessStagingArea();
        }

        return null;
    }

    // When called, InputManager will get into synchronized input processing mode.
    internal static bool StartListeningSynchronizedInput(DependencyObject d, SynchronizedInputType inputType)
    {
        lock (_synchronizedInputLock)
        {
            if (IsSynchronizedInput) return false;

            IsSynchronizedInput = true;
            SynchronizedInputState = SynchronizedInputStates.NoOpportunity;
            ListeningElement = d;
            SynchronizeInputType = inputType;
            SynchronizedInputEvents = SynchronizedInputHelper.MapInputTypeToRoutedEvents(inputType);
            PairedSynchronizedInputEvents =
                SynchronizedInputHelper.MapInputTypeToRoutedEvents(
                    SynchronizedInputHelper.GetPairedInputType(inputType));
            return true;
        }
    }

    // This method is used to cancel synchronized input processing.
    internal static void CancelSynchronizedInput()
    {
        lock (_synchronizedInputLock)
        {
            IsSynchronizedInput = false;
            SynchronizedInputState = SynchronizedInputStates.NoOpportunity;
            ListeningElement = null;
            SynchronizedInputEvents = null;
            PairedSynchronizedInputEvents = null;
            _synchronizedInputAsyncClearOperation?.Abort();
            _synchronizedInputAsyncClearOperation = null;
        }
    }


    private bool ProcessStagingArea()
    {
        var handled = false;

        // For performance reasons, try to reuse the input event args.
        // If we are reentrered, we have to start over with fresh event
        // args, so we clear the member variables before continuing.
        // Also, we cannot simply make an single instance of the
        // PreProcessedInputEventArgs and cast it to NotifyInputEventArgs
        // or ProcessInputEventArgs because a malicious user could upcast
        // the object and call inappropriate methods.
        var notifyInputEventArgs = _notifyInputEventArgs ?? new NotifyInputEventArgs();
        var processInputEventArgs = _processInputEventArgs ?? new ProcessInputEventArgs();
        var preProcessInputEventArgs = _preProcessInputEventArgs ?? new PreProcessInputEventArgs();
        _notifyInputEventArgs = null;
        _processInputEventArgs = null;
        _preProcessInputEventArgs = null;

        // Because we can be reentered, we can't just enumerate over the
        // staging area - that could throw an exception if the queue
        // changes underneath us.  Instead, just loop until we find a
        // frame marker or until the staging area is empty.
        StagingAreaInputItem item = null;
        while ((item = PopInput()) != null)
        {
            // If we found a marker, we have reached the end of a
            // "section" of the staging area.  We just return from
            // the synchronous processing of the staging area.
            // If a dispatcher frame has been pushed by someone, this
            // will not return to the original ProcessInput.  Instead
            // it will unwind to the dispatcher and since we have
            // already pushed a work item to continue processing the
            // input, it will simply call back into us to do more
            // processing.  At which point we will continue to drain
            // the staging area.  This could cause strage behavior,
            // but it is deemed more acceptable than stalling input
            // processing.

            // In the future, in ordre to 
            // make sure we all agree on this.  We could also
            // just delay the rest of the staging area until
            // the dispatcher frame finishes.  Unfortunately,
            // this means one could receive an input event for
            // something that happened a long time ago.
            if (item.IsMarker) break;

            // Pre-Process the input.  This could modify the staging
            // area, and it could cancel the processing of this
            // input event.
            //
            // Because we use multi-cast delegates, we always have to
            // create a new multi-cast delegate when we add or remove
            // a handler.  This means we can just call the current
            // multi-cast delegate instance, and it is safe to iterate
            // over, even if we get reentered.
            if (_preProcessInput != null)
            {
                preProcessInputEventArgs.Reset(item, this);

                // Invoke the handlers in reverse order so that handlers that
                // users add are invoked before handlers in the system.
                var handlers = _preProcessInput.Item2;
                for (var i = handlers.Length - 1; i >= 0; i--)
                {
                    var handler = (PreProcessInputEventHandler)handlers[i];
                    handler(this, preProcessInputEventArgs);
                }
            }

            if (!preProcessInputEventArgs.Canceled)
            {
                // Pre-Notify the input.
                //
                // Because we use multi-cast delegates, we always have to
                // create a new multi-cast delegate when we add or remove
                // a handler.  This means we can just call the current
                // multi-cast delegate instance, and it is safe to iterate
                // over, even if we get reentered.
                if (_preNotifyInput != null)
                {
                    notifyInputEventArgs.Reset(item, this);

                    // Invoke the handlers in reverse order so that handlers that
                    // users add are invoked before handlers in the system.
                    var handlers = _preNotifyInput.Item2;
                    for (var i = handlers.Length - 1; i >= 0; i--)
                    {
                        var handler = (NotifyInputEventHandler)handlers[i];
                        handler(this, notifyInputEventArgs);
                    }
                }

                // Raise the input event being processed.
                var input = item.Input;

                // Some input events are explicitly associated with
                // an element.  Those that are not are associated with
                // the target of the input device for this event.
                var eventSource = input.Source as DependencyObject;
                if (eventSource == null || !InputElement.IsValid(eventSource as IInputElement))
                    if (input.Device != null)
                        eventSource = input.Device.Target as DependencyObject;

                // During synchronized input processing, event should be discarded if not listening for this input type.
                if (IsSynchronizedInput &&
                    SynchronizedInputHelper.IsMappedEvent(input) &&
                    Array.IndexOf(SynchronizedInputEvents, input.RoutedEvent) < 0 &&
                    Array.IndexOf(PairedSynchronizedInputEvents, input.RoutedEvent) < 0)
                {
                    if (!SynchronizedInputHelper.ShouldContinueListening(input))
                    {
                        // Discard the event
                        SynchronizedInputState = SynchronizedInputStates.Discarded;
                        SynchronizedInputHelper.RaiseAutomationEvents();
                        CancelSynchronizedInput();
                    }
                    else
                    {
                        _synchronizedInputAsyncClearOperation = Dispatcher.BeginInvoke((Action)delegate
                            {
                                // Discard the event
                                SynchronizedInputState = SynchronizedInputStates.Discarded;
                                SynchronizedInputHelper.RaiseAutomationEvents();
                                CancelSynchronizedInput();
                            },
                            DispatcherPriority.Background);
                    }
                }
                else
                {
                    if (eventSource != null)
                    {
                        if (eventSource is UIElement e)
                            e.RaiseEvent(input, true); // Call the "trusted" flavor of RaiseEvent. 
                        else if (eventSource is ContentElement ce)
                            ce.RaiseEvent(input, true); // Call the "trusted" flavor of RaiseEvent.
                        else if
                            (eventSource is UIElement3D e3D)
                            e3D.RaiseEvent(input, true); // Call the "trusted" flavor of RaiseEvent

                        // If synchronized input raise appropriate automation event.

                        if (IsSynchronizedInput && SynchronizedInputHelper.IsListening(ListeningElement, input))
                        {
                            if (!SynchronizedInputHelper.ShouldContinueListening(input))
                            {
                                SynchronizedInputHelper.RaiseAutomationEvents();
                                CancelSynchronizedInput();
                            }
                            else
                            {
                                _synchronizedInputAsyncClearOperation = Dispatcher.BeginInvoke((Action)delegate
                                    {
                                        SynchronizedInputHelper.RaiseAutomationEvents();
                                        CancelSynchronizedInput();
                                    },
                                    DispatcherPriority.Background);
                            }
                        }
                    }
                }

                // Post-Notify the input.
                //
                // Because we use multi-cast delegates, we always have to
                // create a new multi-cast delegate when we add or remove
                // a handler.  This means we can just call the current
                // multi-cast delegate instance, and it is safe to iterate
                // over, even if we get reentered.
                if (_postNotifyInput != null)
                {
                    notifyInputEventArgs.Reset(item, this);

                    // Invoke the handlers in reverse order so that handlers that
                    // users add are invoked before handlers in the system.
                    var handlers = _postNotifyInput.Item2;
                    for (var i = handlers.Length - 1; i >= 0; i--)
                    {
                        var handler = (NotifyInputEventHandler)handlers[i];
                        handler(this, notifyInputEventArgs);
                    }
                }

                // Post-Process the input.  This could modify the staging
                // area.
                //
                // Because we use multi-cast delegates, we always have to
                // create a new multi-cast delegate when we add or remove
                // a handler.  This means we can just call the current
                // multi-cast delegate instance, and it is safe to iterate
                // over, even if we get reentered.
                if (_postProcessInput != null)
                {
                    processInputEventArgs.Reset(item, this);

                    RaiseProcessInputEventHandlers(_postProcessInput, processInputEventArgs);

                    // PreviewInputReport --> InputReport
                    if (item.Input.RoutedEvent == PreviewInputReportEvent)
                        if (!item.Input.Handled)
                        {
                            var previewInputReport = (InputReportEventArgs)item.Input;

                            InputReportEventArgs inputReport = new(previewInputReport.Device, previewInputReport.Report)
                            {
                                RoutedEvent = InputReportEvent
                            };
                            PushInput(inputReport, item);
                        }
                }

                if (input.Handled) handled = true;
            }
        }

        // Store our input event args so that we can use them again, and
        // avoid having to allocate more.
        _notifyInputEventArgs = notifyInputEventArgs;
        _processInputEventArgs = processInputEventArgs;
        _preProcessInputEventArgs = preProcessInputEventArgs;

        // Make sure to throw away the contents of the event args so
        // we don't keep refs around to things we don't mean to.
        _notifyInputEventArgs.Reset(null, null);
        _processInputEventArgs.Reset(null, null);
        _preProcessInputEventArgs.Reset(null, null);

        return handled;
    }

    private void RaiseProcessInputEventHandlers(Tuple<ProcessInputEventHandler, Delegate[]> postProcessInput,
        ProcessInputEventArgs processInputEventArgs)
    {
        processInputEventArgs.StagingItem.Input.MarkAsUserInitiated();

        try
        {
            // Invoke the handlers in reverse order so that handlers that
            // users add are invoked before handlers in the system.
            var handlers = postProcessInput.Item2;
            for (var i = handlers.Length - 1; i >= 0; i--)
            {
                var handler = (ProcessInputEventHandler)handlers[i];
                handler(this, processInputEventArgs);
            }
        }
        finally // we do this in a finally block in case of exceptions
        {
            processInputEventArgs.StagingItem.Input.ClearUserInitiated();
        }
    }


    private void RequestContinueProcessingStagingArea()
    {
        if (!_continueProcessingStagingArea)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, _continueProcessingStagingAreaCallback, null);
            _continueProcessingStagingArea = true;
        }
    }

    private event KeyEventHandler _translateAccelerator;
}