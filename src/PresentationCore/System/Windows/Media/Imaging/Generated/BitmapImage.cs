// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.IO;
using System.Net.Cache;

namespace System.Windows.Media.Imaging;

public sealed partial class BitmapImage : BitmapSource
{
    internal const int c_DecodePixelWidth = 0;
    internal const int c_DecodePixelHeight = 0;
    internal const Rotation c_Rotation = Rotation.Rotate0;


    public static readonly DependencyProperty UriCachePolicyProperty;
    public static readonly DependencyProperty UriSourceProperty;
    public static readonly DependencyProperty StreamSourceProperty;
    public static readonly DependencyProperty DecodePixelWidthProperty;
    public static readonly DependencyProperty DecodePixelHeightProperty;
    public static readonly DependencyProperty RotationProperty;
    public static readonly DependencyProperty SourceRectProperty;
    public static readonly DependencyProperty CreateOptionsProperty;
    public static readonly DependencyProperty CacheOptionProperty;


    internal static RequestCachePolicy s_UriCachePolicy = null;
    internal static Uri s_UriSource = null;
    internal static Stream s_StreamSource = null;
    internal static Int32Rect s_SourceRect = Int32Rect.Empty;
    internal static BitmapCreateOptions s_CreateOptions = BitmapCreateOptions.None;
    internal static BitmapCacheOption s_CacheOption = BitmapCacheOption.Default;


    static BitmapImage()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(BitmapImage);
        UriCachePolicyProperty =
            RegisterProperty("UriCachePolicy",
                typeof(RequestCachePolicy),
                typeofThis,
                null,
                UriCachePolicyPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceUriCachePolicy);
        UriSourceProperty =
            RegisterProperty("UriSource",
                typeof(Uri),
                typeofThis,
                null,
                UriSourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceUriSource);
        StreamSourceProperty =
            RegisterProperty("StreamSource",
                typeof(Stream),
                typeofThis,
                null,
                StreamSourcePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceStreamSource);
        DecodePixelWidthProperty =
            RegisterProperty("DecodePixelWidth",
                typeof(int),
                typeofThis,
                0,
                DecodePixelWidthPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceDecodePixelWidth);
        DecodePixelHeightProperty =
            RegisterProperty("DecodePixelHeight",
                typeof(int),
                typeofThis,
                0,
                DecodePixelHeightPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceDecodePixelHeight);
        RotationProperty =
            RegisterProperty("Rotation",
                typeof(Rotation),
                typeofThis,
                Rotation.Rotate0,
                RotationPropertyChanged,
                ValidateEnums.IsRotationValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceRotation);
        SourceRectProperty =
            RegisterProperty("SourceRect",
                typeof(Int32Rect),
                typeofThis,
                Int32Rect.Empty,
                SourceRectPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceSourceRect);
        CreateOptionsProperty =
            RegisterProperty("CreateOptions",
                typeof(BitmapCreateOptions),
                typeofThis,
                BitmapCreateOptions.None,
                CreateOptionsPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceCreateOptions);
        CacheOptionProperty =
            RegisterProperty("CacheOption",
                typeof(BitmapCacheOption),
                typeofThis,
                BitmapCacheOption.Default,
                CacheOptionPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ CoerceCacheOption);
    }


    [TypeConverter(typeof(RequestCachePolicyConverter))]
    public RequestCachePolicy UriCachePolicy
    {
        get => (RequestCachePolicy)GetValue(UriCachePolicyProperty);
        set => SetValueInternal(UriCachePolicyProperty, value);
    }

    public Uri UriSource
    {
        get => (Uri)GetValue(UriSourceProperty);
        set => SetValueInternal(UriSourceProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Stream StreamSource
    {
        get => (Stream)GetValue(StreamSourceProperty);
        set => SetValueInternal(StreamSourceProperty, value);
    }

    public int DecodePixelWidth
    {
        get => (int)GetValue(DecodePixelWidthProperty);
        set => SetValueInternal(DecodePixelWidthProperty, value);
    }

    public int DecodePixelHeight
    {
        get => (int)GetValue(DecodePixelHeightProperty);
        set => SetValueInternal(DecodePixelHeightProperty, value);
    }

    public Rotation Rotation
    {
        get => (Rotation)GetValue(RotationProperty);
        set => SetValueInternal(RotationProperty, value);
    }

    public Int32Rect SourceRect
    {
        get => (Int32Rect)GetValue(SourceRectProperty);
        set => SetValueInternal(SourceRectProperty, value);
    }

    public BitmapCreateOptions CreateOptions
    {
        get => (BitmapCreateOptions)GetValue(CreateOptionsProperty);
        set => SetValueInternal(CreateOptionsProperty, value);
    }

    public BitmapCacheOption CacheOption
    {
        get => (BitmapCacheOption)GetValue(CacheOptionProperty);
        set => SetValueInternal(CacheOptionProperty, value);
    }


    public new BitmapImage Clone()
    {
        return (BitmapImage)base.Clone();
    }

    public new BitmapImage CloneCurrentValue()
    {
        return (BitmapImage)base.CloneCurrentValue();
    }


    private static void UriCachePolicyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.UriCachePolicyPropertyChangedHook(e);

        target.PropertyChanged(UriCachePolicyProperty);
    }

    private static void UriSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.UriSourcePropertyChangedHook(e);

        target.PropertyChanged(UriSourceProperty);
    }

    private static void StreamSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.StreamSourcePropertyChangedHook(e);

        target.PropertyChanged(StreamSourceProperty);
    }

    private static void DecodePixelWidthPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.DecodePixelWidthPropertyChangedHook(e);

        target.PropertyChanged(DecodePixelWidthProperty);
    }

    private static void DecodePixelHeightPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.DecodePixelHeightPropertyChangedHook(e);

        target.PropertyChanged(DecodePixelHeightProperty);
    }

    private static void RotationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.RotationPropertyChangedHook(e);

        target.PropertyChanged(RotationProperty);
    }

    private static void SourceRectPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.SourceRectPropertyChangedHook(e);

        target.PropertyChanged(SourceRectProperty);
    }

    private static void CreateOptionsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.CreateOptionsPropertyChangedHook(e);

        target.PropertyChanged(CreateOptionsProperty);
    }

    private static void CacheOptionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (BitmapImage)d;


        target.CacheOptionPropertyChangedHook(e);

        target.PropertyChanged(CacheOptionProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new BitmapImage();
    }

    protected override void CloneCore(Freezable source)
    {
        var sourceBitmapImage = (BitmapImage)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceBitmapImage);

        base.CloneCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceBitmapImage);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        var sourceBitmapImage = (BitmapImage)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceBitmapImage);

        base.CloneCurrentValueCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceBitmapImage);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceBitmapImage = (BitmapImage)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceBitmapImage);

        base.GetAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceBitmapImage);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceBitmapImage = (BitmapImage)source;

        // Set any state required before actual clone happens
        ClonePrequel(sourceBitmapImage);

        base.GetCurrentValueAsFrozenCore(source);


        // Set state once clone has finished
        ClonePostscript(sourceBitmapImage);
    }
}