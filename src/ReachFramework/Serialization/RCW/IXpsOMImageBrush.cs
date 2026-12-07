// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("3DF0B466-D382-49EF-8550-DD94C80242E4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMImageBrush : IXpsOMTileBrush
    {
        IXpsOMImageBrush Clone();
        IXpsOMColorProfileResource GetColorProfileResource();
        IXpsOMImageResource GetImageResource();
        void SetColorProfileResource([In] IXpsOMColorProfileResource colorProfileResource);
        void SetImageResource([In] IXpsOMImageResource imageResource);
    }
}
