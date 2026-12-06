// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Input.StylusPlugIns;

namespace System.Windows.Input;

internal class RawStylusInputReport : InputReport
{
    private readonly Func<StylusPointDescription> _stylusPointDescGenerator;

    internal RawStylusInputReport(
        InputMode mode,
        int timestamp,
        PresentationSource inputSource,
        PenContext penContext,
        RawStylusActions actions,
        int tabletDeviceId,
        int stylusDeviceId,
        int[] data)
        : this(mode, timestamp, inputSource, actions, () => penContext.StylusPointDescription, tabletDeviceId,
            stylusDeviceId, data)
    {
        // Validate parameters
        if (!RawStylusActionsHelper.IsValid(actions))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, nameof(actions)));
        if (actions != RawStylusActions.InRange) ArgumentNullException.ThrowIfNull(data);

        Actions = actions;
        Data = data;
        Synchronized = false;
        TabletDeviceId = tabletDeviceId;
        StylusDeviceId = stylusDeviceId;
        PenContext = penContext;
    }

    internal RawStylusInputReport(
        InputMode mode,
        int timestamp,
        PresentationSource inputSource,
        RawStylusActions actions,
        Func<StylusPointDescription> stylusPointDescGenerator,
        int tabletDeviceId,
        int stylusDeviceId,
        int[] data)
        : base(inputSource, InputType.Stylus, mode, timestamp)
    {
        // Validate parameters
        if (!RawStylusActionsHelper.IsValid(actions))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, nameof(actions)));
        if (actions != RawStylusActions.InRange) ArgumentNullException.ThrowIfNull(data);

        Actions = actions;
        _stylusPointDescGenerator = stylusPointDescGenerator;
        Data = data;
        Synchronized = false;
        TabletDeviceId = tabletDeviceId;
        StylusDeviceId = stylusDeviceId;
    }


    internal RawStylusInput RawStylusInput { get; set; }

    internal bool Synchronized { get; set; }

    internal RawStylusActions Actions { get; }

    internal int TabletDeviceId { get; }

    internal PenContext PenContext { get; private set; }

    internal StylusPointDescription StylusPointDescription => _stylusPointDescGenerator();

    internal int StylusDeviceId { get; }

    internal StylusDevice StylusDevice { get; set; }

    internal bool IsQueued { get; set; }

    internal int[] Data { get; }


    internal int[] GetRawPacketData()
    {
        if (Data == null)
            return null;
        return (int[])Data.Clone();
    }

    internal Point GetLastTabletPoint()
    {
        var packetLength = StylusPointDescription.GetInputArrayLengthPerPoint();
        var lastXIndex = Data.Length - packetLength;
        return new Point(Data[lastXIndex], Data[lastXIndex + 1]);
    }
}