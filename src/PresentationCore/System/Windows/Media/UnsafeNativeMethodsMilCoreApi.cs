// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  ABOUT THIS FILE:
//   -- This file contains native methods which are deemed NOT SAFE in the sense that any usage of them
//      must be carefully reviewed.   FXCop will flag callers of these for review.
//   -- These methods DO have the SuppressUnmanagedCodeSecurity attribute which means stalk walks for unmanaged
//      code will stop with the immediate caler.
//   -- Put methods in here when a stack walk is innappropriate due to performance concerns

using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Composition;
using System.Windows.Media.Imaging;
using Microsoft.Win32.SafeHandles;
using MS.Internal;

namespace MS.Win32.PresentationCore;

internal static class UnsafeNativeMethods
{
    internal static unsafe class MilCoreApi
    {
#if WPF_XPLAT
        internal static void EnterCompositionEngineLock()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!EnterCompositionEngineLock");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilCompositionEngine_EnterCompositionEngineLock")]
        internal static extern void EnterCompositionEngineLock();
#endif

#if WPF_XPLAT
        internal static void ExitCompositionEngineLock()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!ExitCompositionEngineLock");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilCompositionEngine_ExitCompositionEngineLock")]
        internal static extern void ExitCompositionEngineLock();
#endif

#if WPF_XPLAT
        internal static void EnterMediaSystemLock()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!EnterMediaSystemLock");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilCompositionEngine_EnterMediaSystemLock")]
        internal static extern void EnterMediaSystemLock();
#endif

#if WPF_XPLAT
        internal static void ExitMediaSystemLock()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!ExitMediaSystemLock");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilCompositionEngine_ExitMediaSystemLock")]
        internal static extern void ExitMediaSystemLock();
#endif

#if WPF_XPLAT
        internal static int MilVersionCheck(uint uiCallerMilSdkVersion)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilVersionCheck");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern int MilVersionCheck(
            uint uiCallerMilSdkVersion
         );
#endif

#if WPF_XPLAT
        internal static bool WgxConnection_ShouldForceSoftwareForGraphicsStreamClient()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!WgxConnection_ShouldForceSoftwareForGraphicsStreamClient");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern bool WgxConnection_ShouldForceSoftwareForGraphicsStreamClient();
#endif

#if WPF_XPLAT
        internal static int WgxConnection_Create(bool requestSynchronousTransport, out IntPtr ppConnection)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!WgxConnection_Create");
            ppConnection = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern int WgxConnection_Create(
        	bool requestSynchronousTransport,
				out IntPtr ppConnection);
#endif

#if WPF_XPLAT
        internal static int WgxConnection_Disconnect(IntPtr pTranspManager)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!WgxConnection_Disconnect");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern int WgxConnection_Disconnect(IntPtr pTranspManager);
#endif

#if WPF_XPLAT
        internal static int MILCreateStreamFromStreamDescriptor(ref StreamDescriptor pSD, out IntPtr ppStream)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MILCreateStreamFromStreamDescriptor");
            ppStream = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern int /* HRESULT */ MILCreateStreamFromStreamDescriptor(ref System.Windows.Media.StreamDescriptor pSD, out IntPtr ppStream);
#endif

#if WPF_XPLAT
        internal static void MilUtility_GetTileBrushMapping(D3DMATRIX* transform, D3DMATRIX* relativeTransform,
            Stretch stretch, AlignmentX alignmentX, AlignmentY alignmentY, BrushMappingMode viewPortUnits,
            BrushMappingMode viewBoxUnits, Rect* shapeFillBounds, Rect* contentBounds, ref Rect viewport,
            ref Rect viewbox, out D3DMATRIX contentToShape, out int brushIsEmpty)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilUtility_GetTileBrushMapping");
            contentToShape = default;
            brushIsEmpty = default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe void MilUtility_GetTileBrushMapping(
            D3DMATRIX* transform,
            D3DMATRIX* relativeTransform,
            Stretch stretch,
            AlignmentX alignmentX,
            AlignmentY alignmentY,
            BrushMappingMode viewPortUnits,
            BrushMappingMode viewBoxUnits,
            Rect* shapeFillBounds,
            Rect* contentBounds,
            ref Rect viewport,
            ref Rect viewbox,
            out D3DMATRIX contentToShape,
            out int brushIsEmpty
            );
#endif

#if WPF_XPLAT
        internal static int MilUtility_PathGeometryBounds(MIL_PEN_DATA* pPenData, double* pDashArray,
            MilMatrix3x2D* pWorldMatrix, FillRule fillRule, byte* pPathData, uint nSize, MilMatrix3x2D* pGeometryMatrix,
            double rTolerance, bool fRelative, bool fSkipHollows, MilRectD* pBounds)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilUtility_PathGeometryBounds");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilUtility_PathGeometryBounds(
            MIL_PEN_DATA *pPenData,
            double *pDashArray,
            MilMatrix3x2D* pWorldMatrix,
            FillRule fillRule,
            byte* pPathData,
            UInt32 nSize,
            MilMatrix3x2D* pGeometryMatrix,
            double rTolerance,
            bool fRelative,
            bool fSkipHollows,
            MilRectD* pBounds);
#endif

#if WPF_XPLAT
        internal static int MilUtility_PathGeometryCombine(MilMatrix3x2D* pMatrix, MilMatrix3x2D* pMatrix1,
            FillRule fillRule1, byte* pPathData1, uint nSize1, MilMatrix3x2D* pMatrix2, FillRule fillRule2,
            byte* pPathData2, uint nSize2, double rTolerance, bool fRelative,
            PathGeometry.AddFigureToListDelegate addFigureCallback, GeometryCombineMode combineMode,
            out FillRule resultFillRule)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilUtility_PathGeometryCombine");
            resultFillRule = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilUtility_PathGeometryCombine(
            MilMatrix3x2D* pMatrix,
            MilMatrix3x2D* pMatrix1,
            FillRule fillRule1,
            byte* pPathData1,
            UInt32 nSize1,
            MilMatrix3x2D* pMatrix2,
            FillRule fillRule2,
            byte* pPathData2,
            UInt32 nSize2,
            double rTolerance,
            bool fRelative,
            PathGeometry.AddFigureToListDelegate addFigureCallback,
            GeometryCombineMode combineMode,
            out FillRule resultFillRule);
#endif

#if WPF_XPLAT
        internal static int MilUtility_PathGeometryWiden(MIL_PEN_DATA* pPenData, double* pDashArray,
            MilMatrix3x2D* pMatrix, FillRule fillRule, byte* pPathData, uint nSize, double rTolerance, bool fRelative,
            PathGeometry.AddFigureToListDelegate addFigureCallback, out FillRule widenedFillRule)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilUtility_PathGeometryWiden");
            widenedFillRule = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilUtility_PathGeometryWiden(
            MIL_PEN_DATA *pPenData,
            double *pDashArray,
            MilMatrix3x2D* pMatrix,
            FillRule fillRule,
            byte* pPathData,
            UInt32 nSize,
            double rTolerance,
            bool fRelative,
            PathGeometry.AddFigureToListDelegate addFigureCallback,
            out FillRule widenedFillRule);
#endif

#if WPF_XPLAT
        internal static int MilUtility_PathGeometryOutline(MilMatrix3x2D* pMatrix, FillRule fillRule, byte* pPathData,
            uint nSize, double rTolerance, bool fRelative, PathGeometry.AddFigureToListDelegate addFigureCallback,
            out FillRule outlinedFillRule)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilUtility_PathGeometryOutline");
            outlinedFillRule = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilUtility_PathGeometryOutline(
            MilMatrix3x2D* pMatrix,
            FillRule fillRule,
            byte* pPathData,
            UInt32 nSize,
            double rTolerance,
            bool fRelative,
            PathGeometry.AddFigureToListDelegate addFigureCallback,
            out FillRule outlinedFillRule);
#endif

#if WPF_XPLAT
        internal static int MilUtility_PathGeometryFlatten(MilMatrix3x2D* pMatrix, FillRule fillRule, byte* pPathData,
            uint nSize, double rTolerance, bool fRelative, PathGeometry.AddFigureToListDelegate addFigureCallback,
            out FillRule resultFillRule)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilUtility_PathGeometryFlatten");
            resultFillRule = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilUtility_PathGeometryFlatten(
            MilMatrix3x2D* pMatrix,
            FillRule fillRule,
            byte* pPathData,
            UInt32 nSize,
            double rTolerance,
            bool fRelative,
            PathGeometry.AddFigureToListDelegate addFigureCallback,
            out FillRule resultFillRule);
#endif

#if WPF_XPLAT
        internal static int MilGlyphCache_BeginCommandAtRenderTime(IntPtr pMilSlaveGlyphCacheTarget, byte* pbData,
            uint cbSize, uint cbExtra)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilGlyphCache_BeginCommandAtRenderTime");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilGlyphCache_BeginCommandAtRenderTime(
            IntPtr pMilSlaveGlyphCacheTarget,
            byte* pbData,
            uint cbSize,
            uint cbExtra
            );
#endif

#if WPF_XPLAT
        internal static int MilGlyphCache_AppendCommandDataAtRenderTime(IntPtr pMilSlaveGlyphCacheTarget, byte* pbData,
            uint cbSize)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilGlyphCache_AppendCommandDataAtRenderTime");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilGlyphCache_AppendCommandDataAtRenderTime(
            IntPtr pMilSlaveGlyphCacheTarget,
            byte* pbData,
            uint cbSize
            );
#endif

#if WPF_XPLAT
        internal static int MilGlyphCache_EndCommandAtRenderTime(IntPtr pMilSlaveGlyphCacheTarget)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilGlyphCache_EndCommandAtRenderTime");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilGlyphCache_EndCommandAtRenderTime(
            IntPtr pMilSlaveGlyphCacheTarget
            );
#endif

