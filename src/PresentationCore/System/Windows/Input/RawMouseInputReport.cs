// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

internal class RawMouseInputReport : InputReport
{
    internal bool _isSynchronize; // Set from MouseDevice.Synchronize.

    public RawMouseInputReport(
        InputMode mode,
        int timestamp,
        PresentationSource inputSource,
        RawMouseActions actions,
        int x,
        int y,
        int wheel,
        IntPtr extraInformation) : base(inputSource, InputType.Mouse, mode, timestamp)
    {
        if (!IsValidRawMouseActions(actions))
            throw new InvalidEnumArgumentException("actions", (int)actions, typeof(RawMouseActions));

        /* we pass a null state from MouseDevice.PreProcessorInput, so null is valid value for state */
        Actions = actions;
        X = x;
        Y = y;
        Wheel = wheel;
        ExtraInformation = extraInformation;
    }

    public RawMouseActions Actions { get; }

    public int X { get; }

    public int Y { get; }

    public int Wheel { get; }

    public IntPtr ExtraInformation { get; }

    // IsValid Method for RawMouseActions. Relies on the enum being flags.
    internal static bool IsValidRawMouseActions(RawMouseActions actions)
    {
        if (actions == RawMouseActions.None)
            return true;

        if (((RawMouseActions.AttributesChanged | RawMouseActions.Activate | RawMouseActions.Deactivate |
              RawMouseActions.RelativeMove | RawMouseActions.AbsoluteMove | RawMouseActions.VirtualDesktopMove |
              RawMouseActions.Button1Press | RawMouseActions.Button1Release |
              RawMouseActions.Button2Press | RawMouseActions.Button2Release |
              RawMouseActions.Button3Press | RawMouseActions.Button3Release |
              RawMouseActions.Button4Press | RawMouseActions.Button4Release |
              RawMouseActions.Button5Press | RawMouseActions.Button5Release |
              RawMouseActions.VerticalWheelRotate | RawMouseActions.HorizontalWheelRotate |
              RawMouseActions.CancelCapture |
              RawMouseActions.QueryCursor) & actions) == actions)
            if (!(((RawMouseActions.Deactivate & actions) == actions && RawMouseActions.Deactivate != actions) ||
                  ((RawMouseActions.Button1Press | RawMouseActions.Button1Release) & actions) ==
                  (RawMouseActions.Button1Press | RawMouseActions.Button1Release) ||
                  ((RawMouseActions.Button2Press | RawMouseActions.Button2Release) & actions) ==
                  (RawMouseActions.Button2Press | RawMouseActions.Button2Release) ||
                  ((RawMouseActions.Button3Press | RawMouseActions.Button3Release) & actions) ==
                  (RawMouseActions.Button3Press | RawMouseActions.Button3Release) ||
                  ((RawMouseActions.Button4Press | RawMouseActions.Button4Release) & actions) ==
                  (RawMouseActions.Button4Press | RawMouseActions.Button4Release) ||
                  ((RawMouseActions.Button5Press | RawMouseActions.Button5Release) & actions) ==
                  (RawMouseActions.Button5Press | RawMouseActions.Button5Release)))
                return true;

        return false;
    }
}