// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Composition;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Internal.Interop;
using MS.Win32;

namespace MS.Internal
{
    internal static class HRESULT
    {
        public const int S_OK = 0;
        public const int S_FALSE = 1;
        public const int E_OUTOFMEMORY = unchecked((int)0x8007000E);
        public const int D3DERR_OUTOFVIDEOMEMORY = unchecked((int)0x8876017C);

        public static void Check(int hr)
        {
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        }

        public static Exception ConvertHRToException(int hr)
        {
            return Marshal.GetExceptionForHR(hr) ?? new Win32Exception(hr);
        }

        public static bool IsWindowsCodecError(int hr)
        {
            return (hr & 0xFFFF0000) == unchecked((int)0x88980000);
        }

        public static bool Failed(int hr)
        {
            return hr < 0;
        }

        public static bool Succeeded(int hr)
        {
            return hr >= 0;
        }
    }

    internal enum WinCodecErrors
    {
        WINCODEC_ERR_GENERIC_ERROR = unchecked((int)0x80004005),
        WINCODEC_ERR_INVALIDPARAMETER = unchecked((int)0x80070057),
        WINCODEC_ERR_OUTOFMEMORY = unchecked((int)0x8007000E),
        WINCODEC_ERR_NOTIMPLEMENTED = unchecked((int)0x80004001),
        WINCODEC_ERR_ABORTED = unchecked((int)0x80004004),
        WINCODEC_ERR_ACCESSDENIED = unchecked((int)0x80070005),
        WINCODEC_ERR_VALUEOVERFLOW = unchecked((int)0x80070216),
        WINCODEC_ERR_NOTINITIALIZED = unchecked((int)0x88982F0C),
        WINCODEC_ERR_UNSUPPORTEDPIXELFORMAT = unchecked((int)0x88982F80),
        WINCODEC_ERR_UNSUPPORTEDOPERATION = unchecked((int)0x88982F81),
        WINCODEC_ERR_PALETTEUNAVAILABLE = unchecked((int)0x88982F45),
        WINCODEC_ERR_CODECNOTHUMBNAIL = unchecked((int)0x88982F44),
        WINCODEC_ERR_COMPONENTNOTFOUND = unchecked((int)0x88982F50),
        WINCODEC_ERR_COMPONENTINITIALIZEFAILURE = unchecked((int)0x88982F8B),
        WINCODEC_ERR_INSUFFICIENTBUFFER = unchecked((int)0x88982F8C),
        WINCODEC_ERR_PROPERTYNOTFOUND = unchecked((int)0x88982F40)
    }

    internal enum MILErrors
    {
        WGXERR_BADNUMBER = unchecked((int)0x8898000A)
    }

    internal static class MILGuidData
    {
        public static readonly byte[] GUID_VendorMicrosoft =
            new Guid("f0e749ca-edef-4589-a73a-ee0e626a2a2b").ToByteArray();

        public static readonly Guid GUID_ContainerFormatBmp = new("0af1d87e-fcfe-4188-bdeb-a7906471cbe3");
        public static readonly Guid GUID_ContainerFormatPng = new("1b7cfaf4-713f-473c-bbcd-6137425faeaf");
        public static readonly Guid GUID_ContainerFormatIco = new("a3a860c4-338f-4c17-919a-fba4b5628f21");
        public static readonly Guid GUID_ContainerFormatJpeg = new("19e4a5aa-5662-4fc5-a0c0-1758028e1057");
        public static readonly Guid GUID_ContainerFormatTiff = new("163bcc30-e2e9-4f0b-961d-a3e9fdb788a3");
        public static readonly Guid GUID_ContainerFormatGif = new("1f8a5601-7d4d-4cbd-9c82-1bc8d4eeb9a5");
        public static readonly Guid GUID_ContainerFormatWmp = new("57a37caa-367a-4540-916b-f183c5093a4b");
        public static readonly Guid IID_IMILRenderTargetBitmap = new("00000001-0000-0000-0000-000000000001");
        public static readonly Guid IID_IWICBitmapSource = new("00000120-a8f2-4877-ba0a-fd2b6645fb94");
        public static readonly Guid IID_IWICMetadataQueryReader = new("30989668-e1c9-4597-b395-458eedb808df");
        public static readonly Guid IID_IWICMetadataQueryWriter = new("a721791a-0def-4d06-bd91-2118bf1db10b");
        public static readonly Guid IID_IWICMetadataReader = new("9204fe99-d8fc-4fd5-a001-9536b067a899");
        public static readonly Guid IID_IWICMetadataWriter = new("f7836e16-3be0-470b-86bb-160d0aecd7de");
        public static readonly Guid IID_IWICPixelFormatInfo = new("e8eda601-3d48-431a-ab44-69059be88bbe");
    }

    internal static class WICPixelFormatGUIDs
    {
        public static readonly Guid WICPixelFormatDontCare = new("6fddc324-4e03-4bfe-b185-3d77768dc900");
        public static readonly Guid WICPixelFormat1bppIndexed = new("6fddc324-4e03-4bfe-b185-3d77768dc901");
        public static readonly Guid WICPixelFormat2bppIndexed = new("6fddc324-4e03-4bfe-b185-3d77768dc902");
        public static readonly Guid WICPixelFormat4bppIndexed = new("6fddc324-4e03-4bfe-b185-3d77768dc903");
        public static readonly Guid WICPixelFormat8bppIndexed = new("6fddc324-4e03-4bfe-b185-3d77768dc904");
        public static readonly Guid WICPixelFormatBlackWhite = new("6fddc324-4e03-4bfe-b185-3d77768dc905");
        public static readonly Guid WICPixelFormat2bppGray = new("6fddc324-4e03-4bfe-b185-3d77768dc906");
        public static readonly Guid WICPixelFormat4bppGray = new("6fddc324-4e03-4bfe-b185-3d77768dc907");
        public static readonly Guid WICPixelFormat8bppGray = new("6fddc324-4e03-4bfe-b185-3d77768dc908");
        public static readonly Guid WICPixelFormat16bppBGR555 = new("6fddc324-4e03-4bfe-b185-3d77768dc909");
        public static readonly Guid WICPixelFormat16bppBGR565 = new("6fddc324-4e03-4bfe-b185-3d77768dc90a");
        public static readonly Guid WICPixelFormat16bppGray = new("6fddc324-4e03-4bfe-b185-3d77768dc90b");
        public static readonly Guid WICPixelFormat24bppBGR = new("6fddc324-4e03-4bfe-b185-3d77768dc90c");
        public static readonly Guid WICPixelFormat24bppRGB = new("6fddc324-4e03-4bfe-b185-3d77768dc90d");
        public static readonly Guid WICPixelFormat32bppBGR = new("6fddc324-4e03-4bfe-b185-3d77768dc90e");
        public static readonly Guid WICPixelFormat32bppBGRA = new("6fddc324-4e03-4bfe-b185-3d77768dc90f");
        public static readonly Guid WICPixelFormat32bppPBGRA = new("6fddc324-4e03-4bfe-b185-3d77768dc910");
        public static readonly Guid WICPixelFormat32bppGrayFloat = new("6fddc324-4e03-4bfe-b185-3d77768dc911");
        public static readonly Guid WICPixelFormat32bppBGR101010 = new("6fddc324-4e03-4bfe-b185-3d77768dc914");
        public static readonly Guid WICPixelFormat48bppRGB = new("6fddc324-4e03-4bfe-b185-3d77768dc915");
        public static readonly Guid WICPixelFormat64bppRGBA = new("6fddc324-4e03-4bfe-b185-3d77768dc916");
        public static readonly Guid WICPixelFormat64bppPRGBA = new("6fddc324-4e03-4bfe-b185-3d77768dc917");
        public static readonly Guid WICPixelFormat128bppRGBAFloat = new("6fddc324-4e03-4bfe-b185-3d77768dc919");
        public static readonly Guid WICPixelFormat128bppPRGBAFloat = new("6fddc324-4e03-4bfe-b185-3d77768dc91a");
        public static readonly Guid WICPixelFormat128bppRGBFloat = new("6fddc324-4e03-4bfe-b185-3d77768dc91b");
        public static readonly Guid WICPixelFormat32bppCMYK = new("6fddc324-4e03-4bfe-b185-3d77768dc91c");
    }