#if WPF_XPLAT
        internal static int MilGlyphRun_SetGeometryAtRenderTime(IntPtr pMilGlyphRunTarget, byte* pCmd, uint cbCmd)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilGlyphRun_SetGeometryAtRenderTime");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilGlyphRun_SetGeometryAtRenderTime(
            IntPtr pMilGlyphRunTarget,
            byte* pCmd,
            uint cbCmd
            );
#endif

#if WPF_XPLAT
        internal static int MilGlyphRun_GetGlyphOutline(IntPtr pFontFace, ushort glyphIndex, bool sideways,
            double renderingEmSize, out byte* pPathGeometryData, out uint pSize, out FillRule pFillRule)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilGlyphRun_GetGlyphOutline");
            pPathGeometryData = default;
            pSize = default;
            pFillRule = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilGlyphRun_GetGlyphOutline(
            IntPtr pFontFace,
            ushort glyphIndex, 
            bool sideways, 
            double renderingEmSize,
            out byte* pPathGeometryData,
            out UInt32 pSize,
            out FillRule pFillRule
            );
#endif

#if WPF_XPLAT
        internal static int MilGlyphRun_ReleasePathGeometryData(byte* pPathGeometryData)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilGlyphRun_ReleasePathGeometryData");
            return default;
        }
#else
        [DllImport(DllImport.MilCore)]
        internal static extern unsafe int MilGlyphRun_ReleasePathGeometryData(
            byte* pPathGeometryData
            );
#endif

#if WPF_XPLAT
        internal static int MilCreateReversePInvokeWrapper(IntPtr pFcn, out IntPtr reversePInvokeWrapper)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilCreateReversePInvokeWrapper");
            reversePInvokeWrapper = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilCreateReversePInvokeWrapper")]
        internal static extern unsafe /*HRESULT*/ int MilCreateReversePInvokeWrapper(
            IntPtr pFcn, 
            out IntPtr reversePInvokeWrapper);
#endif

#if WPF_XPLAT
        internal static void MilReleasePInvokePtrBlocking(IntPtr reversePInvokeWrapper)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!MilReleasePInvokePtrBlocking");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilReleasePInvokePtrBlocking")]
        internal static extern unsafe void MilReleasePInvokePtrBlocking(
            IntPtr reversePInvokeWrapper);
#endif

#if WPF_XPLAT
        internal static void RenderOptions_ForceSoftwareRenderingModeForProcess(bool fForce)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!RenderOptions_ForceSoftwareRenderingModeForProcess");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "RenderOptions_ForceSoftwareRenderingModeForProcess")]
        internal static extern unsafe void RenderOptions_ForceSoftwareRenderingModeForProcess(
            bool fForce);
#endif

#if WPF_XPLAT
        internal static bool RenderOptions_IsSoftwareRenderingForcedForProcess()
        {
            VeloraWin32Trace.LogUnimplemented("milcore!RenderOptions_IsSoftwareRenderingForcedForProcess");
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "RenderOptions_IsSoftwareRenderingForcedForProcess")]
        internal static extern unsafe bool RenderOptions_IsSoftwareRenderingForcedForProcess();
#endif

#if WPF_XPLAT
        internal static void RenderOptions_EnableHardwareAccelerationInRdp(bool value)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!RenderOptions_EnableHardwareAccelerationInRdp");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "RenderOptions_EnableHardwareAccelerationInRdp")]
        internal static extern unsafe void RenderOptions_EnableHardwareAccelerationInRdp(bool value);
#endif

#if WPF_XPLAT
        internal static void WpfGfx_SetDisableBoundsCheckProtection(bool value)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!WpfGfx_SetDisableBoundsCheckProtection");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "WpfGfx_SetDisableBoundsCheckProtection")]
        internal static extern unsafe void WpfGfx_SetDisableBoundsCheckProtection(bool value);
#endif

#if WPF_XPLAT
        internal static int CreateCWICWrapperBitmap(BitmapSourceSafeMILHandle pIWICBitmapSource,
            out BitmapSourceSafeMILHandle pCWICWrapperBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!CreateCWICWrapperBitmap");
            pCWICWrapperBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MilResource_CreateCWICWrapperBitmap")]
        internal static extern unsafe int /* HRESULT */ CreateCWICWrapperBitmap(
            BitmapSourceSafeMILHandle /* IWICBitmapSource */ pIWICBitmapSource,
            out BitmapSourceSafeMILHandle /* CWICWrapperBitmap as IWICBitmapSource */ pCWICWrapperBitmap);
#endif
    }

    internal static class WICComponentInfo
    {
#if WPF_XPLAT
        internal static int GetCLSID(SafeMILHandle THIS_PTR, out Guid pclsid)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetCLSID");
            pclsid = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentInfo_GetCLSID_Proxy")]
        internal static extern int /* HRESULT */ GetCLSID(
            System.Windows.Media.SafeMILHandle /* IWICComponentInfo */ THIS_PTR,
            out Guid pclsid);
#endif

#if WPF_XPLAT
        internal static int GetAuthor(SafeMILHandle THIS_PTR, uint cchAuthor, StringBuilder wzAuthor,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetAuthor");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentInfo_GetAuthor_Proxy")]
        internal static extern int /* HRESULT */ GetAuthor(
            System.Windows.Media.SafeMILHandle /* IWICComponentInfo */ THIS_PTR,
            UInt32 cchAuthor,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzAuthor,
            out UInt32 pcchActual);
#endif

#if WPF_XPLAT
        internal static int GetVersion(SafeMILHandle THIS_PTR, uint cchVersion, StringBuilder wzVersion,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetVersion");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentInfo_GetVersion_Proxy")]
        internal static extern int /* HRESULT */ GetVersion(
            System.Windows.Media.SafeMILHandle /* IWICComponentInfo */ THIS_PTR,
            UInt32 cchVersion,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzVersion,
            out UInt32 pcchActual);
#endif

#if WPF_XPLAT
        internal static int GetSpecVersion(SafeMILHandle THIS_PTR, uint cchSpecVersion, StringBuilder wzSpecVersion,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetSpecVersion");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentInfo_GetSpecVersion_Proxy")]
        internal static extern int /* HRESULT */ GetSpecVersion(
            System.Windows.Media.SafeMILHandle /* IWICComponentInfo */ THIS_PTR,
            UInt32 cchSpecVersion,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzSpecVersion,
            out UInt32 pcchActual);
#endif

#if WPF_XPLAT
        internal static int GetFriendlyName(SafeMILHandle THIS_PTR, uint cchFriendlyName, StringBuilder wzFriendlyName,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetFriendlyName");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentInfo_GetFriendlyName_Proxy")]
        internal static extern int /* HRESULT */ GetFriendlyName(
            System.Windows.Media.SafeMILHandle /* IWICComponentInfo */ THIS_PTR,
            UInt32 cchFriendlyName,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzFriendlyName,
            out UInt32 pcchActual);
#endif
    }

    internal static class WICBitmapCodecInfo
    {
#if WPF_XPLAT
        internal static int GetContainerFormat(SafeMILHandle THIS_PTR, out Guid pguidContainerFormat)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetContainerFormat");
            pguidContainerFormat = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_GetContainerFormat_Proxy")]
        internal static extern int /* HRESULT */ GetContainerFormat(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            out Guid pguidContainerFormat);
#endif

#if WPF_XPLAT
        internal static int GetDeviceManufacturer(SafeMILHandle THIS_PTR, uint cchDeviceManufacturer,
            StringBuilder wzDeviceManufacturer, out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetDeviceManufacturer");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_GetDeviceManufacturer_Proxy")]
        internal static extern int /* HRESULT */ GetDeviceManufacturer(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            UInt32 cchDeviceManufacturer,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzDeviceManufacturer,
            out UInt32 pcchActual
            );
#endif

#if WPF_XPLAT
        internal static int GetDeviceModels(SafeMILHandle THIS_PTR, uint cchDeviceModels, StringBuilder wzDeviceModels,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetDeviceModels");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_GetDeviceModels_Proxy")]
        internal static extern int /* HRESULT */ GetDeviceModels(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            UInt32 cchDeviceModels,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzDeviceModels,
            out UInt32 pcchActual
            );
#endif

#if WPF_XPLAT
        internal static int GetMimeTypes(SafeMILHandle THIS_PTR, uint cchMimeTypes, StringBuilder wzMimeTypes,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMimeTypes");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_GetMimeTypes_Proxy")]
        internal static extern int /* HRESULT */ GetMimeTypes(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            UInt32 cchMimeTypes,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzMimeTypes,
            out UInt32 pcchActual
            );
#endif

#if WPF_XPLAT
        internal static int GetFileExtensions(SafeMILHandle THIS_PTR, uint cchFileExtensions,
            StringBuilder wzFileExtensions, out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetFileExtensions");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_GetFileExtensions_Proxy")]
        internal static extern int /* HRESULT */ GetFileExtensions(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            UInt32 cchFileExtensions,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzFileExtensions,
            out UInt32 pcchActual
            );
#endif

#if WPF_XPLAT
        internal static int DoesSupportAnimation(SafeMILHandle THIS_PTR, out bool pfSupportAnimation)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!DoesSupportAnimation");
            pfSupportAnimation = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_DoesSupportAnimation_Proxy")]
        internal static extern int /* HRESULT */ DoesSupportAnimation(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            out bool pfSupportAnimation
            );
#endif

#if WPF_XPLAT
        internal static int DoesSupportLossless(SafeMILHandle THIS_PTR, out bool pfSupportLossless)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!DoesSupportLossless");
            pfSupportLossless = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_DoesSupportLossless_Proxy")]
        internal static extern int /* HRESULT */ DoesSupportLossless(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            out bool pfSupportLossless
            );
#endif

