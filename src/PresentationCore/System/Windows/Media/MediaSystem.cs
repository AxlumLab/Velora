// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Abstract:
//     Media system holds the relation between an application
//     domain and the underlying transport system.

using System.Collections;
using System.Threading;
using System.Windows.Media.Composition;
using System.Windows.Threading;
using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods.MilCoreApi;

namespace System.Windows.Media;

internal static class MediaSystem
{
    private static int s_refCount;

    private static readonly ArrayList _mediaContexts = new();

    private static IntPtr s_pConnection;

    private static bool s_forceSoftareForGraphicsStreamMagnifier;

    private static bool s_disableDirtyRectangles;

    internal static bool DisableDirtyRectangles => s_disableDirtyRectangles;

    internal static bool IsTransportConnected { get; set; }

    internal static bool ForceSoftwareRendering
    {
        get
        {
            using (CompositionEngineLock.Acquire())
            {
                return s_forceSoftareForGraphicsStreamMagnifier;
            }
        }
    }

    internal static DUCE.Channel ServiceChannel { get; private set; }

    internal static IntPtr Connection => s_pConnection;

    internal static bool AnimationSmoothing { get; } = true;

    public static bool Startup(MediaContext mc)
    {
#if WPF_XPLAT
        using (CompositionEngineLock.Acquire())
        {
            _mediaContexts.Add(mc);
            s_refCount++;
        }

        return true;
#else
        //
        // Note to stress triagers:
        //
        // This call will fail if PresentationCore.dll and milcore.dll have mismatched
        // versions -- please make sure that both binaries have been properly built
        // and deployed.
        //
        // *** Failure here does NOT indicate a bug in MediaContext.Startup! ***
        //

        HRESULT.Check(UnsafeNativeMethods.MilVersionCheck(MS.Internal.Composition.Version.MilSdkVersion));

        using (CompositionEngineLock.Acquire())
        {
            _mediaContexts.Add(mc);

            //Is this the first startup?
            if (0 == s_refCount)
            {
                HRESULT.Check(SafeNativeMethods.MilCompositionEngine_InitializePartitionManager(
                              0 // THREAD_PRIORITY_NORMAL
                              ));

                s_forceSoftareForGraphicsStreamMagnifier =
                    UnsafeNativeMethods.WgxConnection_ShouldForceSoftwareForGraphicsStreamClient();

                ConnectTransport();

                // Read a flag from the registry to determine whether we should run
                // animation smoothing code.
                ReadAnimationSmoothingSetting();
            }
            s_refCount++;
        }

        // Setting renderOption for Hardware acceleration in RDP as per appcontext switch.
        UnsafeNativeMethods.RenderOptions_EnableHardwareAccelerationInRdp(CoreAppContextSwitches.EnableHardwareAccelerationInRdp);

        // Pass security mitigation switch to native WpfGfx code.
        UnsafeNativeMethods.WpfGfx_SetDisableBoundsCheckProtection(CoreAppContextSwitches.DisableWpfGfxBoundsCheckProtection);

        // Consider making MediaSystem.ConnectTransport return the state of transport connectedness so
        // that we can initialize the media system to a disconnected state.

        return true;
#endif
    }

    internal static bool ConnectChannels(MediaContext mc)
    {
#if WPF_XPLAT
        return false;
#else
        bool fCreated = false;

        using (CompositionEngineLock.Acquire())
        {
            if (IsTransportConnected)
            {
                mc.CreateChannels();
                fCreated = true;
            }
        }

        return fCreated;
#endif
    }

    private static void ReadAnimationSmoothingSetting()
    {
#if PRERELEASE && !WPF_XPLAT
        RegistryKey key = Registry.LocalMachine.OpenSubKey(@"Software\Microsoft\Avalon.Graphics");
        if (key != null)
        {
            object keyValue = key.GetValue("AnimationSmoothing");

            // The Regkey now turns off AnimationSmoothing
            s_animationSmoothing = !(keyValue is int && ((int)keyValue) == 0);
        }
#endif
    }

    internal static void Shutdown(MediaContext mc)
    {
#if WPF_XPLAT
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(s_refCount > 0);
            _mediaContexts.Remove(mc);
            s_refCount--;
        }
#else
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(s_refCount > 0);
            _mediaContexts.Remove(mc);

            s_refCount--;
            if (0 == s_refCount)
            {
                // We can shut-down.
                // Debug.WriteLine("MediSystem::NotifyDisconnect Stop Transport\n");

                if (IsTransportConnected)
                {
                    DisconnectTransport();
                }

                HRESULT.Check(SafeNativeMethods.MilCompositionEngine_DeinitializePartitionManager());
            }
        }
#endif
    }

    internal static void PropagateDirtyRectangleSettings()
    {
        var oldValue = s_disableDirtyRectangles;
        var disableDirtyRectangles = CoreAppContextSwitches.DisableDirtyRectangles;

        if (disableDirtyRectangles != oldValue)
            if (Interlocked.CompareExchange(ref s_disableDirtyRectangles, disableDirtyRectangles, oldValue) == oldValue)
                NotifyRedirectionEnvironmentChanged();
    }

    internal static void NotifyRedirectionEnvironmentChanged()
    {
        using (CompositionEngineLock.Acquire())
        {
            // Check to see if we need to force software for the Vista Magnifier
            s_forceSoftareForGraphicsStreamMagnifier =
                UnsafeNativeMethods.WgxConnection_ShouldForceSoftwareForGraphicsStreamClient();

            foreach (MediaContext mc in _mediaContexts) mc.PostInvalidateRenderMode();
        }
    }

    private static void ConnectTransport()
    {
        if (IsTransportConnected) throw new InvalidOperationException(SR.MediaSystem_OutOfOrderConnectOrDisconnect);

        //
        // Create a default transport to be used by this media system.
        // If creation fails, fall back to a local transport.
        //

        HRESULT.Check(UnsafeNativeMethods.WgxConnection_Create(
            false, // false means asynchronous transport
            out s_pConnection));

        // Create service channel used by global glyph cache. This channel is
        // the first channel created for the app, and by creating it with
        // a null channel reference it creates a new partition.
        // All subsequent channel creates will pass in a reference to this
        // channel thus using its partition.
        ServiceChannel = new DUCE.Channel(
            null,
            false, // not out of band
            s_pConnection,
            false);

        IsTransportConnected = true;
    }

    private static void DisconnectTransport()
    {
        if (!IsTransportConnected) return;

        // Close global glyph cache channel.
        ServiceChannel.Close();

        HRESULT.Check(UnsafeNativeMethods.WgxConnection_Disconnect(s_pConnection));

        // Release references to global glyph cache and service channel.
        ServiceChannel = null;
        s_pConnection = IntPtr.Zero;

        IsTransportConnected = false;
    }

    internal static void AssertSameContext(
        DispatcherObject reference,
        DispatcherObject other)
    {
        Debug.Assert(reference != null, "The reference object can not be null.");

        // DispatcherObjects may be created with the option of becoming unbound.
        // An unbound DO may be created without a Dispatcher or may detach from
        // its Dispatcher (e.g., a Freezable).  Unbound DOs return null for their
        // Dispatcher and should be accepted anywhere.
        if (other != null &&
            reference.Dispatcher != null &&
            other.Dispatcher != null &&
            reference.Dispatcher != other.Dispatcher)
            throw new ArgumentException(SR.MediaSystem_ApiInvalidContext);
    }
}