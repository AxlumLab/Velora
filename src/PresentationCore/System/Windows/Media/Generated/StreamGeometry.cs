// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal.KnownBoxes;

namespace System.Windows.Media;

public sealed partial class StreamGeometry : Geometry
{
    internal const FillRule c_FillRule = FillRule.EvenOdd;


    public static readonly DependencyProperty FillRuleProperty;


    static StreamGeometry()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(StreamGeometry);
        FillRuleProperty =
            RegisterProperty("FillRule",
                typeof(FillRule),
                typeofThis,
                FillRule.EvenOdd,
                FillRulePropertyChanged,
                ValidateEnums.IsFillRuleValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty);
        set => SetValueInternal(FillRuleProperty, FillRuleBoxes.Box(value));
    }


    public new StreamGeometry Clone()
    {
        return (StreamGeometry)base.Clone();
    }

    public new StreamGeometry CloneCurrentValue()
    {
        return (StreamGeometry)base.CloneCurrentValue();
    }


    private static void FillRulePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (StreamGeometry)d;


        target.PropertyChanged(FillRuleProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new StreamGeometry();
    }
}