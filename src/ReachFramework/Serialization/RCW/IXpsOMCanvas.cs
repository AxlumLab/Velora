// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("221D1452-331E-47C6-87E9-6CCEFB9B5BA3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMCanvas : IXpsOMVisual
    {
        IXpsOMCanvas Clone();
        string GetAccessibilityLongDescription();
        string GetAccessibilityShortDescription();
        IXpsOMDictionary GetDictionary();
        IXpsOMDictionary GetDictionaryLocal();
        IXpsOMRemoteDictionaryResource GetDictionaryResource();
        int GetUseAliasedEdgeMode();
        IXpsOMVisualCollection GetVisuals();
        void SetAccessibilityLongDescription([In] string longDescription);
        void SetAccessibilityShortDescription([In] string shortDescription);
        void SetDictionaryLocal([In] IXpsOMDictionary resourceDictionary);
        void SetDictionaryResource([In] IXpsOMRemoteDictionaryResource remoteDictionaryResource);
        void SetUseAliasedEdgeMode([In] int useAliasedEdgeMode);
    }
}
