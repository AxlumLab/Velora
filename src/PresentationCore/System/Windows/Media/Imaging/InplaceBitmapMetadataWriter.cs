// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using MS.Win32.PresentationCore;

// SecurityHelper

namespace System.Windows.Media.Imaging;

public sealed class InPlaceBitmapMetadataWriter : BitmapMetadata
{
    private readonly SafeMILHandle _fmeHandle;

    private InPlaceBitmapMetadataWriter()
    {
    }

    internal InPlaceBitmapMetadataWriter(
        SafeMILHandle /* IWICFastMetadataEncoder */ fmeHandle,
        SafeMILHandle /* IWICMetadataQueryWriter */ metadataHandle,
        object syncObject
    ) : base(metadataHandle, false, false, syncObject)
    {
        _fmeHandle = fmeHandle;
    }

    internal static InPlaceBitmapMetadataWriter CreateFromFrameDecode(BitmapSourceSafeMILHandle frameHandle,
        object syncObject)
    {
        Invariant.Assert(frameHandle != null);

        SafeMILHandle /* IWICFastMetadataEncoder */
            fmeHandle = null;

        using (FactoryMaker factoryMaker = new())
        {
            lock (syncObject)
            {
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateFastMetadataEncoderFromFrameDecode(
                    factoryMaker.ImagingFactoryPtr,
                    frameHandle,
                    out fmeHandle));
            }
        }

        HRESULT.Check(UnsafeNativeMethods.WICFastMetadataEncoder.GetMetadataQueryWriter(
            fmeHandle,
            out var metadataHandle));

        return new InPlaceBitmapMetadataWriter(fmeHandle, metadataHandle, syncObject);
    }

    internal static InPlaceBitmapMetadataWriter CreateFromDecoder(SafeMILHandle decoderHandle, object syncObject)
    {
        Invariant.Assert(decoderHandle != null);

        SafeMILHandle /* IWICFastMetadataEncoder */
            fmeHandle = null;

        using (FactoryMaker factoryMaker = new())
        {
            lock (syncObject)
            {
                HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreateFastMetadataEncoderFromDecoder(
                    factoryMaker.ImagingFactoryPtr,
                    decoderHandle,
                    out fmeHandle));
            }
        }

        HRESULT.Check(UnsafeNativeMethods.WICFastMetadataEncoder.GetMetadataQueryWriter(
            fmeHandle,
            out var metadataHandle));

        return new InPlaceBitmapMetadataWriter(fmeHandle, metadataHandle, syncObject);
    }

    public bool TrySave()
    {
        int hr;

        Invariant.Assert(_fmeHandle != null);

        lock (SyncObject)
        {
            hr = UnsafeNativeMethods.WICFastMetadataEncoder.Commit(_fmeHandle);
        }

        return HRESULT.Succeeded(hr);
    }


    public new InPlaceBitmapMetadataWriter Clone()
    {
        return (InPlaceBitmapMetadataWriter)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        throw new InvalidOperationException(SR.Image_InplaceMetadataNoCopy);
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        throw new InvalidOperationException(SR.Image_InplaceMetadataNoCopy);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        throw new InvalidOperationException(SR.Image_InplaceMetadataNoCopy);
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        throw new InvalidOperationException(SR.Image_InplaceMetadataNoCopy);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        throw new InvalidOperationException(SR.Image_InplaceMetadataNoCopy);
    }
}