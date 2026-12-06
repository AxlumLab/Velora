// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;
using MS.Win32.Pointer;

namespace System.Windows.Input.StylusPointer;

internal class PointerTabletDeviceInfo : TabletDeviceInfo
{
    private readonly UnsafeNativeMethods.POINTER_DEVICE_INFO _deviceInfo;


    internal PointerTabletDeviceInfo(int id, UnsafeNativeMethods.POINTER_DEVICE_INFO deviceInfo)
    {
        _deviceInfo = deviceInfo;

        Id = id;
        Name = _deviceInfo.productString;
        PlugAndPlayId = _deviceInfo.productString;
    }


    internal UnsafeNativeMethods.POINTER_DEVICE_PROPERTY[] SupportedPointerProperties { get; private set; }

    internal int SupportedButtonPropertyIndex { get; private set; }

    internal StylusButtonCollection StylusButtons { get; private set; }

    internal IntPtr Device => _deviceInfo.device;

    internal bool UsingFakePressure { get; private set; }

    internal UnsafeNativeMethods.RECT DeviceRect { get; private set; }

    internal UnsafeNativeMethods.RECT DisplayRect { get; private set; }

    internal bool TryInitialize()
    {
        var success = true;

        InitializeDeviceType();

        success = TryInitializeSupportedStylusPointProperties();

        // If we fail to initialize properties we may or may not get a failure in
        // the win32 call in TryInitializeDeviceRects.  If we don't fail, we will crash
        // so add a guard here as well.
        if (success) success = TryInitializeDeviceRects();

        return success;
    }

    private void InitializeDeviceType()
    {
        switch (_deviceInfo.pointerDeviceType)
        {
            case UnsafeNativeMethods.POINTER_DEVICE_TYPE.POINTER_DEVICE_TYPE_EXTERNAL_PEN:
            {
                DeviceType = TabletDeviceType.Stylus;
            }
                break;
            case UnsafeNativeMethods.POINTER_DEVICE_TYPE.POINTER_DEVICE_TYPE_INTEGRATED_PEN:
            {
                DeviceType = TabletDeviceType.Stylus;
                HardwareCapabilities |= TabletHardwareCapabilities.Integrated;
            }
                break;
            case UnsafeNativeMethods.POINTER_DEVICE_TYPE.POINTER_DEVICE_TYPE_TOUCH:
            {
                DeviceType = TabletDeviceType.Touch;
                HardwareCapabilities |= TabletHardwareCapabilities.Integrated;
            }
                break;
            case UnsafeNativeMethods.POINTER_DEVICE_TYPE.POINTER_DEVICE_TYPE_TOUCH_PAD:
            {
                DeviceType = TabletDeviceType.Touch;
            }
                break;
        }

        HardwareCapabilities |= TabletHardwareCapabilities.HardProximity;
    }

