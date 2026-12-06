// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media;

internal class VisualDrawingContext : RenderDataDrawingContext
{
    private Visual _ownerVisual;

    internal VisualDrawingContext(
        Visual ownerVisual
    )
    {
        Debug.Assert(null != ownerVisual);

        _ownerVisual = ownerVisual;
    }


    protected override void CloseCore(RenderData renderData)
    {
        Debug.Assert(null != _ownerVisual);

        _ownerVisual.RenderClose(renderData);

#if DEBUG
        _ownerVisual = null;
#endif
    }
}