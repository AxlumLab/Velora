// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.IO;
using System.Net.Cache;
using System.Windows.Markup;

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
    }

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