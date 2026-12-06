// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D matrix transform.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

namespace System.Windows.Media.Media3D;

public sealed partial class MatrixTransform3D : Transform3D
{
    public MatrixTransform3D()
    {
    }

    public MatrixTransform3D(Matrix3D matrix)
    {
        Matrix = matrix;
    }


    public override Matrix3D Value => Matrix;

    public override bool IsAffine => Matrix.IsAffine;


    internal override void Append(ref Matrix3D matrix)
    {
        matrix *= Matrix;
    }
}