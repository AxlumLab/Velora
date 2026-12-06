// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

[ContentProperty("Storyboard")]
public class VisualTransition : DependencyObject
{
    public VisualTransition()
    {
        DynamicStoryboardCompleted = true;
        ExplicitStoryboardCompleted = true;
    }

    public string From { get; set; }

    public string To { get; set; }

    public Storyboard Storyboard { get; set; }

    [TypeConverter(typeof(DurationConverter))]
    public Duration GeneratedDuration { get; set; } = new(new TimeSpan());

    public IEasingFunction GeneratedEasingFunction { get; set; }

    internal bool IsDefault => From == null && To == null;

    internal bool DynamicStoryboardCompleted { get; set; }

    internal bool ExplicitStoryboardCompleted { get; set; }
}