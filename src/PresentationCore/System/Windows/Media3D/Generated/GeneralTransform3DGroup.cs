// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using MS.Internal;

namespace System.Windows.Media.Media3D;

public sealed partial class GeneralTransform3DGroup : GeneralTransform3D
{
    public static readonly DependencyProperty ChildrenProperty;


    internal static GeneralTransform3DCollection s_Children = GeneralTransform3DCollection.Empty;


    static GeneralTransform3DGroup()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Children == null || s_Children.IsFrozen,
            "Detected context bound default value GeneralTransform3DGroup.s_Children (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(GeneralTransform3DGroup);
        ChildrenProperty =
            RegisterProperty("Children",
                typeof(GeneralTransform3DCollection),
                typeofThis,
                new FreezableDefaultValueFactory(GeneralTransform3DCollection.Empty),
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public GeneralTransform3DCollection Children
    {
        get => (GeneralTransform3DCollection)GetValue(ChildrenProperty);
        set => SetValueInternal(ChildrenProperty, value);
    }


    public new GeneralTransform3DGroup Clone()
    {
        return (GeneralTransform3DGroup)base.Clone();
    }

    public new GeneralTransform3DGroup CloneCurrentValue()
    {
        return (GeneralTransform3DGroup)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new GeneralTransform3DGroup();
    }
}