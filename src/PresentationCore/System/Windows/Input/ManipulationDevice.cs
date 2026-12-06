// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections.ObjectModel;
using System.Windows.Input.Manipulations;
using System.Windows.Media;
using MS.Utility;

namespace System.Windows.Input;

internal sealed class ManipulationDevice : InputDevice
{
    private const long
        ThrottleTimeout = TimeSpan.TicksPerSecond * 5; // 5 seconds (in 100ns units) of no activity will throttle down

    [ThreadStatic] private static long LastUpdatedTimestamp;

    [ThreadStatic] private static Dictionary<UIElement, ManipulationDevice> _manipulationDevices;

    private readonly InputManager _inputManager;

    private readonly ManipulationLogic _manipulationLogic;

    private readonly UIElement _target;
    private Func<Point, Point> _compensateForBoundaryFeedback;
    private bool _manipulationEnded;
    private List<IManipulator> _manipulators;
    private IManipulator _removedManipulator;
    private bool _ticking;
    private bool _wasTicking; // boolean used to track suspended manipulation devices

    private ManipulationDevice(UIElement element)
    {
        _target = element;
        ActiveSource = PresentationSource.CriticalFromVisual(element);

        _inputManager = InputManager.UnsecureCurrent;
        _inputManager.PostProcessInput += PostProcessInput;

        _manipulationLogic = new ManipulationLogic(this);
    }

    public override IInputElement Target => _target;

    public override PresentationSource ActiveSource { get; }

    internal ManipulationModes ManipulationMode
    {
        get => _manipulationLogic.ManipulationMode;
        set => _manipulationLogic.ManipulationMode = value;
    }

    internal ManipulationPivot ManipulationPivot
    {
        get => _manipulationLogic.ManipulationPivot;
        set => _manipulationLogic.ManipulationPivot = value;
    }

    internal IInputElement ManipulationContainer
    {
        get => _manipulationLogic.ManipulationContainer;
        set => _manipulationLogic.ManipulationContainer = value;
    }

    internal bool IsManipulationActive => _manipulationLogic.IsManipulationActive;

    private void DetachManipulationDevice()
    {
        _inputManager.PostProcessInput -= PostProcessInput;
    }

    internal static ManipulationDevice AddManipulationDevice(UIElement element)
    {
        Debug.Assert(element != null, "element should be non-null.");

        element.VerifyAccess();

        var device = GetManipulationDevice(element);
        if (device == null)
        {
            _manipulationDevices ??= new Dictionary<UIElement, ManipulationDevice>(2);

            device = new ManipulationDevice(element);
            _manipulationDevices[element] = device;
        }

        return device;
    }

    internal static ManipulationDevice GetManipulationDevice(UIElement element)
    {
        Debug.Assert(element != null, "element should be non-null.");

        if (_manipulationDevices != null)
        {
            _manipulationDevices.TryGetValue(element, out var device);
            return device;
        }

        return null;
    }

    private void RemoveManipulationDevice()
    {
        _wasTicking = false;
        StopTicking();
        DetachManipulationDevice();
        _compensateForBoundaryFeedback = null;

        RemoveAllManipulators();

        _manipulationDevices?.Remove(_target);
    }

    private void RemoveAllManipulators()
    {
        if (_manipulators != null)
        {
            for (var i = _manipulators.Count - 1; i >= 0; i--) _manipulators[i].Updated -= OnManipulatorUpdated;
            _manipulators.Clear();
        }
    }

    internal void AddManipulator(IManipulator manipulator)
    {
        Debug.Assert(manipulator != null);
        VerifyAccess();
        _manipulationEnded = false;

        _manipulators ??= new List<IManipulator>(2);

        _manipulators.Add(manipulator);
        manipulator.Updated += OnManipulatorUpdated;

        // Adding a manipulator counts as an update
        OnManipulatorUpdated(manipulator, EventArgs.Empty);
    }

    internal void RemoveManipulator(IManipulator manipulator)
    {
        Debug.Assert(manipulator != null);
        VerifyAccess();

        manipulator.Updated -= OnManipulatorUpdated;
        _manipulators?.Remove(manipulator);

        // Removing a manipulator counts as an update
        OnManipulatorUpdated(manipulator, EventArgs.Empty);
        if (!_manipulationEnded)
        {
            if (_manipulators == null || _manipulators.Count == 0)
                // cache the last removed manipulator
                _removedManipulator = manipulator;
            // Call ReportFrame so that ManipulationInertiaStarting / ManipulationCompleted 
            // gets called synchronously if needed
            ReportFrame();
            _removedManipulator = null;
        }
    }

