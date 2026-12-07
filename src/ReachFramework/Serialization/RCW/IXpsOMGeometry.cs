// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Xps.Serialization.RCW
{
    [Guid("64FCF3D7-4D58-44BA-AD73-A13AF6492072"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IXpsOMGeometry : IXpsOMShareable
    {
        IXpsOMGeometry Clone();
        IXpsOMGeometryFigureCollection GetFigures();
        XPS_FILL_RULE GetFillRule();
        IXpsOMMatrixTransform GetTransform();
        IXpsOMMatrixTransform GetTransformLocal();
        string GetTransformLookup();
        void SetFillRule([In][ComAliasName("System.Windows.Xps.Serialization.RCW.XPS_FILL_RULE")] XPS_FILL_RULE fillRule);
        void SetTransformLocal([In] IXpsOMMatrixTransform transform);
        void SetTransformLookup([In] string lookup);
    }
}
