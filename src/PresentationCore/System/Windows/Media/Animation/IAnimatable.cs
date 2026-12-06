// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows.Media.Animation;

public interface IAnimatable
{
    bool HasAnimatedProperties { get; }
    void ApplyAnimationClock(DependencyProperty dp, AnimationClock clock);

    void ApplyAnimationClock(DependencyProperty dp, AnimationClock clock, HandoffBehavior handoffBehavior);

    void BeginAnimation(DependencyProperty dp, AnimationTimeline animation);

    void BeginAnimation(DependencyProperty dp, AnimationTimeline animation, HandoffBehavior handoffBehavior);

    object GetAnimationBaseValue(DependencyProperty dp);
}