#if WPF_XPLAT
        internal static int DoesSupportMultiframe(SafeMILHandle THIS_PTR, out bool pfSupportMultiframe)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!DoesSupportMultiframe");
            pfSupportMultiframe = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapCodecInfo_DoesSupportMultiframe_Proxy")]
        internal static extern int /* HRESULT */ DoesSupportMultiframe(
            System.Windows.Media.SafeMILHandle /* IWICBitmapCodecInfo */ THIS_PTR,
            out bool pfSupportMultiframe
            );
#endif
    }

    internal static class WICMetadataQueryReader
    {
#if WPF_XPLAT
        internal static int GetContainerFormat(SafeMILHandle THIS_PTR, out Guid pguidContainerFormat)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetContainerFormat");
            pguidContainerFormat = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryReader_GetContainerFormat_Proxy")]
        internal static extern int /* HRESULT */ GetContainerFormat(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryReader */ THIS_PTR,
            out Guid pguidContainerFormat);
#endif

#if WPF_XPLAT
        internal static int GetLocation(SafeMILHandle THIS_PTR, uint cchLocation, StringBuilder wzNamespace,
            out uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetLocation");
            pcchActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryReader_GetLocation_Proxy")]
        internal static extern int /* HRESULT */ GetLocation(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryReader */ THIS_PTR,
            UInt32 cchLocation,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzNamespace,
            out UInt32 pcchActual
            );
#endif

#if WPF_XPLAT
        internal static int GetMetadataByName(SafeMILHandle THIS_PTR, string wzName, ref PROPVARIANT propValue)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMetadataByName");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryReader_GetMetadataByName_Proxy")]
        internal static extern int /* HRESULT */ GetMetadataByName(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryReader */ THIS_PTR,
            [MarshalAs(UnmanagedType.LPWStr)] String wzName,
            ref System.Windows.Media.Imaging.PROPVARIANT propValue
            );
#endif

#if WPF_XPLAT
        internal static int ContainsMetadataByName(SafeMILHandle THIS_PTR, string wzName, IntPtr propVar)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!ContainsMetadataByName");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryReader_GetMetadataByName_Proxy")]
        internal static extern int /* HRESULT */ ContainsMetadataByName(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryReader */ THIS_PTR,
            [MarshalAs(UnmanagedType.LPWStr)] String wzName,
            IntPtr propVar
            );
#endif

#if WPF_XPLAT
        internal static int GetEnumerator(SafeMILHandle THIS_PTR, out SafeMILHandle enumString)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetEnumerator");
            enumString = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryReader_GetEnumerator_Proxy")]
        internal static extern int /* HRESULT */ GetEnumerator(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryReader */ THIS_PTR,
            out System.Windows.Media.SafeMILHandle /* IEnumString */ enumString
            );
#endif
    }

    internal static class WICMetadataQueryWriter
    {
#if WPF_XPLAT
        internal static int SetMetadataByName(SafeMILHandle THIS_PTR, string wzName, ref PROPVARIANT propValue)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetMetadataByName");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryWriter_SetMetadataByName_Proxy")]
        internal static extern int /* HRESULT */ SetMetadataByName(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryWriter */ THIS_PTR,
            [MarshalAs(UnmanagedType.LPWStr)] String wzName,
            ref System.Windows.Media.Imaging.PROPVARIANT propValue
            );
#endif

#if WPF_XPLAT
        internal static int RemoveMetadataByName(SafeMILHandle THIS_PTR, string wzName)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!RemoveMetadataByName");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataQueryWriter_RemoveMetadataByName_Proxy")]
        internal static extern int /* HRESULT */ RemoveMetadataByName(
            System.Windows.Media.SafeMILHandle /* IWICMetadataQueryWriter */ THIS_PTR,
            [MarshalAs(UnmanagedType.LPWStr)] String wzName
            );
#endif
    }

    internal static class WICFastMetadataEncoder
    {
#if WPF_XPLAT
        internal static int Commit(SafeMILHandle THIS_PTR)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Commit");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICFastMetadataEncoder_Commit_Proxy")]
        internal static extern int /* HRESULT */ Commit(
            System.Windows.Media.SafeMILHandle /* IWICFastMetadataEncoder */ THIS_PTR
            );
#endif

#if WPF_XPLAT
        internal static int GetMetadataQueryWriter(SafeMILHandle THIS_PTR, out SafeMILHandle ppIQueryWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMetadataQueryWriter");
            ppIQueryWriter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICFastMetadataEncoder_GetMetadataQueryWriter_Proxy")]
        internal static extern int /* HRESULT */ GetMetadataQueryWriter(
            System.Windows.Media.SafeMILHandle /* IWICFastMetadataEncoder */ THIS_PTR,
            out SafeMILHandle /* IWICMetadataQueryWriter */ ppIQueryWriter
            );
#endif
    }

    internal static class EnumString
    {
#if WPF_XPLAT
        internal static int Next(SafeMILHandle THIS_PTR, int celt, ref IntPtr rgElt, ref int pceltFetched)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Next");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IEnumString_Next_WIC_Proxy")]
        internal static extern int /* HRESULT */ Next(
            System.Windows.Media.SafeMILHandle /* IEnumString */ THIS_PTR,
            Int32 celt,
            ref IntPtr rgElt,
            ref Int32 pceltFetched
            );
#endif

#if WPF_XPLAT
        internal static int Reset(SafeMILHandle THIS_PTR)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Reset");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IEnumString_Reset_WIC_Proxy")]
        internal static extern int /* HRESULT */ Reset(
            System.Windows.Media.SafeMILHandle /* IEnumString */ THIS_PTR
            );
#endif
    }

    internal static class IPropertyBag2
    {
#if WPF_XPLAT
        internal static int Write(SafeMILHandle THIS_PTR, uint cProperties, ref PROPBAG2 propBag,
            ref PROPVARIANT propValue)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Write");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IPropertyBag2_Write_Proxy")]
        internal static extern int /* HRESULT */ Write(
            System.Windows.Media.SafeMILHandle /* IPropertyBag2 */ THIS_PTR,
            UInt32 cProperties,
            ref System.Windows.Media.Imaging.PROPBAG2 propBag,
            ref System.Windows.Media.Imaging.PROPVARIANT propValue
            );
#endif
    }

    internal static class WICBitmapSource
    {
#if WPF_XPLAT
        internal static int GetSize(SafeMILHandle THIS_PTR, out uint puiWidth, out uint puiHeight)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetSize");
            puiWidth = default;
            puiHeight = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapSource_GetSize_Proxy")]
        internal static extern int /* HRESULT */ GetSize(
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ THIS_PTR,
            out UInt32 puiWidth,
            out UInt32 puiHeight);
#endif

#if WPF_XPLAT
        internal static int GetPixelFormat(SafeMILHandle THIS_PTR, out Guid pPixelFormatEnum)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetPixelFormat");
            pPixelFormatEnum = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapSource_GetPixelFormat_Proxy")]
        internal static extern int /* HRESULT */ GetPixelFormat(
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ THIS_PTR,
            out Guid pPixelFormatEnum);
#endif

#if WPF_XPLAT
        internal static int GetResolution(SafeMILHandle THIS_PTR, out double pDpiX, out double pDpiY)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetResolution");
            pDpiX = default;
            pDpiY = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapSource_GetResolution_Proxy")]
        internal static extern int /* HRESULT */ GetResolution(
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ THIS_PTR,
            out double pDpiX,
            out double pDpiY);
#endif

#if WPF_XPLAT
        internal static int CopyPalette(SafeMILHandle THIS_PTR, SafeMILHandle pIPalette)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CopyPalette");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapSource_CopyPalette_Proxy")]
        internal static extern int /* HRESULT */ CopyPalette(
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IMILPalette */ pIPalette);
#endif

#if WPF_XPLAT
        internal static int CopyPixels(SafeMILHandle THIS_PTR, ref Int32Rect prc, uint cbStride, uint cbBufferSize,
            IntPtr pvPixels)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CopyPixels");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapSource_CopyPixels_Proxy")]
        internal static extern int /* HRESULT */ CopyPixels(
            SafeMILHandle /* IWICBitmapSource */ THIS_PTR,
            ref Int32Rect prc,
            UInt32 cbStride,
            UInt32 cbBufferSize,
            IntPtr /* BYTE* */ pvPixels);
#endif
    }

    internal static class WICBitmapDecoder
    {
#if WPF_XPLAT
        internal static int GetDecoderInfo(SafeMILHandle THIS_PTR, out SafeMILHandle ppIDecoderInfo)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetDecoderInfo");
            ppIDecoderInfo = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetDecoderInfo_Proxy")]
        internal static extern int /* HRESULT */ GetDecoderInfo(
            SafeMILHandle THIS_PTR,
            out SafeMILHandle /* IWICBitmapDecoderInfo */ ppIDecoderInfo);
#endif

#if WPF_XPLAT
        internal static int CopyPalette(SafeMILHandle THIS_PTR, SafeMILHandle pIPalette)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CopyPalette");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_CopyPalette_Proxy")]
        internal static extern int /* HRESULT */ CopyPalette(
            SafeMILHandle /* IWICBitmapDecoder */ THIS_PTR,
            SafeMILHandle /* IMILPalette */ pIPalette);
#endif

#if WPF_XPLAT
        internal static int GetPreview(SafeMILHandle THIS_PTR, out IntPtr ppIBitmapSource)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetPreview");
            ppIBitmapSource = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetPreview_Proxy")]
        internal static extern int /* HRESULT */ GetPreview(
            SafeMILHandle THIS_PTR,
            out IntPtr /* IWICBitmapSource */ ppIBitmapSource
            );
#endif

