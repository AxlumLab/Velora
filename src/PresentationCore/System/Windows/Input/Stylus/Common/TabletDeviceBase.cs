// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Input;

internal abstract class TabletDeviceBase : DispatcherObject, IDisposable
{
    private const uint DefaultPropertyValue = 1000;

    private readonly MultiTouchSystemGestureLogic _multiTouchSystemGestureLogic;


    protected bool _disposed;


    // Calculated size in screen coordinates for Drag and DoubleTap detection.
    protected Size _doubleTapSize = Size.Empty;
    protected bool _forceUpdateSizeDeltas;

    protected StylusPointDescription _stylusPointDescription;

    protected TabletDeviceInfo _tabletInfo;


    protected TabletDeviceBase(TabletDeviceInfo info)
    {
        // Generate a wrapper for public use
        TabletDevice = new TabletDevice(this);

        _tabletInfo = info;

        if (_tabletInfo.DeviceType == TabletDeviceType.Touch)
            // A touch device requires multi-touch logic
            _multiTouchSystemGestureLogic = new MultiTouchSystemGestureLogic();
    }


    internal TabletDevice TabletDevice { get; private set; }


    internal abstract IInputElement Target { get; }

    internal abstract PresentationSource ActiveSource { get; }


    internal int Id
    {
        get
        {
            VerifyAccess();
            return _tabletInfo.Id;
        }
    }

    internal string Name
    {
        get
        {
            VerifyAccess();
            return _tabletInfo.Name;
        }
    }

    internal string ProductId
    {
        get
        {
            VerifyAccess();
            return _tabletInfo.PlugAndPlayId;
        }
    }


    internal TabletHardwareCapabilities TabletHardwareCapabilities
    {
        get
        {
            VerifyAccess();
            return _tabletInfo.HardwareCapabilities;
        }
    }

    internal ReadOnlyCollection<StylusPointProperty> SupportedStylusPointProperties
    {
        get
        {
            VerifyAccess();
            return _tabletInfo.StylusPointProperties;
        }
    }

    internal TabletDeviceType Type
    {
        get
        {
            VerifyAccess();
            return _tabletInfo.DeviceType;
        }
    }

    internal abstract StylusDeviceCollection StylusDevices { get; }

    internal Matrix TabletToScreen =>
        new(_tabletInfo.SizeInfo.ScreenSize.Width / _tabletInfo.SizeInfo.TabletSize.Width, 0,
            0, _tabletInfo.SizeInfo.ScreenSize.Height / _tabletInfo.SizeInfo.TabletSize.Height,
            0, 0);

    internal Size TabletSize => _tabletInfo.SizeInfo.TabletSize;

    internal Size ScreenSize => _tabletInfo.SizeInfo.ScreenSize;

    internal abstract Size DoubleTapSize { get; }

    // Helper to return a StylusPointDescription using the SupportedStylusProperties info.
    internal StylusPointDescription StylusPointDescription
    {
        get
        {
            if (_stylusPointDescription == null)
            {
                var properties = SupportedStylusPointProperties;

                // InitializeSupportStylusPointProperties must be called first!
                Debug.Assert(properties != null);

                List<StylusPointPropertyInfo> propertyInfos = new();

                foreach (var prop in properties)
                    propertyInfos.Add(prop is StylusPointPropertyInfo
                        ? (StylusPointPropertyInfo)prop
                        : new StylusPointPropertyInfo(prop));

                _stylusPointDescription = new StylusPointDescription(propertyInfos, _tabletInfo.PressureIndex);
            }

            return _stylusPointDescription;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    internal T As<T>()
        where T : TabletDeviceBase
    {
        return this as T;
    }

    protected virtual void Dispose(bool disposing)
    {
        _disposed = true;
    }

    ~TabletDeviceBase()
    {
        Dispose(false);
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.CurrentCulture, "{0}({1})", base.ToString(), Name);
    }


    internal SystemGesture? GenerateStaticGesture(RawStylusInputReport stylusInputReport)
    {
        return _multiTouchSystemGestureLogic?.GenerateStaticGesture(stylusInputReport);
    }


    protected static uint GetPropertyValue(StylusPointPropertyInfo propertyInfo)
    {
        var dw = DefaultPropertyValue;

        switch (propertyInfo.Unit)
        {
            case StylusPointPropertyUnit.Inches:
                if (propertyInfo.Resolution != 0)
                    dw = (uint)((propertyInfo.Maximum - propertyInfo.Minimum) * 254 / propertyInfo.Resolution);
                break;

            case StylusPointPropertyUnit.Centimeters:
                if (propertyInfo.Resolution != 0)
                    dw = (uint)((propertyInfo.Maximum - propertyInfo.Minimum) * 100 / propertyInfo.Resolution);
                break;
        }

        return dw;
    }
}