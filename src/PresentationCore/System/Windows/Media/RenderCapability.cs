// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      The RenderCapability class allows clients to query for the current
//      render tier associated with their Dispatcher and to register for 
//      notification on change.
//

namespace System.Windows.Media;

public static class RenderCapability
{
    private const string IsShaderEffectSoftwareRenderingSupported_Deprecated =
        "IsShaderEffectSoftwareRenderingSupported property is deprecated.  Use IsPixelShaderVersionSupportedInSoftware static method instead.";

    public static int Tier
    {
        get
        {
            var mediaContext = MediaContext.CurrentMediaContext;

            // The Dispatcher auto-creates if there is no Dispatcher associated with this
            // thread, and the MediaContext does the same.  Thus, mediaContext should never
            // be null.
            Debug.Assert(mediaContext != null);

            return mediaContext.Tier;
        }
    }

    [Obsolete(IsShaderEffectSoftwareRenderingSupported_Deprecated)]
    public static bool IsShaderEffectSoftwareRenderingSupported
    {
        get
        {
            var mediaContext = MediaContext.CurrentMediaContext;
            return mediaContext.HasSSE2Support;
        }
    }

    public static Size MaxHardwareTextureSize
    {
        get
        {
            var mediaContext = MediaContext.CurrentMediaContext;
            return mediaContext.MaxTextureSize;
        }
    }

    public static bool IsPixelShaderVersionSupported(short majorVersionRequested, short minorVersionRequested)
    {
        var isSupported = false;

        //
        // For now, we only support PS 2.0 and 3.0.  Can only return true if this is
        // the version asked for.
        //
        if ((majorVersionRequested == 2 && minorVersionRequested == 0) ||
            (majorVersionRequested == 3 && minorVersionRequested == 0))
        {
            // Now actually check.

            var mediaContext = MediaContext.CurrentMediaContext;
            var majorVersion = (byte)((mediaContext.PixelShaderVersion >> 8) & 0xFF);
            var minorVersion = (byte)((mediaContext.PixelShaderVersion >> 0) & 0xFF);

            // We assume here that a higher version does in fact support the
            // version we're requiring.
            if (majorVersion >= majorVersionRequested)
                isSupported = true;
            else if (majorVersion == majorVersionRequested && minorVersion >= minorVersionRequested) isSupported = true;
        }

        return isSupported;
    }

    public static bool IsPixelShaderVersionSupportedInSoftware(short majorVersionRequested, short minorVersionRequested)
    {
        var isSupported = false;

        //
        // Software rendering is only supported for PS 2.0.
        //
        if (majorVersionRequested == 2 && minorVersionRequested == 0)
        {
            // Now actually check.

            var mediaContext = MediaContext.CurrentMediaContext;
            isSupported = mediaContext.HasSSE2Support;
        }

        return isSupported;
    }

    public static int MaxPixelShaderInstructionSlots(short majorVersionRequested, short minorVersionRequested)
    {
        if (majorVersionRequested == 2 && minorVersionRequested == 0)
            // ps_2_0 supports 32 texture + 64 arithmetic = 96 instruction slots.
            return 96;

        if (majorVersionRequested == 3 && minorVersionRequested == 0)
        {
            var mediaContext = MediaContext.CurrentMediaContext;
            return (int)mediaContext.MaxPixelShader30InstructionSlots;
        }

        // anything other than ps_2_0 and ps_3_0 are not supported.
        return 0;
    }

    public static event EventHandler TierChanged
    {
        add
        {
            var mediaContext = MediaContext.CurrentMediaContext;

            // The Dispatcher auto-creates if there is no Dispatcher associated with this
            // thread, and the MediaContext does the same.  Thus, mediaContext should never
            // be null.
            Debug.Assert(mediaContext != null);

            mediaContext.TierChanged += value;
        }
        remove
        {
            var mediaContext = MediaContext.CurrentMediaContext;

            // The Dispatcher auto-creates if there is no Dispatcher associated with this
            // thread, and the MediaContext does the same.  Thus, mediaContext should never
            // be null.
            Debug.Assert(mediaContext != null);

            mediaContext.TierChanged -= value;
        }
    }
}