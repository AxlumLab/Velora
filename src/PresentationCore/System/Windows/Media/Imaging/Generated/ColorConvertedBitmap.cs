// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Imaging;

public sealed partial class ColorConvertedBitmap : BitmapSource
{
    public static readonly DependencyProperty SourceProperty;
    public static readonly DependencyProperty SourceColorContextProperty;
    public static readonly DependencyProperty DestinationColorContextProperty;
    public static readonly DependencyProperty DestinationFormatProperty;


    internal static BitmapSource s_Source = null;
    internal static ColorContext s_SourceColorContext = null;
    internal static ColorContext s_DestinationColorContext = null;
    internal static PixelFormat s_DestinationFormat = PixelFormats.Pbgra32;


    static ColorConvertedBitmap()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Source == null || s_Source.IsFrozen,
            "Detected context bound default value ColorConvertedBitmap.s_Source (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(ColorConvertedBitmap);
        SourceProperty =
            RegisterProperty("Source",
                typeof(BitmapSource),
                typeofThis,
                null,
                SourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSource);
        SourceColorContextProperty =
            RegisterProperty("SourceColorContext",
                typeof(ColorContext),
                typeofThis,
                null,
                SourceColorContextPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSourceColorContext);
        DestinationColorContextProperty =
            RegisterProperty("DestinationColorContext",
                typeof(ColorContext),
                typeofThis,
                null,
                DestinationColorContextPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceDestinationColorContext);
        DestinationFormatProperty =
            RegisterProperty("DestinationFormat",
                typeof(PixelFormat),
                typeofThis,
                PixelFormats.Pbgra32,
                DestinationFormatPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceDestinationFormat);
    }


    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValueInternal(SourceProperty, value);
    }

    public ColorContext SourceColorContext
    {
        get => (ColorContext)GetValue(SourceColorContextProperty);
        set => SetValueInternal(SourceColorContextProperty, value);
    }

    public ColorContext DestinationColorContext
    {
        get => (ColorContext)GetValue(DestinationColorContextProperty);
        set => SetValueInternal(DestinationColorContextProperty, value);
    }

    public PixelFormat DestinationFormat
    {
        get => (PixelFormat)GetValue(DestinationFormatProperty);
        set => SetValueInternal(DestinationFormatProperty, value);
    }


    public new ColorConvertedBitmap Clone()
    {
        return (ColorConvertedBitmap)base.Clone();
    }

    public new ColorConvertedBitmap CloneCurrentValue()
    {
        return (ColorConvertedBitmap)base.CloneCurrentValue();
    }


    private static void SourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ColorConvertedBitmap)d;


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

    private static void SourceColorContextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ColorConvertedBitmap)d;


        target.SourceColorContextPropertyChangedHook(e);

        target.PropertyChanged(SourceColorContextProperty);
    }

    private static void DestinationColorContextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ColorConvertedBitmap)d;


        target.DestinationColorContextPropertyChangedHook(e);

        target.PropertyChanged(DestinationColorContextProperty);
    }

    private static void DestinationFormatPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (ColorConvertedBitmap)d;


        target.DestinationFormatPropertyChangedHook(e);

        target.PropertyChanged(DestinationFormatProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new ColorConvertedBitmap();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceColorConvertedBitmap = (ColorConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceColorConvertedBitmap);

        base.CloneCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceColorConvertedBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceColorConvertedBitmap = (ColorConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceColorConvertedBitmap);

        base.CloneCurrentValueCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceColorConvertedBitmap);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceColorConvertedBitmap = (ColorConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceColorConvertedBitmap);

        base.GetAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceColorConvertedBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceColorConvertedBitmap = (ColorConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceColorConvertedBitmap);

        base.GetCurrentValueAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceColorConvertedBitmap);
    }
}