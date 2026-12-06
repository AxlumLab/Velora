// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media.Imaging;

public class BitmapMetadataBlob
{
    private readonly byte[] _blob;

    public BitmapMetadataBlob(byte[] blob)
    {
        _blob = blob;
    }

    public byte[] GetBlobValue()
    {
        return (byte[])_blob.Clone();
    }

    internal byte[] InternalGetBlobValue()
    {
        return _blob;
    }
}