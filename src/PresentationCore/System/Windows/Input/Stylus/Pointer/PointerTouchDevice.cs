// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Input.StylusPointer;

internal sealed class PointerTouchDevice : StylusTouchDeviceBase
{
    private PointerStylusDevice _stylusDevice;


    internal PointerTouchDevice(PointerStylusDevice stylusDevice)
        : base(stylusDevice)
    {
        _stylusDevice = stylusDevice;
    }


    protected override void OnManipulationEnded(bool cancel)
    {
        base.OnManipulationEnded(cancel);

        if (cancel)
            // Set PromotingToOther to true because the
            // the manipulation has been canceled and hence
            // we want the promotions to happen.
            PromotingToOther = true;
        else
            // Set PromotingToOther to false because we
            // dont want any mouse promotions to happen for
            // rest of this touch cycle.
            PromotingToOther = false;
    }

    protected override void OnManipulationStarted()
    {
        base.OnManipulationStarted();
        PromotingToOther = false;
    }


    protected override double GetStylusPointWidthOrHeight(StylusPoint stylusPoint, bool isWidth)
    {
        var pixelsPerInch = DpiUtil.DefaultPixelsPerInch;

        // If we have an active source and root visual use the DPI from there
        if (ActiveSource?.RootVisual != null)
            pixelsPerInch = VisualTreeHelper.GetDpi(ActiveSource.RootVisual).PixelsPerInchX;

        var property = isWidth ? StylusPointProperties.Width : StylusPointProperties.Height;

        var value = 0d;

        if (stylusPoint.HasProperty(property))
        {
            // Get the property value in the corresponding units
            value = stylusPoint.GetPropertyValue(property);

            var propertyInfo = stylusPoint.Description.GetPropertyInfo(property);

            if (!DoubleUtil.AreClose(propertyInfo.Resolution, 0d))
                value /= propertyInfo.Resolution;
            else
                value = 0;

            // Convert the value to Inches
            if (propertyInfo.Unit == StylusPointPropertyUnit.Centimeters) value /= CentimetersPerInch;

            // Convert the value to pixels
            value *= pixelsPerInch;
        }

        return value;
    }

    protected override void OnActivateImpl()
    {
        // Note this is not needed for pointer stack.  It is here that WISP stack
        // sets primary pointer for mouse promotion, but this is now tracked by windows.
    }

    protected override void OnDeactivateImpl()
    {
        // Note this is not needed for the pointer stack.  In the WISP stack this clears
        // mouse promotion and staging vars.
    }
}