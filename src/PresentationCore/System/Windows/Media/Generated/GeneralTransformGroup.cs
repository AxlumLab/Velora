// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal;

namespace System.Windows.Media;

public sealed partial class GeneralTransformGroup : GeneralTransform
{
    public static readonly DependencyProperty ChildrenProperty;


    internal static GeneralTransformCollection s_Children = GeneralTransformCollection.Empty;


    static GeneralTransformGroup()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Children == null || s_Children.IsFrozen,
            "Detected context bound default value GeneralTransformGroup.s_Children (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(GeneralTransformGroup);
        ChildrenProperty =
            RegisterProperty("Children",
                typeof(GeneralTransformCollection),
                typeofThis,
                new FreezableDefaultValueFactory(GeneralTransformCollection.Empty),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public GeneralTransformCollection Children
    {
        get => (GeneralTransformCollection)GetValue(ChildrenProperty);
        set => SetValueInternal(ChildrenProperty, value);
    }


    public new GeneralTransformGroup Clone()
    {
        return (GeneralTransformGroup)base.Clone();
    }

    public new GeneralTransformGroup CloneCurrentValue()
    {
        return (GeneralTransformGroup)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GeneralTransformGroup();
    }
}