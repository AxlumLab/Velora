// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace System.Windows.Media.Effects;

public sealed partial class BitmapEffectInput : Animatable
{
    internal const BrushMappingMode c_AreaToApplyEffectUnits = BrushMappingMode.RelativeToBoundingBox;


    public static readonly DependencyProperty InputProperty;
    public static readonly DependencyProperty AreaToApplyEffectUnitsProperty;
    public static readonly DependencyProperty AreaToApplyEffectProperty;


    internal static BitmapSource s_Input = ContextInputSource;
    internal static Rect s_AreaToApplyEffect = Rect.Empty;


    static BitmapEffectInput()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Input == null || s_Input.IsFrozen,
            "Detected context bound default value BitmapEffectInput.s_Input (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(BitmapEffectInput);
        InputProperty =
            RegisterProperty("Input",
                typeof(BitmapSource),
                typeofThis,
                ContextInputSource,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        AreaToApplyEffectUnitsProperty =
            RegisterProperty("AreaToApplyEffectUnits",
                typeof(BrushMappingMode),
                typeofThis,
                BrushMappingMode.RelativeToBoundingBox,
                null,
                Media.ValidateEnums.IsBrushMappingModeValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        AreaToApplyEffectProperty =
            RegisterProperty("AreaToApplyEffect",
                typeof(Rect),
                typeofThis,
                Rect.Empty,
                AreaToApplyEffectPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public BitmapSource Input
    {
        get => (BitmapSource)GetValue(InputProperty);
        set => SetValueInternal(InputProperty, value);
    }

    public BrushMappingMode AreaToApplyEffectUnits
    {
        get => (BrushMappingMode)GetValue(AreaToApplyEffectUnitsProperty);
        set => SetValueInternal(AreaToApplyEffectUnitsProperty, value);
    }

    public Rect AreaToApplyEffect
    {
        get => (Rect)GetValue(AreaToApplyEffectProperty);
        set => SetValueInternal(AreaToApplyEffectProperty, value);
    }


    public new BitmapEffectInput Clone()
    {
        return (BitmapEffectInput)base.Clone();
    }

    public new BitmapEffectInput CloneCurrentValue()
    {
        return (BitmapEffectInput)base.CloneCurrentValue();
    }


    private static void AreaToApplyEffectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapEffectInput)d;


        target.PropertyChanged(AreaToApplyEffectProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BitmapEffectInput();
    }
}