#if WPF_XPLAT
        internal static int GetColorContexts(SafeMILHandle THIS_PTR, uint count, IntPtr[] ppIColorContext,
            out uint pActualCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetColorContexts");
            pActualCount = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetColorContexts_Proxy")]
        internal static extern int /* HRESULT */ GetColorContexts(
            SafeMILHandle THIS_PTR,
            uint count,
            IntPtr[] /* IWICColorContext */ ppIColorContext,
            out uint pActualCount
            );
#endif

#if WPF_XPLAT
        internal static int GetThumbnail(SafeMILHandle THIS_PTR, out IntPtr ppIThumbnail)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetThumbnail");
            ppIThumbnail = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetThumbnail_Proxy")]
        internal static extern int /* HRESULT */ GetThumbnail(
            SafeMILHandle /* IWICBitmapDecoder */ THIS_PTR,
            out IntPtr /* IWICBitmapSource */ ppIThumbnail
            );
#endif

#if WPF_XPLAT
        internal static int GetMetadataQueryReader(SafeMILHandle THIS_PTR, out IntPtr ppIQueryReader)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMetadataQueryReader");
            ppIQueryReader = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetMetadataQueryReader_Proxy")]
        internal static extern int /* HRESULT */ GetMetadataQueryReader(
            SafeMILHandle /* IWICBitmapDecoder */ THIS_PTR,
            out IntPtr /* IWICMetadataQueryReader */ ppIQueryReader
            );
#endif

#if WPF_XPLAT
        internal static int GetFrameCount(SafeMILHandle THIS_PTR, out uint pFrameCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetFrameCount");
            pFrameCount = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetFrameCount_Proxy")]
        internal static extern int /* HRESULT */ GetFrameCount(
            SafeMILHandle THIS_PTR,
            out uint pFrameCount
            );
#endif

#if WPF_XPLAT
        internal static int GetFrame(SafeMILHandle THIS_PTR, uint index, out IntPtr ppIFrameDecode)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetFrame");
            ppIFrameDecode = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapDecoder_GetFrame_Proxy")]
        internal static extern int /* HRESULT */ GetFrame(
            SafeMILHandle /* IWICBitmapDecoder */ THIS_PTR,
            UInt32 index,
            out IntPtr /* IWICBitmapFrameDecode */ ppIFrameDecode
            );
#endif
    }

    internal static class WICBitmapFrameDecode
    {
#if WPF_XPLAT
        internal static int GetThumbnail(SafeMILHandle THIS_PTR, out IntPtr ppIThumbnail)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetThumbnail");
            ppIThumbnail = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameDecode_GetThumbnail_Proxy")]
        internal static extern int /* HRESULT */ GetThumbnail(
            SafeMILHandle /* IWICBitmapFrameDecode */ THIS_PTR,
            out IntPtr /* IWICBitmap */ ppIThumbnail
            );
#endif

#if WPF_XPLAT
        internal static int GetMetadataQueryReader(SafeMILHandle THIS_PTR, out IntPtr ppIQueryReader)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMetadataQueryReader");
            ppIQueryReader = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameDecode_GetMetadataQueryReader_Proxy")]
        internal static extern int /* HRESULT */ GetMetadataQueryReader(
            SafeMILHandle /* IWICBitmapFrameDecode */ THIS_PTR,
            out IntPtr /* IWICMetadataQueryReader */ ppIQueryReader
            );
#endif

#if WPF_XPLAT
        internal static int GetColorContexts(SafeMILHandle THIS_PTR, uint count, IntPtr[] ppIColorContext,
            out uint pActualCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetColorContexts");
            pActualCount = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameDecode_GetColorContexts_Proxy")]
        internal static extern int /* HRESULT */ GetColorContexts(
            SafeMILHandle /* IWICBitmapFrameDecode */ THIS_PTR,
            uint count,
            IntPtr[] /* IWICColorContext */ ppIColorContext,
            out uint pActualCount
            );
#endif
    }

    internal static class MILUnknown
    {
#if WPF_XPLAT
        internal static uint AddRef(SafeMILHandle pIUnkown)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!AddRef");
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILAddRef")]
        internal static extern UInt32 AddRef(SafeMILHandle pIUnkown);
#endif

#if WPF_XPLAT
        internal static uint AddRef(SafeReversePInvokeWrapper pIUnknown)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!AddRef");
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILAddRef")]
        internal static extern UInt32 AddRef(SafeReversePInvokeWrapper pIUnknown);
#endif

#if WPF_XPLAT
        internal static int Release(IntPtr pIUnkown)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!Release");
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILRelease")]

        internal static extern int Release(IntPtr pIUnkown);
#endif

        internal static void ReleaseInterface(ref IntPtr ptr)
        {
            if (ptr != IntPtr.Zero)
            {
                // Return value ignored on purpose.
                Release(ptr);
                ptr = IntPtr.Zero;
            }
        }

#if WPF_XPLAT
        internal static int QueryInterface(IntPtr pIUnknown, ref Guid guid, out IntPtr ppvObject)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!QueryInterface");
            ppvObject = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILQueryInterface")]
        internal static extern int /* HRESULT */ QueryInterface(
            IntPtr pIUnknown,
            ref Guid guid,
            out IntPtr ppvObject);
#endif

#if WPF_XPLAT
        internal static int QueryInterface(SafeMILHandle pIUnknown, ref Guid guid, out IntPtr ppvObject)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!QueryInterface");
            ppvObject = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILQueryInterface")]
        internal static extern int /* HRESULT */ QueryInterface(
            SafeMILHandle pIUnknown,
            ref Guid guid,
            out IntPtr ppvObject);
#endif
    }

    internal static class WICStream
    {
#if WPF_XPLAT
        internal static int InitializeFromIStream(IntPtr pIWICStream, IntPtr pIStream)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializeFromIStream");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICStream_InitializeFromIStream_Proxy")]
        internal static extern int /*HRESULT*/ InitializeFromIStream(
            IntPtr pIWICStream,
            IntPtr pIStream);
#endif

#if WPF_XPLAT
        internal static int InitializeFromMemory(IntPtr pIWICStream, IntPtr pbBuffer, uint cbSize)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializeFromMemory");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICStream_InitializeFromMemory_Proxy")]
        internal static extern int /*HRESULT*/ InitializeFromMemory(
            IntPtr pIWICStream,
            IntPtr pbBuffer,
            uint cbSize);
#endif
    }

    internal static class WindowsCodecApi
    {
#if WPF_XPLAT
        internal static int CreateBitmapFromSection(uint width, uint height, ref Guid pixelFormatGuid, IntPtr hSection,
            uint stride, uint offset, out BitmapSourceSafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapFromSection");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICCreateBitmapFromSection")]
        internal static extern int /*HRESULT*/ CreateBitmapFromSection(
            UInt32 width,
            UInt32 height,
            ref Guid pixelFormatGuid,
            IntPtr hSection,
            UInt32 stride,
            UInt32 offset,
            out BitmapSourceSafeMILHandle /* IWICBitmap */ ppIBitmap);
#endif
    }

    internal static class WICBitmapFrameEncode
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, SafeMILHandle pIEncoderOptions)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(SafeMILHandle /* IWICBitmapFrameEncode*  */ THIS_PTR,
            SafeMILHandle /* IPropertyBag2* */ pIEncoderOptions);
#endif

#if WPF_XPLAT
        internal static int Commit(SafeMILHandle THIS_PTR)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Commit");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_Commit_Proxy")]
        internal static extern int /* HRESULT */ Commit(SafeMILHandle /* IWICBitmapFrameEncode*  */ THIS_PTR);
#endif

#if WPF_XPLAT
        internal static int SetSize(SafeMILHandle THIS_PTR, int width, int height)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetSize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_SetSize_Proxy")]
        internal static extern int /* HRESULT */ SetSize(SafeMILHandle /* IWICBitmapFrameEncode*  */ THIS_PTR,
            int width,
            int height);
#endif

#if WPF_XPLAT
        internal static int SetResolution(SafeMILHandle THIS_PTR, double dpiX, double dpiY)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetResolution");
            return default;
        }
#else
       [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_SetResolution_Proxy")]
        internal static extern int /* HRESULT */ SetResolution(SafeMILHandle /* IWICBitmapFrameEncode*  */ THIS_PTR,
            double dpiX,
            double dpiY);
#endif

#if WPF_XPLAT
        internal static int WriteSource(SafeMILHandle THIS_PTR, SafeMILHandle pIBitmapSource, ref Int32Rect r)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!WriteSource");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_WriteSource_Proxy")]
        internal static extern int /* HRESULT */ WriteSource(SafeMILHandle /* IWICBitmapFrameEncode*  */ THIS_PTR,
            SafeMILHandle /* IWICBitmapSource* */ pIBitmapSource,
            ref Int32Rect /* MILRect* */ r);
#endif

#if WPF_XPLAT
        internal static int SetThumbnail(SafeMILHandle THIS_PTR, SafeMILHandle pIThumbnail)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetThumbnail");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_SetThumbnail_Proxy")]
        internal static extern int /* HRESULT */ SetThumbnail(SafeMILHandle /* IWICBitmapFrameEncode*  */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource* */ pIThumbnail);
#endif

#if WPF_XPLAT
        internal static int GetMetadataQueryWriter(SafeMILHandle THIS_PTR, out SafeMILHandle ppIQueryWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMetadataQueryWriter");
            ppIQueryWriter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_GetMetadataQueryWriter_Proxy")]
        internal static extern int /* HRESULT */ GetMetadataQueryWriter(
            SafeMILHandle /* IWICBitmapFrameEncode */ THIS_PTR,
            out SafeMILHandle /* IWICMetadataQueryWriter */ ppIQueryWriter
            );
#endif

#if WPF_XPLAT
        internal static int SetColorContexts(SafeMILHandle THIS_PTR, uint nIndex, IntPtr[] ppIColorContext)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetColorContexts");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFrameEncode_SetColorContexts_Proxy")]
        internal static extern int /* HRESULT */ SetColorContexts(SafeMILHandle /* IWICBitmapEncoder*  */ THIS_PTR,
                uint nIndex,
                IntPtr[] /* IWICColorContext */ ppIColorContext
                );
#endif
    }

    internal static class WICBitmapEncoder
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, IntPtr pStream, WICBitmapEncodeCacheOption option)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(SafeMILHandle /* IWICBitmapEncoder* */ THIS_PTR,
            IntPtr /* IStream */ pStream,
            WICBitmapEncodeCacheOption option);
