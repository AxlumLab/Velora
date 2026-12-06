// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal;

namespace System.Windows.Media.Effects;

public sealed partial class BitmapEffectGroup : BitmapEffect
{
    public static readonly DependencyProperty ChildrenProperty;


    internal static BitmapEffectCollection s_Children = BitmapEffectCollection.Empty;


    static BitmapEffectGroup()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Children == null || s_Children.IsFrozen,
            "Detected context bound default value BitmapEffectGroup.s_Children (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(BitmapEffectGroup);
        ChildrenProperty =
            RegisterProperty("Children",
                typeof(BitmapEffectCollection),
                typeofThis,
                new FreezableDefaultValueFactory(BitmapEffectCollection.Empty),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public BitmapEffectCollection Children
    {
        get => (BitmapEffectCollection)GetValue(ChildrenProperty);
        set => SetValueInternal(ChildrenProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Children
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new BitmapEffectGroup Clone()
    {
        return (BitmapEffectGroup)base.Clone();
    }

    public new BitmapEffectGroup CloneCurrentValue()
    {
        return (BitmapEffectGroup)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BitmapEffectGroup();
    }
}