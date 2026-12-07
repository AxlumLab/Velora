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
    [Guid("D3E18888-F120-4FEE-8C68-35296EAE91D4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMPage : IXpsOMPart
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        new IOpcPartUri GetPartName();
        new void SetPartName([MarshalAs(UnmanagedType.Interface)][In] IOpcPartUri partUri);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMPageReference GetOwner();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMVisualCollection GetVisuals();
        [return: ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_SIZE")]
        XPS_SIZE GetPageDimensions();
        void SetPageDimensions([ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_SIZE")][In] ref XPS_SIZE pageDimensions);
        [return: ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_RECT")]
        XPS_RECT GetContentBox();
        void SetContentBox([ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_RECT")][In] ref XPS_RECT contentBox);
        [return: ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_RECT")]
        XPS_RECT GetBleedBox();
        void SetBleedBox([ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_RECT")][In] ref XPS_RECT bleedBox);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetLanguage();
        void SetLanguage([MarshalAs(UnmanagedType.LPWStr)][In] string language);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetName();
        void SetName([MarshalAs(UnmanagedType.LPWStr)][In] string name);
        int GetIsHyperlinkTarget();
        void SetIsHyperlinkTarget([In] int isHyperlinkTarget);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMDictionary GetDictionary();
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMDictionary GetDictionaryLocal();
        void SetDictionaryLocal([MarshalAs(UnmanagedType.Interface)][In] IXpsOMDictionary resourceDictionary);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMRemoteDictionaryResource GetDictionaryResource();
        void SetDictionaryResource([MarshalAs(UnmanagedType.Interface)][In] IXpsOMRemoteDictionaryResource remoteDictionaryResource);
        void Write([MarshalAs(UnmanagedType.Interface)][In] ISequentialStream stream, [In] int optimizeMarkupSize);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GenerateUnusedLookupKey([ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_OBJECT_TYPE")][In] XPS_OBJECT_TYPE type);
        [return: MarshalAs(UnmanagedType.Interface)]
        IXpsOMPage Clone();
    }
}