#endif

#if WPF_XPLAT
        internal static int GetEncoderInfo(SafeMILHandle THIS_PTR, out SafeMILHandle ppIEncoderInfo)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetEncoderInfo");
            ppIEncoderInfo = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_GetEncoderInfo_Proxy")]
        internal static extern int /* HRESULT */ GetEncoderInfo(SafeMILHandle /* IWICBitmapEncoder* */ THIS_PTR,
            out SafeMILHandle /* IWICBitmapEncoderInfo ** */ ppIEncoderInfo
            );
#endif

#if WPF_XPLAT
        internal static int CreateNewFrame(SafeMILHandle THIS_PTR, out SafeMILHandle ppIFramEncode,
            out SafeMILHandle ppIEncoderOptions)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateNewFrame");
            ppIFramEncode = default;
            ppIEncoderOptions = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_CreateNewFrame_Proxy")]
        internal static extern int /* HRESULT */ CreateNewFrame(SafeMILHandle /* IWICBitmapEncoder* */ THIS_PTR,
            out SafeMILHandle /* IWICBitmapFrameEncode ** */ ppIFramEncode,
            out SafeMILHandle /* IPropertyBag2 ** */ ppIEncoderOptions
        );
#endif

#if WPF_XPLAT
        internal static int SetThumbnail(SafeMILHandle THIS_PTR, SafeMILHandle pIThumbnail)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetThumbnail");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_SetThumbnail_Proxy")]
        internal static extern int /* HRESULT */ SetThumbnail(SafeMILHandle /* IWICBitmapEncoder*  */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource* */ pIThumbnail);
#endif

#if WPF_XPLAT
        internal static int SetPalette(SafeMILHandle THIS_PTR, SafeMILHandle pIPalette)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetPalette");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_SetPalette_Proxy")]
        internal static extern int /* HRESULT */ SetPalette(SafeMILHandle /* IWICBitmapEncoder*  */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICPalette* */ pIPalette);
#endif

#if WPF_XPLAT
        internal static int GetMetadataQueryWriter(SafeMILHandle THIS_PTR, out SafeMILHandle ppIQueryWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetMetadataQueryWriter");
            ppIQueryWriter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_GetMetadataQueryWriter_Proxy")]
        internal static extern int /* HRESULT */ GetMetadataQueryWriter(
            SafeMILHandle /* IWICBitmapEncoder */ THIS_PTR,
            out SafeMILHandle /* IWICMetadataQueryWriter */ ppIQueryWriter
            );
#endif

#if WPF_XPLAT
        internal static int Commit(SafeMILHandle THIS_PTR)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Commit");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapEncoder_Commit_Proxy")]
        internal static extern int /* HRESULT */ Commit(SafeMILHandle /* IWICBitmapEncoder* */ THIS_PTR);
#endif
    }

    internal static class WICPalette
    {
#if WPF_XPLAT
        internal static int InitializePredefined(SafeMILHandle THIS_PTR, WICPaletteType ePaletteType,
            bool fAddTransparentColor)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializePredefined");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_InitializePredefined_Proxy")]
        internal static extern int /* HRESULT */ InitializePredefined(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
            WICPaletteType ePaletteType,
            bool fAddTransparentColor);
#endif

#if WPF_XPLAT
        internal static int InitializeCustom(SafeMILHandle THIS_PTR, IntPtr pColors, int colorCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializeCustom");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_InitializeCustom_Proxy")]
        internal static extern int /* HRESULT */ InitializeCustom(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
            IntPtr /* MILColor* */ pColors,
            int colorCount);
#endif

#if WPF_XPLAT
        internal static int InitializeFromBitmap(SafeMILHandle THIS_PTR, SafeMILHandle pISurface, int colorCount,
            bool fAddTransparentColor)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializeFromBitmap");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_InitializeFromBitmap_Proxy")]
        internal static extern int /* HRESULT */ InitializeFromBitmap(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource* */ pISurface,
            int colorCount,
            bool fAddTransparentColor);
#endif

#if WPF_XPLAT
        internal static int InitializeFromPalette(IntPtr THIS_PTR, SafeMILHandle pIWICPalette)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializeFromPalette");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_InitializeFromPalette_Proxy")]
        internal static extern int /* HRESULT */ InitializeFromPalette(IntPtr /* IWICPalette */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICPalette */ pIWICPalette);
#endif

#if WPF_XPLAT
        internal static int GetType(SafeMILHandle THIS_PTR, out WICPaletteType pePaletteType)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetType");
            pePaletteType = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_GetType_Proxy")]
        internal static extern int /* HRESULT */ GetType(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
            out WICPaletteType pePaletteType);
#endif

