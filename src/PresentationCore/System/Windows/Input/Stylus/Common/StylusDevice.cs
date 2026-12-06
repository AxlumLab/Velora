// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows.Media;

namespace System.Windows.Input;

public sealed class StylusDevice : InputDevice
{
    internal StylusDevice(StylusDeviceBase impl)
    {
        ArgumentNullException.ThrowIfNull(impl);
        StylusDeviceImpl = impl;
    }

    internal StylusDeviceBase StylusDeviceImpl { get; set; }

    public override IInputElement Target
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.Target;
        }
    }

    public bool IsValid => StylusDeviceImpl.IsValid;
    public override PresentationSource ActiveSource => StylusDeviceImpl.ActiveSource;

    public IInputElement DirectlyOver
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.DirectlyOver;
        }
    }

    public IInputElement Captured
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.Captured;
        }
    }

    public TabletDevice TabletDevice => StylusDeviceImpl.TabletDevice;

    public string Name
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.Name;
        }
    }

    public int Id
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.Id;
        }
    }

    public StylusButtonCollection StylusButtons
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.StylusButtons;
        }
    }

    public bool InAir
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.InAir;
        }
    }

    public bool Inverted
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.Inverted;
        }
    }

    public bool InRange
    {
        get
        {
            VerifyAccess();
            return StylusDeviceImpl.InRange;
        }
    }

    internal int DoubleTapDeltaX => StylusDeviceImpl.DoubleTapDeltaX;
    internal int DoubleTapDeltaY => StylusDeviceImpl.DoubleTapDeltaY;
    internal int DoubleTapDeltaTime => StylusDeviceImpl.DoubleTapDeltaTime;

    public bool Capture(IInputElement element, CaptureMode captureMode)
    {
        return StylusDeviceImpl.Capture(element, captureMode);
    }

    public bool Capture(IInputElement element)
    {
        // No need for calling ApplyTemplate since we forward the call.

        return Capture(element, CaptureMode.Element);
    }

    public void Synchronize()
    {
        StylusDeviceImpl.Synchronize();
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.CurrentCulture, "{0}({1})", base.ToString(), Name);
    }

    public StylusPointCollection GetStylusPoints(IInputElement relativeTo)
    {
        VerifyAccess();

        return StylusDeviceImpl.GetStylusPoints(relativeTo);
    }

    public StylusPointCollection GetStylusPoints(IInputElement relativeTo, StylusPointDescription subsetToReformatTo)
    {
        return StylusDeviceImpl.GetStylusPoints(relativeTo, subsetToReformatTo);
    }

    public Point GetPosition(IInputElement relativeTo)
    {
        VerifyAccess();
        return StylusDeviceImpl.GetPosition(relativeTo);
    }

    internal Point GetMouseScreenPosition(MouseDevice mouseDevice)
    {
        return StylusDeviceImpl.GetMouseScreenPosition(mouseDevice);
    }

    internal MouseButtonState GetMouseButtonState(MouseButton mouseButton, MouseDevice mouseDevice)
    {
        return StylusDeviceImpl.GetMouseButtonState(mouseButton, mouseDevice);
    }


    internal static IInputElement LocalHitTest(PresentationSource inputSource, Point pt)
    {
        return MouseDevice.LocalHitTest(pt, inputSource);
    }

    internal static IInputElement GlobalHitTest(PresentationSource inputSource, Point pt)
    {
        return MouseDevice.GlobalHitTest(pt, inputSource);
    }

    internal static GeneralTransform GetElementTransform(IInputElement relativeTo)
    {
        GeneralTransform elementTransform = Transform.Identity;

        if (relativeTo is DependencyObject doRelativeTo)
        {
            var visualFirstAncestor =
                VisualTreeHelper.GetContainingVisual2D(InputElement.GetContainingVisual(doRelativeTo));
            var visualRoot = VisualTreeHelper.GetContainingVisual2D(InputElement.GetRootVisual(doRelativeTo));

            var g = visualRoot.TransformToDescendant(visualFirstAncestor);
            if (g != null) elementTransform = g;
        }

        return elementTransform;
    }


    internal T As<T>()
        where T : StylusDeviceBase
    {
        return StylusDeviceImpl as T;
    }
}