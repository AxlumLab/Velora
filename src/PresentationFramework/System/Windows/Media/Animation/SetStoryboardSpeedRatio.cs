// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* This object includes a Storyboard reference.  When triggered, the Storyboard
*  speed ratio is set to the given parameter.
*
*
\***************************************************************************/

using System.ComponentModel;

// DefaultValueAttribute

namespace System.Windows.Media.Animation;

public sealed class SetStoryboardSpeedRatio : ControllableStoryboardAction
{
    private double _speedRatio = 1.0;

    [DefaultValue(1.0)]
    public double SpeedRatio
    {
        get => _speedRatio;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SetStoryboardSpeedRatio"));

            _speedRatio = value;
        }
    }

    internal override void Invoke(FrameworkElement containingFE, FrameworkContentElement containingFCE,
        Storyboard storyboard)
    {
        Debug.Assert(containingFE != null || containingFCE != null,
            "Caller of internal function failed to verify that we have a FE or FCE - we have neither.");

        if (containingFE != null)
            storyboard.SetSpeedRatio(containingFE, SpeedRatio);
        else
            storyboard.SetSpeedRatio(containingFCE, SpeedRatio);
    }
}