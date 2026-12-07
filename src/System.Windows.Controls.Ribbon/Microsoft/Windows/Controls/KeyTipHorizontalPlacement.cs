// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls
#else
namespace Microsoft.Windows.Controls
#endif
{
    public enum KeyTipHorizontalPlacement
    {
        KeyTipLeftAtTargetLeft = 0,
        KeyTipLeftAtTargetCenter,
        KeyTipLeftAtTargetRight,
        KeyTipCenterAtTargetLeft,
        KeyTipCenterAtTargetCenter,
        KeyTipCenterAtTargetRight,
        KeyTipRightAtTargetLeft,
        KeyTipRightAtTargetCenter,
        KeyTipRightAtTargetRight
    }
}