// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

internal class RawStylusSystemGestureInputReport : RawStylusInputReport
{
    // We don't want to publically expose the double tap system gesture so we define it here.
    internal const SystemGesture InternalSystemGestureDoubleTap = (SystemGesture)0x11;


    internal RawStylusSystemGestureInputReport(
        InputMode mode,
        int timestamp,
        PresentationSource inputSource,
        Func<StylusPointDescription> stylusPointDescGenerator,
        int tabletId,
        int stylusDeviceId,
        SystemGesture systemGesture,
        int gestureX,
        int gestureY,
        int buttonState)
        : base(mode, timestamp, inputSource,
            RawStylusActions.SystemGesture,
            stylusPointDescGenerator, tabletId,
            stylusDeviceId, [])
    {
        Initialize(systemGesture, gestureX, gestureY, buttonState);
    }

    internal RawStylusSystemGestureInputReport(
        InputMode mode,
        int timestamp,
        PresentationSource inputSource,
        PenContext penContext,
        int tabletId,
        int stylusDeviceId,
        SystemGesture systemGesture,
        int gestureX,
        int gestureY,
        int buttonState)
        : base(mode, timestamp, inputSource, penContext, RawStylusActions.SystemGesture, tabletId, stylusDeviceId, [])
    {
        Initialize(systemGesture, gestureX, gestureY, buttonState);
    }

    internal SystemGesture SystemGesture { get; private set; }

    internal int GestureX { get; private set; }

    internal int GestureY { get; private set; }

    internal int ButtonState { get; private set; }

    internal static bool IsValidSystemGesture(SystemGesture systemGesture, bool allowFlick, bool allowDoubleTap)
    {
        return systemGesture switch
        {
            SystemGesture.None or SystemGesture.Tap or SystemGesture.RightTap or SystemGesture.Drag
                or SystemGesture.RightDrag or SystemGesture.HoldEnter or SystemGesture.HoldLeave
                or SystemGesture.HoverEnter or SystemGesture.HoverLeave or SystemGesture.TwoFingerTap => true,
            SystemGesture.Flick => allowFlick,
            InternalSystemGestureDoubleTap => allowDoubleTap,
            _ => false
        };
    }

    private void Initialize(SystemGesture systemGesture, int gestureX, int gestureY, int buttonState)
    {
        if (!IsValidSystemGesture(systemGesture, true, true))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, nameof(systemGesture)));

        SystemGesture = systemGesture;
        GestureX = gestureX;
        GestureY = gestureY;
        ButtonState = buttonState;
    }
}