#if WPF_XPLAT
        internal static int GetColorCount(SafeMILHandle THIS_PTR, out int pColorCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetColorCount");
            pColorCount = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_GetColorCount_Proxy")]
        internal static extern int /* HRESULT */ GetColorCount(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
            out int pColorCount);
#endif

#if WPF_XPLAT
        internal static int GetColors(SafeMILHandle THIS_PTR, int colorCount, IntPtr pColors, out int pcActualCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetColors");
            pcActualCount = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_GetColors_Proxy")]
        internal static extern int /* HRESULT */ GetColors(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
            int colorCount,
            IntPtr /* MILColor* */ pColors,
            out int pcActualCount);
#endif

#if WPF_XPLAT
        internal static int HasAlpha(SafeMILHandle THIS_PTR, out bool pfHasAlpha)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!HasAlpha");
            pfHasAlpha = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPalette_HasAlpha_Proxy")]
        internal static extern int /* HRESULT */ HasAlpha(System.Windows.Media.SafeMILHandle /* IWICPalette */ THIS_PTR,
               out bool pfHasAlpha);
#endif
    }

    internal static class WICImagingFactory
    {
#if WPF_XPLAT
        internal static int CreateDecoderFromStream(IntPtr pICodecFactory, IntPtr pIStream, ref Guid guidVendor,
            uint metadataFlags, out IntPtr ppIDecode)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateDecoderFromStream");
            ppIDecode = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateDecoderFromStream_Proxy")]
        internal static extern int /*HRESULT*/ CreateDecoderFromStream(
            IntPtr pICodecFactory,
            IntPtr /* IStream */ pIStream,
            ref Guid guidVendor,
            UInt32 metadataFlags,
            out IntPtr /* IWICBitmapDecoder */ ppIDecode);
#endif

#if WPF_XPLAT
        internal static int CreateDecoderFromFileHandle(IntPtr pICodecFactory, SafeFileHandle hFileHandle,
            ref Guid guidVendor, uint metadataFlags, out IntPtr ppIDecode)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateDecoderFromFileHandle");
            ppIDecode = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateDecoderFromFileHandle_Proxy")]
        internal static extern int /*HRESULT*/ CreateDecoderFromFileHandle(
            IntPtr pICodecFactory,
            Microsoft.Win32.SafeHandles.SafeFileHandle  /*ULONG_PTR*/ hFileHandle,
            ref Guid guidVendor,
            UInt32 metadataFlags,
            out IntPtr /* IWICBitmapDecoder */ ppIDecode);
#endif

#if WPF_XPLAT
        internal static int CreateComponentInfo(IntPtr pICodecFactory, ref Guid clsidComponent,
            out IntPtr ppIComponentInfo)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateComponentInfo");
            ppIComponentInfo = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateComponentInfo_Proxy")]
        internal static extern int /*HRESULT*/ CreateComponentInfo(
            IntPtr pICodecFactory,
            ref Guid clsidComponent,
            out IntPtr /* IWICComponentInfo */ ppIComponentInfo);
#endif

#if WPF_XPLAT
        internal static int CreatePalette(IntPtr pICodecFactory, out SafeMILHandle ppIPalette)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreatePalette");
            ppIPalette = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreatePalette_Proxy")]
        internal static extern int /*HRESULT*/ CreatePalette(
            IntPtr pICodecFactory,
            out SafeMILHandle /* IWICPalette */ ppIPalette);
#endif

#if WPF_XPLAT
        internal static int CreateFormatConverter(IntPtr pICodecFactory,
            out BitmapSourceSafeMILHandle ppFormatConverter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateFormatConverter");
            ppFormatConverter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateFormatConverter_Proxy")]
        internal static extern int /* HRESULT */ CreateFormatConverter(
            IntPtr pICodecFactory,
            out BitmapSourceSafeMILHandle /* IWICFormatConverter */ ppFormatConverter);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapScaler(IntPtr pICodecFactory, out BitmapSourceSafeMILHandle ppBitmapScaler)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapScaler");
            ppBitmapScaler = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapScaler_Proxy")]
        internal static extern int /* HRESULT */ CreateBitmapScaler(
            IntPtr pICodecFactory,
            out BitmapSourceSafeMILHandle /* IWICBitmapScaler */ ppBitmapScaler);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapClipper(IntPtr pICodecFactory, out BitmapSourceSafeMILHandle ppBitmapClipper)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapClipper");
            ppBitmapClipper = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapClipper_Proxy")]
        internal static extern int /* HRESULT */ CreateBitmapClipper(
            IntPtr pICodecFactory,
            out BitmapSourceSafeMILHandle /* IWICBitmapClipper */ ppBitmapClipper);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapFlipRotator(IntPtr pICodecFactory,
            out BitmapSourceSafeMILHandle ppBitmapFlipRotator)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapFlipRotator");
            ppBitmapFlipRotator = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapFlipRotator_Proxy")]
        internal static extern int /* HRESULT */ CreateBitmapFlipRotator(
            IntPtr pICodecFactory,
            out BitmapSourceSafeMILHandle /* IWICBitmapFlipRotator */ ppBitmapFlipRotator);
#endif

#if WPF_XPLAT
        internal static int CreateStream(IntPtr pICodecFactory, out IntPtr ppIStream)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateStream");
            ppIStream = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateStream_Proxy")]
        internal static extern int /* HRESULT */ CreateStream(
            IntPtr pICodecFactory,
            out IntPtr /* IWICBitmapStream */ ppIStream);
#endif

#if WPF_XPLAT
        internal static int CreateEncoder(IntPtr pICodecFactory, ref Guid guidContainerFormat, ref Guid guidVendor,
            out SafeMILHandle ppICodec)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateEncoder");
            ppICodec = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateEncoder_Proxy")]
        internal static extern int /* HRESULT */ CreateEncoder(
            IntPtr pICodecFactory,
            ref Guid guidContainerFormat,
            ref Guid guidVendor,
            out SafeMILHandle /* IUnknown** */ ppICodec);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapFromSource(IntPtr THIS_PTR, SafeMILHandle pIBitmapSource,
            WICBitmapCreateCacheOptions options, out BitmapSourceSafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapFromSource");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapFromSource_Proxy")]
        internal static extern int /*HRESULT*/ CreateBitmapFromSource(
            IntPtr THIS_PTR,
            SafeMILHandle /* IWICBitmapSource */ pIBitmapSource,
            WICBitmapCreateCacheOptions options,
            out BitmapSourceSafeMILHandle /* IWICBitmap */ ppIBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapFromMemory(IntPtr THIS_PTR, uint width, uint height, ref Guid pixelFormatGuid,
            uint stride, uint cbBufferSize, IntPtr pvPixels, out BitmapSourceSafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapFromMemory");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapFromMemory_Proxy")]
        internal static extern int /*HRESULT*/ CreateBitmapFromMemory(
            IntPtr THIS_PTR,
            UInt32 width,
            UInt32 height,
            ref Guid pixelFormatGuid,
            UInt32 stride,
            UInt32 cbBufferSize,
            IntPtr /* BYTE* */ pvPixels,
            out BitmapSourceSafeMILHandle /* IWICBitmap */ ppIBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateBitmap(IntPtr THIS_PTR, uint width, uint height, ref Guid pixelFormatGuid,
            WICBitmapCreateCacheOptions options, out BitmapSourceSafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmap");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmap_Proxy")]
        internal static extern int /*HRESULT*/ CreateBitmap(
            IntPtr THIS_PTR,
            UInt32 width,
            UInt32 height,
            ref Guid pixelFormatGuid,
            WICBitmapCreateCacheOptions options,
            out BitmapSourceSafeMILHandle /* IWICBitmap */ ppIBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapFromHBITMAP(IntPtr THIS_PTR, IntPtr hBitmap, IntPtr hPalette,
            WICBitmapAlphaChannelOption options, out BitmapSourceSafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapFromHBITMAP");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapFromHBITMAP_Proxy")]
        internal static extern int /*HRESULT*/ CreateBitmapFromHBITMAP(
            IntPtr THIS_PTR,
            IntPtr hBitmap,
            IntPtr hPalette,
            WICBitmapAlphaChannelOption options,
            out BitmapSourceSafeMILHandle /* IWICBitmap */ ppIBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapFromHICON(IntPtr THIS_PTR, IntPtr hIcon,
            out BitmapSourceSafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateBitmapFromHICON");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateBitmapFromHICON_Proxy")]
        internal static extern int /*HRESULT*/ CreateBitmapFromHICON(
            IntPtr THIS_PTR,
            IntPtr hIcon,
            out BitmapSourceSafeMILHandle /* IWICBitmap */ ppIBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateFastMetadataEncoderFromDecoder(IntPtr THIS_PTR, SafeMILHandle pIDecoder,
            out SafeMILHandle ppIFME)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateFastMetadataEncoderFromDecoder");
            ppIFME = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint =
 "IWICImagingFactory_CreateFastMetadataEncoderFromDecoder_Proxy")]
        internal static extern int /*HRESULT*/ CreateFastMetadataEncoderFromDecoder(
            IntPtr THIS_PTR,
            SafeMILHandle /* IWICBitmapDecoder */ pIDecoder,
            out SafeMILHandle /* IWICFastMetadataEncoder */ ppIFME);
#endif

#if WPF_XPLAT
        internal static int CreateFastMetadataEncoderFromFrameDecode(IntPtr THIS_PTR,
            BitmapSourceSafeMILHandle pIFrameDecode, out SafeMILHandle ppIBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateFastMetadataEncoderFromFrameDecode");
            ppIBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint =
 "IWICImagingFactory_CreateFastMetadataEncoderFromFrameDecode_Proxy")]
        internal static extern int /*HRESULT*/ CreateFastMetadataEncoderFromFrameDecode(
            IntPtr THIS_PTR,
            BitmapSourceSafeMILHandle /* IWICBitmapFrameDecode */ pIFrameDecode,
            out SafeMILHandle /* IWICFastMetadataEncoder */ ppIBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateQueryWriter(IntPtr THIS_PTR, ref Guid metadataFormat, ref Guid guidVendor,
            out IntPtr queryWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateQueryWriter");
            queryWriter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateQueryWriter_Proxy")]
        internal static extern int /*HRESULT*/ CreateQueryWriter(
            IntPtr THIS_PTR,
            ref Guid metadataFormat,
            ref Guid guidVendor,
            out IntPtr /* IWICMetadataQueryWriter */ queryWriter
        );
#endif

#if WPF_XPLAT
        internal static int CreateQueryWriterFromReader(IntPtr THIS_PTR, SafeMILHandle queryReader, ref Guid guidVendor,
            out IntPtr queryWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateQueryWriterFromReader");
            queryWriter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICImagingFactory_CreateQueryWriterFromReader_Proxy")]
        internal static extern int /*HRESULT*/ CreateQueryWriterFromReader(
            IntPtr THIS_PTR,
            SafeMILHandle /* IWICMetadataQueryReader */ queryReader,
            ref Guid guidVendor,
            out IntPtr /* IWICMetadataQueryWriter */ queryWriter
        );
#endif
    }

    internal static class WICComponentFactory
    {
#if WPF_XPLAT
        internal static int CreateMetadataWriterFromReader(IntPtr pICodecFactory, SafeMILHandle pIMetadataReader,
            ref Guid guidVendor, out IntPtr metadataWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateMetadataWriterFromReader");
            metadataWriter = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentFactory_CreateMetadataWriterFromReader_Proxy")]
        internal static extern int /*HRESULT*/ CreateMetadataWriterFromReader(
            IntPtr pICodecFactory,
            SafeMILHandle pIMetadataReader,
            ref Guid guidVendor,
            out IntPtr metadataWriter
        );
#endif

#if WPF_XPLAT
        internal static int CreateQueryWriterFromBlockWriter(IntPtr pICodecFactory, IntPtr pIBlockWriter,
            ref IntPtr ppIQueryWriter)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateQueryWriterFromBlockWriter");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICComponentFactory_CreateQueryWriterFromBlockWriter_Proxy")]
        internal static extern int /*HRESULT*/ CreateQueryWriterFromBlockWriter(
            IntPtr pICodecFactory,
            IntPtr pIBlockWriter,
            ref IntPtr ppIQueryWriter
        );
#endif
    }

    internal static class WICMetadataBlockReader
    {
#if WPF_XPLAT
        internal static int GetCount(IntPtr pIBlockReader, out uint count)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetCount");
            count = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataBlockReader_GetCount_Proxy")]
        internal static extern int /*HRESULT*/ GetCount(
            IntPtr pIBlockReader,
            out UInt32 count
        );
#endif

#if WPF_XPLAT
        internal static int GetReaderByIndex(IntPtr pIBlockReader, uint index, out SafeMILHandle pIMetadataReader)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetReaderByIndex");
            pIMetadataReader = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICMetadataBlockReader_GetReaderByIndex_Proxy")]
        internal static extern int /*HRESULT*/ GetReaderByIndex(
            IntPtr pIBlockReader,
            UInt32 index,
            out SafeMILHandle /* IWICMetadataReader* */ pIMetadataReader
        );
#endif
    }

    internal static unsafe class WICPixelFormatInfo
    {
#if WPF_XPLAT
        internal static int GetBitsPerPixel(IntPtr pIPixelFormatInfo, out uint uiBitsPerPixel)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetBitsPerPixel");
            uiBitsPerPixel = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPixelFormatInfo_GetBitsPerPixel_Proxy")]
        internal static extern int /*HRESULT*/ GetBitsPerPixel(
            IntPtr /* IWICPixelFormatInfo */ pIPixelFormatInfo,
            out UInt32 uiBitsPerPixel
        );
#endif

#if WPF_XPLAT
        internal static int GetChannelCount(IntPtr pIPixelFormatInfo, out uint uiChannelCount)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetChannelCount");
            uiChannelCount = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPixelFormatInfo_GetChannelCount_Proxy")]
        internal static extern int /*HRESULT*/ GetChannelCount(
            IntPtr /* IWICPixelFormatInfo */ pIPixelFormatInfo,
            out UInt32 uiChannelCount
        );
#endif

#if WPF_XPLAT
        internal static int GetChannelMask(IntPtr pIPixelFormatInfo, uint uiChannelIndex, uint cbMaskBuffer,
            byte* pbMaskBuffer, out uint cbActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetChannelMask");
            cbActual = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICPixelFormatInfo_GetChannelMask_Proxy")]
        internal static extern unsafe int /*HRESULT*/ GetChannelMask(
            IntPtr /* IWICPixelFormatInfo */ pIPixelFormatInfo,
            UInt32 uiChannelIndex,
            UInt32 cbMaskBuffer,
            byte *pbMaskBuffer,
            out UInt32 cbActual
        );
#endif
    }

    internal static class WICBitmapClipper
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, SafeMILHandle source, ref Int32Rect prc)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapClipper_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(
            System.Windows.Media.SafeMILHandle /* IWICBitmapClipper */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ source,
            ref Int32Rect prc);
#endif
    }

    internal static class WICBitmapFlipRotator
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, SafeMILHandle source, WICBitmapTransformOptions options)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapFlipRotator_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(
            System.Windows.Media.SafeMILHandle /* IWICBitmapFlipRotator */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ source,
            WICBitmapTransformOptions options);
