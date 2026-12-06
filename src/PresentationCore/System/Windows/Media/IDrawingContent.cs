// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: IDrawingContent defines a common interface for representations
//              of content populated by a DrawingContext.  Currently 
//              Drawing content can be represented by either RenderData
//              or DrawingGroups.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

internal interface IDrawingContent : DUCE.IResource
{
    Rect GetContentBounds(BoundsDrawingContextWalker ctx);

    void WalkContent(DrawingContextWalker walker);

    bool HitTestPoint(Point point);

    IntersectionDetail HitTestGeometry(PathGeometry geometry);

    void PropagateChangedHandler(EventHandler handler, bool adding);
}