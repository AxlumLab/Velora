// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Media.Imaging;

internal class BitmapCodecInfoInternal : BitmapCodecInfo
{
    private BitmapCodecInfoInternal()
    {
    }

    internal BitmapCodecInfoInternal(SafeMILHandle codecInfoHandle) :
        base(codecInfoHandle)
    {
    }
}