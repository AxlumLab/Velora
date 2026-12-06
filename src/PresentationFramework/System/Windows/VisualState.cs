// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

[ContentProperty("Storyboard")]
[RuntimeNameProperty("Name")]
public class VisualState : DependencyObject
{
    private static readonly DependencyProperty StoryboardProperty =
        DependencyProperty.Register(
            "Storyboard",
            typeof(Storyboard),
            typeof(VisualState));

    public string Name { get; set; }

    public Storyboard Storyboard
    {
        get => (Storyboard)GetValue(StoryboardProperty);
        set => SetValue(StoryboardProperty, value);
    }
}