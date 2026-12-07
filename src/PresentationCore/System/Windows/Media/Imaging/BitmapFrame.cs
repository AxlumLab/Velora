// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.IO;
using System.Net.Cache;
using System.Windows.Markup;
#if WPF_XPLAT
using System.Windows.Navigation;
using MS.Internal;
using Wpf.Platform;
using Wpf.Platform.Imaging;
#endif

namespace System.Windows.Media.Imaging;

public abstract class BitmapFrame : BitmapSource, IUriContext
{
    internal BitmapMetadata _metadata;

    internal ReadOnlyCollection<ColorContext> _readOnlycolorContexts;


    internal BitmapSource _thumbnail = null;

    protected BitmapFrame()
    {
    }

    internal BitmapFrame(bool useVirtuals) : base(useVirtuals)
    {
    }


    public abstract BitmapSource Thumbnail { get; }

    public abstract BitmapDecoder Decoder { get; }

    public abstract ReadOnlyCollection<ColorContext> ColorContexts { get; }


    internal virtual BitmapMetadata InternalMetadata
    {
        get => null;
        set => throw new NotImplementedException();
    }


    public abstract Uri BaseUri { get; set; }

    internal static BitmapFrame CreateFromUriOrStream(
        Uri baseUri,
        Uri uri,
        Stream stream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        RequestCachePolicy uriCachePolicy
    )
    {
#if WPF_XPLAT
        return CreateVeloraFrame(baseUri, uri, stream);
#else
        // Create a decoder and return the first frame
        if (uri != null)
        {
            Debug.Assert(stream == null, "Both stream and uri are non-null");

            var decoder = BitmapDecoder.CreateFromUriOrStream(
                baseUri,
                uri,
                null,
                createOptions,
                cacheOption,
                uriCachePolicy,
                true
            );

            if (decoder.Frames.Count == 0) throw new ArgumentException(SR.Image_NoDecodeFrames, nameof(uri));

            return decoder.Frames[0];
        }
        else
        {
            Debug.Assert(stream != null, "Both stream and uri are null");

            var decoder = BitmapDecoder.Create(
                stream,
                createOptions,
                cacheOption
            );

            if (decoder.Frames.Count == 0) throw new ArgumentException(SR.Image_NoDecodeFrames, nameof(stream));

            return decoder.Frames[0];
        }
#endif
    }

#if WPF_XPLAT
    private static BitmapFrame CreateVeloraFrame(Uri baseUri, Uri uri, Stream stream)
    {
        byte[] encodedBytes = null;
        Uri resolvedUri = null;

        if (stream != null)
        {
            using MemoryStream ms = new();
            if (stream.CanSeek) stream.Position = 0;
            stream.CopyTo(ms);
            encodedBytes = ms.ToArray();
        }
        else if (uri != null)
        {
            resolvedUri = baseUri != null ? BaseUriHelper.GetResolvedUri(baseUri, uri) : uri;
            if (resolvedUri.IsAbsoluteUri && resolvedUri.IsFile)
            {
                if (File.Exists(resolvedUri.LocalPath))
                    encodedBytes = File.ReadAllBytes(resolvedUri.LocalPath);
            }
            else if (resolvedUri.IsAbsoluteUri)
            {
                try
                {
                    using Stream webStream = WpfWebRequestHelper.CreateRequestAndGetResponseStream(resolvedUri);
                    if (webStream != null)
                    {
                        using MemoryStream ms = new();
                        webStream.CopyTo(ms);
                        encodedBytes = ms.ToArray();
                    }
                }
                catch
                {
                }
            }
            else if (File.Exists(resolvedUri.OriginalString))
            {
                encodedBytes = File.ReadAllBytes(resolvedUri.OriginalString);
            }
        }

        int width = 16;
        int height = 16;
        ImageId imgId = default;

        if (encodedBytes != null && encodedBytes.Length > 0)
        {
            TryReadPngDimensions(encodedBytes, ref width, ref height);
            if (WpfPlatform.IsInitialized)
            {
                try
                {
                    imgId = WpfPlatform.Current.Imaging.DecodeFromMemory(encodedBytes, out var info);
                    if (info.PixelWidth > 0) width = info.PixelWidth;
                    if (info.PixelHeight > 0) height = info.PixelHeight;
                }
                catch (NotSupportedException)
                {
                }
            }
        }

        return new VeloraBitmapFrame(width, height, imgId, resolvedUri ?? baseUri);
    }

    private static void TryReadPngDimensions(byte[] bytes, ref int width, ref int height)
    {
        if (bytes.Length >= 24 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            if (w > 0 && h > 0)
            {
                width = w;
                height = h;
            }
        }
    }

    private sealed class VeloraBitmapFrame : BitmapFrame
    {
        private Uri _baseUri;

