// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed partial class ColorConvertedBitmap : BitmapSource, ISupportInitialize
{
    private ColorContext _destinationColorContext;

    private PixelFormat _destinationFormat;


    private BitmapSource _source;

    private ColorContext _sourceColorContext;

    public ColorConvertedBitmap() : base(true)
    {
    }

    public ColorConvertedBitmap(BitmapSource source, ColorContext sourceColorContext,
        ColorContext destinationColorContext, PixelFormat format)
        : base(true) // Use base class virtuals
    {
        ArgumentNullException.ThrowIfNull(source);

        ArgumentNullException.ThrowIfNull(sourceColorContext);

        ArgumentNullException.ThrowIfNull(destinationColorContext);

        _bitmapInit.BeginInit();

        Source = source;
        SourceColorContext = sourceColorContext;
        DestinationColorContext = destinationColorContext;
        DestinationFormat = format;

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

    private void ClonePrequel(ColorConvertedBitmap otherColorConvertedBitmap)
    {
        BeginInit();
    }

    private void ClonePostscript(ColorConvertedBitmap otherColorConvertedBitmap)
    {
        EndInit();
    }

    internal override void FinalizeCreation()
    {
        _bitmapInit.EnsureInitializedComplete();

        HRESULT.Check(UnsafeNativeMethods.WICCodec.CreateColorTransform(
            out var wicConverter));

        lock (_syncObject)
        {
            var fmtDestFmt = DestinationFormat.Guid;

            HRESULT.Check(UnsafeNativeMethods.WICColorTransform.Initialize(
                wicConverter,
                Source.WicSourceHandle,
                SourceColorContext.ColorContextHandle,
                DestinationColorContext.ColorContextHandle,
                ref fmtDestFmt));
        }

        //
        // This is just a link in a BitmapSource chain. The memory is being used by
        // the BitmapSource at the end of the chain, so no memory pressure needs
        // to be added here.
        //
        WicSourceHandle = wicConverter;
        _isSourceCached = Source.IsSourceCached;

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

        if (SourceColorContext == null)
        {
            if (throwIfInvalid) throw new InvalidOperationException(SR.Color_NullColorContext);
            return false;
        }

        if (DestinationColorContext == null)
        {
            if (throwIfInvalid)
                throw new InvalidOperationException(SR.Format(SR.Image_NoArgument, "DestinationColorContext"));
            return false;
        }

        return true;
    }

    private void SourceColorContextPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _sourceColorContext = e.NewValue as ColorContext;
    }

    private void DestinationColorContextPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _destinationColorContext = e.NewValue as ColorContext;
    }

    private void DestinationFormatPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _destinationFormat = (PixelFormat)e.NewValue;
    }

    private static object CoerceSource(DependencyObject d, object value)
    {
        var bitmap = (ColorConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._source;

        return value;
    }

    private static object CoerceSourceColorContext(DependencyObject d, object value)
    {
        var bitmap = (ColorConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._sourceColorContext;

        return value;
    }

    private static object CoerceDestinationColorContext(DependencyObject d, object value)
    {
        var bitmap = (ColorConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._destinationColorContext;

        return value;
    }

    private static object CoerceDestinationFormat(DependencyObject d, object value)
    {
        var bitmap = (ColorConvertedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._destinationFormat;

        return value;
    }
}