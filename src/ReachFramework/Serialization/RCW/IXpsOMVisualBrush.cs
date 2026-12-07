// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("97E294AF-5B37-46B4-8057-874D2F64119B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMVisualBrush : IXpsOMTileBrush
    {
        IXpsOMVisualBrush Clone();
        IXpsOMVisual GetVisual();
        IXpsOMVisual GetVisualLocal();
        string GetVisualLookup();
        void SetVisualLocal([In] IXpsOMVisual visual);
        void SetVisualLookup([In] string lookup);
    }
}
