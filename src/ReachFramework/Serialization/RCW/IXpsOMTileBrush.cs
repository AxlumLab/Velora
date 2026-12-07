// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("0FC2328D-D722-4A54-B2EC-BE90218A789E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMTileBrush : IXpsOMBrush
    {
        XPS_TILE_MODE GetTileMode();
        IXpsOMMatrixTransform GetTransform();
        IXpsOMMatrixTransform GetTransformLocal();
        string GetTransformLookup();
        XPS_RECT GetViewbox();
        XPS_RECT GetViewport();
        void SetTileMode([In][ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_TILE_MODE")] XPS_TILE_MODE tileMode);
        void SetTransformLocal([In] IXpsOMMatrixTransform transform);
        void SetTransformLookup([In] string key);
        void SetViewbox([In][ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_RECT")] ref XPS_RECT viewbox);
        void SetViewport([In][ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_RECT")] ref XPS_RECT viewport);
    }
}
