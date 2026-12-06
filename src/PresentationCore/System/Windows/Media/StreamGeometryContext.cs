// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// This class is used by the StreamGeometry class to generate an inlined,
// flattened geometry stream.

#if !PBTCOMPILER
using System.Windows.Threading;

namespace System.Windows.Media;

#elif PBTCOMPILER
using MS.Internal.Markup;

namespace MS.Internal.Markup
#endif

#if !PBTCOMPILER
public abstract class StreamGeometryContext : DispatcherObject, IDisposable
#else
internal abstract class StreamGeometryContext : IDisposable
#endif
{
    internal StreamGeometryContext()
    {
    }


    void IDisposable.Dispose()
    {
#if ! PBTCOMPILER
        VerifyAccess();
#endif
        DisposeCore();
        GC.SuppressFinalize(this);
    }


    public virtual void Close()
    {
        DisposeCore();
    }


    public abstract void BeginFigure(Point startPoint, bool isFilled, bool isClosed);

    public abstract void LineTo(Point point, bool isStroked, bool isSmoothJoin);

    public abstract void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin);

    public abstract void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin);

    public abstract void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin);

    public abstract void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin);

    public abstract void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin);


    // Special case this one. Bringing in sweep direction requires code-gen changes. 
    // 
#if !PBTCOMPILER
    public abstract void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc,
        SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin);
#else
    public abstract void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, bool sweepDirection, bool isStroked, bool isSmoothJoin);
#endif


    internal virtual void DisposeCore()
    {
    }

    internal abstract void SetClosedState(bool closed);
}