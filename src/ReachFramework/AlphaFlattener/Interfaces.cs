// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;                 // for Rect    WindowsBase.dll
using System.Windows.Media;           // for Brush, ImageData, Geometry. PresentationCore.dll

namespace System.Windows.Xps.Serialization
{
    internal interface IMetroDrawingContext
    {
        void DrawGeometry(Brush brush, Pen pen, Geometry geometry);

        void DrawImage(ImageSource image, Rect rectangle);

        void DrawGlyphRun(Brush foreground, GlyphRun glyphRun);

        void Push(
            Matrix transform,
            Geometry clip,
            double opacity,
            Brush opacityMask,
            Rect maskBounds,
            bool onePrimitive,
            String nameAttr,
            Visual node,
            Uri navigateUri,
            EdgeMode edgeMode
            );

        void Pop();

        void Comment(string message);
    }
}

namespace Microsoft.Internal.AlphaFlattener
{
    [Flags]
    internal enum ProxyDrawingFlags
    {
        None = 0,

        PixelSnapBounds = 0x00000001,
    }

    internal interface IProxyDrawingContext
    {
        void Push(double opacity, BrushProxy opacityMask);

        void Pop();

        void DrawGeometry(BrushProxy brush, PenProxy pen, Geometry geometry, Geometry clip, Matrix brushTrans, ProxyDrawingFlags flags);

        void DrawImage(ImageProxy image, Rect dest, Geometry clip, Matrix trans);

        bool DrawGlyphs(GlyphRun glyphrun, Geometry clip, Matrix trans, BrushProxy foreground);

        void Comment(string message);
    }
}