        public VeloraBitmapFrame() : base(true)
        {
            _dpiX = 96.0;
            _dpiY = 96.0;
            _format = PixelFormats.Bgra32;
            CreationCompleted = true;
        }

        public VeloraBitmapFrame(int pixelWidth, int pixelHeight, ImageId imageId, Uri baseUri) : this()
        {
            _pixelWidth = Math.Max(1, pixelWidth);
            _pixelHeight = Math.Max(1, pixelHeight);
            VeloraImageId = imageId;
            _baseUri = baseUri;
        }

        public override BitmapSource Thumbnail => null;
        public override BitmapDecoder Decoder => null;
        public override ReadOnlyCollection<ColorContext> ColorContexts => null;
        public override Uri BaseUri { get => _baseUri; set => _baseUri = value; }
        public override InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter() => null;

        protected override Freezable CreateInstanceCore() => new VeloraBitmapFrame();

        private void CopyFrom(VeloraBitmapFrame source)
        {
            _pixelWidth = source._pixelWidth;
            _pixelHeight = source._pixelHeight;
            _dpiX = source._dpiX;
            _dpiY = source._dpiY;
            _format = source._format;
            VeloraImageId = source.VeloraImageId;
            _baseUri = source._baseUri;
            CreationCompleted = true;
        }

        protected override void CloneCore(Freezable sourceFreezable)
        {
            base.CloneCore(sourceFreezable);
            CopyFrom((VeloraBitmapFrame)sourceFreezable);
        }

        protected override void CloneCurrentValueCore(Freezable sourceFreezable)
        {
            base.CloneCurrentValueCore(sourceFreezable);
            CopyFrom((VeloraBitmapFrame)sourceFreezable);
        }

        protected override void GetAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetAsFrozenCore(sourceFreezable);
            CopyFrom((VeloraBitmapFrame)sourceFreezable);
        }

        protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetCurrentValueAsFrozenCore(sourceFreezable);
            CopyFrom((VeloraBitmapFrame)sourceFreezable);
        }
    }
#endif

    public static BitmapFrame Create(
        Uri bitmapUri
    )
    {
        return Create(bitmapUri, null);
    }

    public static BitmapFrame Create(
        Uri bitmapUri,
        RequestCachePolicy uriCachePolicy
    )
    {
        ArgumentNullException.ThrowIfNull(bitmapUri);

        return CreateFromUriOrStream(
            null,
            bitmapUri,
            null,
            BitmapCreateOptions.None,
            BitmapCacheOption.Default,
            uriCachePolicy
        );
    }

    public static BitmapFrame Create(
        Uri bitmapUri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption
    )
    {
        return Create(bitmapUri, createOptions, cacheOption, null);
    }

    public static BitmapFrame Create(
        Uri bitmapUri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        RequestCachePolicy uriCachePolicy
    )
    {
        ArgumentNullException.ThrowIfNull(bitmapUri);

        return CreateFromUriOrStream(
            null,
            bitmapUri,
            null,
            createOptions,
            cacheOption,
            uriCachePolicy
        );
    }

    public static BitmapFrame Create(
        Stream bitmapStream
    )
    {
        ArgumentNullException.ThrowIfNull(bitmapStream);

        return CreateFromUriOrStream(
            null,
            null,
            bitmapStream,
            BitmapCreateOptions.None,
            BitmapCacheOption.Default,
            null
        );
    }

    public static BitmapFrame Create(
        Stream bitmapStream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption
    )
    {
        ArgumentNullException.ThrowIfNull(bitmapStream);

        return CreateFromUriOrStream(
            null,
            null,
            bitmapStream,
            createOptions,
            cacheOption,
            null
        );
    }

    public static BitmapFrame Create(
        BitmapSource source
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        BitmapMetadata metadata = null;

        try
        {
            metadata = source.Metadata as BitmapMetadata;
        }
        catch (NotSupportedException)
        {
            //do not throw not support exception
            //just pass null
        }

        if (metadata != null) metadata = metadata.Clone();

        return new BitmapFrameEncode(source, null, metadata, null);
    }

    public static BitmapFrame Create(
        BitmapSource source,
        BitmapSource thumbnail
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        BitmapMetadata metadata = null;

        try
        {
            metadata = source.Metadata as BitmapMetadata;
        }
        catch (NotSupportedException)
        {
            //do not throw not support exception
            //just pass null
        }


        if (metadata != null) metadata = metadata.Clone();

        return Create(source, thumbnail, metadata, null);
    }


    public static BitmapFrame Create(
        BitmapSource source,
        BitmapSource thumbnail,
        BitmapMetadata metadata,
        ReadOnlyCollection<ColorContext> colorContexts
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        return new BitmapFrameEncode(source, thumbnail, metadata, colorContexts);
    }


    public abstract InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter();
}