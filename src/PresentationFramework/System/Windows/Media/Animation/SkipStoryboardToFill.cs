// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* This object includes a Storyboard reference.  When triggered, the Storyboard
*  SkipToFills.
*
*
\***************************************************************************/

namespace System.Windows.Media.Animation;

public sealed class SkipStoryboardToFill : ControllableStoryboardAction
{
    internal override void Invoke(FrameworkElement containingFE, FrameworkContentElement containingFCE,
        Storyboard storyboard)
    {
        Debug.Assert(containingFE != null || containingFCE != null,
            "Caller of internal function failed to verify that we have a FE or FCE - we have neither.");

        if (containingFE != null)
            storyboard.SkipToFill(containingFE);
        else
            storyboard.SkipToFill(containingFCE);
    }
}