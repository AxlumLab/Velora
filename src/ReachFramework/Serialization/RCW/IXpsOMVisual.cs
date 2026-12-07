// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    /// <summary>
    /// RCW for xpsobjectmodel.idl found in Windows SDK
    /// This is generated code with minor manual edits.
    /// i.  Generate TLB
    ///      MIDL /TLB xpsobjectmodel.tlb xpsobjectmodel.IDL //xpsobjectmodel.IDL found in Windows SDK
    /// ii. Generate RCW in a DLL
    ///      TLBIMP xpsobjectmodel.tlb // Generates xpsobjectmodel.dll
    /// iii.Decompile the DLL and copy out the RCW by hand.
    ///      ILDASM xpsobjectmodel.dll
    /// </summary>
    [Guid("BC3E7333-FB0B-4AF3-A819-0B4EAAD0D2FD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMVisual : IXpsOMShareable
    {
        [return: MarshalAs(UnmanagedType.IUnknown)]
        new object GetOwner();
        [return: ComAliasName("MSXPS.XPS_OBJECT_TYPE")]
        new XPS_OBJECT_TYPE GetType();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMMatrixTransform GetTransform();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMMatrixTransform GetTransformLocal();
        void SetTransformLocal([MarshalAs(UnmanagedType.Interface)][In] IXpsOMMatrixTransform matrixTransform);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetTransformLookup();
        void SetTransformLookup([MarshalAs(UnmanagedType.LPWStr)][In] string key);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMGeometry GetClipGeometry();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMGeometry GetClipGeometryLocal();
        void SetClipGeometryLocal([MarshalAs(UnmanagedType.Interface)][In] IXpsOMGeometry clipGeometry);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetClipGeometryLookup();
        void SetClipGeometryLookup([MarshalAs(UnmanagedType.LPWStr)][In] string key);
        float GetOpacity();
        void SetOpacity([In] float opacity);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMBrush GetOpacityMaskBrush();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMBrush GetOpacityMaskBrushLocal();
        void SetOpacityMaskBrushLocal([MarshalAs(UnmanagedType.Interface)][In] IXpsOMBrush opacityMaskBrush);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetOpacityMaskBrushLookup();
        void SetOpacityMaskBrushLookup([MarshalAs(UnmanagedType.LPWStr)][In] string key);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetName();
        void SetName([MarshalAs(UnmanagedType.LPWStr)][In] string name);
        int GetIsHyperlinkTarget();
        void SetIsHyperlinkTarget([In] int isHyperlink);
        [return: MarshalAs(UnmanagedType.Interface)]
        IUri GetHyperlinkNavigateUri();
        void SetHyperlinkNavigateUri([MarshalAs(UnmanagedType.Interface)][In] IUri hyperlinkUri);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetLanguage();
        void SetLanguage([MarshalAs(UnmanagedType.LPWStr)][In] string language);
    }
}
