// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implementation of GeometryGroup
//

using System.Windows.Markup;

namespace System.Windows.Media;

[ContentProperty("Children")]
public sealed partial class GeometryGroup : Geometry
{
    internal override PathGeometryData GetPathGeometryData()
    {
        var pathGeometry = GetAsPathGeometry();

        return pathGeometry.GetPathGeometryData();
    }

    internal override PathGeometry GetAsPathGeometry()
    {
        PathGeometry pg = new();
        pg.AddGeometry(this);

        pg.FillRule = FillRule;

        Debug.Assert(pg.CanFreeze);

        return pg;
    }


    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        // Combine the transform argument with the internal transform
        Transform combined = new MatrixTransform(GetCombinedMatrix(transform));

        PathFigureCollection result = new();
        var children = Children;

        if (children != null)
            for (var i = 0; i < children.Count; i++)
            {
                var pathFigures = children.Internal_GetItem(i).GetTransformedFigureCollection(combined);
                if (pathFigures != null)
                {
                    var count = pathFigures.Count;
                    for (var j = 0; j < count; ++j) result.Add(pathFigures[j]);
                }
            }

        return result;
    }


    public override bool IsEmpty()
    {
        var children = Children;
        if (children == null) return true;

        for (var i = 0; i < children.Count; i++)
            if (!children[i].IsEmpty())
                return false;

        return true;
    }

    internal override bool IsObviouslyEmpty()
    {
        var children = Children;
        return children == null || children.Count == 0;
    }


    public override bool MayHaveCurves()
    {
        var children = Children;
        if (children == null) return false;

        for (var i = 0; i < children.Count; i++)
            if (children[i].MayHaveCurves())
                return true;

        return false;
    }
}