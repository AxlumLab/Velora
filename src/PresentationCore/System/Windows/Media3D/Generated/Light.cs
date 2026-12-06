// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Media3D;

public abstract partial class Light : Model3D
{
    public static readonly DependencyProperty ColorProperty;


    internal static Color s_Color = Colors.White;


    static Light()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(Light);
        ColorProperty =
            RegisterProperty("Color",
                typeof(Color),
                typeofThis,
                Colors.White,
                ColorPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValueInternal(ColorProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Color
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new Light Clone()
    {
        return (Light)base.Clone();
    }

    public new Light CloneCurrentValue()
    {
        return (Light)base.CloneCurrentValue();
    }


    private static void ColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Light)d;


        target.PropertyChanged(ColorProperty);
    }
}