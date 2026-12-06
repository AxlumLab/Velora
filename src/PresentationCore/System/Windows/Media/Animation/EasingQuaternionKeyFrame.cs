// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 

using MS.Internal.KnownBoxes;

namespace System.Windows.Media.Animation;

public partial class EasingQuaternionKeyFrame : QuaternionKeyFrame
{
    public static readonly DependencyProperty UseShortestPathProperty =
        DependencyProperty.Register(
            "UseShortestPath",
            typeof(bool),
            typeof(EasingQuaternionKeyFrame),
            new PropertyMetadata(BooleanBoxes.TrueBox));

    public bool UseShortestPath
    {
        get => (bool)GetValue(UseShortestPathProperty);
        set => SetValue(UseShortestPathProperty, value);
    }
}