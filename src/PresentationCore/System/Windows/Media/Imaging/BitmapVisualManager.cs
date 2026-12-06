// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Threading;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

internal class BitmapVisualManager : DispatcherObject
{
    private readonly RenderTargetBitmap _bitmapTarget;

    private BitmapVisualManager()
    {
    }

    public BitmapVisualManager(RenderTargetBitmap bitmapTarget)
    {
        ArgumentNullException.ThrowIfNull(bitmapTarget);

        if (bitmapTarget.IsFrozen) throw new ArgumentException(SR.Format(SR.Image_CantBeFrozen, null));

        _bitmapTarget = bitmapTarget;
    }


    public void Render(Visual visual)
    {
        Render(visual, Matrix.Identity, Rect.Empty);
    }

    internal void Render(Visual visual, Matrix worldTransform, Rect windowClip)
    {
        ArgumentNullException.ThrowIfNull(visual);

        // If the bitmapTarget we're writing to is frozen then we can't proceed.  Note that
        // it's possible for the BitmapVisualManager to be constructed with a mutable BitmapImage
        // and for the app to later freeze it.  Such an application is misbehaving if
        // they subsequently try to render to the BitmapImage.
        if (_bitmapTarget.IsFrozen) throw new ArgumentException(SR.Image_CantBeFrozen);

        var sizeX = _bitmapTarget.PixelWidth;
        var sizeY = _bitmapTarget.PixelHeight;
        var dpiX = _bitmapTarget.DpiX;
        var dpiY = _bitmapTarget.DpiY;

        Debug.Assert(sizeX > 0 && sizeY > 0);
        Debug.Assert(dpiX > 0 && dpiY > 0);

        // validate the data
        if (sizeX <= 0 || sizeY <= 0) return; // nothing to draw

        if (dpiX <= 0 || dpiY <= 0)
        {
            dpiX = 96;
            dpiY = 96;
        }

        var renderTargetBitmap = _bitmapTarget.MILRenderTarget;
        Debug.Assert(renderTargetBitmap != null, "Render Target is null");

        var pIRenderTargetBitmap = IntPtr.Zero;

        try
        {
            //
            // Allocate a fresh synchronous channel.
            //

            var mctx = MediaContext.CurrentMediaContext;
            var channel = mctx.AllocateSyncChannel();


            //
            // Acquire the target bitmap.
            //

            var iidRTB = MILGuidData.IID_IMILRenderTargetBitmap;

            HRESULT.Check(UnsafeNativeMethods.MILUnknown.QueryInterface(
                renderTargetBitmap,
                ref iidRTB,
                out pIRenderTargetBitmap));


            //
            // Render the visual on the synchronous channel.
            //

            Renderer.Render(
                pIRenderTargetBitmap,
                channel,
                visual,
                sizeX,
                sizeY,
                dpiX,
                dpiY,
                worldTransform,
                windowClip);

            //
            // Release the synchronous channel. This way we can
            // re-use that channel later.
            //

            mctx.ReleaseSyncChannel(channel);
        }
        finally
        {
            UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref pIRenderTargetBitmap);
        }

        _bitmapTarget.RenderTargetContentsChanged();
    }
}