#endif
    }

    internal static class WICBitmapScaler
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, SafeMILHandle source, uint width, uint height,
            WICInterpolationMode mode)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapScaler_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(
            System.Windows.Media.SafeMILHandle /* IWICBitmapScaler */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ source,
            uint width,
            uint height,
            WICInterpolationMode mode);
#endif
    }

    internal static class WICFormatConverter
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, SafeMILHandle source, ref Guid dstFormat,
            DitherType dither, SafeMILHandle bitmapPalette, double alphaThreshold, WICPaletteType paletteTranslate)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICFormatConverter_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(
            System.Windows.Media.SafeMILHandle /* IWICFormatConverter */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ source,
            ref Guid dstFormat,
            DitherType dither,
            System.Windows.Media.SafeMILHandle /* IWICBitmapPalette */ bitmapPalette,
            double alphaThreshold,
            WICPaletteType paletteTranslate
            );
#endif
    }

    internal static class IWICColorContext
    {
        internal enum WICColorContextType : uint
        {
            WICColorContextUninitialized = 0,
            WICColorContextProfile = 1,
            WICColorContextExifColorSpace = 2
        }

#if WPF_XPLAT
        internal static int InitializeFromMemory(SafeMILHandle THIS_PTR, byte[] pbBuffer, uint cbBufferSize)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!InitializeFromMemory");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICColorContext_InitializeFromMemory_Proxy")]
        internal static extern int /* HRESULT */ InitializeFromMemory(
            SafeMILHandle THIS_PTR,
            byte[] pbBuffer,
            uint cbBufferSize
            );
#endif

        // We import the following functions from MilCore because WindowsCodecs does not have 
        // them built-in
#if WPF_XPLAT
        internal static int GetProfileBytes(SafeMILHandle THIS_PTR, uint cbBuffer, byte[] pbBuffer, out uint pcbActual)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!GetProfileBytes");
            pcbActual = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "IWICColorContext_GetProfileBytes_Proxy")]
        internal static extern int /* HRESULT */ GetProfileBytes(
            SafeMILHandle THIS_PTR,
            uint cbBuffer,
            /* inout */ byte[] pbBuffer,
            out uint pcbActual
            );
#endif

#if WPF_XPLAT
        internal static int GetType(SafeMILHandle THIS_PTR, out WICColorContextType pType)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!GetType");
            pType = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "IWICColorContext_GetType_Proxy")]
        internal static extern int /* HRESULT */ GetType(
            SafeMILHandle THIS_PTR,
            out WICColorContextType pType
            );
#endif

#if WPF_XPLAT
        internal static int GetExifColorSpace(SafeMILHandle THIS_PTR, out uint pValue)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!GetExifColorSpace");
            pValue = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "IWICColorContext_GetExifColorSpace_Proxy")]
        internal static extern int /* HRESULT */ GetExifColorSpace(
            SafeMILHandle THIS_PTR,
            out uint pValue
            );
#endif
    }

    internal static class WICColorTransform
    {
#if WPF_XPLAT
        internal static int Initialize(SafeMILHandle THIS_PTR, SafeMILHandle source, SafeMILHandle pIContextSource,
            SafeMILHandle pIContextDest, ref Guid pixelFmtDest)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecsext!Initialize");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecsExt, EntryPoint = "IWICColorTransform_Initialize_Proxy")]
        internal static extern int /* HRESULT */ Initialize(
            System.Windows.Media.SafeMILHandle /* IWICColorTransform */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IWICBitmapSource */ source,
            System.Windows.Media.SafeMILHandle /* IWICColorContext */ pIContextSource,
            System.Windows.Media.SafeMILHandle /* IWICColorContext */ pIContextDest,
            ref Guid pixelFmtDest
            );
#endif
    }

    internal static class WICBitmap
    {
#if WPF_XPLAT
        internal static int Lock(SafeMILHandle THIS_PTR, ref Int32Rect prcLock, LockFlags flags,
            out SafeMILHandle ppILock)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!Lock");
            ppILock = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmap_Lock_Proxy")]
        internal static extern int /* HRESULT */ Lock(
            System.Windows.Media.SafeMILHandle /* IWICBitmap */ THIS_PTR,
            ref Int32Rect prcLock,
            LockFlags flags,
            out SafeMILHandle /* IWICBitmapLock* */ ppILock);
#endif

#if WPF_XPLAT
        internal static int SetResolution(SafeMILHandle THIS_PTR, double dpiX, double dpiY)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetResolution");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmap_SetResolution_Proxy")]
        internal static extern int /* HRESULT */ SetResolution(
            System.Windows.Media.SafeMILHandle /* IWICBitmap */ THIS_PTR,
            double dpiX,
            double dpiY);
#endif

#if WPF_XPLAT
        internal static int SetPalette(SafeMILHandle THIS_PTR, SafeMILHandle pIPalette)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!SetPalette");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmap_SetPalette_Proxy")]
        internal static extern int /* HRESULT */ SetPalette(
            System.Windows.Media.SafeMILHandle /* IWICBitmap */ THIS_PTR,
            System.Windows.Media.SafeMILHandle /* IMILPalette */ pIPalette);
#endif
    }

    internal static class WICBitmapLock
    {
#if WPF_XPLAT
        internal static int GetStride(SafeMILHandle pILock, ref uint pcbStride)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetStride");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapLock_GetStride_Proxy")]
        internal static extern int /* HRESULT */ GetStride(
            SafeMILHandle /* IWICBitmapLock */ pILock,
            ref uint pcbStride
            );
#endif

#if WPF_XPLAT
        internal static int GetDataPointer(SafeMILHandle pILock, ref uint pcbBufferSize, ref IntPtr ppbData)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!GetDataPointer");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "IWICBitmapLock_GetDataPointer_STA_Proxy")]
        internal static extern int /* HRESULT */ GetDataPointer(
            SafeMILHandle /* IWICBitmapLock */ pILock,
            ref uint pcbBufferSize,
            ref IntPtr ppbData
            );
#endif
    }

    internal static class WICCodec
    {
        // When updating this value be sure to update milrender.h's version
        // Reserve the number by editing and resubmitting SDKVersion.txt
        internal const int WINCODEC_SDK_VERSION = 0x0236;

#if WPF_XPLAT
        internal static int CreateImagingFactory(uint SDKVersion, out IntPtr ppICodecFactory)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateImagingFactory");
            ppICodecFactory = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICCreateImagingFactory_Proxy")]
        internal static extern int CreateImagingFactory(
            UInt32 SDKVersion,
            out IntPtr ppICodecFactory
            );
#endif

#if WPF_XPLAT
        internal static int WICConvertBitmapSource(ref Guid dstPixelFormatGuid, SafeMILHandle pISrc,
            out BitmapSourceSafeMILHandle ppIDst)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!WICConvertBitmapSource");
            ppIDst = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICConvertBitmapSource")]
        internal static extern int /* HRESULT */ WICConvertBitmapSource(
            ref Guid dstPixelFormatGuid,
            SafeMILHandle /* IWICBitmapSource */ pISrc,
            out BitmapSourceSafeMILHandle /* IWICBitmapSource* */ ppIDst);
#endif

#if WPF_XPLAT
        internal static int WICSetEncoderFormat(SafeMILHandle pSourceIn, SafeMILHandle pIPalette,
            SafeMILHandle pIFrameEncode, out SafeMILHandle ppSourceOut)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!WICSetEncoderFormat");
            ppSourceOut = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICSetEncoderFormat_Proxy")]
        internal static extern int /* HRESULT */ WICSetEncoderFormat(
            SafeMILHandle /* IWICBitmapSource */ pSourceIn,
            SafeMILHandle /* IMILPalette */ pIPalette,
            SafeMILHandle /* IWICBitmapFrameEncode*  */ pIFrameEncode,
            out SafeMILHandle /* IWICBitmapSource**  */ ppSourceOut);
#endif

#if WPF_XPLAT
        internal static int WICMapGuidToShortName(ref Guid guid, uint cchName, StringBuilder wzName,
            ref uint pcchActual)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!WICMapGuidToShortName");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICMapGuidToShortName")]//CASRemoval:
        internal static extern int /* HRESULT */ WICMapGuidToShortName(
            ref Guid guid,
            uint cchName,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder wzName,
            ref uint pcchActual);
#endif

#if WPF_XPLAT
        internal static int WICMapShortNameToGuid(string wzName, ref Guid guid)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!WICMapShortNameToGuid");
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICMapShortNameToGuid")]//CASRemoval:
        internal static extern int /* HRESULT */ WICMapShortNameToGuid(
            [MarshalAs(UnmanagedType.LPWStr)] String wzName,
            ref Guid guid);
#endif

#if WPF_XPLAT
        internal static int CreateColorTransform(out BitmapSourceSafeMILHandle ppWICColorTransform)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecsext!CreateColorTransform");
            ppWICColorTransform = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecsExt, EntryPoint = "WICCreateColorTransform_Proxy")]
        internal static extern int /* HRESULT */ CreateColorTransform(
            out BitmapSourceSafeMILHandle  /* IWICColorTransform */ ppWICColorTransform);
#endif

#if WPF_XPLAT
        internal static int CreateColorContext(IntPtr pICodecFactory, out SafeMILHandle ppColorContext)
        {
            VeloraWin32Trace.LogUnimplemented("windowscodecs!CreateColorContext");
            ppColorContext = default;
            return default;
        }
#else
        [DllImport(DllImport.WindowsCodecs, EntryPoint = "WICCreateColorContext_Proxy")]
        internal static extern int /* HRESULT */ CreateColorContext(
            IntPtr pICodecFactory,
            out System.Windows.Media.SafeMILHandle /* IWICColorContext */ ppColorContext);
