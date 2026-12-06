// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PROPBAG2
{
    internal UInt32 dwType;
    internal ushort vt;
    internal ushort cfType;
    internal IntPtr dwHint;

    internal IntPtr pstrName; //this is string array

    internal Guid clsid;

    internal void Init(string name)
    {
        pstrName = Marshal.StringToCoTaskMemUni(name);
    }

    internal void Clear()
    {
        Marshal.FreeCoTaskMem(pstrName);
        pstrName = IntPtr.Zero;
    }
}

public abstract class BitmapEncoder : DispatcherObject
{
    private readonly IList<SafeMILHandle> _frameHandles = new List<SafeMILHandle>(0);

    private readonly bool _isBuiltIn;
    private readonly IList<SafeMILHandle> _writeSourceHandles = new List<SafeMILHandle>(0);

    private BitmapCodecInfoInternal _codecInfo;
    private EncodeState _encodeState;

    private SafeMILHandle _encoderHandle;

    private IList<BitmapFrame> _frames;

    private bool _hasSaved;

    private BitmapMetadata _metadata;

    private SafeMILHandle _metadataHandle;

    private BitmapPalette _palette;

    private BitmapSource _preview;

    private ReadOnlyCollection<ColorContext> _readOnlycolorContexts;

    internal bool _supportsColorContext = false;

    internal bool _supportsFrameMetadata = true;

    internal bool _supportsFrameThumbnails = true;

    internal bool _supportsGlobalMetadata = true;

    internal bool _supportsGlobalThumbnail = true;

    internal bool _supportsMultipleFrames = false;


    internal bool _supportsPreview = true;

    private BitmapSource _thumbnail;

    protected BitmapEncoder()
    {
    }

    internal BitmapEncoder(bool isBuiltIn)
    {
        _isBuiltIn = isBuiltIn;
    }


