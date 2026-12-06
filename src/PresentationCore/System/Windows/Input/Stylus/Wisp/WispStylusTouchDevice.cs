// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;

namespace System.Windows.Input.StylusWisp;

internal sealed class WispStylusTouchDevice : StylusTouchDeviceBase
{
    private static readonly object NoMousePromotionStylusDevice = new();


    private readonly WispLogic _stylusLogic;

    private WispLogic.StagingAreaInputItemList _storedStagingAreaItems;

    internal WispStylusTouchDevice(StylusDeviceBase stylusDevice)
        : base(stylusDevice)
    {
        _stylusLogic = StylusLogic.GetCurrentStylusLogicAs<WispLogic>();
        PromotingToOther = true;
    }

    internal WispLogic.StagingAreaInputItemList StoredStagingAreaItems
    {
        get
        {
            _storedStagingAreaItems ??= new WispLogic.StagingAreaInputItemList();
            return _storedStagingAreaItems;
        }
    }

    protected override double GetStylusPointWidthOrHeight(StylusPoint stylusPoint, bool isWidth)
    {
        var pixelsPerInch = DpiUtil.DefaultPixelsPerInch;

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


    protected override void OnManipulationStarted()
    {
        base.OnManipulationStarted();
        PromotingToOther = false;
    }

    protected override void OnManipulationEnded(bool cancel)
    {
        base.OnManipulationEnded(cancel);
        if (cancel)
        {
            // Set PromotingToOther to true because the
            // the manipulation has been canceled and hence
            // we want the promotions to happen.
            PromotingToOther = true;
            _stylusLogic.PromoteStoredItemsToMouse(this);
        }
        else
        {
            // Set PromotingToOther to false because we
            // dont want any mouse promotions to happen for
            // rest of this touch cycle.
            PromotingToOther = false;
        }

        _storedStagingAreaItems?.Clear();
    }

    protected override void OnActivateImpl()
    {
        if (ActiveDeviceCount == 1) _stylusLogic.CurrentMousePromotionStylusDevice = StylusDevice;
    }

    protected override void OnDeactivateImpl()
    {
        _storedStagingAreaItems?.Clear();

        if (ActiveDeviceCount == 0)
            _stylusLogic.CurrentMousePromotionStylusDevice = null;
        else if (IsPrimary) _stylusLogic.CurrentMousePromotionStylusDevice = NoMousePromotionStylusDevice;
    }
}