// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description:
//      A sub-class of SafeMILHandle that can estimate size for bitmap
//      source objects.

using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media.Imaging;

internal class BitmapSourceSafeMILHandle : SafeMILHandle
{
    private static Guid _uuidBitmap = MILGuidData.IID_IWICBitmapSource;

    static BitmapSourceSafeMILHandle()
    {
    }

    internal BitmapSourceSafeMILHandle()
    {
    }

    internal BitmapSourceSafeMILHandle(IntPtr handle)
    {
        SetHandle(handle);
    }

    internal BitmapSourceSafeMILHandle(IntPtr handle, SafeMILHandle copyMemoryPressureFrom)
        : this(handle)
    {
        CopyMemoryPressure(copyMemoryPressureFrom);
    }

    internal void CalculateSize()
    {
        UpdateEstimatedSize(ComputeEstimatedSize(handle));
    }

    private static long ComputeEstimatedSize(IntPtr bitmapObject)
    {
        long estimatedSize = 0;

        if (bitmapObject != IntPtr.Zero)
        {
            //
            // QueryInterface for the bitmap source to ensure we are
            // calling through the right vtable on the pinvoke.
            //

            var hr = UnsafeNativeMethods.MILUnknown.QueryInterface(
                bitmapObject,
                ref _uuidBitmap,
                out var wicBitmap
            );

            if (hr == HRESULT.S_OK)
            {
                Debug.Assert(wicBitmap != IntPtr.Zero);

                //
                // The safe handle will release the ref added by the above QI
                //
                // There's no need to copy memory pressure. Partly because this SafeMILHandle
                // is temporary and will be collected after this method returns, partly
                // because there might no memory pressure calculated yet.
                //
                SafeMILHandle bitmapSourceSafeHandle = new(wicBitmap);


                hr = UnsafeNativeMethods.WICBitmapSource.GetSize(
                    bitmapSourceSafeHandle,
                    out var pixelWidth,
                    out var pixelHeight);

                if (hr == HRESULT.S_OK)
                {
                    hr = UnsafeNativeMethods.WICBitmapSource.GetPixelFormat(bitmapSourceSafeHandle, out var guidFormat);
                    if (hr == HRESULT.S_OK)
                    {
                        //
                        // Go to long space to avoid overflow and check for overflow
                        //
                        PixelFormat pixelFormat = new(guidFormat);

                        var scanlineSize = pixelWidth * pixelFormat.InternalBitsPerPixel / 8;

                        //
                        // Check that scanlineSize is small enough that we can multiply by pixelHeight
                        // without an overflow.  Since pixelHeight is a 32-bit value and we multiply by pixelHeight,
                        // then we can only have a 32-bit scanlineSize.  Since we need a sign bit as well,
                        // we need to check that scanlineSize can fit in 30 bits.
                        //

                        if (scanlineSize < 0x40000000) estimatedSize = pixelHeight * scanlineSize;
                    }
                }
            }
        }

        return estimatedSize;
    }

    protected override bool ReleaseHandle()
    {
        return base.ReleaseHandle();
    }
}