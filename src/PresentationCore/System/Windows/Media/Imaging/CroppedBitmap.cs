// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed partial class CroppedBitmap : BitmapSource, ISupportInitialize
{
    private BitmapSource _source;

    private Int32Rect _sourceRect;

    public CroppedBitmap() : base(true)
    {
    }

    public CroppedBitmap(BitmapSource source, Int32Rect sourceRect)
        : base(true) // Use base class virtuals
    {
        ArgumentNullException.ThrowIfNull(source);

        _bitmapInit.BeginInit();

        Source = source;
        SourceRect = sourceRect;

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

    private void ClonePrequel(CroppedBitmap otherCroppedBitmap)
    {
        BeginInit();
    }

    private void ClonePostscript(CroppedBitmap otherCroppedBitmap)
    {
        EndInit();
    }

    internal override void FinalizeCreation()
    {
        _bitmapInit.EnsureInitializedComplete();
        BitmapSourceSafeMILHandle wicClipper = null;

        var rect = SourceRect;
        var source = Source;

        if (rect.IsEmpty)
        {
            rect.Width = source.PixelWidth;
            rect.Height = source.PixelHeight;
        }

        using (FactoryMaker factoryMaker = new())
        {
            try
            {
                var wicFactory = factoryMaker.ImagingFactoryPtr;

                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateBitmapClipper(
                    wicFactory,
                    out wicClipper));

                lock (_syncObject)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICBitmapClipper.Initialize(
                        wicClipper,
                        source.WicSourceHandle,
                        ref rect));
                }

                //
                // This is just a link in a BitmapSource chain. The memory is being used by
                // the BitmapSource at the end of the chain, so no memory pressure needs
                // to be added here.
                //
                WicSourceHandle = wicClipper;
                _isSourceCached = source.IsSourceCached;
                wicClipper = null;
            }
            catch
            {
                _bitmapInit.Reset();
                throw;
            }
            finally
            {
                wicClipper?.Close();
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

        return true;
    }

    private void SourceRectPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsASubPropertyChange) _sourceRect = (Int32Rect)e.NewValue;
    }

    private static object CoerceSource(DependencyObject d, object value)
    {
        var bitmap = (CroppedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._source;

        return value;
    }

    private static object CoerceSourceRect(DependencyObject d, object value)
    {
        var bitmap = (CroppedBitmap)d;
        if (!bitmap._bitmapInit.IsInInit) return bitmap._sourceRect;

        return value;
    }
}