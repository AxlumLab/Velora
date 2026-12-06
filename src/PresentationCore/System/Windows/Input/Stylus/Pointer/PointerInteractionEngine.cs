// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media;
using MS.Win32.Pointer;

namespace System.Windows.Input.StylusPointer;

internal class PointerInteractionEngine : IDisposable
{
    private const int HoverActivationThresholdTicks = 275;

    private const double DragThresholdInches = 0.106299;

    private static readonly List<UnsafeNativeMethods.INTERACTION_CONTEXT_CONFIGURATION> DefaultConfiguration =
        new()
        {
            new UnsafeNativeMethods.INTERACTION_CONTEXT_CONFIGURATION
            {
                enable = UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS.INTERACTION_CONFIGURATION_FLAG_TAP,
                interactionId = UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_TAP
            },
            new UnsafeNativeMethods.INTERACTION_CONTEXT_CONFIGURATION
            {
                enable = UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS.INTERACTION_CONFIGURATION_FLAG_HOLD,
                interactionId = UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_HOLD
            },
            new UnsafeNativeMethods.INTERACTION_CONTEXT_CONFIGURATION
            {
                enable = UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS
                    .INTERACTION_CONFIGURATION_FLAG_SECONDARY_TAP,
                interactionId = UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_SECONDARY_TAP
            },
            new UnsafeNativeMethods.INTERACTION_CONTEXT_CONFIGURATION
            {
                enable = UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS.INTERACTION_CONFIGURATION_FLAG_MANIPULATION
                         | UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS
                             .INTERACTION_CONFIGURATION_FLAG_MANIPULATION_TRANSLATION_INERTIA
                         | UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS
                             .INTERACTION_CONFIGURATION_FLAG_MANIPULATION_TRANSLATION_X
                         | UnsafeNativeMethods.INTERACTION_CONFIGURATION_FLAGS
                             .INTERACTION_CONFIGURATION_FLAG_MANIPULATION_TRANSLATION_Y,
                interactionId = UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_MANIPULATION
            }
        };

    private readonly UnsafeNativeMethods.INTERACTION_CONTEXT_OUTPUT_CALLBACK _callbackDelegate;

    private readonly PointerFlickEngine _flickEngine = null;

    private readonly PointerStylusDevice _stylusDevice;


    private bool _disposed;


    private bool _firedDrag;

    private bool _firedFlick;

    private bool _firedHold;

    private uint _hoverStartTicks;

    private HoverState _hoverState;


    private IntPtr _interactionContext = IntPtr.Zero;


    internal PointerInteractionEngine(PointerStylusDevice stylusDevice,
        List<UnsafeNativeMethods.INTERACTION_CONTEXT_CONFIGURATION> configuration = null)
    {
        _stylusDevice = stylusDevice;

        // Only create a flick engine for Pen devices
        if (_stylusDevice.TabletDevice.Type == TabletDeviceType.Stylus)
        {
            // Currently disabled pending decision about flick support in Windows 10 RS3
            //_flickEngine = new PointerFlickEngine(_stylusDevice);
        }

        // Create our interaction context for gesture recognition
        var interactionContext = IntPtr.Zero;
        UnsafeNativeMethods.CreateInteractionContext(out interactionContext);
        _interactionContext = interactionContext;

        configuration ??= DefaultConfiguration;

        if (_interactionContext != IntPtr.Zero)
        {
            // We do not want to filter specific pointers
            UnsafeNativeMethods.SetPropertyInteractionContext(_interactionContext,
                UnsafeNativeMethods.INTERACTION_CONTEXT_PROPERTY.INTERACTION_CONTEXT_PROPERTY_FILTER_POINTERS,
                Convert.ToUInt32(false));

            // Use screen measurements here as this makes certain math easier for us
            UnsafeNativeMethods.SetPropertyInteractionContext(_interactionContext,
                UnsafeNativeMethods.INTERACTION_CONTEXT_PROPERTY.INTERACTION_CONTEXT_PROPERTY_MEASUREMENT_UNITS,
                (uint)UnsafeNativeMethods.InteractionMeasurementUnits.Screen);

            // Configure the context
            UnsafeNativeMethods.SetInteractionConfigurationInteractionContext(_interactionContext,
                (uint)configuration.Count, [.. configuration]);

            // Store the delegate so it can be accessed over time
            _callbackDelegate = Callback;

            // Register for interaction notifications
            UnsafeNativeMethods.RegisterOutputCallbackInteractionContext(_interactionContext, _callbackDelegate);
        }
    }

