// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

namespace System.Windows.Input;

public class StylusButton
{
    private StylusDeviceBase _stylusDevice;

    internal StylusButton(string name, Guid id)
    {
        Name = name;
        Guid = id;
    }

    public Guid Guid { get; }

    public StylusButtonState StylusButtonState
    {
        // Ideally, we should be locally caching the button state and not read from stylusdevice.
        get
        {
            var stylusPoints = _stylusDevice.GetStylusPoints(null);
            if (stylusPoints == null || stylusPoints.Count == 0)
                return CachedButtonState;

            return (StylusButtonState)stylusPoints[^1].GetPropertyValue(new StylusPointProperty(Guid, true));
        }
    }

    internal StylusButtonState CachedButtonState { get; set; } = StylusButtonState.Up;

    public string Name { get; }

    public StylusDevice StylusDevice => _stylusDevice.StylusDevice;

    internal void SetOwner(StylusDeviceBase stylusDevice)
    {
        _stylusDevice = stylusDevice;
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.CurrentCulture, "{0}({1})", base.ToString(), Name);
    }
}