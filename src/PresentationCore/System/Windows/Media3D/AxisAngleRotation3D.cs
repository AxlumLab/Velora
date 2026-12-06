// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using MS.Internal;

namespace System.Windows.Media.Media3D;

public partial class AxisAngleRotation3D
{
    // Arbitrary quaternion that will signify that our cached quat is dirty
    // Reasonable quaternions are normalized so it's very unlikely that this
    // will ever occurr in a normal application.
    internal static readonly Quaternion c_dirtyQuaternion = new(
        Math.E, Math.PI, Math.E * Math.PI, 55.0
    );


    private Quaternion _cachedQuaternionValue = c_dirtyQuaternion;


    public AxisAngleRotation3D()
    {
    }

    public AxisAngleRotation3D(Vector3D axis, double angle)
    {
        Axis = axis;
        Angle = angle;
    }


    // Used by animation to get a snapshot of the current rotational
    // configuration for interpolation in Rotation3DAnimations.
    internal override Quaternion InternalQuaternion
    {
        get
        {
            if (_cachedQuaternionValue == c_dirtyQuaternion)
            {
                var axis = Axis;

                // Quaternion's axis/angle ctor throws if the axis has zero length.
                //
                // This threshold needs to match the one we used in D3DXVec3Normalize (d3dxmath9.cpp)
                // and in unmanaged code.  See also AxisAngleRotation3D.cpp.
                if (axis.LengthSquared > DoubleUtil.FLT_MIN)
                    _cachedQuaternionValue = new Quaternion(axis, Angle);
                else
                    // If we have a zero-length axis we return identity (i.e.,
                    // we consider this to be no rotation.)
                    _cachedQuaternionValue = Quaternion.Identity;
            }

            return _cachedQuaternionValue;
        }
    }


    internal void AxisPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        _cachedQuaternionValue = c_dirtyQuaternion;
    }

    internal void AnglePropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        _cachedQuaternionValue = c_dirtyQuaternion;
    }
}