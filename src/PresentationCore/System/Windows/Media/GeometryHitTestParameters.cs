// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using MS.Internal;

namespace System.Windows.Media;

public class GeometryHitTestParameters : HitTestParameters
{
    private readonly MatrixStack _matrixStack;
    private readonly Rect _origBounds;
    private Geometry _hitGeometryCache; // Cached frozen copy we hand out from HitGeometry property.

    public GeometryHitTestParameters(Geometry geometry)
    {
        // This ctor guarantees that we are initialized in the following way:
        //
        //  1.  The geometry provided by the user is unmodified
        //  2.  _hitGeometryInternal is a PathGeometry equivilent to the supplied geometry
        //  3.  _hitGeometryInternal.Tranform is a MatrixTransform equivilent to the supplied
        //      geometry.Transform
        //  4.  _origBounds is the untransformed bounds of the _hitGeometryInternal (inner space).
        //  5.  _bounds is the transformed bounds of the _hitGeometryInternal (outer space).
        //  6.  _matrixStack is an empty stack.            

        ArgumentNullException.ThrowIfNull(geometry);

        // Convert the Geometry to an equivilent PathGeometry up front to prevent
        // conversion on every call to DoesContainWithDetail.  If the geometry is
        // animate this also has the side effect of eliminating animation interplay.
        InternalHitGeometry = geometry.GetAsPathGeometry();

        // If GetAsPathGeometry was a no-op, force the copy because we do not
        // went to modify the user's Geometry.
        if (ReferenceEquals(InternalHitGeometry, geometry)) InternalHitGeometry = InternalHitGeometry.Clone();

        // Convert _hitGeometryInternal.Transform to an equivilent MatrixTransform
        // so that we can aggregate in PushMatrix/PopMatrix without building a
        // TransformCollection.
        var origTransform = InternalHitGeometry.Transform;
        MatrixTransform newTransform = new();

        InternalHitGeometry.Transform = newTransform;

        // Before we initialize MatrixTransform.Matrix, cache the bounds of this
        // geometry without any transforms.
        _origBounds = InternalHitGeometry.Bounds;

        // If we had a non-Identity transform, update our MatrixTransform.Matrix
        // with its Value.  (Note that when GetAsPathGeometry *isn't* a no-op
        // it applies the transform to the figures and returns with a Geometry
        // with an identity Transform.)
        if (origTransform != null && !origTransform.IsIdentity) newTransform.Matrix = origTransform.Value;

        // Initialize the current transformed bounds of this Geometry
        Bounds = InternalHitGeometry.Bounds;
        _matrixStack = new MatrixStack();
    }

    public Geometry HitGeometry
    {
        get
        {
            _hitGeometryCache ??= (Geometry)InternalHitGeometry.GetAsFrozen();

            Debug.Assert(InternalHitGeometry.Transform.Value == _hitGeometryCache.Transform.Value,
                "HitGeometry has a different transform than HitGeometryInternal. Did we forget to invalidate the cache?");

            return _hitGeometryCache;
        }
    }

    // Use this property when retrieving the hit geometry internally.  Right now it avoids a
    // a cast.  In the future it will avoid a copy as well. 
    // There is a bug that allows the HitGeometry returned from GeometryHitTestParamaters
    // to be unintentially mutable, allowing users to modify the hit geometry or attach
    // changed handlers after the GeometryHitTestParamaters is constructed.
    // The value from this property should never be exposed to the user (e.g., do not use it to return
    // hit test results.)

    internal PathGeometry InternalHitGeometry { get; }

    internal Rect Bounds { get; private set; }

    internal void PushMatrix(ref Matrix newMatrix)
    {
        var matrixTransform = (MatrixTransform)InternalHitGeometry.Transform;

        // Grab the old composedMatrix from our MatrixTransform and save
        // it on our MatrixStack.
        var composedMatrix = matrixTransform.Value;
        _matrixStack.Push(ref composedMatrix, false);

        // Compose the new matrix into our MatrixTransform
        MatrixUtil.MultiplyMatrix(ref composedMatrix, ref newMatrix);

        matrixTransform.Matrix = composedMatrix;

        // Update active bounds based on new tranform.
        Bounds = Rect.Transform(_origBounds, composedMatrix);

        ClearHitGeometryCache();
    }

    internal void PopMatrix()
    {
        var matrix = _matrixStack.Peek();

        // Restore saved transform.
        ((MatrixTransform)InternalHitGeometry.Transform).Matrix = matrix;

        // Update active bounds based on new X-form.
        Bounds = Rect.Transform(_origBounds, matrix);

        _matrixStack.Pop();

        ClearHitGeometryCache();
    }

    // This method is called to restore the _hitGeometryInternal's transform to its original state
    // in the event that a user's delegate threw an exception during the hit test walk.
    internal void EmergencyRestoreOriginalTransform()
    {
        // Replace the current transform with the first matrix pushed onto the stack.
        var matrix = ((MatrixTransform)InternalHitGeometry.Transform).Matrix;

        while (!_matrixStack.IsEmpty)
        {
            matrix = _matrixStack.Peek();
            _matrixStack.Pop();
        }

        ((MatrixTransform)InternalHitGeometry.Transform).Matrix = matrix;

        ClearHitGeometryCache();
    }

    // This clears the 
    private void ClearHitGeometryCache()
    {
        _hitGeometryCache = null;
    }
}