// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;

namespace System.Windows.Media;

public sealed partial class TextEffect : Animatable
{
    internal const int c_PositionStart = 0;
    internal const int c_PositionCount = 0;


    public static readonly DependencyProperty TransformProperty;
    public static readonly DependencyProperty ClipProperty;
    public static readonly DependencyProperty ForegroundProperty;
    public static readonly DependencyProperty PositionStartProperty;
    public static readonly DependencyProperty PositionCountProperty;


    static TextEffect()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(TextEffect);
        TransformProperty =
            RegisterProperty("Transform",
                typeof(Transform),
                typeofThis,
                null,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ClipProperty =
            RegisterProperty("Clip",
                typeof(Geometry),
                typeofThis,
                null,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ForegroundProperty =
            RegisterProperty("Foreground",
                typeof(Brush),
                typeofThis,
                null,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        PositionStartProperty =
            RegisterProperty("PositionStart",
                typeof(int),
                typeofThis,
                0,
                null,
                ValidatePositionStartValue,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        PositionCountProperty =
            RegisterProperty("PositionCount",
                typeof(int),
                typeofThis,
                0,
                null,
                ValidatePositionCountValue,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValueInternal(TransformProperty, value);
    }

    public Geometry Clip
    {
        get => (Geometry)GetValue(ClipProperty);
        set => SetValueInternal(ClipProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValueInternal(ForegroundProperty, value);
    }

    public int PositionStart
    {
        get => (int)GetValue(PositionStartProperty);
        set => SetValueInternal(PositionStartProperty, value);
    }

    public int PositionCount
    {
        get => (int)GetValue(PositionCountProperty);
        set => SetValueInternal(PositionCountProperty, value);
    }


    public new TextEffect Clone()
    {
        return (TextEffect)base.Clone();
    }

    public new TextEffect CloneCurrentValue()
    {
        return (TextEffect)base.CloneCurrentValue();
    }


    private static bool ValidatePositionStartValue(object value)
    {
        // This resource needs to be notified on new values being set.
        if (!OnPositionStartChanging((int)value)) return false;
        return true;
    }

    private static bool ValidatePositionCountValue(object value)
    {
        // This resource needs to be notified on new values being set.
        if (!OnPositionCountChanging((int)value)) return false;
        return true;
    }


    protected override Freezable CreateInstanceCore()
    {
        return new TextEffect();
    }
}