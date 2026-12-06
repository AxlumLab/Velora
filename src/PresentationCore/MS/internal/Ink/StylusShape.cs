// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Ink;

public abstract class StylusShape
{
    private readonly StylusTip m_tip;

    private Matrix _transform = Matrix.Identity;
    private Point[] m_vertices;


    internal StylusShape()
    {
    }

    internal StylusShape(StylusTip tip, double width, double height, double rotation)
    {
        if (double.IsNaN(width) || double.IsInfinity(width) || width < DrawingAttributes.MinWidth ||
            width > DrawingAttributes.MaxWidth) throw new ArgumentOutOfRangeException(nameof(width));

        if (double.IsNaN(height) || double.IsInfinity(height) || height < DrawingAttributes.MinHeight ||
            height > DrawingAttributes.MaxHeight) throw new ArgumentOutOfRangeException(nameof(height));

        if (double.IsNaN(rotation) || double.IsInfinity(rotation))
            throw new ArgumentOutOfRangeException(nameof(rotation));

        if (!StylusTipHelper.IsDefined(tip)) throw new ArgumentOutOfRangeException(nameof(tip));


        //
        //  mod rotation to 360 (720 to 0, 361 to 1, -270 to 90)
        //
        Width = width;
        Height = height;
        Rotation = rotation == 0 ? 0 : rotation % 360;
        m_tip = tip;
        if (tip == StylusTip.Rectangle) ComputeRectangleVertices();
    }


    public double Width { get; }

    public double Height { get; }

    public double Rotation { get; }


    internal Matrix Transform
    {
        get => _transform;
        set
        {
            Debug.Assert(value.HasInverse);
            _transform = value;
        }
    }

    internal bool IsEllipse => null == m_vertices;

    internal bool IsPolygon => null != m_vertices;

    internal Rect BoundingBox
    {
        get
        {
            Rect bbox;

            if (IsPolygon)
            {
                bbox = Rect.Empty;
                foreach (var vertex in m_vertices) bbox.Union(vertex);
            }
            // Future enhancement: Implement bbox for rotated ellipses.
            else //if (DoubleUtil.IsZero(m_rotation) || DoubleUtil.AreClose(m_width, m_height))
            {
                bbox = new Rect(-(Width * 0.5), -(Height * 0.5), Width, Height);
            }
            //else
            //{
            //    throw new NotImplementedException("Rotated ellipse");
            //}

            return bbox;
        }
    }

    internal Vector[] GetVerticesAsVectors()
    {
        Vector[] vertices;

        if (null != m_vertices)
        {
            // For a Rectangle
            vertices = new Vector[m_vertices.Length];

            if (_transform.IsIdentity)
            {
                for (var i = 0; i < vertices.Length; i++) vertices[i] = (Vector)m_vertices[i];
            }
            else
            {
                for (var i = 0; i < vertices.Length; i++) vertices[i] = _transform.Transform((Vector)m_vertices[i]);

                // A transform might make the vertices in counter-clockwise order
                // Fix it if this is the case.
                FixCounterClockwiseVertices(vertices);
            }
        }
        else
        {
            // For ellipse

            // The transform is already applied on these points.
            var p = GetBezierControlPoints();
            vertices = new Vector[p.Length];
            for (var i = 0; i < vertices.Length; i++) vertices[i] = (Vector)p[i];
        }

        return vertices;
    }

    private void ComputeRectangleVertices()
    {
        Point topLeft = new(-(Width * 0.5), -(Height * 0.5));
        m_vertices =
        [
            topLeft,
            topLeft + new Vector(Width, 0),
            topLeft + new Vector(Width, Height),
            topLeft + new Vector(0, Height)
        ];
        if (!DoubleUtil.IsZero(Rotation))
        {
            var rotationTransform = Matrix.Identity;
            rotationTransform.Rotate(Rotation);
            rotationTransform.Transform(m_vertices);
        }
    }


    private void FixCounterClockwiseVertices(Vector[] vertices)
    {
        // The private method should only called for Rectangle case.
        Debug.Assert(vertices.Length == 4);

        var prevVertex = (Point)vertices[^1];
        int counterClockIndex = 0, clockWiseIndex = 0;

        for (var i = 0; i < vertices.Length; i++)
        {
            var vertex = (Point)vertices[i];
            var edge = vertex - prevVertex;

            // Verify that the next vertex is on the right side off the edge vector.
            var det = Vector.Determinant(edge, (Point)vertices[(i + 1) % vertices.Length] - vertex);
            if (0 > det)
                counterClockIndex++;
            else if (0 < det) clockWiseIndex++;

            prevVertex = vertex;
        }

        // Assert the transform will make it either clockwise or counter-clockwise.
        Debug.Assert(clockWiseIndex == vertices.Length || counterClockIndex == vertices.Length);

        if (counterClockIndex == vertices.Length)
        {
            // Make it Clockwise
            var lastIndex = vertices.Length - 1;
            for (var j = 0; j < vertices.Length / 2; j++)
            {
                var tmp = vertices[j];
                vertices[j] = vertices[lastIndex - j];
                vertices[lastIndex - j] = tmp;
            }
        }
    }


    private Point[] GetBezierControlPoints()
    {
        Debug.Assert(m_tip == StylusTip.Ellipse);

        // Approximating a 1/4 circle with a Bezier curve (borrowed from Avalon's EllipseGeometry.cs)
        const double ArcAsBezier = 0.5522847498307933984; // =(\/2 - 1)*4/3

        var radiusX = Width / 2;
        var radiusY = Height / 2;
        var borderMagicX = radiusX * ArcAsBezier;
        var borderMagicY = radiusY * ArcAsBezier;

        Point[] controlPoints =
        [
            new(-radiusX, -borderMagicY),
            new(-borderMagicX, -radiusY),
            new(0, -radiusY),
            new(borderMagicX, -radiusY),
            new(radiusX, -borderMagicY),
            new(radiusX, 0),
            new(radiusX, borderMagicY),
            new(borderMagicX, radiusY),
            new(0, radiusY),
            new(-borderMagicX, radiusY),
            new(-radiusX, borderMagicY),
            new(-radiusX, 0)
        ];

        // Future enhancement: Apply the transform to the vertices
        // Apply rotation and the shape transform to the control points
        var transform = Matrix.Identity;
        if (Rotation != 0) transform.Rotate(Rotation);

        if (!_transform.IsIdentity) transform *= _transform;

        if (!transform.IsIdentity)
            for (var i = 0; i < controlPoints.Length; i++)
                controlPoints[i] = transform.Transform(controlPoints[i]);

        return controlPoints;
    }
}

public sealed class EllipseStylusShape : StylusShape
{
    public EllipseStylusShape(double width, double height)
        : this(width, height, 0f)
    {
    }

    public EllipseStylusShape(double width, double height, double rotation)
        : base(StylusTip.Ellipse, width, height, rotation)
    {
    }
}

public sealed class RectangleStylusShape : StylusShape
{
    public RectangleStylusShape(double width, double height)
        : this(width, height, 0f)
    {
    }

    public RectangleStylusShape(double width, double height, double rotation)
        : base(StylusTip.Rectangle, width, height, rotation)
    {
    }
}