    public virtual ReadOnlyCollection<ColorContext> ColorContexts
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return _readOnlycolorContexts;
        }
        set
        {
            VerifyAccess();
            EnsureBuiltIn();

            ArgumentNullException.ThrowIfNull(value);

            if (!_supportsColorContext) throw new InvalidOperationException(SR.Image_EncoderNoColorContext);

            _readOnlycolorContexts = value;
        }
    }

    public virtual BitmapSource Thumbnail
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return _thumbnail;
        }
        set
        {
            VerifyAccess();
            EnsureBuiltIn();

            ArgumentNullException.ThrowIfNull(value);

            if (!_supportsGlobalThumbnail) throw new InvalidOperationException(SR.Image_EncoderNoGlobalThumbnail);

            _thumbnail = value;
        }
    }

    public virtual BitmapMetadata Metadata
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            EnsureMetadata(true);

            return _metadata;
        }
        set
        {
            VerifyAccess();
            EnsureBuiltIn();

            ArgumentNullException.ThrowIfNull(value);

            if (value.GuidFormat != ContainerFormat)
                throw new InvalidOperationException(SR.Image_MetadataNotCompatible);

            if (!_supportsGlobalMetadata) throw new InvalidOperationException(SR.Image_EncoderNoGlobalMetadata);

            _metadata = value;
        }
    }

    public virtual BitmapSource Preview
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return _preview;
        }
        set
        {
            VerifyAccess();
            EnsureBuiltIn();

            ArgumentNullException.ThrowIfNull(value);

            if (!_supportsPreview) throw new InvalidOperationException(SR.Image_EncoderNoPreview);

            _preview = value;
        }
    }

    public virtual BitmapCodecInfo CodecInfo
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            EnsureUnmanagedEncoder();

            // There should always be a codec info.
            if (_codecInfo == null)
            {
                SafeMILHandle /* IWICBitmapEncoderInfo */
                    codecInfoHandle = new();

                HRESULT.Check(UnsafeNativeMethods.WICBitmapEncoder.GetEncoderInfo(
                    _encoderHandle,
                    out codecInfoHandle
                ));

                _codecInfo = new BitmapCodecInfoInternal(codecInfoHandle);
            }

            return _codecInfo;
        }
    }

    public virtual BitmapPalette Palette
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return _palette;
        }
        set
        {
            VerifyAccess();
            EnsureBuiltIn();

            ArgumentNullException.ThrowIfNull(value);

            _palette = value;
        }
    }

    public virtual IList<BitmapFrame> Frames
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            _frames ??= new List<BitmapFrame>(0);

            return _frames;
        }
        set
        {
            VerifyAccess();
            EnsureBuiltIn();

            ArgumentNullException.ThrowIfNull(value);

            _frames = value;
        }
    }


    internal virtual Guid ContainerFormat => Guid.Empty;

    internal virtual bool IsMetadataFixedSize => false;

    public static BitmapEncoder Create(Guid containerFormat)
    {
        if (containerFormat == Guid.Empty)
            throw new ArgumentException(
                SR.Format(SR.Image_GuidEmpty, "containerFormat"),
                nameof(containerFormat)
            );

        if (containerFormat == MILGuidData.GUID_ContainerFormatBmp) return new BmpBitmapEncoder();

        if (containerFormat == MILGuidData.GUID_ContainerFormatGif) return new GifBitmapEncoder();

        if (containerFormat == MILGuidData.GUID_ContainerFormatJpeg) return new JpegBitmapEncoder();

        if (containerFormat == MILGuidData.GUID_ContainerFormatPng) return new PngBitmapEncoder();

        if (containerFormat == MILGuidData.GUID_ContainerFormatTiff) return new TiffBitmapEncoder();

        if (containerFormat == MILGuidData.GUID_ContainerFormatWmp) return new WmpBitmapEncoder();

        return new UnknownBitmapEncoder(containerFormat);
    }


    public virtual void Save(Stream stream)
    {
        VerifyAccess();
        EnsureBuiltIn();
        EnsureUnmanagedEncoder();

        // No-op to get rid of build error
        if (_encodeState == EncodeState.None)
        {
        }

        if (_hasSaved) throw new InvalidOperationException(SR.Image_OnlyOneSave);

        if (_frames == null) throw new NotSupportedException(SR.Format(SR.Image_NoFrames, null));

        var count = _frames.Count;
        if (count <= 0) throw new NotSupportedException(SR.Format(SR.Image_NoFrames, null));

        var comStream = IntPtr.Zero;
        var encoderHandle = _encoderHandle;

        try
        {
            comStream = StreamAsIStream.IStreamFrom(stream);

            // does this addref the stream?
            HRESULT.Check(UnsafeNativeMethods.WICBitmapEncoder.Initialize(
                encoderHandle,
                comStream,
                WICBitmapEncodeCacheOption.WICBitmapEncodeNoCache
            ));

            // Helpful for debugging stress and remote dumps
            _encodeState = EncodeState.EncoderInitialized;

            // Save global thumbnail if any.
            if (_thumbnail != null)
            {
                Debug.Assert(_supportsGlobalThumbnail);
                SafeMILHandle thumbnailBitmapSource = _thumbnail.WicSourceHandle;

                lock (_thumbnail.SyncObject)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICBitmapEncoder.SetThumbnail(
                        encoderHandle,
                        thumbnailBitmapSource
                    ));

                    // Helpful for debugging stress and remote dumps
                    _encodeState = EncodeState.EncoderThumbnailSet;
                }
            }

            // Save global palette if any.
            if (_palette != null && _palette.Colors.Count > 0)
            {
                var paletteHandle = _palette.InternalPalette;

                HRESULT.Check(UnsafeNativeMethods.WICBitmapEncoder.SetPalette(
                    encoderHandle,
                    paletteHandle
                ));

                // Helpful for debugging stress and remote dumps
                _encodeState = EncodeState.EncoderPaletteSet;
            }

            // Save global metadata if any.
            if (_metadata != null && _metadata.GuidFormat == ContainerFormat)
            {
                Debug.Assert(_supportsGlobalMetadata);

                EnsureMetadata(false);

                if (_metadata.InternalMetadataHandle != _metadataHandle)
                {
                    PROPVARIANT propVar = new();

                    try
                    {
                        propVar.Init(_metadata);

                        lock (_metadata.SyncObject)
                        {
                            HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryWriter.SetMetadataByName(
                                _metadataHandle,
                                "/",
                                ref propVar
                            ));
                        }
                    }
                    finally
                    {
                        propVar.Clear();
                    }
                }
            }

            for (var i = 0; i < count; i++)
            {
                SafeMILHandle frameEncodeHandle = new();
                SafeMILHandle encoderOptions = new();
                HRESULT.Check(UnsafeNativeMethods.WICBitmapEncoder.CreateNewFrame(
                    encoderHandle,
                    out frameEncodeHandle,
                    out encoderOptions
                ));

                // Helpful for debugging stress and remote dumps
                _encodeState = EncodeState.EncoderCreatedNewFrame;
                _frameHandles.Add(frameEncodeHandle);

                SaveFrame(frameEncodeHandle, encoderOptions, _frames[i]);

                // If multiple frames are not supported, break out
                if (!_supportsMultipleFrames) break;
            }

            // Now let the encoder know we are done encoding the file.
            HRESULT.Check(UnsafeNativeMethods.WICBitmapEncoder.Commit(encoderHandle));

            // Helpful for debugging stress and remote dumps
            _encodeState = EncodeState.EncoderCommitted;
        }
        finally
        {
            UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref comStream);
        }

        _hasSaved = true;
    }

    internal virtual void SetupFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions)
    {
        throw new NotImplementedException();
    }


    private void EnsureBuiltIn()
    {
        if (!_isBuiltIn) throw new NotImplementedException();
    }

    private void EnsureMetadata(bool createBitmapMetadata)
    {
        if (!_supportsGlobalMetadata) return;

        if (_metadataHandle == null)
        {
            SafeMILHandle /* IWICMetadataQueryWriter */
                metadataHandle = new();

            var hr = UnsafeNativeMethods.WICBitmapEncoder.GetMetadataQueryWriter(
                _encoderHandle,
                out metadataHandle
            );

            if (hr == (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION)
            {
                _supportsGlobalMetadata = false;
                return;
            }

            HRESULT.Check(hr);

            _metadataHandle = metadataHandle;
        }

        if (createBitmapMetadata &&
            _metadata == null &&
            _metadataHandle != null)
            _metadata = new BitmapMetadata(_metadataHandle, false, IsMetadataFixedSize, _metadataHandle);
    }

    private void EnsureUnmanagedEncoder()
    {
        if (_encoderHandle == null)
        {
            using FactoryMaker myFactory = new();

            Guid vendorMicrosoft = new(MILGuidData.GUID_VendorMicrosoft);
            var containerFormat = ContainerFormat;

            HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateEncoder(
                myFactory.ImagingFactoryPtr,
                ref containerFormat,
                ref vendorMicrosoft,
                out var encoderHandle
            ));

            _encoderHandle = encoderHandle;
        }
    }

    private void SaveFrame(SafeMILHandle frameEncodeHandle, SafeMILHandle encoderOptions, BitmapFrame frame)
    {
        SetupFrame(frameEncodeHandle, encoderOptions);

        // Helpful for debugging stress and remote dumps
        _encodeState = EncodeState.FrameEncodeInitialized;

        // Set the size
        HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.SetSize(
            frameEncodeHandle,
            frame.PixelWidth,
            frame.PixelHeight
        ));

        // Helpful for debugging stress and remote dumps
        _encodeState = EncodeState.FrameEncodeSizeSet;

        // Set the resolution
        var dpiX = frame.DpiX;
        var dpiY = frame.DpiY;

        if (dpiX <= 0) dpiX = 96;
        if (dpiY <= 0) dpiY = 96;

        HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.SetResolution(
            frameEncodeHandle,
            dpiX,
            dpiY
        ));

        // Helpful for debugging stress and remote dumps
        _encodeState = EncodeState.FrameEncodeResolutionSet;

        if (_supportsFrameThumbnails)
        {
            // Set the thumbnail.
            var thumbnail = frame.Thumbnail;

            if (thumbnail != null)
            {
                SafeMILHandle thumbnailHandle = thumbnail.WicSourceHandle;

                lock (thumbnail.SyncObject)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.SetThumbnail(
                        frameEncodeHandle,
                        thumbnailHandle
                    ));

                    // Helpful for debugging stress and remote dumps
                    _encodeState = EncodeState.FrameEncodeThumbnailSet;
                }
            }
        }

        // if the source has been color corrected, we want to use a corresponding color profile
        if (frame._isColorCorrected)
        {
            ColorContext colorContext = new(frame.Format);
            IntPtr[] colorContextPtrs = [colorContext.ColorContextHandle.DangerousGetHandle()];

            var hr = UnsafeNativeMethods.WICBitmapFrameEncode.SetColorContexts(
                frameEncodeHandle,
                1,
                colorContextPtrs
            );

            // It's possible that some encoders may not support color contexts so don't check hr
            if (hr == HRESULT.S_OK)
                // Helpful for debugging stress and remote dumps
                _encodeState = EncodeState.FrameEncodeColorContextsSet;
        }
        // if the caller has explicitly provided color contexts, add them to the encoder
        else
        {
            IList<ColorContext> colorContexts = frame.ColorContexts;
            if (colorContexts != null && colorContexts.Count > 0)
            {
                var count = colorContexts.Count;

                // Marshal can't convert SafeMILHandle[] so we must
                {
                    var colorContextPtrs = new IntPtr[count];
                    for (var i = 0; i < count; ++i)
                        colorContextPtrs[i] = colorContexts[i].ColorContextHandle.DangerousGetHandle();

                    var hr = UnsafeNativeMethods.WICBitmapFrameEncode.SetColorContexts(
                        frameEncodeHandle,
                        (uint)count,
                        colorContextPtrs
                    );

                    // It's possible that some encoders may not support color contexts so don't check hr
                    if (hr == HRESULT.S_OK)
                        // Helpful for debugging stress and remote dumps
                        _encodeState = EncodeState.FrameEncodeColorContextsSet;
                }
            }
        }

        // Set the pixel format and palette

        lock (frame.SyncObject)
        {
            SafeMILHandle outSourceHandle = new();
            SafeMILHandle bitmapSourceHandle = frame.WicSourceHandle;
            SafeMILHandle paletteHandle = new();

            // Set the pixel format and palette of the bitmap.
            // This could (but hopefully won't) introduce a format converter.
            HRESULT.Check(UnsafeNativeMethods.WICCodec.WICSetEncoderFormat(
                bitmapSourceHandle,
                paletteHandle,
                frameEncodeHandle,
                out outSourceHandle
            ));

            // Helpful for debugging stress and remote dumps
            _encodeState = EncodeState.FrameEncodeFormatSet;
            _writeSourceHandles.Add(outSourceHandle);

            // Set the metadata
            if (_supportsFrameMetadata)
                // If the frame has metadata associated with a different container format, then we ignore it.
                if (frame.Metadata is BitmapMetadata metadata && metadata.GuidFormat == ContainerFormat)
                {
                    SafeMILHandle /* IWICMetadataQueryWriter */
                        metadataHandle = new();

                    HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.GetMetadataQueryWriter(
                        frameEncodeHandle,
                        out metadataHandle
                    ));

                    PROPVARIANT propVar = new();

                    try
                    {
                        propVar.Init(metadata);

                        lock (metadata.SyncObject)
                        {
                            HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryWriter.SetMetadataByName(
                                metadataHandle,
                                "/",
                                ref propVar
                            ));

                            // Helpful for debugging stress and remote dumps
                            _encodeState = EncodeState.FrameEncodeMetadataSet;
                        }
                    }
                    finally
                    {
                        propVar.Clear();
                    }
                }

            Int32Rect r = new();
            HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.WriteSource(
                frameEncodeHandle,
                outSourceHandle,
                ref r
            ));

            // Helpful for debugging stress and remote dumps
            _encodeState = EncodeState.FrameEncodeSourceWritten;

            HRESULT.Check(UnsafeNativeMethods.WICBitmapFrameEncode.Commit(
                frameEncodeHandle
            ));

            // Helpful for debugging stress and remote dumps
            _encodeState = EncodeState.FrameEncodeCommitted;
        }
    }


    internal abstract void SealObject();

    private enum EncodeState
    {
        None = 0,
        EncoderInitialized = 1,
        EncoderThumbnailSet = 2,
        EncoderPaletteSet = 3,
        EncoderCreatedNewFrame = 4,
        FrameEncodeInitialized = 5,
        FrameEncodeSizeSet = 6,
        FrameEncodeResolutionSet = 7,
        FrameEncodeThumbnailSet = 8,
        FrameEncodeMetadataSet = 9,
        FrameEncodeFormatSet = 10,
        FrameEncodeSourceWritten = 11,
        FrameEncodeCommitted = 12,
        EncoderCommitted = 13,
        FrameEncodeColorContextsSet = 14
    }
}