    internal enum WICPaletteType
    {
        WICPaletteTypeCustom = 0,
        WICPaletteTypeMedianCut = 1,
        WICPaletteTypeFixedBW = 2,
        WICPaletteTypeFixedHalftone8 = 3,
        WICPaletteTypeFixedHalftone27 = 4,
        WICPaletteTypeFixedHalftone64 = 5,
        WICPaletteTypeFixedHalftone125 = 6,
        WICPaletteTypeFixedHalftone216 = 7,
        WICPaletteTypeFixedWebPalette = WICPaletteTypeFixedHalftone216,
        WICPaletteTypeFixedHalftone252 = 8,
        WICPaletteTypeFixedHalftone256 = 9,
        WICPaletteTypeFixedGray4 = 10,
        WICPaletteTypeFixedGray16 = 11,
        WICPaletteTypeFixedGray256 = 12,
        WICPaletteTypeOptimal = 13
    }

    internal enum WICBitmapCreateCacheOptions
    {
        WICBitmapNoCache = 0,
        WICBitmapCacheOnDemand = 1,
        WICBitmapCacheOnLoad = 2
    }

    internal enum WICBitmapEncodeCacheOption
    {
        WICBitmapEncodeCacheInMemory = 0,
        WICBitmapEncodeCacheTempFile = 1,
        WICBitmapEncodeNoCache = 2
    }

    internal enum WICBitmapAlphaChannelOption
    {
        WICBitmapUseAlpha = 0,
        WICBitmapUsePremultipliedAlpha = 1,
        WICBitmapIgnoreAlpha = 2
    }

    [Flags]
    internal enum WICBitmapTransformOptions
    {
        WICBitmapTransformRotate0 = 0x0,
        WICBitmapTransformRotate90 = 0x1,
        WICBitmapTransformRotate180 = 0x2,
        WICBitmapTransformRotate270 = 0x3,
        WICBitmapTransformFlipHorizontal = 0x8,
        WICBitmapTransformFlipVertical = 0x10
    }

    internal enum WICInterpolationMode
    {
        NearestNeighbor = 0,
        Linear = 1,
        Cubic = 2,
        Fant = 3,
        WICInterpolationModeNearestNeighbor = 0,
        WICInterpolationModeLinear = 1,
        WICInterpolationModeCubic = 2,
        WICInterpolationModeFant = 3
    }

    internal enum WICMetadataCacheOptions
    {
        WICMetadataCacheOnDemand = 0,
        WICMetadataCacheOnLoad = 1
    }

    internal enum DitherType
    {
        DitherTypeNone = 0,
        DitherTypeSolid = 1,
        DitherTypeOrdered4x4 = 2,
        DitherTypeOrdered8x8 = 3,
        DitherTypeOrdered16x16 = 4,
        DitherTypeSpiral4x4 = 5,
        DitherTypeSpiral8x8 = 6,
        DitherTypeDualSpiral4x4 = 7,
        DitherTypeDualSpiral8x8 = 8,
        DitherTypeErrorDiffusion = 9
    }

    [Flags]
    internal enum LockFlags
    {
        Read = 1,
        Write = 2,
        MIL_LOCK_READ = 1,
        MIL_LOCK_WRITE = 2
    }

    internal enum PixelFormatEnum
    {
        Default = 0,
        Extended = 1,
        Indexed1 = 2,
        Indexed2 = 3,
        Indexed4 = 4,
        Indexed8 = 5,
        BlackWhite = 6,
        Gray2 = 7,
        Gray4 = 8,
        Gray8 = 9,
        Bgr555 = 10,
        Bgr565 = 11,
        Gray16 = 12,
        Bgr24 = 13,
        Rgb24 = 14,
        Bgr32 = 15,
        Bgra32 = 16,
        Pbgra32 = 17,
        Gray32Float = 18,
        Bgr101010 = 19,
        Rgb48 = 20,
        Rgba64 = 21,
        Prgba64 = 22,
        Rgba128Float = 23,
        Prgba128Float = 24,
        Rgb128Float = 25,
        Cmyk32 = 26
    }

    internal static class MILSwDoubleBufferedBitmap
    {
        public static int Create(uint width, uint height, double dpiX, double dpiY, ref Guid pixelFormat,
            SafeMILHandle palette, out SafeMILHandle doubleBufferedBitmap)
        {
            MS.Win32.VeloraStubTrace.WarnOnce("MILSwDoubleBufferedBitmap.Create");
            doubleBufferedBitmap = new SafeMILHandle();
            return HRESULT.S_OK;
        }

        public static int GetBackBuffer(SafeMILHandle doubleBufferedBitmap, out BitmapSourceSafeMILHandle backBuffer,
            out uint size)
        {
            MS.Win32.VeloraStubTrace.WarnOnce("MILSwDoubleBufferedBitmap.GetBackBuffer");
            backBuffer = new BitmapSourceSafeMILHandle();
            size = 0;
            return HRESULT.S_OK;
        }

        public static int AddDirtyRect(SafeMILHandle doubleBufferedBitmap, ref Int32Rect dirtyRect)
        {
            MS.Win32.VeloraStubTrace.WarnOnce("MILSwDoubleBufferedBitmap.AddDirtyRect");
            return HRESULT.S_OK;
        }

        public static int ProtectBackBuffer(SafeMILHandle doubleBufferedBitmap)
        {
            MS.Win32.VeloraStubTrace.WarnOnce("MILSwDoubleBufferedBitmap.ProtectBackBuffer");
            return HRESULT.S_OK;
        }
    }

    internal static class MILRenderTargetBitmap
    {
        public static int Clear(SafeMILHandle renderTargetBitmap)
        {
            return HRESULT.S_OK;
        }

        public static int GetBitmap(SafeMILHandle renderTargetBitmap, out BitmapSourceSafeMILHandle wicBitmap)
        {
            wicBitmap = new BitmapSourceSafeMILHandle();
            return HRESULT.S_OK;
        }
    }

    internal static class MILUpdateSystemParametersInfo
    {
        public static int Update()
        {
            return HRESULT.S_OK;
        }
    }

    internal enum AVEvent
    {
        AVMediaNone = 0,
        AVMediaOpened = 1,
        AVMediaEnded = 2,
        AVMediaFailed = 3,
        AVMediaBufferingStarted = 4,
        AVMediaBufferingEnded = 5,
        AVMediaPrerolled = 6,
        AVMediaNewFrame = 7,
        AVMediaScriptCommand = 8
    }

    internal static class MILMedia
    {
        public static int Open(SafeMediaHandle player, string url)
        {
            return HRESULT.S_OK;
        }

        public static int Close(SafeMediaHandle player)
        {
            return HRESULT.S_OK;
        }

        public static int Shutdown(SafeMediaHandle player)
        {
            return HRESULT.S_OK;
        }

        public static int Shutdown(IntPtr player)
        {
            return HRESULT.S_OK;
        }

        public static int ProcessExitHandler(SafeMediaHandle player)
        {
            return HRESULT.S_OK;
        }

        public static int GetPosition(SafeMediaHandle player, ref long position)
        {
            position = 0;
            return HRESULT.S_OK;
        }

        public static int SetPosition(SafeMediaHandle player, long position)
        {
            return HRESULT.S_OK;
        }

        public static int SetVolume(SafeMediaHandle player, double volume)
        {
            return HRESULT.S_OK;
        }

        public static int SetBalance(SafeMediaHandle player, double balance)
        {
            return HRESULT.S_OK;
        }

        public static int SetRate(SafeMediaHandle player, double rate)
        {
            return HRESULT.S_OK;
        }

        public static int SetIsScrubbingEnabled(SafeMediaHandle player, bool enabled)
        {
            return HRESULT.S_OK;
        }

        public static int HasAudio(SafeMediaHandle player, ref bool hasAudio)
        {
            hasAudio = false;
            return HRESULT.S_OK;
        }

        public static int HasVideo(SafeMediaHandle player, ref bool hasVideo)
        {
            hasVideo = false;
            return HRESULT.S_OK;
        }