    internal IEnumerable<IManipulator> GetManipulatorsReadOnly()
    {
        if (_manipulators != null) return new ReadOnlyCollection<IManipulator>(_manipulators);

        return ReadOnlyCollection<IManipulator>.Empty;
    }

    internal void OnManipulatorUpdated(object sender, EventArgs e)
    {
        // After a period of inactivity, the ManipulationDevice will stop polling at the screen framerate
        // to stop wasting CPU usage. This notification will tell the device that activity is happening
        // so that it can know to poll.

        LastUpdatedTimestamp = ManipulationLogic.GetCurrentTimestamp();
        ResumeAllTicking(); // Resumes the ticking of all the suspended devices on the thread
        StartTicking(); // Ensures that we continue ticking or restart ticking for this device
    }

    internal Point GetTransformedManipulatorPosition(Point point)
    {
        if (_compensateForBoundaryFeedback != null) return _compensateForBoundaryFeedback(point);
        return point;
    }

    private static void ResumeAllTicking()
    {
        if (_manipulationDevices != null)
            foreach (var element in _manipulationDevices.Keys)
            {
                var device = _manipulationDevices[element];
                if (device != null && device._wasTicking)
                {
                    device.StartTicking();
                    device._wasTicking = false;
                }
            }
    }

    private void StartTicking()
    {
        if (!_ticking)
        {
            _ticking = true;
            CompositionTarget.Rendering += OnRendering;
            SubscribeToLayoutUpdate();
        }
    }

    private void StopTicking()
    {
        if (_ticking)
        {
            CompositionTarget.Rendering -= OnRendering;
            _ticking = false;
            UnsubscribeFromLayoutUpdate();
        }
    }

    private void SubscribeToLayoutUpdate()
    {
        _manipulationLogic.ContainerLayoutUpdated += OnContainerLayoutUpdated;
    }

    private void UnsubscribeFromLayoutUpdate()
    {
        _manipulationLogic.ContainerLayoutUpdated -= OnContainerLayoutUpdated;
    }

    private void OnContainerLayoutUpdated(object sender, EventArgs e)
    {
        ReportFrame();
    }

    private void OnRendering(object sender, EventArgs e)
    {
        ReportFrame();

        // If Manipulation didn't activate or becomes disabled, then stop ticking.
        // If we've exceeded the timeout without any manipulators updating, then stop ticking
        // to save energy. If a manipulator updates, we'll start ticking again.
        if (!IsManipulationActive ||
            ManipulationLogic.GetCurrentTimestamp() - LastUpdatedTimestamp > ThrottleTimeout)
        {
            _wasTicking = _ticking; // ReportFrame could have stopped the ticking, hence take the latest value.
            StopTicking();
        }
    }

