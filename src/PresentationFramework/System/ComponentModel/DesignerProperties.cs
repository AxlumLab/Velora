// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using MS.Internal.KnownBoxes;

//
// Description: 
//              Provides attached properties used to communicate with a designer.
//              See spec at: Design%20Mode%20Property.doc
// 


namespace System.ComponentModel;

public static class DesignerProperties
{
    public static readonly DependencyProperty IsInDesignModeProperty =
        DependencyProperty.RegisterAttached(
            "IsInDesignMode",
            typeof(bool), typeof(DesignerProperties),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.Inherits |
                FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public static bool GetIsInDesignMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsInDesignModeProperty);
    }


    public static void SetIsInDesignMode(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsInDesignModeProperty, value);
    }
}