        public static int CanPause(SafeMediaHandle player, ref bool canPause)
        {
            canPause = false;
            return HRESULT.S_OK;
        }

        public static int IsBuffering(SafeMediaHandle player, ref bool isBuffering)
        {
            isBuffering = false;
            return HRESULT.S_OK;
        }

        public static int GetBufferingProgress(SafeMediaHandle player, ref double progress)
        {
            progress = 0;
            return HRESULT.S_OK;
        }

        public static int GetDownloadProgress(SafeMediaHandle player, ref double progress)
        {
            progress = 1;
            return HRESULT.S_OK;
        }

        public static int GetMediaLength(SafeMediaHandle player, ref long length)
        {
            length = 0;
            return HRESULT.S_OK;
        }

        public static int GetNaturalHeight(SafeMediaHandle player, ref uint height)
        {
            height = 0;
            return HRESULT.S_OK;
        }

        public static int GetNaturalWidth(SafeMediaHandle player, ref uint width)
        {
            width = 0;
            return HRESULT.S_OK;
        }

        public static int NeedUIFrameUpdate(SafeMediaHandle player)
        {
            return HRESULT.S_OK;
        }
    }
}

namespace System.Windows.Media
{
    internal enum MIL_SEGMENT_TYPE
    {
        MilSegmentNone = 0,
        MilSegmentLine = 1,
        MilSegmentBezier = 2,
        MilSegmentQuadraticBezier = 3,
        MilSegmentArc = 4,
        MilSegmentPolyLine = 5,
        MilSegmentPolyBezier = 6,
        MilSegmentPolyQuadraticBezier = 7
    }

    [Flags]
    internal enum MILCoreSegFlags : uint
    {
        None = 0,
        SegIsAGap = 0x1,
        SegIsCurved = 0x2,
        SegSmoothJoin = 0x4,
        SegClosed = 0x8,
        SegTypeLine = 0x10,
        SegTypeBezier = 0x20,
        SegTypeMask = 0x30
    }

    [Flags]
    internal enum MilPathGeometryFlags : uint
    {
        None = 0,
        HasGaps = 0x1,
        HasCurves = 0x2,
        IsFilled = 0x4,
        BoundsValid = 0x8,
        HasHollows = 0x10
    }

