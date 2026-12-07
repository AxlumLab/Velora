// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("FD48C3F3-A58E-4B5A-8826-1DE54ABE72B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMGeometryFigureCollection
    {
        void Append([In] IXpsOMGeometryFigure geometryFigure);
        IXpsOMGeometryFigure GetAt([In] uint index);
        uint GetCount();
        void InsertAt([In] uint index, [In] IXpsOMGeometryFigure geometryFigure);
        void RemoveAt([In] uint index);
        void SetAt([In] uint index, [In] IXpsOMGeometryFigure geometryFigure);
    }
}