#endif

#if WPF_XPLAT
        internal static int CoInitialize(IntPtr reserved)
        {
            VeloraWin32Trace.LogUnimplemented("ole32!CoInitialize");
            return default;
        }
#else
        [DllImport("ole32.dll")]
        internal static extern int /* HRESULT */ CoInitialize(
                IntPtr reserved);
#endif

#if WPF_XPLAT
        internal static void CoUninitialize()
        {
            VeloraWin32Trace.LogUnimplemented("ole32!CoUninitialize");
        }
#else
        [DllImport("ole32.dll")]
        internal static extern void CoUninitialize();
#endif
    }

    internal static class Mscms
    {
#if WPF_XPLAT
        internal static ColorTransformHandle CreateMultiProfileTransform(IntPtr[] pahProfiles, uint nProfiles,
            uint[] padwIntent, uint nIntents, uint dwFlags, uint indexPreferredCMM)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!CreateMultiProfileTransform");
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "CreateMultiProfileTransform")]
        internal static extern ColorTransformHandle /* HTRANSFORM */ CreateMultiProfileTransform(IntPtr[] /* PHPROFILE */ pahProfiles, UInt32 nProfiles, UInt32[] padwIntent, UInt32 nIntents, UInt32 dwFlags, UInt32 indexPreferredCMM);
#endif

#if WPF_XPLAT
        internal static bool DeleteColorTransform(IntPtr hColorTransform)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!DeleteColorTransform");
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "DeleteColorTransform", SetLastError = true)]
        internal static extern bool DeleteColorTransform(IntPtr /* HTRANSFORM */ hColorTransform);
#endif

#if WPF_XPLAT
        internal static int TranslateColors(ColorTransformHandle hColorTransform, IntPtr paInputColors, uint nColors,
            uint ctInput, IntPtr paOutputColors, uint ctOutput)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!TranslateColors");
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "TranslateColors")]
        internal static extern int /* HRESULT */ TranslateColors(ColorTransformHandle /* HTRANSFORM */ hColorTransform, IntPtr paInputColors, UInt32 nColors, UInt32 ctInput, IntPtr paOutputColors, UInt32 ctOutput);
#endif

#if WPF_XPLAT
        internal static SafeProfileHandle OpenColorProfile(ref Win32.UnsafeNativeMethods.PROFILE pProfile,
            uint dwDesiredAccess, uint dwShareMode, uint dwCreationMode)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!OpenColorProfile");
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "OpenColorProfile")]
        internal static extern SafeProfileHandle /* HANDLE */ OpenColorProfile(ref MS.Win32.UnsafeNativeMethods.PROFILE pProfile, UInt32 dwDesiredAccess, UInt32 dwShareMode, UInt32 dwCreationMode);
#endif

#if WPF_XPLAT
        internal static bool CloseColorProfile(IntPtr phProfile)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!CloseColorProfile");
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "CloseColorProfile", SetLastError = true)]
        internal static extern bool CloseColorProfile(IntPtr /* HANDLE */ phProfile);
#endif

#if WPF_XPLAT
        internal static bool GetColorProfileHeader(SafeProfileHandle phProfile,
            out Win32.UnsafeNativeMethods.PROFILEHEADER pHeader)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!GetColorProfileHeader");
            pHeader = default;
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "GetColorProfileHeader", SetLastError = true)]
        internal static extern bool GetColorProfileHeader(SafeProfileHandle /* HANDLE */ phProfile, out MS.Win32.UnsafeNativeMethods.PROFILEHEADER pHeader);
#endif

#if WPF_XPLAT
        internal static int GetColorDirectory(IntPtr pMachineName, StringBuilder pBuffer, out uint pdwSize)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!GetColorDirectory");
            pdwSize = default;
            return default;
        }
#else
        [DllImport(DllImport.Mscms, CharSet = CharSet.Auto, BestFitMapping = false)]
        internal static extern int /* HRESULT */ GetColorDirectory(IntPtr pMachineName, StringBuilder pBuffer, out uint pdwSize);
#endif

#if WPF_XPLAT
        internal static int GetStandardColorSpaceProfile(IntPtr pMachineName, uint dwProfileID,
            StringBuilder pProfileName, out uint pdwSize)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!GetStandardColorSpaceProfile");
            pdwSize = default;
            return default;
        }
#else
        [DllImport(DllImport.Mscms, CharSet = CharSet.Auto, BestFitMapping = false)]
        internal static extern int /* HRESULT */ GetStandardColorSpaceProfile(IntPtr pMachineName, uint dwProfileID, StringBuilder pProfileName, out uint pdwSize);
#endif

#if WPF_XPLAT
        internal static bool GetColorProfileFromHandle(SafeProfileHandle hProfile, byte[] pBuffer, ref uint pdwSize)
        {
            VeloraWin32Trace.LogUnimplemented("mscms!GetColorProfileFromHandle");
            return default;
        }
#else
        [DllImport(DllImport.Mscms, EntryPoint = "GetColorProfileFromHandle", SetLastError = true)]
        internal static extern bool GetColorProfileFromHandle(SafeProfileHandle /* HANDLE */ hProfile, byte[] pBuffer, ref uint pdwSize);
#endif
    }

    internal static class MILFactory2
    {
#if WPF_XPLAT
        internal static int CreateFactory(out IntPtr ppIFactory, uint SDKVersion)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!CreateFactory");
            ppIFactory = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILCreateFactory")]
        internal static extern int CreateFactory(
            out IntPtr ppIFactory,
            UInt32 SDKVersion
            );
#endif

#if WPF_XPLAT
        internal static int CreateMediaPlayer(IntPtr THIS_PTR, SafeMILHandle pEventProxy, bool canOpenAllMedia,
            out SafeMediaHandle ppMedia)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!CreateMediaPlayer");
            ppMedia = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILFactoryCreateMediaPlayer")]
        internal static extern int /*HRESULT*/ CreateMediaPlayer(
            IntPtr THIS_PTR,
            SafeMILHandle /* CEventProxy */ pEventProxy,
            bool canOpenAllMedia,
            out SafeMediaHandle /* IMILMedia */ ppMedia);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapRenderTarget(IntPtr THIS_PTR, uint width, uint height,
            PixelFormatEnum pixelFormatEnum, float dpiX, float dpiY, MILRTInitializationFlags dwFlags,
            out SafeMILHandle ppIRenderTargetBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!CreateBitmapRenderTarget");
            ppIRenderTargetBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILFactoryCreateBitmapRenderTarget")]
        internal static extern int /* HRESULT */ CreateBitmapRenderTarget(
            IntPtr THIS_PTR,
            UInt32 width,
            UInt32 height,
            PixelFormatEnum pixelFormatEnum,
            float dpiX,
            float dpiY,
            MILRTInitializationFlags dwFlags,
            out SafeMILHandle /* IMILRenderTargetBitmap */ ppIRenderTargetBitmap);
#endif

#if WPF_XPLAT
        internal static int CreateBitmapRenderTargetForBitmap(IntPtr THIS_PTR, BitmapSourceSafeMILHandle pIBitmap,
            out SafeMILHandle ppIRenderTargetBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!CreateBitmapRenderTargetForBitmap");
            ppIRenderTargetBitmap = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "MILFactoryCreateSWRenderTargetForBitmap")]
        internal static extern int /* HRESULT */ CreateBitmapRenderTargetForBitmap(
            IntPtr THIS_PTR,
            BitmapSourceSafeMILHandle /* IWICBitmap */ pIBitmap,
            out SafeMILHandle /* IMILRenderTargetBitmap */ ppIRenderTargetBitmap);
#endif
    }

    internal static class InteropDeviceBitmap
    {
        internal delegate void FrontBufferAvailableCallback(bool lost, uint version);

#if WPF_XPLAT
        internal static int Create(IntPtr d3dResource, double dpiX, double dpiY, uint version,
            FrontBufferAvailableCallback pfnCallback, bool isSoftwareFallbackEnabled,
            out SafeMILHandle ppInteropDeviceBitmap, out uint pixelWidth, out uint pixelHeight)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!Create");
            ppInteropDeviceBitmap = default;
            pixelWidth = default;
            pixelHeight = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "InteropDeviceBitmap_Create")]
        internal static extern int Create(
            IntPtr d3dResource,
            double dpiX,
            double dpiY,
            uint version,
            FrontBufferAvailableCallback pfnCallback,
            bool isSoftwareFallbackEnabled,
            out SafeMILHandle ppInteropDeviceBitmap,
            out uint pixelWidth,
            out uint pixelHeight
            );
#endif

#if WPF_XPLAT
        internal static void Detach(SafeMILHandle pInteropDeviceBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!Detach");
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "InteropDeviceBitmap_Detach")]
        internal static extern void Detach(
            SafeMILHandle pInteropDeviceBitmap
            );
#endif

#if WPF_XPLAT
        internal static int AddDirtyRect(int x, int y, int w, int h, SafeMILHandle pInteropDeviceBitmap)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!AddDirtyRect");
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "InteropDeviceBitmap_AddDirtyRect")]
        internal static extern int AddDirtyRect(

            int x, 
            int y, 
            int w, 
            int h,
            SafeMILHandle pInteropDeviceBitmap
            );
#endif

#if WPF_XPLAT
        internal static int GetAsSoftwareBitmap(SafeMILHandle pInteropDeviceBitmap,
            out BitmapSourceSafeMILHandle pIWICBitmapSource)
        {
            VeloraWin32Trace.LogUnimplemented("milcore!GetAsSoftwareBitmap");
            pIWICBitmapSource = default;
            return default;
        }
#else
        [DllImport(DllImport.MilCore, EntryPoint = "InteropDeviceBitmap_GetAsSoftwareBitmap")]
        internal static extern int GetAsSoftwareBitmap(SafeMILHandle pInteropDeviceBitmap, out BitmapSourceSafeMILHandle pIWICBitmapSource);
#endif
    }
}