// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Imaging;

public sealed partial class CroppedBitmap : BitmapSource
{
    public static readonly DependencyProperty SourceProperty;
    public static readonly DependencyProperty SourceRectProperty;


    internal static BitmapSource s_Source = null;
    internal static Int32Rect s_SourceRect = Int32Rect.Empty;


    static CroppedBitmap()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Source == null || s_Source.IsFrozen,
            "Detected context bound default value CroppedBitmap.s_Source (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(CroppedBitmap);
        SourceProperty =
            RegisterProperty("Source",
                typeof(BitmapSource),
                typeofThis,
                null,
                SourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSource);
        SourceRectProperty =
            RegisterProperty("SourceRect",
                typeof(Int32Rect),
                typeofThis,
                Int32Rect.Empty,
                SourceRectPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSourceRect);
    }


    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValueInternal(SourceProperty, value);
    }

    public Int32Rect SourceRect
    {
        get => (Int32Rect)GetValue(SourceRectProperty);
        set => SetValueInternal(SourceRectProperty, value);
    }


    public new CroppedBitmap Clone()
    {
        return (CroppedBitmap)base.Clone();
    }

    public new CroppedBitmap CloneCurrentValue()
    {
        return (CroppedBitmap)base.CloneCurrentValue();
    }


    private static void SourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (CroppedBitmap)d;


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

    private static void SourceRectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (CroppedBitmap)d;


        target.SourceRectPropertyChangedHook(e);

        target.PropertyChanged(SourceRectProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new CroppedBitmap();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceCroppedBitmap = (CroppedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceCroppedBitmap);

        base.CloneCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceCroppedBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceCroppedBitmap = (CroppedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceCroppedBitmap);

        base.CloneCurrentValueCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceCroppedBitmap);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceCroppedBitmap = (CroppedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceCroppedBitmap);

        base.GetAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceCroppedBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceCroppedBitmap = (CroppedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceCroppedBitmap);

        base.GetCurrentValueAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceCroppedBitmap);
    }
}