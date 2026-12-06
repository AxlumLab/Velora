// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Imaging;

public sealed partial class TransformedBitmap : BitmapSource
{
    public static readonly DependencyProperty SourceProperty;
    public static readonly DependencyProperty TransformProperty;


    internal static BitmapSource s_Source = null;
    internal static Transform s_Transform = Transform.Identity;


    static TransformedBitmap()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Source == null || s_Source.IsFrozen,
            "Detected context bound default value TransformedBitmap.s_Source (See OS Bug #947272).");


        Debug.Assert(s_Transform == null || s_Transform.IsFrozen,
            "Detected context bound default value TransformedBitmap.s_Transform (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(TransformedBitmap);
        SourceProperty =
            RegisterProperty("Source",
                typeof(BitmapSource),
                typeofThis,
                null,
                SourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSource);
        TransformProperty =
            RegisterProperty("Transform",
                typeof(Transform),
                typeofThis,
                Transform.Identity,
                TransformPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceTransform);
    }


    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValueInternal(SourceProperty, value);
    }

    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValueInternal(TransformProperty, value);
    }


    public new TransformedBitmap Clone()
    {
        return (TransformedBitmap)base.Clone();
    }

    public new TransformedBitmap CloneCurrentValue()
    {
        return (TransformedBitmap)base.CloneCurrentValue();
    }


    private static void SourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TransformedBitmap)d;


        target.SourcePropertyChangedHook(e);


        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        target.PropertyChanged(SourceProperty);
    }

    private static void TransformPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (TransformedBitmap)d;


        target.TransformPropertyChangedHook(e);


        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        target.PropertyChanged(TransformProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new TransformedBitmap();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceTransformedBitmap = (TransformedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceTransformedBitmap);

        base.CloneCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceTransformedBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceTransformedBitmap = (TransformedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceTransformedBitmap);

        base.CloneCurrentValueCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceTransformedBitmap);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceTransformedBitmap = (TransformedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceTransformedBitmap);

        base.GetAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceTransformedBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceTransformedBitmap = (TransformedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceTransformedBitmap);

        base.GetCurrentValueAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceTransformedBitmap);
    }
}