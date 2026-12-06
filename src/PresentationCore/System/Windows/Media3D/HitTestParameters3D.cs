// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//

namespace System.Windows.Media.Media3D;

public abstract class HitTestParameters3D
{
    private readonly Matrix3DStack _modelTransformStack = new();
    private readonly Matrix3DStack _visualTransformStack = new();
    internal GeometryModel3D CurrentGeometry;
    internal Model3D CurrentModel;

    internal Visual3D CurrentVisual;


    private Matrix3D? _hitTestProjectionMatrix;


    // Internal to prevent 3rd parties from extending this abstract base class.
    internal HitTestParameters3D()
    {
    }


    internal bool HasWorldTransformMatrix => _visualTransformStack.Count > 0 || _modelTransformStack.Count > 0;

    internal Matrix3D WorldTransformMatrix
    {
        get
        {
            Debug.Assert(HasWorldTransformMatrix,
                "Check HasWorldTransformMatrix before accessing WorldTransformMatrix.");

            if (_modelTransformStack.IsEmpty) return _visualTransformStack.Top;

            if (_visualTransformStack.IsEmpty) return _modelTransformStack.Top;

            return _modelTransformStack.Top * _visualTransformStack.Top;
        }
    }


    internal bool HasModelTransformMatrix => _modelTransformStack.Count > 0;

    internal Matrix3D ModelTransformMatrix
    {
        get
        {
            Debug.Assert(HasModelTransformMatrix,
                "Check HasModelTransformMatrix before accessing ModelTransformMatrix.");

            return _modelTransformStack.Top;
        }
    }

    internal bool HasHitTestProjectionMatrix => _hitTestProjectionMatrix != null;

    internal Matrix3D HitTestProjectionMatrix
    {
        get
        {
            Debug.Assert(HasHitTestProjectionMatrix,
                "Check HasHitTestProjectionMatrix before accessing HitTestProjectionMatrix.");

            return _hitTestProjectionMatrix.Value;
        }

        set => _hitTestProjectionMatrix = value;
    }


    internal void PushVisualTransform(Transform3D transform)
    {
        Debug.Assert(!HasModelTransformMatrix,
            "ModelTransform stack should be empty when pusing a visual transform");

        if (transform != null && transform != Transform3D.Identity) _visualTransformStack.Push(transform.Value);
    }

    internal void PushModelTransform(Transform3D transform)
    {
        if (transform != null && transform != Transform3D.Identity) _modelTransformStack.Push(transform.Value);
    }

    internal void PopTransform(Transform3D transform)
    {
        if (transform != null && transform != Transform3D.Identity)
        {
            if (_modelTransformStack.Count > 0)
                _modelTransformStack.Pop();
            else
                _visualTransformStack.Pop();
        }
    }
}