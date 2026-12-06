// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using MS.Internal;

// These types are aliased to match the unamanaged names used in interop

namespace System.Windows.Media;

public sealed partial class GradientStop : Animatable, IFormattable
{
    internal const double c_Offset = 0.0;


    public static readonly DependencyProperty ColorProperty
        = RegisterProperty("Color",
            typeof(Color),
            typeof(GradientStop),
            Colors.Transparent,
            null,
            null,
            /* isIndependentlyAnimated  = */ false,
            /* coerceValueCallback */ null);

    public static readonly DependencyProperty OffsetProperty
        = RegisterProperty("Offset",
            typeof(double),
            typeof(GradientStop),
            0.0,
            null,
            null,
            /* isIndependentlyAnimated  = */ false,
            /* coerceValueCallback */ null);


    internal static Color s_Color = Colors.Transparent;


    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValueInternal(ColorProperty, value);
    }

    public double Offset
    {
        get => (double)GetValue(OffsetProperty);
        set => SetValueInternal(OffsetProperty, value);
    }

    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }


    public new GradientStop Clone()
    {
        return (GradientStop)base.Clone();
    }

    public new GradientStop CloneCurrentValue()
    {
        return (GradientStop)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GradientStop();
    }


    public override string ToString()
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, null /* format provider */);
    }

    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, provider);
    }

    internal string ConvertToString(string format, IFormatProvider provider)
    {
        // Helper to get the numeric list separator for a given culture.
        var separator = TokenizerHelper.GetNumericListSeparator(provider);
        return string.Format(provider,
            "{1:" + format + "}{0}{2:" + format + "}",
            separator,
            Color,
            Offset);
    }
}