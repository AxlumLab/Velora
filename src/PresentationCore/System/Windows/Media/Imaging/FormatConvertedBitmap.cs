// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed partial class FormatConvertedBitmap : BitmapSource, ISupportInitialize
{
    private double _alphaThreshold;

    private PixelFormat _destinationFormat;

    private BitmapPalette _destinationPalette;


    private BitmapSource _source;

    public FormatConvertedBitmap() : base(true)
    {
    }

    public FormatConvertedBitmap(BitmapSource source, PixelFormat destinationFormat, BitmapPalette destinationPalette,
        double alphaThreshold)
        : base(true) // Use base class virtuals
    {
        ArgumentNullException.ThrowIfNull(source);
        if (alphaThreshold is < 0.0 or > 100.0) throw new ArgumentException(SR.Image_AlphaThresholdOutOfRange);

        _bitmapInit.BeginInit();

        Source = source;
        DestinationFormat = destinationFormat;
        DestinationPalette = destinationPalette;
        AlphaThreshold = alphaThreshold;

        _bitmapInit.EndInit();
        FinalizeCreation();
    }

    // ISupportInitialize

    public void BeginInit()
    {
        WritePreamble();
        _bitmapInit.BeginInit();
    }

    public void EndInit()
    {
        WritePreamble();
        _bitmapInit.EndInit();

        IsValidForFinalizeCreation(true);
        FinalizeCreation();
    }

    private void ClonePrequel(FormatConvertedBitmap otherFormatConvertedBitmap)
    {
        BeginInit();
    }

    private void ClonePostscript(FormatConvertedBitmap otherFormatConvertedBitmap)
    {
        EndInit();
    }

    internal override void FinalizeCreation()
    {
        _bitmapInit.EnsureInitializedComplete();
        BitmapSourceSafeMILHandle wicFormatter = null;

        using (FactoryMaker factoryMaker = new())
        {
            try
            {
                var wicFactory = factoryMaker.ImagingFactoryPtr;

                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateFormatConverter(
                    wicFactory,
                    out wicFormatter));

                SafeMILHandle internalPalette;
                if (DestinationPalette != null)
                    internalPalette = DestinationPalette.InternalPalette;
                else
                    internalPalette = new SafeMILHandle();

                var format = DestinationFormat.Guid;

                lock (_syncObject)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICFormatConverter.Initialize(
                        wicFormatter,
                        Source.WicSourceHandle,
                        ref format,
                        DitherType.DitherTypeErrorDiffusion,
                        internalPalette,
                        AlphaThreshold,
                        WICPaletteType.WICPaletteTypeOptimal
                    ));
                }

                //
                // This is just a link in a BitmapSource chain. The memory is being used by
                // the BitmapSource at the end of the chain, so no memory pressure needs
                // to be added here.
                //
                WicSourceHandle = wicFormatter;

                // Even if our source is cached, format conversion is expensive and so we'll
                // always maintain our own cache for the purpose of rendering.
                _isSourceCached = false;
            }
            catch
            {
                _bitmapInit.Reset();
                throw;
            }
            finally
            {
                wicFormatter?.Close();
            }
        }

        CreationCompleted = true;
        UpdateCachedSettings();
    }

    private void SourcePropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange)
        {
            var newSource = e.NewValue as BitmapSource;
            _source = newSource;
            RegisterDownloadEventSource(_source);
            _syncObject = newSource != null ? newSource.SyncObject : _bitmapInit;
        }
    }

    internal override bool IsValidForFinalizeCreation(bool throwIfInvalid)
    {
        if (Source == null)
        {
            if (throwIfInvalid) throw new InvalidOperationException(SR.Format(SR.Image_NoArgument, "Source"));
            return false;
        }

        if (DestinationFormat.Palettized)
        {
            if (DestinationPalette == null)
            {
                if (throwIfInvalid) throw new InvalidOperationException(SR.Image_IndexedPixelFormatRequiresPalette);
                return false;
            }

            if (1 << DestinationFormat.BitsPerPixel < DestinationPalette.Colors.Count)
            {
                if (throwIfInvalid) throw new InvalidOperationException(SR.Image_PaletteColorsDoNotMatchFormat);
                return false;
            }
        }

        return true;
    }

    private void DestinationFormatPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _destinationFormat = (PixelFormat)e.NewValue;
    }

    private void DestinationPalettePropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _destinationPalette = e.NewValue as BitmapPalette;
    }

    private void AlphaThresholdPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _alphaThreshold = (double)e.NewValue;
    }

    private static object CoerceSource(DependencyObject d, object value)
    {
        var bitmap = (FormatConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._source;

        return value;
    }

    private static object CoerceDestinationFormat(DependencyObject d, object value)
    {
        var bitmap = (FormatConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._destinationFormat;

        //
        // If the client is trying to create a FormatConvertedBitmap with a
        // DestinationFormat == PixelFormats.Default, then coerce it to either
        // the Source bitmaps format (providing the Source bitmap is non-null)
        // or the original DP value.
        //
        if (((PixelFormat)value).Format == PixelFormatEnum.Default)
        {
            if (bitmap.Source != null) return bitmap.Source.Format;

            return bitmap._destinationFormat;
        }

        return value;
    }

    private static object CoerceDestinationPalette(DependencyObject d, object value)
    {
        var bitmap = (FormatConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._destinationPalette;

        return value;
    }

    private static object CoerceAlphaThreshold(DependencyObject d, object value)
    {
        var bitmap = (FormatConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._alphaThreshold;

        return value;
    }
}