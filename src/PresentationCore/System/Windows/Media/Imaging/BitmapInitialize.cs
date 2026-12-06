// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Media.Imaging;

internal class BitmapInitialize : ISupportInitialize
{
    public bool IsInInit { get; private set; }

    public bool IsInitAtLeastOnce { get; private set; }

    public void BeginInit()
    {
        if (IsInitAtLeastOnce)
            throw new InvalidOperationException(SR.Format(SR.Image_OnlyOneInit, null));

        if (IsInInit)
            throw new InvalidOperationException(SR.Format(SR.Image_InInitialize, null));

        IsInInit = true;
    }

    public void EndInit()
    {
        if (!IsInInit)
            throw new InvalidOperationException(SR.Format(SR.Image_EndInitWithoutBeginInit, null));

        IsInInit = false;
        IsInitAtLeastOnce = true;
    }

    public void SetPrologue()
    {
        if (!IsInInit) throw new InvalidOperationException(SR.Format(SR.Image_SetPropertyOutsideBeginEndInit, null));
    }

    public void EnsureInitializedComplete()
    {
        if (IsInInit)
            throw new InvalidOperationException(SR.Format(SR.Image_InitializationIncomplete, null));

        if (!IsInitAtLeastOnce)
            throw new InvalidOperationException(SR.Format(SR.Image_NotInitialized, null));
    }

    public void Reset()
    {
        IsInInit = false;
        IsInitAtLeastOnce = false;
    }
}