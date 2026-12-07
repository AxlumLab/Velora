// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media.Composition;
using MS.Internal;
using MS.Win32;
using Wpf.Platform;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media.Imaging;

public sealed class WriteableBitmap : BitmapSource
{
    internal WriteableBitmap()
    {
    }

    public WriteableBitmap(
        BitmapSource source
    )
        : base(true) // Use base class virtuals
    {
        InitFromBitmapSource(source);
    }

    public WriteableBitmap(
        int pixelWidth,
        int pixelHeight,
        double dpiX,
        double dpiY,
        PixelFormat pixelFormat,
        BitmapPalette palette
    )
        : base(true) // Use base class virtuals
    {
        BeginInit();

        //
        // Sanitize inputs
        //

        if (pixelFormat.Palettized && palette == null)
            throw new InvalidOperationException(SR.Image_IndexedPixelFormatRequiresPalette);

        if (pixelFormat.Format == PixelFormatEnum.Extended)
            // We don't support third-party pixel formats yet.
            throw new ArgumentException(SR.Effect_PixelFormat, nameof(pixelFormat));

        if (pixelWidth < 0)
            // Backwards Compat
            HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_VALUEOVERFLOW);

        if (pixelWidth == 0)
            // Backwards Compat
            HRESULT.Check(NativeMethods.E_INVALIDARG);

        if (pixelHeight < 0)
            // Backwards Compat
            HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_VALUEOVERFLOW);

        if (pixelHeight == 0)
            // Backwards Compat
            HRESULT.Check(NativeMethods.E_INVALIDARG);

        //
        // Create and initialize a new unmanaged double buffered bitmap.
        //
#if WPF_XPLAT
        _pixelWidth = pixelWidth;
        _pixelHeight = pixelHeight;
        _dpiX = dpiX > 0 ? dpiX : 96.0;
        _dpiY = dpiY > 0 ? dpiY : 96.0;
        _format = pixelFormat;
        var bytesPerPixel = Math.Max(1, (pixelFormat.InternalBitsPerPixel + 7) / 8);
        _backBufferStride = checked(pixelWidth * bytesPerPixel);
        _xplatPixels = new byte[checked(_backBufferStride * pixelHeight)];
        _xplatHasPixels = true;
        _backBufferSize = (uint)_xplatPixels.Length;
        CreationCompleted = true;
        DelayCreation = false;
        Lock();
        Unlock();
        EndInit();
    }
#else
        Guid formatGuid = pixelFormat.Guid;

        // This SafeMILHandle gets ignored if the pixel format is not palettized.
        SafeMILHandle internalPalette = new SafeMILHandle();
        if (pixelFormat.Palettized)
        {
            internalPalette = palette.InternalPalette;
        }

        HRESULT.Check(MILSwDoubleBufferedBitmap.Create(
            (uint) pixelWidth, // safe cast
            (uint) pixelHeight, // safe cast
            dpiX,
            dpiY,
            ref formatGuid,
            internalPalette,
            out _pDoubleBufferedBitmap
            ));

        _pDoubleBufferedBitmap.UpdateEstimatedSize(
            GetEstimatedSize(pixelWidth, pixelHeight, pixelFormat));

        // Momentarily lock to populate the BackBuffer/BackBufferStride properties.
        Lock();
        Unlock();

        EndInit();
    }
