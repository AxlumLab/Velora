// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.IO;
using Microsoft.Win32.SafeHandles;
using MS.Internal;

namespace System.Windows.Media.Imaging;

public sealed class WmpBitmapDecoder : BitmapDecoder
{
    private WmpBitmapDecoder()
    {
    }

    public WmpBitmapDecoder(
        Uri bitmapUri,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption
    ) : base(bitmapUri, createOptions, cacheOption, MILGuidData.GUID_ContainerFormatWmp)
    {
    }

    public WmpBitmapDecoder(
        Stream bitmapStream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption
    ) : base(bitmapStream, createOptions, cacheOption, MILGuidData.GUID_ContainerFormatWmp)
    {
    }

    internal WmpBitmapDecoder(
        SafeMILHandle decoderHandle,
        BitmapDecoder decoder,
        Uri baseUri,
        Uri uri,
        Stream stream,
        BitmapCreateOptions createOptions,
        BitmapCacheOption cacheOption,
        bool insertInDecoderCache,
        bool originalWritable,
        Stream uriStream,
        UnmanagedMemoryStream unmanagedMemoryStream,
        SafeFileHandle safeFilehandle
    ) : base(decoderHandle, decoder, baseUri, uri, stream, createOptions, cacheOption, insertInDecoderCache,
        originalWritable, uriStream, unmanagedMemoryStream, safeFilehandle)
    {
    }


    internal override void SealObject()
    {
        throw new NotImplementedException();
    }
}