    private bool TryInitializeSupportedStylusPointProperties()
    {
        var success = false;

        uint propCount = 0;

        // Initialize to having not seen a real pressure property
        PressureIndex = -1;
        UsingFakePressure = true;

        // Retrieve all properties from the WM_POINTER stack
        success = UnsafeNativeMethods.GetPointerDeviceProperties(Device, ref propCount, null);

        if (success)
        {
            SupportedPointerProperties = new UnsafeNativeMethods.POINTER_DEVICE_PROPERTY[propCount];

            success = UnsafeNativeMethods.GetPointerDeviceProperties(Device, ref propCount, SupportedPointerProperties);

            if (success)
            {
                // Prepare a location for X, Y, and Pressure
                List<StylusPointProperty> properties = new()
                {
                    StylusPointPropertyInfoDefaults.X,
                    StylusPointPropertyInfoDefaults.Y,
                    StylusPointPropertyInfoDefaults.NormalPressure
                };

                List<StylusPointProperty> buttonProperties = new();

                // Prepare a location for X and Y.  Pressure does not need a location as it will be added later if applicable.
                List<UnsafeNativeMethods.POINTER_DEVICE_PROPERTY> supportedProperties = new()
                {
                    new UnsafeNativeMethods.POINTER_DEVICE_PROPERTY(),
                    new UnsafeNativeMethods.POINTER_DEVICE_PROPERTY()
                };

                List<UnsafeNativeMethods.POINTER_DEVICE_PROPERTY> supportedButtonProperties = new();

                bool seenX = false, seenY = false, seenPressure = false;

                foreach (var prop in SupportedPointerProperties)
                {
                    var propInfo = PointerStylusPointPropertyInfoHelper.CreatePropertyInfo(prop);

                    if (propInfo != null)
                    {
                        // If seeing a required property, just overwrite the default placeholder
                        // otherwise tack it onto the end of the appropriate list.
                        if (propInfo.Id == StylusPointPropertyIds.NormalPressure)
                        {
                            seenPressure = true;
                            properties[StylusPointDescription.RequiredPressureIndex] = propInfo;

                            // Pressure is not in the pointer properties by default so we must insert it.
                            supportedProperties.Insert(StylusPointDescription.RequiredPressureIndex, prop);
                        }
                        else if (propInfo.Id == StylusPointPropertyIds.X)
                        {
                            seenX = true;
                            properties[StylusPointDescription.RequiredXIndex] = propInfo;
                            supportedProperties[StylusPointDescription.RequiredXIndex] = prop;
                        }
                        else if (propInfo.Id == StylusPointPropertyIds.Y)
                        {
                            seenY = true;
                            properties[StylusPointDescription.RequiredYIndex] = propInfo;
                            supportedProperties[StylusPointDescription.RequiredYIndex] = prop;
                        }
                        else if (propInfo.IsButton)
                        {
                            buttonProperties.Add(propInfo);
                            supportedButtonProperties.Add(prop);
                        }
                        else
                        {
                            properties.Add(propInfo);
                            supportedProperties.Add(prop);
                        }
                    }
                }

                // If we saw a real pressure property, we should mark that down
                if (seenPressure)
                {
                    PressureIndex = StylusPointDescription.RequiredPressureIndex;
                    UsingFakePressure = false;
                    HardwareCapabilities |= TabletHardwareCapabilities.SupportsPressure;
                }

                Debug.Assert(
                    properties[StylusPointDescription.RequiredXIndex /*0*/].Id == StylusPointPropertyIds.X || !seenX,
                    "X isn't where we expect it! Fix pointer stack to ask for X at index 0");
                Debug.Assert(
                    properties[StylusPointDescription.RequiredYIndex /*1*/].Id == StylusPointPropertyIds.Y || !seenY,
                    "Y isn't where we expect it! Fix pointer stack to ask for Y at index 1");
                Debug.Assert(
                    properties[StylusPointDescription.RequiredPressureIndex /*1*/].Id ==
                    StylusPointPropertyIds.NormalPressure /*2*/,
                    "Fix pointer stack to ask for NormalPressure at index 2!");

                // Append buttons to the end of normal properties
                properties.AddRange(buttonProperties);

                SupportedButtonPropertyIndex = supportedProperties.Count;
                supportedProperties.AddRange(supportedButtonProperties);

                // Reset the properties to only what we support, this way we can generate raw data directly from them
                StylusPointProperties = new ReadOnlyCollection<StylusPointProperty>(properties);
                SupportedPointerProperties = [.. supportedProperties];
            }
        }

        return success;
    }

    private bool TryInitializeDeviceRects()
    {
        var success = false;

        var deviceRect = new UnsafeNativeMethods.RECT();
        var displayRect = new UnsafeNativeMethods.RECT();

        success = UnsafeNativeMethods.GetPointerDeviceRects(_deviceInfo.device, ref deviceRect, ref displayRect);

        if (success)
        {
            DeviceRect = deviceRect;

            DisplayRect = displayRect;

            // We use the max X and Y properties here as this is more readily useful for raw data
            // which is where all conversions come from.
            SizeInfo = new TabletDeviceSizeInfo(
                new Size(SupportedPointerProperties[StylusPointDescription.RequiredXIndex].logicalMax,
                    SupportedPointerProperties[StylusPointDescription.RequiredYIndex].logicalMax),
                new Size(displayRect.right - displayRect.left, displayRect.bottom - displayRect.top));
        }

        return success;
    }
}