#endif


    public void AddDirtyRect(Int32Rect dirtyRect)
    {
        WritePreamble();

        if (_lockCount == 0) throw new InvalidOperationException(SR.Image_MustBeLocked);

        //
        // Sanitize the dirty rect.
        //
        dirtyRect.ValidateForDirtyRect(nameof(dirtyRect), _pixelWidth, _pixelHeight);
        if (dirtyRect.HasArea)
        {
            MILSwDoubleBufferedBitmap.AddDirtyRect(
                _pDoubleBufferedBitmap,
                ref dirtyRect);

            _hasDirtyRects = true;
        }

        // Note: we do not call WritePostscript because we do not want to
        // raise change notifications until the writeable bitmap is unlocked.
    }

    public new WriteableBitmap Clone()
    {
        return (WriteableBitmap)base.Clone();
    }

    public new WriteableBitmap CloneCurrentValue()
    {
        return (WriteableBitmap)base.CloneCurrentValue();
    }

    public void Lock()
    {
        var locked = TryLock(Duration.Forever);
        Debug.Assert(locked);
    }

    public bool TryLock(Duration timeout)
    {
        WritePreamble();

        TimeSpan timeoutSpan;
        if (timeout == Duration.Automatic) throw new ArgumentOutOfRangeException(nameof(timeout));

        if (timeout == Duration.Forever)
            timeoutSpan = TimeSpan.FromMilliseconds(-1);
        else
            timeoutSpan = timeout.TimeSpan;

        if (_lockCount == uint.MaxValue) throw new InvalidOperationException(SR.Image_LockCountLimit);

        if (_lockCount == 0)
        {
#if WPF_XPLAT
            if (_xplatHasPixels && _xplatPixels != null)
            {
                _xplatPinHandle = GCHandle.Alloc(_xplatPixels, GCHandleType.Pinned);
                BackBuffer = _xplatPinHandle.AddrOfPinnedObject();
                _lockCount++;
                return true;
            }
#endif
            // Try to acquire the back buffer by the supplied timeout, if the acquire call times out, return false.
            if (!AcquireBackBuffer(timeoutSpan, true)) return false;

            Int32Rect rect = new(0, 0, _pixelWidth, _pixelHeight);

            HRESULT.Check(UnsafeNativeMethods.WICBitmap.Lock(
                WicSourceHandle,
                ref rect,
                LockFlags.MIL_LOCK_WRITE,
                out _pBackBufferLock
            ));

            // If this is the first lock operation, cache the BackBuffer and
            // BackBufferStride.  These two values will never change, so we
            // don't fetch them on every lock.
            if (_backBuffer == IntPtr.Zero)
            {
                var tempBackBufferPointer = IntPtr.Zero;
                uint lockBufferSize = 0;
                HRESULT.Check(UnsafeNativeMethods.WICBitmapLock.GetDataPointer(
                    _pBackBufferLock,
                    ref lockBufferSize,
                    ref tempBackBufferPointer
                ));
                BackBuffer = tempBackBufferPointer;

                uint lockBufferStride = 0;
                HRESULT.Check(UnsafeNativeMethods.WICBitmapLock.GetStride(
                    _pBackBufferLock,
                    ref lockBufferStride
                ));
                Invariant.Assert(lockBufferStride <= int.MaxValue);
                _backBufferStride = (int)lockBufferStride;
            }

            // If we were subscribed to the CommittingBatch event, unsubscribe
            // since we should not be part of the batch now that we are
            // locked.  When we unlock, we will subscribe to the
            // CommittingBatch again.
            UnsubscribeFromCommittingBatch();
        }

        _lockCount++;
        return true;
    }

    public void Unlock()
    {
        UnlockWithoutSubscribeToCommittingBatch();
        SubscribeToCommittingBatchAndWritePostscript();
    }

    private void UnlockWithoutSubscribeToCommittingBatch()
    {
        WritePreamble();

        if (_lockCount == 0) throw new InvalidOperationException(SR.Image_MustBeLocked);
        Invariant.Assert(_lockCount > 0, "Lock count should never be negative!");

        _lockCount--;
        if (_lockCount == 0)
        {
#if WPF_XPLAT
            if (_xplatHasPixels)
            {
                if (_xplatPinHandle.IsAllocated) _xplatPinHandle.Free();
                BackBuffer = IntPtr.Zero;
                VeloraUploadPixels();
                return;
            }
#endif
            // This makes the back buffer read-only.
            _pBackBufferLock.Dispose();
            _pBackBufferLock = null;
        }
    }

    private void SubscribeToCommittingBatchAndWritePostscript()
    {
        if (_lockCount == 0 && _hasDirtyRects)
        {
            SubscribeToCommittingBatch();

            //
            // Notify listeners that we have changed.
            //
            WritePostscript();
        }
    }

    public void WritePixels(
        Int32Rect sourceRect,
        IntPtr sourceBuffer,
        int sourceBufferSize,
        int sourceBufferStride,
        int destinationX,
        int destinationY
    )
    {
        WritePreamble();

        WritePixelsImpl(sourceRect,
            sourceBuffer,
            (uint)sourceBufferSize,
            sourceBufferStride,
            destinationX,
            destinationY,
            false);
    }

    public void WritePixels(
        Int32Rect sourceRect,
        Array sourceBuffer,
        int sourceBufferStride,
        int destinationX,
        int destinationY
    )
    {
        WritePreamble();

        ValidateArrayAndGetInfo(sourceBuffer,
            false,
            out _,
            out var sourceBufferSize,
            out var elementType);

        // We accept arrays of arbitrary value types - but not reference types.
        if (elementType == null || !elementType.IsValueType) throw new ArgumentException(SR.Image_InvalidArrayForPixel);

        // Get the address of the data in the array by pinning it.
        unsafe
        {
            fixed (byte* buffer = &MemoryMarshal.GetArrayDataReference(sourceBuffer))
            {
                WritePixelsImpl(sourceRect,
                    (nint)buffer,
                    sourceBufferSize,
                    sourceBufferStride,
                    destinationX,
                    destinationY,
                    false);
            }
        }
    }

    public void WritePixels(
        Int32Rect sourceRect,
        IntPtr buffer,
        int bufferSize,
        int stride
    )
    {
        WritePreamble();

        ArgumentOutOfRangeException.ThrowIfZero(bufferSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);

        if (sourceRect.IsEmpty || sourceRect.Width <= 0 || sourceRect.Height <= 0) return;

        // Backwards-Compat:
        //
        // The "sourceRect" is actually a "destinationRect", as in it
        // refers to the location where the contents are written.
        //
        // This method presumes that the pixels are copied from the
        // the specified offset (element count) in the source buffer, and
        // that no sub-byte pixel formats are used.
        var destinationX = sourceRect.X;
        var destinationY = sourceRect.Y;
        sourceRect.X = 0;
        sourceRect.Y = 0;

        WritePixelsImpl(sourceRect,
            buffer,
            (uint)bufferSize,
            stride,
            destinationX,
            destinationY,
            true);
    }

    public void WritePixels(
        Int32Rect sourceRect,
        Array pixels,
        int stride,
        int offset
    )
    {
        WritePreamble();

        if (sourceRect.IsEmpty || sourceRect.Width <= 0 || sourceRect.Height <= 0) return;

        ValidateArrayAndGetInfo(pixels,
            true,
            out var elementSize,
            out var sourceBufferSize,
            out var elementType);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);

        // We accept arrays of arbitrary value types - but not reference types.
        if (elementType == null || !elementType.IsValueType) throw new ArgumentException(SR.Image_InvalidArrayForPixel);

        checked
        {
            var offsetInBytes = (uint)offset * (uint)elementSize;
            if (offsetInBytes >= sourceBufferSize)
                // Backwards compat:
                //
                // The original code would throw an exception deeper in
                // the code when it indexed off the end of the array.  We
                // now check earlier (compat break) but throw the same
                // exception.
                throw new IndexOutOfRangeException();

            // Backwards-Compat:
            //
            // The "sourceRect" is actually a "destinationRect", as in it
            // refers to the location where the contents are written.
            //
            // This method presumes that the pixels are copied from the
            // the specified offset (element count) in the source buffer, and
            // that no sub-byte pixel formats are used.  We handle the offset
            // later.
            var destinationX = sourceRect.X;
            var destinationY = sourceRect.Y;
            sourceRect.X = 0;
            sourceRect.Y = 0;

            // Get the address of the data in the array by pinning it.
            unsafe
            {
                fixed (byte* buffer = &MemoryMarshal.GetArrayDataReference(pixels))
                {
                    nint adjustedBuffer;
                    checked
                    {
                        adjustedBuffer = new IntPtr((long)buffer + offsetInBytes);
                        sourceBufferSize -= offsetInBytes;
                    }

                    WritePixelsImpl(sourceRect,
                        adjustedBuffer,
                        sourceBufferSize,
                        stride,
                        destinationX,
                        destinationY,
                        true);
                }
            }
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new WriteableBitmap();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (WriteableBitmap)sourceFreezable;

        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = _lockCount == 0 && base.FreezeCore(isChecking);

        if (canFreeze && !isChecking)
        {
            Debug.Assert(_pBackBufferLock == null);

            //
            // By entering 'frozen' mode, we convert from being a 
            // DoubleBufferedBitmap to a regular BitmapSource.
            //

            // Protect the back buffer for writing
            HRESULT.Check(MILSwDoubleBufferedBitmap.ProtectBackBuffer(_pDoubleBufferedBitmap));

            // Get the back buffer to be used as our WicSourceHandle
            AcquireBackBuffer(TimeSpan.Zero, false);
            _needsUpdate = true;
            _hasDirtyRects = false;

            // Transfer the memory pressure over to WicSourceHandle.
            WicSourceHandle.CopyMemoryPressure(_pDoubleBufferedBitmap);

            // From here on out we're going to effectively be an ordinary
            // BitmapSource.
            _actLikeSimpleBitmap = true;

            // Pull this resource off all the channels and put it back on.
            var channelCount = _duceResource.GetChannelCount();
            for (var i = 0; i < channelCount; i++)
            {
                var resource = this as DUCE.IResource;
                var channel = _duceResource.GetChannel(i);

                //
                // It could have been added multiple times, so release until
                // it's no longer on a channel.
                //
                var refCount = _duceResource.GetRefCountOnChannel(channel);
                for (uint j = 0; j < refCount; j++) resource.ReleaseOnChannel(channel);

                // Put it back on the Channel, only this time it wont
                // be a SwDoubleBufferedBitmap.
                for (uint j = 0; j < refCount; j++) resource.AddRefOnChannel(channel);
            }

            Debug.Assert(!_isWaitingForCommit);

            // We no longer need the SwDoubleBufferedBitmap
            _pDoubleBufferedBitmap.Dispose();
            _pDoubleBufferedBitmap = null;

            // We will no longer need to wait for this event.
            _copyCompletedEvent.Close();
            _copyCompletedEvent = null;

            // Clear out unused variables
            _committingBatchHandler = null;
            _pBackBuffer = null;
        }

        return canFreeze;
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (WriteableBitmap)sourceFreezable;

        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (WriteableBitmap)sourceFreezable;

        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmap = (WriteableBitmap)sourceFreezable;

        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmap);
    }


    private long GetEstimatedSize(int pixelWidth, int pixelHeight, PixelFormat pixelFormat)
    {
        // Dimensions of the bitmap * bytes per pixel, then multiply by 2 because
        // WriteableBitmap uses 2 buffers.
        return pixelWidth * pixelHeight * pixelFormat.InternalBitsPerPixel / 8 * 2;
    }

    private void InitFromBitmapSource(
        BitmapSource source
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source.PixelWidth < 0)
            // Backwards Compat
            HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_VALUEOVERFLOW);

        if (source.PixelHeight < 0)
            // Backwards Compat
            HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_VALUEOVERFLOW);

        BeginInit();

        // We will change the _syncObject object in Lock()
        var syncObject = _syncObject = source.SyncObject;
        try
        {
            Monitor.Enter(syncObject);
            var formatGuid = source.Format.Guid;

            SafeMILHandle internalPalette = new();
            if (source.Format.Palettized) internalPalette = source.Palette.InternalPalette;

            HRESULT.Check(MILSwDoubleBufferedBitmap.Create(
                (uint)source.PixelWidth, // safe cast
                (uint)source.PixelHeight, // safe cast
                source.DpiX,
                source.DpiY,
                ref formatGuid,
                internalPalette,
                out _pDoubleBufferedBitmap
            ));

            _pDoubleBufferedBitmap.UpdateEstimatedSize(
                GetEstimatedSize(source.PixelWidth, source.PixelHeight, source.Format));

            Lock();

            try
            {
                Int32Rect rcFull = new(0, 0, _pixelWidth, _pixelHeight);
                var bufferSize = checked((uint)_backBufferStride * (uint)source.PixelHeight);
                source.CriticalCopyPixels(rcFull, _backBuffer, bufferSize, _backBufferStride);
                AddDirtyRect(rcFull);
            }
            finally
            {
                UnlockWithoutSubscribeToCommittingBatch();
                Monitor.Exit(syncObject);
            }

            SubscribeToCommittingBatchAndWritePostscript();
        }
        finally
        {
            if (Monitor.IsEntered(syncObject)) Monitor.Exit(syncObject);
        }

        EndInit();
    }

    private void WritePixelsImpl(
        Int32Rect sourceRect,
        IntPtr sourceBuffer,
        uint sourceBufferSize,
        int sourceBufferStride,
        int destinationX,
        int destinationY,
        bool backwardsCompat
    )
    {
        //
        // Sanitize the source rect and assure it will fit within the back buffer.
        //
        Debug.Assert(!(backwardsCompat &&
                       (sourceRect.X < 0 || sourceRect.Y < 0 || sourceRect.Width < 0 || sourceRect.Height < 0)));
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRect.X, nameof(sourceRect));
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRect.Y, nameof(sourceRect));
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRect.Width, nameof(sourceRect));
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRect.Height, nameof(sourceRect));

        if (!backwardsCompat)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceRect.Width, _pixelWidth, nameof(sourceRect));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceRect.Height, _pixelHeight, nameof(sourceRect));
            ArgumentOutOfRangeException.ThrowIfNegative(destinationX);
            ArgumentOutOfRangeException.ThrowIfNegative(destinationY);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(destinationX, _pixelWidth - sourceRect.Width);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(destinationY, _pixelHeight - sourceRect.Height);
        }
        else if (sourceRect.Width > _pixelWidth || sourceRect.Height > _pixelHeight ||
                 destinationX > _pixelWidth - sourceRect.Width || destinationY > _pixelHeight - sourceRect.Height)
        {
            HRESULT.Check(NativeMethods.E_INVALIDARG);
        }
        else if (destinationX < 0 || destinationY < 0)
        {
            HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_VALUEOVERFLOW);
        }

        //
        // Sanitize the other parameters.
        //
        if (sourceBuffer == IntPtr.Zero)
            // Backwards Compat:
            //
            // The original code would null-ref when it was passed a null
            // buffer (IntPtr.Zero).  We choose to throw a better
            // exception.
            throw new ArgumentNullException(backwardsCompat ? "buffer" : "sourceBuffer");

        Debug.Assert(!(backwardsCompat && sourceBufferStride < 1));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceBufferStride);

        if (sourceRect.Width == 0 || sourceRect.Height == 0)
        {
            Debug.Assert(!backwardsCompat);

            // Nothing to do.
            return;
        }

        checked
        {
            var finalRowWidthInBits = (uint)((sourceRect.X + sourceRect.Width) * _format.InternalBitsPerPixel);
            var finalRowWidthInBytes = (finalRowWidthInBits + 7) / 8;
            var requiredBufferSize = (uint)(sourceRect.Y + sourceRect.Height - 1) * (uint)sourceBufferStride +
                                     finalRowWidthInBytes;
            if (sourceBufferSize < requiredBufferSize)
            {
                if (backwardsCompat)
                    HRESULT.Check((int)WinCodecErrors.WINCODEC_ERR_INSUFFICIENTBUFFER);
                else
                    throw new ArgumentException(SR.Image_InsufficientBufferSize, nameof(sourceBufferSize));
            }

            var copyWidthInBits = (uint)(sourceRect.Width * _format.InternalBitsPerPixel);

            // Calculate some offsets that we'll need in a moment.
            var sourceXbyteOffset = (uint)(sourceRect.X * _format.InternalBitsPerPixel / 8);
            var sourceBufferBitOffset = (uint)(sourceRect.X * _format.InternalBitsPerPixel % 8);
            var firstPixelByteOffet = (uint)(sourceRect.Y * sourceBufferStride + sourceXbyteOffset);
            var destXbyteOffset = (uint)(destinationX * _format.InternalBitsPerPixel / 8);
            var destBufferBitOffset = (uint)(destinationX * _format.InternalBitsPerPixel % 8);

            var destinationRect = sourceRect;
            destinationRect.X = destinationX;
            destinationRect.Y = destinationY;

            //
            // Copy pixel information from the user supplied buffer to the back buffer.
            //
            unsafe
            {
                var destOffset = (uint)destinationY * (uint)_backBufferStride + destXbyteOffset;
                var pDest = (byte*)_backBuffer.ToPointer();
                pDest += destOffset;
                var outputBufferSize = _backBufferSize - destOffset;

                var pSource = (byte*)sourceBuffer.ToPointer();
                pSource += firstPixelByteOffet;
                var inputBufferSize = sourceBufferSize - firstPixelByteOffet;

                Lock();

                try
                {
#if WPF_XPLAT
                    if (_xplatHasPixels && _xplatPixels != null)
                    {
                        var rowBytes = checked((copyWidthInBits + 7) / 8);
                        for (var row = 0; row < sourceRect.Height; row++)
                        {
                            var srcRow = pSource + (long)row * sourceBufferStride;
                            var dstRow = pDest + (long)row * _backBufferStride;
                            Buffer.MemoryCopy(srcRow, dstRow, rowBytes, rowBytes);
                        }

                        AddDirtyRect(destinationRect);
                    }
                    else
                    {
                        MILUtilities.MILCopyPixelBuffer(
                            pDest,
                            outputBufferSize,
                            (uint)_backBufferStride,
                            destBufferBitOffset,
                            pSource,
                            inputBufferSize,
                            (uint)sourceBufferStride,
                            sourceBufferBitOffset,
                            (uint)sourceRect.Height,
                            copyWidthInBits);
                        AddDirtyRect(destinationRect);
                    }
#else
                    MILUtilities.MILCopyPixelBuffer(
                        pDest,
                        outputBufferSize,
                        (uint) _backBufferStride,
                        destBufferBitOffset,
                        pSource,
                        inputBufferSize,
                        (uint) sourceBufferStride,
                        sourceBufferBitOffset,
                        (uint) sourceRect.Height,
                        copyWidthInBits);
                    AddDirtyRect(destinationRect);
#endif
                }
                finally
                {
                    // MILUtilities.MILCopyPixelBuffer may throw ArgumentException (e.g. for invalid stride)
                    // See https://github.com/dotnet/wpf/issues/8134
                    Unlock();
                }
            }
        }

        // Note: we do not call WritePostscript because we do not want to
        // raise change notifications until the writeable bitmap is unlocked.
        //
        // Change notifications may have already been raised in the Unlock
        // call in this method.
    }

    private bool AcquireBackBuffer(TimeSpan timeout, bool waitForCopy)
    {
        var backBufferAcquired = false;

        //
        // Only get the back buffer from the unmanaged double buffered bitmap if this is our
        // first time being called since the last successful call to OnCommittingBatch.
        // OnCommittingBatch sets _pBackBuffer to null.
        //
        if (_pBackBuffer == null)
        {
            var shouldGetBackBuffer = true;

            if (waitForCopy)
                // If we have committed a copy-forward command, we need to wait
                // for the render thread to finish the copy before we can use
                // the back buffer.
                shouldGetBackBuffer = _copyCompletedEvent.WaitOne(timeout, false);

            if (shouldGetBackBuffer)
            {
                MILSwDoubleBufferedBitmap.GetBackBuffer(
                    _pDoubleBufferedBitmap,
                    out _pBackBuffer,
                    out _backBufferSize);

                _syncObject = WicSourceHandle = _pBackBuffer;
                backBufferAcquired = true;
            }
        }
        else
        {
            backBufferAcquired = true;
        }

        return backBufferAcquired;
    }

    private void CopyCommon(WriteableBitmap sourceBitmap)
    {
        // Avoid Animatable requesting resource updates for invalidations
        // that occur during construction.
        Animatable_IsResourceInvalidationNecessary = false;
        _actLikeSimpleBitmap = false;

        // Create a SwDoubleBufferedBitmap and copy the sourceBitmap into it.
        InitFromBitmapSource(sourceBitmap);

        // The next invalidation will cause Animatable to register an
        // UpdateResource callback.
        Animatable_IsResourceInvalidationNecessary = true;
    }


    // ISupportInitialize

    private void BeginInit()
    {
        _bitmapInit.BeginInit();
    }

    private void EndInit()
    {
        _bitmapInit.EndInit();

        FinalizeCreation();
    }

    internal override void FinalizeCreation()
    {
        IsSourceCached = true;
        CreationCompleted = true;
#if WPF_XPLAT
        if (_xplatHasPixels) return;
#endif
        UpdateCachedSettings();
    }

    private static void ValidateArrayAndGetInfo(Array sourceBuffer,
        bool backwardsCompat,
        out int elementSize,
        out uint sourceBufferSize,
        out Type elementType)
    {
        //
        // Assure that a valid pixels Array was provided.
        //
        if (sourceBuffer == null) throw new ArgumentNullException(backwardsCompat ? "pixels" : "sourceBuffer");

        if (sourceBuffer.Rank == 1)
        {
            var firstDimLength = sourceBuffer.GetLength(0);
            if (firstDimLength == 0)
            {
                if (backwardsCompat)
                {
                    elementSize = 1;
                    sourceBufferSize = 0;
                    elementType = null;
                }
                else
                {
                    throw new ArgumentException(SR.Image_InsufficientBuffer, nameof(sourceBuffer));
                }
            }
            else
            {
                checked
                {
                    var exemplar = sourceBuffer.GetValue(0);
                    elementSize = Marshal.SizeOf(exemplar);
                    sourceBufferSize = (uint)firstDimLength * (uint)elementSize;
                    elementType = exemplar.GetType();
                }
            }
        }
        else if (sourceBuffer.Rank == 2)
        {
            var firstDimLength = sourceBuffer.GetLength(0);
            var secondDimLength = sourceBuffer.GetLength(1);
            if (firstDimLength == 0 || secondDimLength == 0)
            {
                if (backwardsCompat)
                {
                    elementSize = 1;
                    sourceBufferSize = 0;
                    elementType = null;
                }
                else
                {
                    throw new ArgumentException(SR.Image_InsufficientBuffer, nameof(sourceBuffer));
                }
            }
            else
            {
                checked
                {
                    var exemplar = sourceBuffer.GetValue(0, 0);
                    elementSize = Marshal.SizeOf(exemplar);
                    sourceBufferSize = (uint)firstDimLength * (uint)secondDimLength * (uint)elementSize;
                    elementType = exemplar.GetType();
                }
            }
        }
        else
        {
            throw new ArgumentException(SR.Collection_BadRank, backwardsCompat ? "pixels" : "sourceBuffer");
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        //
        // If we're in BitmapSource mode, then just defer to the BitmapSource
        // implementation.
        //
        if (_actLikeSimpleBitmap) return base.AddRefOnChannelCore(channel);

        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_DOUBLEBUFFEREDBITMAP))
        {
            // This is the first AddRef on this channel...

            // If we are being put onto the asynchronous compositor channel in
            // a dirty state, we need to subscribe to the CommittingBatch event.
            if (!channel.IsSynchronous && _hasDirtyRects) SubscribeToCommittingBatch();

            AddRefOnChannelAnimations(channel);

            // The first time our resource is created on a channel, we need
            // to update it.  We can skip "on channel" check since we
            // already know that the resource is on channel.
            UpdateResource(channel, true);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            // This is the last release from this channel...

            // If we are being pulled off the asynchronous compositor channel
            // then unsubscribe from the CommittingBatch event.
            if (!channel.IsSynchronous) UnsubscribeFromCommittingBatch();

            ReleaseOnChannelAnimations(channel);
        }
    }

    internal override void UpdateBitmapSourceResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        //
        // If we're in BitmapSource mode, then just defer to the BitmapSource
        // implementation.
        //
        if (_actLikeSimpleBitmap)
        {
            base.UpdateBitmapSourceResource(channel, skipOnChannelCheck);
            return;
        }

        // We override this method because we use a different resource type
        // than our base class does.  This probably suggests that the base
        // class should not presume the resource type, but it currently
        // does.  The base class uses TYPE_BITMAPSOURCE resources, and we
        // use TYPE_DOUBLEBUFFEREDBITMAP resources.

        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            DUCE.MILCMD_DOUBLEBUFFEREDBITMAP command;
            command.Type = MILCMD.MilCmdDoubleBufferedBitmap;
            command.Handle = _duceResource.GetHandle(channel);
            unsafe
            {
                command.SwDoubleBufferedBitmap = (ulong)_pDoubleBufferedBitmap.DangerousGetHandle().ToPointer();
            }

            command.UseBackBuffer = channel.IsSynchronous ? 1u : 0u;

            //
            // We need to ensure that this object stays alive while traveling over the channel
            // so we'll AddRef it here, and simply take over the reference on the other side.
            //
            UnsafeNativeMethods.MILUnknown.AddRef(_pDoubleBufferedBitmap);

            unsafe
            {
                channel.SendCommand(
                    (byte*)&command,
                    sizeof(DUCE.MILCMD_DOUBLEBUFFEREDBITMAP),
                    false);
            }
        }
    }

    private void SubscribeToCommittingBatch()
    {
        // Only subscribe the the CommittingBatch event if we are on-channel.
        if (!_isWaitingForCommit)
        {
            var mediaContext = MediaContext.From(Dispatcher);
            if (_duceResource.IsOnChannel(mediaContext.Channel))
            {
                mediaContext.CommittingBatch += CommittingBatchHandler;
                _isWaitingForCommit = true;
            }
        }
    }

    private void UnsubscribeFromCommittingBatch()
    {
        if (_isWaitingForCommit)
        {
            var mediaContext = MediaContext.From(Dispatcher);
            mediaContext.CommittingBatch -= CommittingBatchHandler;
            _isWaitingForCommit = false;
        }
    }

    private void OnCommittingBatch(object sender, EventArgs args)
    {
        Debug.Assert(_isWaitingForCommit); // How else are we here?
        UnsubscribeFromCommittingBatch();

        Debug.Assert(_lockCount == 0); // How else are we here?
        Debug.Assert(_hasDirtyRects); // How else are we here?

        // Before using the back buffer again, we need to know when
        // the rendering thread has completed the copy. By setting
        // our back buffer pointer to null, we'll have to re-acquire
        // it the next time, which will wait for the copy to complete.
        _copyCompletedEvent.Reset();
        _pBackBuffer = null;

        var channel = sender as DUCE.Channel;
        Debug.Assert(_duceResource.IsOnChannel(channel)); // How else are we here?

        // We are going to pass an event in the command packet we send to
        // the composition thread.  We need to make sure the event stays 
        // alive in case we get collected before the composition thread
        // processes the packet.  We do this by duplicating the event
        // handle, and the composition thread will close the handle after
        // signalling it.
        IntPtr hCurrentProc = MS.Win32.UnsafeNativeMethods.GetCurrentProcess();
        if (!MS.Win32.UnsafeNativeMethods.DuplicateHandle(
                hCurrentProc,
                _copyCompletedEvent.SafeWaitHandle,
                hCurrentProc,
                out nint hDuplicate,
                0,
                false,
                MS.Win32.UnsafeNativeMethods.DUPLICATE_SAME_ACCESS
            ))
            throw new Win32Exception();

        DUCE.MILCMD_DOUBLEBUFFEREDBITMAP_COPYFORWARD command;
        command.Type = MILCMD.MilCmdDoubleBufferedBitmapCopyForward;
        command.Handle = _duceResource.GetHandle(channel);
        command.CopyCompletedEvent = (ulong)hDuplicate.ToInt64();

        // Note that the batch is closed after the sendcommand because this method is called under the 
        // context of the MediaContext.CommitChannel and the command needs to make it into the current set of changes which are 
        // being commited to the compositor.  If the batch is not closed, it would go into the 
        // "future" batch which would not get submitted this time around. This leads to a dead-lock situation which occurs when 
        // the app calls Lock on the WriteableBitmap because Lock waits on _copyCompletedEvent which the compositor sets when it sees the 
        // Present command. However, since the compositor does not get the Present command, it will not set the event and the 
        // UI thread will wait forever on the compositor which will cause the application to stop responding.
        // Another option is to send the command in its own batch (instead of closing the batch). This doesn't work in all cases 
        // because the command for creating the resource handle (AddRefOnChannelCore) or the command for initializing the resource (UpdateBitmapSourceResource)
        // could be in the "future" batch thus crashing the CopyForward operation in this batch.


        unsafe
        {
            channel.SendCommand(
                (byte*)&command,
                sizeof(DUCE.MILCMD_DOUBLEBUFFEREDBITMAP_COPYFORWARD));
            channel.CloseBatch();
        }

        // We are committing the batch to the asynchronous compositor,
        // which will copy the rects forward.  The copy will complete
        // before we can access the back buffer again.  So, we consider
        // ourselves clean.
        _hasDirtyRects = false;
    }


    public IntPtr BackBuffer
    {
        get
        {
            ReadPreamble();

            return _backBuffer;
        }

        private set => _backBuffer = value;
    }

    private IntPtr _backBuffer;

    private uint _backBufferSize;

    public int BackBufferStride
    {
        get
        {
            ReadPreamble();

            return _backBufferStride;
        }
    }

    private int _backBufferStride;

