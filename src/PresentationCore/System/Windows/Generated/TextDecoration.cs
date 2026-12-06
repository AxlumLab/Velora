// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows;

public sealed partial class TextDecoration : Animatable
{
    internal const double c_PenOffset = 0.0;
    internal const TextDecorationUnit c_PenOffsetUnit = TextDecorationUnit.FontRecommended;
    internal const TextDecorationUnit c_PenThicknessUnit = TextDecorationUnit.FontRecommended;
    internal const TextDecorationLocation c_Location = TextDecorationLocation.Underline;


    public static readonly DependencyProperty PenProperty;
    public static readonly DependencyProperty PenOffsetProperty;
    public static readonly DependencyProperty PenOffsetUnitProperty;
    public static readonly DependencyProperty PenThicknessUnitProperty;
    public static readonly DependencyProperty LocationProperty;


    static TextDecoration()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(TextDecoration);
        PenProperty =
            RegisterProperty("Pen",
                typeof(Pen),
                typeofThis,
                null,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        PenOffsetProperty =
            RegisterProperty("PenOffset",
                typeof(double),
                typeofThis,
                0.0,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        PenOffsetUnitProperty =
            RegisterProperty("PenOffsetUnit",
                typeof(TextDecorationUnit),
                typeofThis,
                TextDecorationUnit.FontRecommended,
                null,
                ValidateEnums.IsTextDecorationUnitValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        PenThicknessUnitProperty =
            RegisterProperty("PenThicknessUnit",
                typeof(TextDecorationUnit),
                typeofThis,
                TextDecorationUnit.FontRecommended,
                null,
                ValidateEnums.IsTextDecorationUnitValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        LocationProperty =
            RegisterProperty("Location",
                typeof(TextDecorationLocation),
                typeofThis,
                TextDecorationLocation.Underline,
                null,
                ValidateEnums.IsTextDecorationLocationValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Pen Pen
    {
        get => (Pen)GetValue(PenProperty);
        set => SetValueInternal(PenProperty, value);
    }

    public double PenOffset
    {
        get => (double)GetValue(PenOffsetProperty);
        set => SetValueInternal(PenOffsetProperty, value);
    }

    public TextDecorationUnit PenOffsetUnit
    {
        get => (TextDecorationUnit)GetValue(PenOffsetUnitProperty);
        set => SetValueInternal(PenOffsetUnitProperty, value);
    }

    public TextDecorationUnit PenThicknessUnit
    {
        get => (TextDecorationUnit)GetValue(PenThicknessUnitProperty);
        set => SetValueInternal(PenThicknessUnitProperty, value);
    }

    public TextDecorationLocation Location
    {
        get => (TextDecorationLocation)GetValue(LocationProperty);
        set => SetValueInternal(LocationProperty, value);
    }


    public new TextDecoration Clone()
    {
        return (TextDecoration)base.Clone();
    }

    public new TextDecoration CloneCurrentValue()
    {
        return (TextDecoration)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new TextDecoration();
    }
}