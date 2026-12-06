// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media;

internal class FactoryMaker : IDisposable
{
    private static IntPtr s_pFactory;
    private static IntPtr s_pImagingFactory;

    private static int s_cInstance;

    private static readonly object s_factoryMakerLock = new();
    private bool _disposed;
    private bool _fValidObject;

    internal FactoryMaker()
    {
        lock (s_factoryMakerLock)
        {
            // If we haven't have a factory, create one

            if (s_pFactory == IntPtr.Zero)
                // Create the Core MIL factory.
                // Note: the call below might throw exception. The caller
                // should catch it. We won't add ref counter here if this
                // happens.
                HRESULT.Check(UnsafeNativeMethods.MILFactory2.CreateFactory(out s_pFactory,
                    MS.Internal.Composition.Version.MilSdkVersion));

            s_cInstance++;
            _fValidObject = true;
        }
    }

    internal IntPtr FactoryPtr
    {
        get
        {
            Debug.Assert(s_pFactory != IntPtr.Zero);
            return s_pFactory;
        }
    }

    internal IntPtr ImagingFactoryPtr
    {
        get
        {
            if (s_pImagingFactory == IntPtr.Zero)
                lock (s_factoryMakerLock)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICCodec.CreateImagingFactory(
                        UnsafeNativeMethods.WICCodec.WINCODEC_SDK_VERSION, out s_pImagingFactory));
                }

            Debug.Assert(s_pImagingFactory != IntPtr.Zero);
            return s_pImagingFactory;
        }
    }

    public void Dispose()
    {
        Dispose(true);
    }

    ~FactoryMaker()
    {
        Dispose(false);
    }

    protected virtual void Dispose(bool fDisposing)
    {
        if (!_disposed)
        {
            if (_fValidObject)
                lock (s_factoryMakerLock)
                {
                    s_cInstance--;

                    // Make sure we don't dispose twice
                    _fValidObject = false;

                    // If there is no FactoryMaker object out there, release
                    // factory object
                    if (s_cInstance == 0)
                    {
                        UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref s_pFactory);

                        if (s_pImagingFactory != IntPtr.Zero)
                            UnsafeNativeMethods.MILUnknown.ReleaseInterface(ref s_pImagingFactory);

                        s_pFactory = IntPtr.Zero;
                        s_pImagingFactory = IntPtr.Zero;
                    }
                }


            // Set the sentinel.
            _disposed = true;

            // Suppress finalization of this disposed instance.
            if (fDisposing) GC.SuppressFinalize(this);
        }
    }
}