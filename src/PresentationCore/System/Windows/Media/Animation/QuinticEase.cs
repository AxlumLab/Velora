// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Animation;

public class QuinticEase : EasingFunctionBase
{
    protected override double EaseInCore(double normalizedTime)
    {
        return normalizedTime * normalizedTime * normalizedTime * normalizedTime * normalizedTime;
    }

    protected override Freezable CreateInstanceCore()
    {
        return new QuinticEase();
    }
}