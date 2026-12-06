// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

namespace System.Windows.Media.Imaging;

public sealed partial class FormatConvertedBitmap : BitmapSource
{
    internal const double c_AlphaThreshold = 0.0;


    public static readonly DependencyProperty SourceProperty;
    public static readonly DependencyProperty DestinationFormatProperty;
    public static readonly DependencyProperty DestinationPaletteProperty;
    public static readonly DependencyProperty AlphaThresholdProperty;


    internal static BitmapSource s_Source = null;
    internal static PixelFormat s_DestinationFormat = PixelFormats.Pbgra32;
    internal static BitmapPalette s_DestinationPalette = null;


    static FormatConvertedBitmap()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Source == null || s_Source.IsFrozen,
            "Detected context bound default value FormatConvertedBitmap.s_Source (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(FormatConvertedBitmap);
        SourceProperty =
            RegisterProperty("Source",
                typeof(BitmapSource),
                typeofThis,
                null,
                SourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSource);
        DestinationFormatProperty =
            RegisterProperty("DestinationFormat",
                typeof(PixelFormat),
                typeofThis,
                PixelFormats.Pbgra32,
                DestinationFormatPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceDestinationFormat);
        DestinationPaletteProperty =
            RegisterProperty("DestinationPalette",
                typeof(BitmapPalette),
                typeofThis,
                null,
                DestinationPalettePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceDestinationPalette);
        AlphaThresholdProperty =
            RegisterProperty("AlphaThreshold",
                typeof(double),
                typeofThis,
                0.0,
                AlphaThresholdPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceAlphaThreshold);
    }


    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValueInternal(SourceProperty, value);
    }

    public PixelFormat DestinationFormat
    {
        get => (PixelFormat)GetValue(DestinationFormatProperty);
        set => SetValueInternal(DestinationFormatProperty, value);
    }

    public BitmapPalette DestinationPalette
    {
        get => (BitmapPalette)GetValue(DestinationPaletteProperty);
        set => SetValueInternal(DestinationPaletteProperty, value);
    }

    public double AlphaThreshold
    {
        get => (double)GetValue(AlphaThresholdProperty);
        set => SetValueInternal(AlphaThresholdProperty, value);
    }


    public new FormatConvertedBitmap Clone()
    {
        return (FormatConvertedBitmap)base.Clone();
    }

    public new FormatConvertedBitmap CloneCurrentValue()
    {
        return (FormatConvertedBitmap)base.CloneCurrentValue();
    }


    private static void SourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (FormatConvertedBitmap)d;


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

    private static void DestinationFormatPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (FormatConvertedBitmap)d;


        target.DestinationFormatPropertyChangedHook(e);

        target.PropertyChanged(DestinationFormatProperty);
    }

    private static void DestinationPalettePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (FormatConvertedBitmap)d;


        target.DestinationPalettePropertyChangedHook(e);

        target.PropertyChanged(DestinationPaletteProperty);
    }

    private static void AlphaThresholdPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (FormatConvertedBitmap)d;


        target.AlphaThresholdPropertyChangedHook(e);

        target.PropertyChanged(AlphaThresholdProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new FormatConvertedBitmap();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceFormatConvertedBitmap = (FormatConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceFormatConvertedBitmap);

        base.CloneCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceFormatConvertedBitmap);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceFormatConvertedBitmap = (FormatConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceFormatConvertedBitmap);

        base.CloneCurrentValueCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceFormatConvertedBitmap);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceFormatConvertedBitmap = (FormatConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceFormatConvertedBitmap);

        base.GetAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceFormatConvertedBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceFormatConvertedBitmap = (FormatConvertedBitmap)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceFormatConvertedBitmap);

        base.GetCurrentValueAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceFormatConvertedBitmap);
    }
}