    [Flags]
    internal enum MilPathFigureFlags : uint
    {
        None = 0,
        HasGaps = 0x1,
        HasCurves = 0x2,
        IsClosed = 0x4,
        IsFillable = 0x8
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_SEGMENT
    {
        public MIL_SEGMENT_TYPE Type;
        public uint BackSize;
        public MILCoreSegFlags Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_SEGMENT_LINE
    {
        public MIL_SEGMENT_TYPE Type;
        public uint BackSize;
        public MILCoreSegFlags Flags;
        public Point Point;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_SEGMENT_BEZIER
    {
        public MIL_SEGMENT_TYPE Type;
        public uint BackSize;
        public MILCoreSegFlags Flags;
        public Point Point1;
        public Point Point2;
        public Point Point3;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_SEGMENT_QUADRATICBEZIER
    {
        public MIL_SEGMENT_TYPE Type;
        public uint BackSize;
        public MILCoreSegFlags Flags;
        public Point Point1;
        public Point Point2;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_PATHGEOMETRY
    {
        public uint Size;
        public MilPathGeometryFlags Flags;
        public uint FigureCount;
        public MilRectD Bounds;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_PATHFIGURE
    {
        public uint BackSize;
        public uint Size;
        public Point StartPoint;
        public MilPathFigureFlags Flags;
        public uint Count;
        public uint OffsetToLastSegment;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_SEGMENT_POLY
    {
        public MIL_SEGMENT_TYPE Type;
        public uint BackSize;
        public MILCoreSegFlags Flags;
        public uint Count;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_SEGMENT_ARC
    {
        public MIL_SEGMENT_TYPE Type;
        public uint BackSize;
        public MILCoreSegFlags Flags;
        public Point Point;
        public Size Size;
        public double XRotation;
        public uint LargeArc;
        public uint Sweep;
    }

    internal static class CompositionEngineLock
    {
        private static readonly Scope s_scope = new();

        public static IDisposable Acquire()
        {
            return s_scope;
        }

        private sealed class Scope : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}

namespace System.Windows.Media.Composition
{
    internal enum ChannelMarshalType
    {
        ChannelMarshalTypeSameThread = 1,
        ChannelMarshalTypeCrossThread = 2
    }

    [Flags]
    internal enum MilRenderOptionFlags : uint
    {
        BitmapScalingMode = 0x1,
        EdgeMode = 0x2,
        TextRenderingMode = 0x4,
        TextHintingMode = 0x8,
        ClearTypeHint = 0x10
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilRenderOptions
    {
        public MilRenderOptionFlags Flags;
        public EdgeMode EdgeMode;
        public BitmapScalingMode BitmapScalingMode;
        public TextRenderingMode TextRenderingMode;
        public TextHintingMode TextHintingMode;
        public ClearTypeHint ClearTypeHint;
    }

    internal static class MilGlyphRun
    {
        public const ushort IsSideways = 1;
        public const ushort Sideways = 1;
        public const ushort HasBidiLevel = 2;
        public const ushort HasOffsets = 16;
    }

    [Flags]
    internal enum MILRTInitializationFlags
    {
        MIL_RT_INITIALIZE_DEFAULT = 0x0,
        MIL_RT_SOFTWARE_ONLY = 0x1,
        MIL_RT_HARDWARE_ONLY = 0x2,
        MIL_RT_NULL = 0x4,
        MIL_RT_USE_REF_RAST = 0x8,
        MIL_RT_PRESENT_USING_HAL = 0x10,
        MIL_RT_PRESENT_IMMEDIATELY = 0x20,
        MIL_RT_PRESENT_RETAIN_CONTENTS = 0x40,
        MIL_RT_IS_SYSTEM_MEMORY = 0x80,
        MIL_RT_ALLOW_MULTISAMPLE = 0x100,
        MIL_RT_DISABLE_MULTIMON_DISPLAY_CLIPPING = 0x200,
        MIL_RT_IS_DISABLE_MULTIMON_DISPLAY_CLIPPING_VALID = 0x400,
        MIL_RT_DISABLE_DIRTY_RECTANGLES = 0x800
    }

    internal enum MILWindowLayerType
    {
        NotLayered = 0,
        SystemManagedLayer = 1,
        ApplicationManagedLayer = 2
    }

    [Flags]
    internal enum MILTransparencyFlags
    {
        Opaque = 0x0,
        ConstantAlpha = 0x1,
        PerPixelAlpha = 0x2,
        ColorKey = 0x4
    }

    internal enum MIL_PRESENTATION_RESULTS
    {
        MIL_PRESENTATION_VSYNC = 0,
        MIL_PRESENTATION_NOPRESENT = 1,
        MIL_PRESENTATION_VSYNC_UNSUPPORTED = 2,
        MIL_PRESENTATION_DWM = 3
    }

    internal enum MIL_PEN_CAP : uint
    {
        MilPenCapFlat = 0,
        MilPenCapSquare = 1,
        MilPenCapRound = 2,
        MilPenCapTriangle = 3
    }

    internal enum MIL_PEN_JOIN : uint
    {
        MilPenJoinMiter = 0,
        MilPenJoinBevel = 1,
        MilPenJoinRound = 2
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilColorF
    {
        public float r;
        public float g;
        public float b;
        public float a;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilColorI
    {
        public int r;
        public int g;
        public int b;
        public int a;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilPoint2F
    {
        public float X;
        public float Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilPoint3F
    {
        public float X;
        public float Y;
        public float Z;

        public static implicit operator Point3D(MilPoint3F p)
        {
            return new Point3D(p.X, p.Y, p.Z);
        }

        public static implicit operator Vector3D(MilPoint3F p)
        {
            return new Vector3D(p.X, p.Y, p.Z);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilQuaternionF
    {
        public float X;
        public float Y;
        public float Z;
        public float W;

        public static implicit operator Quaternion(MilQuaternionF q)
        {
            return new Quaternion(q.X, q.Y, q.Z, q.W);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilMatrix3x2D
    {
        public double S_11;
        public double S_12;
        public double S_21;
        public double S_22;
        public double DX;
        public double DY;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilMatrix4x4D
    {
        public double M_11, M_12, M_13, M_14;
        public double M_21, M_22, M_23, M_24;
        public double M_31, M_32, M_33, M_34;
        public double M_41, M_42, M_43, M_44;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilRectD
    {
        public static readonly MilRectD NaN = new()
            { left = double.NaN, top = double.NaN, right = double.NaN, bottom = double.NaN };

        public double left;
        public double top;
        public double right;
        public double bottom;
        public Rect AsRect => new(new Point(left, top), new Point(right, bottom));
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilRectF
    {
        public float Left;
        public float Top;
        public float Right;
        public float Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MilGraphicsAccelerationCaps
    {
        public int TierValue;
        public int SupportsHardware;
        public uint PixelShaderVersion;
        public uint VertexShaderVersion;
        public uint MaxTextureWidth;
        public uint MaxTextureHeight;
        public uint WindowedPresentFeatures;
        public uint MaxNumTextureCoordinates;
        public uint MaxNumSamplers;
        public uint MaxPixelShader30InstructionSlots;
        public uint HasSSE2Support;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct D3DMATRIX
    {
        public float _11, _12, _13, _14;
        public float _21, _22, _23, _24;
        public float _31, _32, _33, _34;
        public float _41, _42, _43, _44;

        public D3DMATRIX(
            float m11, float m12, float m13, float m14,
            float m21, float m22, float m23, float m24,
            float m31, float m32, float m33, float m34,
            float m41, float m42, float m43, float m44)
        {
            _11 = m11;
            _12 = m12;
            _13 = m13;
            _14 = m14;
            _21 = m21;
            _22 = m22;
            _23 = m23;
            _24 = m24;
            _31 = m31;
            _32 = m32;
            _33 = m33;
            _34 = m34;
            _41 = m41;
            _42 = m42;
            _43 = m43;
            _44 = m44;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MIL_PEN_DATA
    {
        public double Thickness;
        public double MiterLimit;
        public double DashOffset;
        public MIL_PEN_CAP StartLineCap;
        public MIL_PEN_CAP EndLineCap;
        public MIL_PEN_CAP DashCap;
        public MIL_PEN_JOIN LineJoin;
        public uint DashArraySize;
    }

    internal enum MILCMD
    {
        MilCmdInvalid = 0,
        MilCmdSolidColorBrush,
        MilCmdLinearGradientBrush,
        MilCmdRadialGradientBrush,
        MilCmdImageBrush,
        MilCmdDrawingBrush,
        MilCmdVisualBrush,
        MilCmdBitmapCacheBrush,
        MilCmdImplicitInputBrush,
        MilCmdDashStyle,
        MilCmdPen,
        MilCmdLineGeometry,
        MilCmdRectangleGeometry,
        MilCmdEllipseGeometry,
        MilCmdGeometryGroup,
        MilCmdCombinedGeometry,
        MilCmdPathGeometry,
        MilCmdTranslateTransform,
        MilCmdScaleTransform,
        MilCmdSkewTransform,
        MilCmdRotateTransform,
        MilCmdMatrixTransform,
        MilCmdTransformGroup,
        MilCmdGuidelineSet,
        MilCmdGeometryDrawing,
        MilCmdGlyphRunDrawing,
        MilCmdImageDrawing,
        MilCmdVideoDrawing,
        MilCmdDrawingGroup,
        MilCmdDrawingImage,
        MilCmdBitmapCache,
        MilCmdDoubleBufferedBitmap,
        MilCmdDoubleBufferedBitmapCopyForward,
        MilCmdRenderData,
        MilCmdGlyphRunCreate,
        MilCmdBitmapInvalidate,
        MilCmdDoubleResource,
        MilCmdColorResource,
        MilCmdPointResource,
        MilCmdRectResource,
        MilCmdSizeResource,
        MilCmdMatrixResource,
        MilCmdPoint3DResource,
        MilCmdVector3DResource,
        MilCmdQuaternionResource,
        MilCmdBlurEffect,
        MilCmdDropShadowEffect,
        MilCmdShaderEffect,
        MilCmdPixelShader,
        MilCmdPartitionRegisterForNotifications,
        MilCmdPartitionNotifyPresent,
        MilCmdPartitionSetVBlankSyncMode,
        MilCmdChannelRequestTier,
        MilCmdGlyphCacheSetCallback,
        MilCmdD3DImage,
        MilCmdD3DImagePresent,
        MilCmdTranslateTransform3D,
        MilCmdScaleTransform3D,
        MilCmdRotateTransform3D,
        MilCmdMatrixTransform3D,
        MilCmdTransform3DGroup,
        MilCmdAxisAngleRotation3D,
        MilCmdQuaternionRotation3D,
        MilCmdPerspectiveCamera,
        MilCmdOrthographicCamera,
        MilCmdMatrixCamera,
        MilCmdModel3DGroup,
        MilCmdAmbientLight,
        MilCmdDirectionalLight,
        MilCmdPointLight,
        MilCmdSpotLight,
        MilCmdGeometryModel3D,
        MilCmdMeshGeometry3D,
        MilCmdMaterialGroup,
        MilCmdDiffuseMaterial,
        MilCmdSpecularMaterial,
        MilCmdEmissiveMaterial,
        MilDrawLine,
        MilDrawLineAnimate,
        MilDrawRectangle,
        MilDrawRectangleAnimate,
        MilDrawRoundedRectangle,
        MilDrawRoundedRectangleAnimate,
        MilDrawEllipse,
        MilDrawEllipseAnimate,
        MilDrawGeometry,
        MilDrawImage,
        MilDrawImageAnimate,
        MilDrawGlyphRun,
        MilDrawDrawing,
        MilDrawVideo,
        MilDrawVideoAnimate,
        MilPushClip,
        MilPushOpacityMask,
        MilPushOpacity,
        MilPushOpacityAnimate,
        MilPushTransform,
        MilPushGuidelineSet,
        MilPushGuidelineY1,
        MilPushGuidelineY2,
        MilPushEffect,
        MilPop
    }

    internal static unsafe class DUCE
    {
        internal static void CopyBytes(byte* pbTo, byte* pbFrom, int cbData)
        {
            Buffer.MemoryCopy(pbFrom, pbTo, cbData, cbData);
        }

        internal static void NotifyPolicyChangeForNonInteractiveMode(bool isNonInteractive, Channel channel)
        {
        }

        internal enum ResourceType
        {
            TYPE_NULL = 0,
            TYPE_MEDIA_PLAYER,
            TYPE_MEDIAPLAYER = TYPE_MEDIA_PLAYER,
            TYPE_BITMAPSOURCE,
            TYPE_ROTATION3D,
            TYPE_AXISANGLEROTATION3D,
            TYPE_QUATERNIONROTATION3D,
            TYPE_PERSPECTIVECAMERA,
            TYPE_ORTHOGRAPHICCAMEA,
            TYPE_ORTHOGRAPHICCAMEA_EX,
            TYPE_ORTHOGRAPHICCAMERA = TYPE_ORTHOGRAPHICCAMEA,
            TYPE_MATRIXCAMERA,
            TYPE_MODEL3DGROUP,
            TYPE_AMBIENTLIGHT,
            TYPE_DIRECTIONALLIGHT,
            TYPE_POINTLIGHT,
            TYPE_SPOTLIGHT,
            TYPE_GEOMETRYMODEL3D,
            TYPE_MESHGEOMETRY3D,
            TYPE_MATERIALGROUP,
            TYPE_DIFFUSEMATERIAL,
            TYPE_SPECULARMATERIAL,
            TYPE_EMISSIVEMATERIAL,
            TYPE_TRANSFORM3DGROUP,
            TYPE_TRANSLATETRANSFORM3D,
            TYPE_SCALETRANSFORM3D,
            TYPE_ROTATETRANSFORM3D,
            TYPE_MATRIXTRANSFORM3D,
            TYPE_PIXELSHADER,
            TYPE_IMPLICITINPUTBRUSH,
            TYPE_BLUREFFECT,
            TYPE_DROPSHADOWEFFECT,
            TYPE_SHADEREFFECT,
            TYPE_VISUAL,
            TYPE_VIEWPORT3DVISUAL,
            TYPE_VISUAL3D,
            TYPE_GLYPHRUN,
            TYPE_RENDERDATA,
            TYPE_DRAWINGCONTEXT,
            TYPE_RENDERTARGET,
            TYPE_HWNDRENDERTARGET,
            TYPE_GENERICRENDERTARGET,
            TYPE_ETWEVENTRESOURCE,
            TYPE_DOUBLERESOURCE,
            TYPE_COLORRESOURCE,
            TYPE_POINTRESOURCE,
            TYPE_RECTRESOURCE,
            TYPE_SIZERESOURCE,
            TYPE_MATRIXRESOURCE,
            TYPE_POINT3DRESOURCE,
            TYPE_VECTOR3DRESOURCE,
            TYPE_QUATERNIONRESOURCE,
            TYPE_IMAGESOURCE,
            TYPE_SOLIDCOLORBRUSH,
            TYPE_LINEARGRADIENTBRUSH,
            TYPE_RADIALGRADIENTBRUSH,
            TYPE_IMAGEBRUSH,
            TYPE_DRAWINGBRUSH,
            TYPE_VISUALBRUSH,
            TYPE_BITMAPCACHEBRUSH,
            TYPE_DASHSTYLE,
            TYPE_PEN,
            TYPE_GEOMETRY,
            TYPE_LINEGEOMETRY,
            TYPE_RECTANGLEGEOMETRY,
            TYPE_ELLIPSEGEOMETRY,
            TYPE_GEOMETRYGROUP,
            TYPE_COMBINEDGEOMETRY,
            TYPE_PATHGEOMETRY,
            TYPE_TRANSFORM,
            TYPE_TRANSLATETRANSFORM,
            TYPE_SCALETRANSFORM,
            TYPE_SKEWTRANSFORM,
            TYPE_ROTATETRANSFORM,
            TYPE_MATRIXTRANSFORM,
            TYPE_TRANSFORMGROUP,
            TYPE_GUIDELINESET,
            TYPE_DRAWING,
            TYPE_GEOMETRYDRAWING,
            TYPE_GLYPHRUNDRAWING,
            TYPE_IMAGEDRAWING,
            TYPE_VIDEODRAWING,
            TYPE_DRAWINGGROUP,
            TYPE_DRAWINGIMAGE,
            TYPE_BITMAPCACHE,
            TYPE_DOUBLEBUFFEREDBITMAP,
            TYPE_D3DIMAGE
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct ResourceHandle
        {
            public static readonly ResourceHandle Null = new(0);
            private readonly uint _handle;

            public ResourceHandle(uint handle)
            {
                _handle = handle;
            }

            public bool IsNull => _handle == 0;

            public static implicit operator bool(ResourceHandle h)
            {
                return h._handle != 0;
            }

            public static explicit operator uint(ResourceHandle h)
            {
                return h._handle;
            }

            public static explicit operator ResourceHandle(uint h)
            {
                return new ResourceHandle(h);
            }

            public static bool operator ==(ResourceHandle a, ResourceHandle b)
            {
                return a._handle == b._handle;
            }

            public static bool operator !=(ResourceHandle a, ResourceHandle b)
            {
                return a._handle != b._handle;
            }

            public override bool Equals(object? obj)
            {
                return obj is ResourceHandle other && _handle == other._handle;
            }

            public override int GetHashCode()
            {
                return (int)_handle;
            }
        }

        internal struct Resource
        {
            private ResourceHandle _handle;
            public ResourceHandle Handle => _handle;

            public bool CreateOrAddRefOnChannel(Channel channel, ResourceType type)
            {
                if (_handle.IsNull)
                {
                    _handle = new ResourceHandle(1);
                    return true;
                }

                return false;
            }

            public bool CreateOrAddRefOnChannel(object instance, Channel channel, ResourceType type)
            {
                return CreateOrAddRefOnChannel(channel, type);
            }

            public bool ReleaseOnChannel(Channel channel)
            {
                return true;
            }

            public bool IsOnChannel(Channel channel)
            {
                return !_handle.IsNull;
            }
        }

        internal interface IResource
        {
            ResourceHandle AddRefOnChannel(Channel channel);
            void ReleaseOnChannel(Channel channel);
            ResourceHandle GetHandle(Channel channel);
            int GetChannelCount();
            Channel GetChannel(int index);

            ResourceHandle Get3DHandle(Channel channel)
            {
                return ResourceHandle.Null;
            }

            void RemoveChildFromParent(IResource parent, Channel channel);
        }

        internal interface IResources
        {
        }

        internal sealed class Channel
        {
            public Channel(Channel referenceChannel, bool isOutOfBand, IntPtr pConnection, bool isSynchronous)
            {
                IsOutOfBandChannel = isOutOfBand;
                IsSynchronous = isSynchronous;
            }

            public bool IsConnected => false;
            public bool IsSynchronous { get; }

            public bool IsOutOfBandChannel { get; }

            public ChannelMarshalType MarshalType => ChannelMarshalType.ChannelMarshalTypeSameThread;

            public bool CreateOrAddRefOnChannel(object instance, ref ResourceHandle handle, ResourceType resourceType)
            {
                if (handle.IsNull)
                {
                    handle = new ResourceHandle(1);
                    return true;
                }

                return false;
            }

            public bool ReleaseOnChannel(ResourceHandle handle)
            {
                return true;
            }

            public bool DuplicateHandle(ResourceHandle sourceHandle, Channel targetChannel,
                out ResourceHandle targetHandle)
            {
                targetHandle = sourceHandle;
                return true;
            }

            public void SendCommand(byte* pbCommand, int cbSize)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.SendCommand");
            }

            public void SendCommand(byte* pbCommand, int cbSize, bool sendInSeparateBatch)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.SendCommand");
            }

            public void SendCommandBitmapSource(ResourceHandle hBitmap, SafeMILHandle source)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.SendCommandBitmapSource");
            }

            public void SendCommandMedia(ResourceHandle hMedia, SafeMediaHandle player, bool notify)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.SendCommandMedia");
            }

            public void BeginCommand(byte* pbCommand, int cbSize, int cbExtra)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.BeginCommand");
            }

            public void AppendCommandData(byte* pbData, int cbSize)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.AppendCommandData");
            }

            public void EndCommand()
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.EndCommand");
            }

            public void CloseBatch()
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.CloseBatch");
            }

            public void Commit()
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.Commit");
            }

            public void SyncFlush()
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.SyncFlush");
            }

            public void Close()
            {
            }

            public void Present()
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.Present");
            }

            public void MarshalOutOfBandCommand(byte* pbCommand, int cbSize)
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.MarshalOutOfBandCommand");
            }

            public bool PeekNextMessage(out MilMessage.Message message)
            {
                message = default;
                return false;
            }

            public void WaitForNextMessage()
            {
                MS.Win32.VeloraStubTrace.WarnOnce("Channel.WaitForNextMessage");
            }

            public void SetNotificationWindow(IntPtr hwnd, WindowMessage message)
            {
            }
        }

        internal struct ChannelSet
        {
            public Channel Channel;
            public Channel OutOfBandChannel;
        }

        internal struct MultiChannelResource
        {
            public ResourceHandle CreateOrAddRefOnChannel(object instance, Channel channel, ResourceType type)
            {
                return new ResourceHandle(1);
            }

            public bool ReleaseOnChannel(Channel channel)
            {
                return true;
            }

            public ResourceHandle GetHandle(Channel channel)
            {
                return ResourceHandle.Null;
            }

            public bool IsOnChannel(Channel channel)
            {
                return false;
            }

            public bool IsOnAnyChannel => false;

            public int GetChannelCount()
            {
                return 0;
            }

            public uint GetRefCountOnChannel(Channel channel)
            {
                return 0;
            }

            public Channel? GetChannel(int index)
            {
                return null;
            }

            public ResourceHandle DuplicateHandle(Channel sourceChannel, Channel targetChannel)
            {
                return ResourceHandle.Null;
            }
        }

        internal struct ShareableDUCEMultiChannelResource
        {
            public MultiChannelResource _duceResource;
        }

        internal struct Map
        {
            public bool IsEmpty()
            {
                return true;
            }

            public int Count()
            {
                return 0;
            }

            public object? Get(object key)
            {
                return null;
            }

            public bool Set(object key, ResourceHandle handle)
            {
                return true;
            }

            public bool Remove(object key)
            {
                return true;
            }

            public object? GetKey(int index)
            {
                return null;
            }

            public ResourceHandle GetValue(int index)
            {
                return ResourceHandle.Null;
            }
        }

        internal struct Map<TValue>
        {
            public bool IsEmpty()
            {
                return true;
            }

            public int Count()
            {
                return 0;
            }

            public bool TryGetValue(object key, [MaybeNullWhen(false)] out TValue value)
            {
                value = default;
                return false;
            }

            public void Set(object key, TValue value)
            {
            }

            public bool Remove(object key)
            {
                return true;
            }

            public object? GetKey(int index)
            {
                return null;
            }

            public TValue? GetValue(int index)
            {
                return default;
            }
        }

        internal static class ETWEvent
        {
            public static void RaiseEvent(ResourceHandle hEtwEvent, uint id, Channel channel)
            {
            }
        }

        internal static class CompositionNode
        {
            public static void SetTransform(ResourceHandle hCompositionNode, ResourceHandle hTransform, Channel channel)
            {
            }

            public static void SetEffect(ResourceHandle hCompositionNode, ResourceHandle hEffect, Channel channel)
            {
            }

            public static void SetCacheMode(ResourceHandle hCompositionNode, ResourceHandle hCacheMode, Channel channel)
            {
            }

            public static void SetOffset(ResourceHandle hCompositionNode, double offsetX, double offsetY,
                Channel channel)
            {
            }

            public static void SetBounds(ResourceHandle hCompositionNode, Rect bounds, Channel channel)
            {
            }

            public static void SetClip(ResourceHandle hCompositionNode, ResourceHandle hClip, Channel channel)
            {
            }

            public static void SetScrollableAreaClip(ResourceHandle hCompositionNode, Rect? clip, Channel channel)
            {
            }

            public static void SetContent(ResourceHandle hCompositionNode, ResourceHandle hContent, Channel channel)
            {
            }

            public static void SetAlpha(ResourceHandle hCompositionNode, double alpha, Channel channel)
            {
            }

            public static void SetAlphaMask(ResourceHandle hCompositionNode, ResourceHandle hAlphaMask, Channel channel)
            {
            }

            public static void SetRenderOptions(ResourceHandle hCompositionNode, MilRenderOptions renderOptions,
                Channel channel)
            {
            }

            public static void SetEdgeMode(ResourceHandle hCompositionNode, EdgeMode edgeMode, Channel channel)
            {
            }

            public static void SetBitmapScalingMode(ResourceHandle hCompositionNode, BitmapScalingMode mode,
                Channel channel)
            {
            }

            public static void SetClearTypeHint(ResourceHandle hCompositionNode, ClearTypeHint hint, Channel channel)
            {
            }

            public static void SetRenderingMode(ResourceHandle hCompositionNode, ClearTypeHint hint, Channel channel)
            {
            }

            public static void SetTextRenderingMode(ResourceHandle hCompositionNode, TextRenderingMode mode,
                Channel channel)
            {
            }

            public static void SetTextHintingMode(ResourceHandle hCompositionNode, TextHintingMode mode,
                Channel channel)
            {
            }

            public static void SetGuidelineCollection(ResourceHandle hCompositionNode, DoubleCollection xGuidelines,
                DoubleCollection yGuidelines, Channel channel)
            {
            }

            public static void InsertChildAt(ResourceHandle hCompositionNode, ResourceHandle hChild, uint iPosition,
                Channel channel)
            {
            }

            public static void RemoveChild(ResourceHandle hCompositionNode, ResourceHandle hChild, Channel channel)
            {
            }

            public static void RemoveAllChildren(ResourceHandle hCompositionNode, Channel channel)
            {
            }

            public static void SetFlags(ResourceHandle hCompositionNode, bool isVisible, uint flags, Channel channel)
            {
            }
        }

        internal static class Visual3DNode
        {
            public static void SetContent(ResourceHandle hNode, ResourceHandle hContent, Channel channel)
            {
            }

            public static void SetTransform(ResourceHandle hNode, ResourceHandle hTransform, Channel channel)
            {
            }

            public static void InsertChildAt(ResourceHandle hNode, ResourceHandle hChild, uint iPosition,
                Channel channel)
            {
            }

            public static void RemoveChild(ResourceHandle hNode, ResourceHandle hChild, Channel channel)
            {
            }

            public static void RemoveAllChildren(ResourceHandle hNode, Channel channel)
            {
            }
        }

        internal static class Viewport3DVisualNode
        {
            public static void SetCamera(ResourceHandle hNode, ResourceHandle hCamera, Channel channel)
            {
            }

            public static void SetViewport(ResourceHandle hNode, Rect viewport, Channel channel)
            {
            }

            public static void Set3DChild(ResourceHandle hNode, ResourceHandle hChild, Channel channel)
            {
            }
        }

        internal static class CompositionTarget
        {
            public static void HwndInitialize(ResourceHandle hCompositionTarget, IntPtr hwnd, int width, int height,
                bool softwareOnly, int dpiAwarenessContext, Channel channel)
            {
            }

            public static void HwndInitialize(ResourceHandle hCompositionTarget, IntPtr hwnd, int width, int height,
                bool softwareOnly, int dpiAwarenessContext, DpiScale2 dpi, Channel channel)
            {
            }

            public static void HwndInitialize(ResourceHandle hCompositionTarget, IntPtr hwnd, int width, int height,
                bool softwareOnly, int dpiAwarenessContext, Channel channel, bool enableDpiAwareness)
            {
            }

            public static void PrintInitialize(ResourceHandle hCompositionTarget, IntPtr pRenderTarget, int width,
                int height, Channel channel)
            {
            }

            public static void ProcessDpiAwareness(ResourceHandle hCompositionTarget, bool isProcessDpiAware,
                Channel channel)
            {
            }

            public static void ProcessDpiChanged(ResourceHandle hCompositionTarget, DpiScale dpi, Channel channel)
            {
            }

            public static void ProcessDpiChanged(ResourceHandle hCompositionTarget, DpiScale2 dpi, bool afterParent,
                Channel channel)
            {
            }

            public static void SetRoot(ResourceHandle hCompositionTarget, ResourceHandle hRoot, Channel channel)
            {
            }

            public static void SetClearColor(ResourceHandle hCompositionTarget, Color color, Channel channel)
            {
            }

            public static void SetRenderingMode(ResourceHandle hCompositionTarget, MILRTInitializationFlags flags,
                Channel channel)
            {
            }

            public static void Invalidate(ResourceHandle hCompositionTarget, Rect rect, Channel channel)
            {
            }

            public static void Invalidate(ResourceHandle hCompositionTarget, ref NativeMethods.RECT rect,
                Channel channel)
            {
            }

            public static void UpdateWindowSettings(ResourceHandle hCompositionTarget, NativeMethods.RECT windowRect,
                Color colorKey, float constantAlpha, MILWindowLayerType windowLayerType,
                MILTransparencyFlags transparencyFlags, bool isChild, bool isRTL, bool renderingEnabled,
                int disableCookie, Channel channel)
            {
            }
        }

        internal static class MilMessage
        {
            internal enum Type
            {
                Invalid = 0,
                SyncFlushReply = 1,
                Caps = 4,
                PartitionIsZombie = 6,
                SyncModeStatus = 9,
                Presented = 10,
                BadPixelShader = 14
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct Message
            {
                public Type Type;
                public int Reserved;
                public CapsData Caps;
                public PresentedData Presented;
                public SyncModeStatusData SyncModeStatus;
                public HRESULTFailureData HRESULTFailure;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct CapsData
            {
                public int Tier;
                public MilGraphicsAccelerationCaps Caps;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct PresentedData
            {
                public long PresentationTime;
                public int RefreshRate;
                public MIL_PRESENTATION_RESULTS PresentationResults;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct SyncModeStatusData
            {
                public int Enabled;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct HRESULTFailureData
            {
                public int HRESULT;

                public int HRESULTFailureCode
                {
                    readonly get => HRESULT;
                    set => HRESULT = value;
                }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MIL_GRADIENTSTOP
        {
            public double Position;
            public MilColorF Color;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SOLIDCOLORBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public MilColorF Color;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public ResourceHandle hColorAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_LINEARGRADIENTBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public Point StartPoint;
            public Point EndPoint;
            public ColorInterpolationMode ColorInterpolationMode;
            public GradientSpreadMethod SpreadMethod;
            public BrushMappingMode MappingMode;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public ResourceHandle hStartPointAnimations;
            public ResourceHandle hEndPointAnimations;
            public uint GradientStopsSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_RADIALGRADIENTBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public Point Center;
            public Point GradientOrigin;
            public double RadiusX;
            public double RadiusY;
            public ColorInterpolationMode ColorInterpolationMode;
            public GradientSpreadMethod SpreadMethod;
            public BrushMappingMode MappingMode;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public ResourceHandle hCenterAnimations;
            public ResourceHandle hRadiusXAnimations;
            public ResourceHandle hRadiusYAnimations;
            public ResourceHandle hGradientOriginAnimations;
            public uint GradientStopsSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_IMAGEBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public Rect Viewport;
            public Rect Viewbox;
            public double CacheInvalidationThresholdMinimum;
            public double CacheInvalidationThresholdMaximum;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public BrushMappingMode ViewportUnits;
            public BrushMappingMode ViewboxUnits;
            public ResourceHandle hViewportAnimations;
            public ResourceHandle hViewboxAnimations;
            public Stretch Stretch;
            public TileMode TileMode;
            public AlignmentX AlignmentX;
            public AlignmentY AlignmentY;
            public CachingHint CachingHint;
            public ResourceHandle hImageSource;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DRAWINGBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public Rect Viewport;
            public Rect Viewbox;
            public double CacheInvalidationThresholdMinimum;
            public double CacheInvalidationThresholdMaximum;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public BrushMappingMode ViewportUnits;
            public BrushMappingMode ViewboxUnits;
            public ResourceHandle hViewportAnimations;
            public ResourceHandle hViewboxAnimations;
            public Stretch Stretch;
            public TileMode TileMode;
            public AlignmentX AlignmentX;
            public AlignmentY AlignmentY;
            public CachingHint CachingHint;
            public ResourceHandle hDrawing;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_VISUALBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public Rect Viewport;
            public Rect Viewbox;
            public double CacheInvalidationThresholdMinimum;
            public double CacheInvalidationThresholdMaximum;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public BrushMappingMode ViewportUnits;
            public BrushMappingMode ViewboxUnits;
            public ResourceHandle hViewportAnimations;
            public ResourceHandle hViewboxAnimations;
            public Stretch Stretch;
            public TileMode TileMode;
            public AlignmentX AlignmentX;
            public AlignmentY AlignmentY;
            public CachingHint CachingHint;
            public ResourceHandle hVisual;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_BITMAPCACHEBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
            public ResourceHandle hBitmapCache;
            public ResourceHandle hInternalTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_IMPLICITINPUTBRUSH
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hTransform;
            public ResourceHandle hRelativeTransform;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DASHSTYLE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Offset;
            public ResourceHandle hOffsetAnimations;
            public uint DashesSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PEN
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Thickness;
            public double MiterLimit;
            public ResourceHandle hBrush;
            public ResourceHandle hThicknessAnimations;
            public PenLineCap StartLineCap;
            public PenLineCap EndLineCap;
            public PenLineCap DashCap;
            public PenLineJoin LineJoin;
            public ResourceHandle hDashStyle;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_LINEGEOMETRY
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Point StartPoint;
            public Point EndPoint;
            public ResourceHandle hTransform;
            public ResourceHandle hStartPointAnimations;
            public ResourceHandle hEndPointAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_RECTANGLEGEOMETRY
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Rect Rect;
            public double RadiusX;
            public double RadiusY;
            public ResourceHandle hTransform;
            public ResourceHandle hRadiusXAnimations;
            public ResourceHandle hRadiusYAnimations;
            public ResourceHandle hRectAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_ELLIPSEGEOMETRY
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Point Center;
            public double RadiusX;
            public double RadiusY;
            public ResourceHandle hTransform;
            public ResourceHandle hRadiusXAnimations;
            public ResourceHandle hRadiusYAnimations;
            public ResourceHandle hCenterAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GEOMETRYGROUP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hTransform;
            public FillRule FillRule;
            public uint ChildrenSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_COMBINEDGEOMETRY
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hTransform;
            public GeometryCombineMode GeometryCombineMode;
            public ResourceHandle hGeometry1;
            public ResourceHandle hGeometry2;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PATHGEOMETRY
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hTransform;
            public FillRule FillRule;
            public uint FiguresSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_TRANSLATETRANSFORM
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double X;
            public double Y;
            public ResourceHandle hXAnimations;
            public ResourceHandle hYAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SCALETRANSFORM
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double ScaleX;
            public double ScaleY;
            public double CenterX;
            public double CenterY;
            public ResourceHandle hScaleXAnimations;
            public ResourceHandle hScaleYAnimations;
            public ResourceHandle hCenterXAnimations;
            public ResourceHandle hCenterYAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SKEWTRANSFORM
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double AngleX;
            public double AngleY;
            public double CenterX;
            public double CenterY;
            public ResourceHandle hAngleXAnimations;
            public ResourceHandle hAngleYAnimations;
            public ResourceHandle hCenterXAnimations;
            public ResourceHandle hCenterYAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_ROTATETRANSFORM
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Angle;
            public double CenterX;
            public double CenterY;
            public ResourceHandle hAngleAnimations;
            public ResourceHandle hCenterXAnimations;
            public ResourceHandle hCenterYAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MATRIXTRANSFORM
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilMatrix3x2D Matrix;
            public ResourceHandle hMatrixAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_TRANSFORMGROUP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint ChildrenSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GUIDELINESET
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint GuidelinesXSize;
            public uint GuidelinesYSize;
            public uint IsDynamic;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GEOMETRYDRAWING
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hBrush;
            public ResourceHandle hPen;
            public ResourceHandle hGeometry;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GLYPHRUNDRAWING
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hGlyphRun;
            public ResourceHandle hForegroundBrush;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_IMAGEDRAWING
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Rect Rect;
            public ResourceHandle hImageSource;
            public ResourceHandle hRectAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_VIDEODRAWING
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Rect Rect;
            public ResourceHandle hPlayer;
            public ResourceHandle hRectAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DRAWINGGROUP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Opacity;
            public ResourceHandle hClipGeometry;
            public ResourceHandle hOpacityMask;
            public ResourceHandle hTransform;
            public ResourceHandle hGuidelineSet;
            public ResourceHandle hOpacityAnimations;
            public EdgeMode EdgeMode;
            public BitmapScalingMode BitmapScalingMode;
            public BitmapScalingMode bitmapScalingMode;
            public ClearTypeHint ClearTypeHint;
            public uint ChildrenSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DRAWINGIMAGE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hDrawing;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_BITMAPCACHE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double RenderAtScale;
            public uint SnapsToDevicePixels;
            public uint EnableClearType;
            public ResourceHandle hRenderAtScaleAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DOUBLEBUFFEREDBITMAP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint Width;
            public uint Height;
            public double DpiX;
            public double DpiY;
            public uint PixelFormat;
            public uint UseBackBuffer;
            public ulong SwDoubleBufferedBitmap;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DOUBLEBUFFEREDBITMAP_COPYFORWARD
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ulong CopyCompletedEvent;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_RENDERDATA
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint cbData;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GLYPHRUN_CREATE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ulong pIDWriteFont;
            public ushort GlyphRunFlags;
            public MilPoint2F Origin;
            public float MuSize;
            public Rect ManagedBounds;
            public ushort GlyphCount;
            public ushort BidiLevel;
            public uint HasSideways;
            public ushort RenderingMode;
            public ushort MeasuringMode;
            public ushort DWriteTextMeasuringMethod;
            public ushort GridFitMode;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_BITMAP_INVALIDATE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint UseDirtyRect;
            public NativeMethods.RECT DirtyRect;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_D3DIMAGE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ulong pInteropDeviceBitmap;
            public ulong pSoftwareBitmap;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_D3DIMAGE_PRESENT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ulong hEvent;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DOUBLERESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_COLORRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_POINTRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Point Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_RECTRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Rect Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SIZERESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public Size Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MATRIXRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilMatrix3x2D Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_POINT3DRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilPoint3F Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_VECTOR3DRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilPoint3F Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_QUATERNIONRESOURCE
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilQuaternionF Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_BLUREFFECT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double Radius;
            public KernelType KernelType;
            public RenderingBias RenderingBias;
            public ResourceHandle hRadiusAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DROPSHADOWEFFECT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double ShadowDepth;
            public double Direction;
            public double Opacity;
            public double BlurRadius;
            public MilColorF Color;
            public RenderingBias RenderingBias;
            public ResourceHandle hShadowDepthAnimations;
            public ResourceHandle hDirectionAnimations;
            public ResourceHandle hOpacityAnimations;
            public ResourceHandle hBlurRadiusAnimations;
            public ResourceHandle hColorAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SHADEREFFECT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double TopPadding;
            public double BottomPadding;
            public double LeftPadding;
            public double RightPadding;
            public ResourceHandle hPixelShader;
            public int DdxUvDdyUvRegisterIndex;
            public uint ShaderConstantFloatRegistersSize;
            public uint ShaderConstantIntRegistersSize;
            public uint ShaderConstantBoolRegistersSize;
            public uint DependencyPropertySamplerValuesSize;
            public uint DependencyPropertyFloatValuesSize;
            public uint DependencyPropertyIntValuesSize;
            public uint DependencyPropertyBoolValuesSize;
            public uint ShaderSamplerRegistrationInfoSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PIXELSHADER
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint PixelShaderBytecodeSize;
            public ShaderRenderMode ShaderRenderMode;
            public uint CompileSoftwareShader;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_TRANSLATETRANSFORM3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double offsetX;
            public double offsetY;
            public double offsetZ;
            public ResourceHandle hOffsetXAnimations;
            public ResourceHandle hOffsetYAnimations;
            public ResourceHandle hOffsetZAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SCALETRANSFORM3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double scaleX;
            public double scaleY;
            public double scaleZ;
            public double centerX;
            public double centerY;
            public double centerZ;
            public ResourceHandle hScaleXAnimations;
            public ResourceHandle hScaleYAnimations;
            public ResourceHandle hScaleZAnimations;
            public ResourceHandle hCenterXAnimations;
            public ResourceHandle hCenterYAnimations;
            public ResourceHandle hCenterZAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_ROTATETRANSFORM3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public double centerX;
            public double centerY;
            public double centerZ;
            public ResourceHandle hCenterXAnimations;
            public ResourceHandle hCenterYAnimations;
            public ResourceHandle hCenterZAnimations;
            public ResourceHandle hRotation;
            public ResourceHandle hrotation;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_AXISANGLEROTATION3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilPoint3F axis;
            public double angle;
            public ResourceHandle hAxisAnimations;
            public ResourceHandle hAngleAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_QUATERNIONROTATION3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilQuaternionF quaternion;
            public ResourceHandle hQuaternionAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MATRIXTRANSFORM3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public D3DMATRIX matrix;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_TRANSFORM3DGROUP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint ChildrenSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PERSPECTIVECAMERA
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilPoint3F position;
            public MilPoint3F lookDirection;
            public MilPoint3F upDirection;
            public double nearPlaneDistance;
            public double farPlaneDistance;
            public double fieldOfView;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hPositionAnimations;
            public ResourceHandle hLookDirectionAnimations;
            public ResourceHandle hUpDirectionAnimations;
            public ResourceHandle hNearPlaneDistanceAnimations;
            public ResourceHandle hFarPlaneDistanceAnimations;
            public ResourceHandle hFieldOfViewAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_ORTHOGRAPHICCAMEA
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilPoint3F position;
            public MilPoint3F lookDirection;
            public MilPoint3F upDirection;
            public double nearPlaneDistance;
            public double farPlaneDistance;
            public double width;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hPositionAnimations;
            public ResourceHandle hLookDirectionAnimations;
            public ResourceHandle hUpDirectionAnimations;
            public ResourceHandle hNearPlaneDistanceAnimations;
            public ResourceHandle hFarPlaneDistanceAnimations;
            public ResourceHandle hWidthAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_ORTHOGRAPHICCAMERA
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilPoint3F position;
            public MilPoint3F lookDirection;
            public MilPoint3F upDirection;
            public double nearPlaneDistance;
            public double farPlaneDistance;
            public double width;
            public ResourceHandle htransform;
            public ResourceHandle hPositionAnimations;
            public ResourceHandle hLookDirectionAnimations;
            public ResourceHandle hUpDirectionAnimations;
            public ResourceHandle hNearPlaneDistanceAnimations;
            public ResourceHandle hFarPlaneDistanceAnimations;
            public ResourceHandle hWidthAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MATRIXCAMERA
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public D3DMATRIX viewMatrix;
            public D3DMATRIX projectionMatrix;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MODEL3DGROUP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public uint ChildrenSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_AMBIENTLIGHT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hColorAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DIRECTIONALLIGHT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public MilPoint3F direction;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hColorAnimations;
            public ResourceHandle hDirectionAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_POINTLIGHT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public MilPoint3F position;
            public double range;
            public double constantAttenuation;
            public double linearAttenuation;
            public double quadraticAttenuation;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hColorAnimations;
            public ResourceHandle hPositionAnimations;
            public ResourceHandle hRangeAnimations;
            public ResourceHandle hConstantAttenuationAnimations;
            public ResourceHandle hLinearAttenuationAnimations;
            public ResourceHandle hQuadraticAttenuationAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SPOTLIGHT
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public MilPoint3F position;
            public MilPoint3F direction;
            public double range;
            public double constantAttenuation;
            public double linearAttenuation;
            public double quadraticAttenuation;
            public double outerConeAngle;
            public double innerConeAngle;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hColorAnimations;
            public ResourceHandle hPositionAnimations;
            public ResourceHandle hDirectionAnimations;
            public ResourceHandle hRangeAnimations;
            public ResourceHandle hConstantAttenuationAnimations;
            public ResourceHandle hLinearAttenuationAnimations;
            public ResourceHandle hQuadraticAttenuationAnimations;
            public ResourceHandle hOuterConeAngleAnimations;
            public ResourceHandle hInnerConeAngleAnimations;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GEOMETRYMODEL3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public ResourceHandle hTransform;
            public ResourceHandle htransform;
            public ResourceHandle hGeometry;
            public ResourceHandle hgeometry;
            public ResourceHandle hMaterial;
            public ResourceHandle hmaterial;
            public ResourceHandle hBackMaterial;
            public ResourceHandle hbackMaterial;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MESHGEOMETRY3D
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint PositionsSize;
            public uint NormalsSize;
            public uint TextureCoordinatesSize;
            public uint TriangleIndicesSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_MATERIALGROUP
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public uint ChildrenSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_DIFFUSEMATERIAL
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public MilColorF ambientColor;
            public ResourceHandle hBrush;
            public ResourceHandle hbrush;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_SPECULARMATERIAL
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public double specularPower;
            public ResourceHandle hBrush;
            public ResourceHandle hbrush;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_EMISSIVEMATERIAL
        {
            public MILCMD Type;
            public ResourceHandle Handle;
            public MilColorF color;
            public ResourceHandle hBrush;
            public ResourceHandle hbrush;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PARTITION_REGISTERFORNOTIFICATIONS
        {
            public MILCMD Type;
            public uint Enable;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PARTITION_NOTIFYPRESENT
        {
            public MILCMD Type;
            public ulong FrameTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_PARTITION_SETVBLANKSYNCMODE
        {
            public MILCMD Type;
            public uint Enable;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_CHANNEL_REQUESTTIER
        {
            public MILCMD Type;
            public uint ReturnCommonMinimum;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MILCMD_GLYPHCACHE_SETCALLBACK
        {
            public MILCMD Type;
            public IntPtr pfnCallback;
        }
    }
}

#endif