#if WPF_XPLAT
    private readonly byte[] _xplatPixels;
    private readonly bool _xplatHasPixels;
    private GCHandle _xplatPinHandle;

    internal void VeloraUploadPixels()
    {
        if (!_xplatHasPixels || _xplatPixels == null || !WpfPlatform.IsInitialized) return;

        var imaging = WpfPlatform.Current.Imaging;
        if (VeloraImageId.Value != 0)
        {
            imaging.DestroyImage(VeloraImageId);
            VeloraImageId = default;
        }

        // Convert BGRA/BGR32 -> RGBA8 expected by IImageBackend.CreateFromRgba8
        var rgba = new byte[checked(_pixelWidth * _pixelHeight * 4)];
        var bpp = Math.Max(1, (_format.InternalBitsPerPixel + 7) / 8);
        var isBgr = _format == PixelFormats.Bgra32 || _format == PixelFormats.Pbgra32 ||
                    _format == PixelFormats.Bgr32 || _format == PixelFormats.Bgr24;
        for (var y = 0; y < _pixelHeight; y++)
        for (var x = 0; x < _pixelWidth; x++)
        {
            var srcIdx = y * _backBufferStride + x * bpp;
            var dstIdx = (y * _pixelWidth + x) * 4;
            if (bpp >= 4)
            {
                var c0 = _xplatPixels[srcIdx + 0];
                var c1 = _xplatPixels[srcIdx + 1];
                var c2 = _xplatPixels[srcIdx + 2];
                var c3 = _xplatPixels[srcIdx + 3];
                if (isBgr)
                {
                    rgba[dstIdx + 0] = c2;
                    rgba[dstIdx + 1] = c1;
                    rgba[dstIdx + 2] = c0;
                    rgba[dstIdx + 3] = _format == PixelFormats.Bgr32 ? (byte)255 : c3;
                }
                else
                {
                    rgba[dstIdx + 0] = c0;
                    rgba[dstIdx + 1] = c1;
                    rgba[dstIdx + 2] = c2;
                    rgba[dstIdx + 3] = c3;
                }
            }
            else if (bpp == 3)
            {
                var c0 = _xplatPixels[srcIdx + 0];
                var c1 = _xplatPixels[srcIdx + 1];
                var c2 = _xplatPixels[srcIdx + 2];
                rgba[dstIdx + 0] = isBgr ? c2 : c0;
                rgba[dstIdx + 1] = c1;
                rgba[dstIdx + 2] = isBgr ? c0 : c2;
                rgba[dstIdx + 3] = 255;
            }
        }

        VeloraImageId = imaging.CreateFromRgba8(rgba, _pixelWidth, _pixelHeight);
    }
#endif


    private SafeMILHandle _pDoubleBufferedBitmap; // CSwDoubleBufferedBitmap

    private SafeMILHandle _pBackBufferLock; // IWICBitmapLock

    private BitmapSourceSafeMILHandle _pBackBuffer; // IWICBitmap

    private uint _lockCount;

    // Flags whether the user has added a dirty rect since the last CopyForward packet was sent.
    private bool _hasDirtyRects = true;

    // Flags whether a MediaContext.CommittingBatch handler has already been added.
    private bool _isWaitingForCommit;

    private ManualResetEvent _copyCompletedEvent = new(true);

    private EventHandler CommittingBatchHandler
    {
        get
        {
            _committingBatchHandler ??= OnCommittingBatch;

            return _committingBatchHandler;
        }
    }

    private EventHandler _committingBatchHandler; // = OnCommittingBatch (CS0236)

    private bool _actLikeSimpleBitmap;
}