    private void ReportFrame()
    {
        if (!_manipulationEnded)
        {
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordInput | EventTrace.Keyword.KeywordPerf,
                EventTrace.Level.Info, EventTrace.Event.ManipulationReportFrame, 0);

            _manipulationLogic.ReportFrame(_manipulators);
        }
    }

    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        var inputEventArgs = e.StagingItem.Input;
        if (inputEventArgs.Device == this)
        {
            var routedEvent = inputEventArgs.RoutedEvent;
            if (routedEvent == Manipulation.ManipulationDeltaEvent)
            {
                if (inputEventArgs is ManipulationDeltaEventArgs deltaEventArgs)
                {
                    // During deltas, see if panning feedback is needed on the window
                    var unusedManipulation = deltaEventArgs.UnusedManipulation;
                    _manipulationLogic.RaiseBoundaryFeedback(unusedManipulation, deltaEventArgs.RequestedComplete);
                    _manipulationLogic.PushEventsToDevice();

                    // If a Complete is requested, then pass it along to the manipulation processor
                    if (deltaEventArgs.RequestedComplete)
                    {
                        _manipulationLogic.Complete(deltaEventArgs.RequestedInertia);
                        _manipulationLogic.PushEventsToDevice();
                    }
                    else if (deltaEventArgs.RequestedCancel)
                    {
                        Debug.Assert(!deltaEventArgs.IsInertial);
                        OnManipulationCancel();
                    }
                }
            }
            else if (routedEvent == Manipulation.ManipulationStartingEvent)
            {
                if (inputEventArgs is ManipulationStartingEventArgs startingEventArgs &&
                    startingEventArgs.RequestedCancel) OnManipulationCancel();
            }
            else if (routedEvent == Manipulation.ManipulationStartedEvent)
            {
                if (inputEventArgs is ManipulationStartedEventArgs startedEventArgs)
                {
                    if (startedEventArgs.RequestedComplete)
                    {
                        // If a Complete is requested, pass it along to the manipulation processor
                        _manipulationLogic.Complete(false);
                        _manipulationLogic.PushEventsToDevice();
                    }
                    else if (startedEventArgs.RequestedCancel)
                    {
                        OnManipulationCancel();
                    }
                    else
                    {
                        // Start ticking to produce delta events
                        ResumeAllTicking(); // Resumes the ticking of all the suspended devices on the thread
                        StartTicking(); // Ensures that we continue ticking or restart ticking for this device
                    }
                }
            }
            else if (routedEvent == Manipulation.ManipulationInertiaStartingEvent)
            {
                // Switching from using rendering for ticking to a timer at lower priority (handled by ManipulationLogic)
                StopTicking();

                // Remove all the manipulators so that we dont re-start manipulations accidentally
                RemoveAllManipulators();

                // Initialize inertia
                if (inputEventArgs is ManipulationInertiaStartingEventArgs inertiaEventArgs)
                {
                    if (inertiaEventArgs.RequestedCancel)
                        OnManipulationCancel();
                    else
                        _manipulationLogic.BeginInertia(inertiaEventArgs);
                }
            }
            else if (routedEvent == Manipulation.ManipulationCompletedEvent)
            {
                _manipulationLogic.OnCompleted();
                if (inputEventArgs is ManipulationCompletedEventArgs completedEventArgs)
                {
                    if (completedEventArgs.RequestedCancel)
                    {
                        Debug.Assert(!completedEventArgs.IsInertial);
                        OnManipulationCancel();
                    }
                    else if (!(completedEventArgs.IsInertial && _ticking))
                    {
                        // Remove the manipulation device only if
                        // another manipulation didnot start
                        OnManipulationComplete();
                    }
                }
            }
            else if (routedEvent == Manipulation.ManipulationBoundaryFeedbackEvent)
            {
                if (inputEventArgs is ManipulationBoundaryFeedbackEventArgs boundaryEventArgs)
                    _compensateForBoundaryFeedback = boundaryEventArgs.CompensateForBoundaryFeedback;
            }
        }
    }

    private void OnManipulationCancel()
    {
        _manipulationEnded = true;
        if (_manipulators != null)
        {
            if (_removedManipulator != null)
            {
                Debug.Assert(_manipulators == null || _manipulators.Count == 0);
                // Report Manipulation Cancel to last removed manipulator
                _removedManipulator.ManipulationEnded(true);
            }
            else
            {
                // Report Manipulation Cancel to all the remaining manipulators
                List<IManipulator> manipulators = new(_manipulators);
                foreach (var manipulator in manipulators) manipulator.ManipulationEnded(true);
            }
        }

        RemoveManipulationDevice();
    }

    private void OnManipulationComplete()
    {
        _manipulationEnded = true;
        if (_manipulators != null)
        {
            // Report Manipulation Complete to all the remaining manipulators
            List<IManipulator> manipulators = new(_manipulators);
            foreach (var manipulator in manipulators) manipulator.ManipulationEnded(false);
        }

        RemoveManipulationDevice();
    }

    internal void SetManipulationParameters(ManipulationParameters2D parameter)
    {
        _manipulationLogic.SetManipulationParameters(parameter);
    }

    internal void CompleteManipulation(bool withInertia)
    {
        if (_manipulationLogic != null)
        {
            _manipulationLogic.Complete(withInertia);
            _manipulationLogic.PushEventsToDevice();
        }
    }

    internal void ProcessManipulationInput(InputEventArgs e)
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordInput | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Info, EventTrace.Event.ManipulationEventRaised, 0);

        _inputManager.ProcessInput(e);
    }
}