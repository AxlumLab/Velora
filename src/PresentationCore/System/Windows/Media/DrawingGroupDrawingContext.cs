// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: DrawingGroupDrawingContext populates a DrawingGroup 
//              from Draw commands that are called on it.
//

namespace System.Windows.Media;

internal class DrawingGroupDrawingContext : DrawingDrawingContext
{
    private readonly DrawingGroup _drawingGroup;

    internal DrawingGroupDrawingContext(DrawingGroup drawingGroup)
    {
        Debug.Assert(null != drawingGroup);

        _drawingGroup = drawingGroup;
    }

    protected override void CloseCore(DrawingCollection rootDrawingGroupChildren)
    {
        Debug.Assert(null != _drawingGroup);

        _drawingGroup.Close(rootDrawingGroupChildren);
    }
}