    public void Dispose()
    {
        Dispose(true);

        GC.SuppressFinalize(this);
    }


    internal event EventHandler<RawStylusSystemGestureInputReport> InteractionDetected;

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            // We must destroy the interaction context when done
            if (_interactionContext != IntPtr.Zero)
            {
                UnsafeNativeMethods.DestroyInteractionContext(_interactionContext);
                _interactionContext = IntPtr.Zero;
            }

            _disposed = true;
        }
    }

    ~PointerInteractionEngine()
    {
        Dispose(false);
    }


    internal void Update(RawStylusInputReport rsir)
    {
        try
        {
            // Queue up the latest message for processing
            UnsafeNativeMethods.BufferPointerPacketsInteractionContext(_interactionContext, 1,
                [_stylusDevice.CurrentPointerInfo]);

            // Hover processing should occur directly from message receipt.
            // Do this prior to the IC engine processing so HoverEnter/Leave has priority.
            DetectHover();

            // This should be removed if flicks become unsupported
            DetectFlick(rsir);

            // Fire processing of the queued messages
            UnsafeNativeMethods.ProcessBufferedPacketsInteractionContext(_interactionContext);
        }
        catch
        {
        }
    }


    private void Callback(IntPtr clientData, ref UnsafeNativeMethods.INTERACTION_CONTEXT_OUTPUT output)
    {
        var gesture = SystemGesture.None;

        // Create the appropriate gesture based on interaction output
        switch (output.interactionId)
        {
            case UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_TAP:
            {
                gesture = SystemGesture.Tap;
            }
                break;
            case UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_SECONDARY_TAP:
            {
                gesture = SystemGesture.RightTap;
            }
                break;
            case UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_HOLD:
            {
                _firedHold = true;

                if (output.interactionFlags.HasFlag(UnsafeNativeMethods.INTERACTION_FLAGS.INTERACTION_FLAG_BEGIN))
                    gesture = SystemGesture.HoldEnter;
                else
                    gesture = SystemGesture.HoldLeave;
            }
                break;
            case UnsafeNativeMethods.INTERACTION_ID.INTERACTION_ID_MANIPULATION:
            {
                gesture = DetectDragOrFlick(output);
            }
                break;
        }

        if (gesture != SystemGesture.None)
            InteractionDetected?.Invoke(this,
                new RawStylusSystemGestureInputReport(
                    InputMode.Foreground,
                    Environment.TickCount,
                    _stylusDevice.CriticalActiveSource,
                    (Func<StylusPointDescription>)null,
                    -1,
                    -1,
                    gesture,
                    Convert.ToInt32(output.x),
                    Convert.ToInt32(output.y),
                    0));
    }


    private void DetectFlick(RawStylusInputReport rsir)
    {
        // Make sure the flick engine has the latest data if applicable.
        _flickEngine?.Update(rsir);

        // If we have received an up then we should check if
        // we can still be a flick.  If this is true, then fire a flick.
        if (rsir.Actions == RawStylusActions.Up
            && (_flickEngine?.Result?.CanBeFlick ?? false))
        {
            // 

            InteractionDetected?.Invoke(this,
                new RawStylusSystemGestureInputReport(
                    InputMode.Foreground,
                    Environment.TickCount,
                    _stylusDevice.CriticalActiveSource,
                    (Func<StylusPointDescription>)null,
                    -1,
                    -1,
                    SystemGesture.Flick,
                    Convert.ToInt32(_flickEngine.Result.TabletStart.X),
                    Convert.ToInt32(_flickEngine.Result.TabletStart.Y),
                    0));

            _firedFlick = true;
        }
    }

    private void DetectHover()
    {
        // Hover only applies to Pen
        if (_stylusDevice.TabletDevice.Type == TabletDeviceType.Stylus)
        {
            var gesture = SystemGesture.None;

            if (_stylusDevice.IsNew)
                // Any new stylus should automatically await hover
                _hoverState = HoverState.AwaitingHover;

            switch (_hoverState)
            {
                case HoverState.AwaitingHover:
                {
                    if (_stylusDevice.InAir)
                    {
                        // If we see an InAir while awaiting, start timing
                        _hoverStartTicks = _stylusDevice.TimeStamp;
                        _hoverState = HoverState.TimingHover;
                    }
                }
                    break;
                case HoverState.TimingHover:
                {
                    if (_stylusDevice.InAir)
                    {
                        if (_stylusDevice.TimeStamp < _hoverStartTicks)
                        {
                            // We looped over in ticks, just retry using the new ticks as the start.
                            // At worst this doubles the hover time, but it is rare and simplifies logic.
                            _hoverStartTicks = _stylusDevice.TimeStamp;
                        }
                        else if (_stylusDevice.TimeStamp - _hoverStartTicks > HoverActivationThresholdTicks)
                        {
                            // We should now activate a hover, so send HoverEnter and switch state
                            gesture = SystemGesture.HoverEnter;
                            _hoverState = HoverState.InHover;
                        }
                    }
                    else if (_stylusDevice.IsDown)
                    {
                        // The device is no longer in air so cancel
                        _hoverState = HoverState.HoverCancelled;
                    }
                }
                    break;
                case HoverState.HoverCancelled:
                {
                    if (_stylusDevice.InAir)
                        // If we are back in air post cancellation, we might need to trigger another hover
                        // so restart the state machine
                        _hoverState = HoverState.AwaitingHover;
                }
                    break;
                case HoverState.InHover:
                {
                    if (_stylusDevice.IsDown || !_stylusDevice.InRange)
                    {
                        // We are cancelling a hover so send HoverLeave and switch state.
                        gesture = SystemGesture.HoverLeave;
                        _hoverState = HoverState.HoverCancelled;
                    }
                }
                    break;
            }

            if (gesture != SystemGesture.None)
                InteractionDetected?.Invoke(this,
                    new RawStylusSystemGestureInputReport(
                        InputMode.Foreground,
                        Environment.TickCount,
                        _stylusDevice.CriticalActiveSource,
                        (Func<StylusPointDescription>)null,
                        -1,
                        -1,
                        gesture,
                        Convert.ToInt32(_stylusDevice.RawStylusPoint.X),
                        Convert.ToInt32(_stylusDevice.RawStylusPoint.Y),
                        0));
        }
    }

    private SystemGesture DetectDragOrFlick(UnsafeNativeMethods.INTERACTION_CONTEXT_OUTPUT output)
    {
        var gesture = SystemGesture.None;

        if (output.interactionFlags.HasFlag(UnsafeNativeMethods.INTERACTION_FLAGS.INTERACTION_FLAG_END))
        {
            // At the end of an interaction, any drag/flick/hold state is no longer needed
            _firedDrag = false;
            _firedHold = false;
            _firedFlick = false;
        }
        else
        {
            // If we have not already fired a drag/flick and we cannot be a flick
            if (!_firedDrag && !_firedFlick
                            && (!_flickEngine?.Result?.CanBeFlick ?? true))
            {
                // Convert screen pixels to inches using current DPI
                var dpi = VisualTreeHelper.GetDpi(_stylusDevice.CriticalActiveSource.RootVisual);

                var xChangeInches = output.arguments.manipulation.cumulative.translationX / dpi.PixelsPerInchX;
                var yChangeInches = output.arguments.manipulation.cumulative.translationY / dpi.PixelsPerInchY;

                // If the cumulative change is greater than our threshold 
                // (taken from WISP, converted to inches) then fire a drag.
                if (xChangeInches > DragThresholdInches || yChangeInches > DragThresholdInches)
                {
                    // If we have a current hold being tracked, convert to right drag
                    gesture = _firedHold ? SystemGesture.RightDrag : SystemGesture.Drag;

                    // This pointer has seen a drag
                    _firedDrag = true;
                }
            }
        }

        return gesture;
    }


    private enum HoverState
    {
        AwaitingHover,
        TimingHover,
        HoverCancelled,
        InHover
    }
}