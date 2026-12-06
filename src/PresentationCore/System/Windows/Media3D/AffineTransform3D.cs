// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Affine 3D transformations. 
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht 
//
//

namespace System.Windows.Media.Media3D;

public abstract partial class AffineTransform3D : Transform3D
{
    // Prevent 3rd parties from extending this abstract base class.
    internal AffineTransform3D()
    {
    }


    public override bool IsAffine
    {
        get
        {
            ReadPreamble();

            // All subclasses should be affine by definition.
            return true;
        }
    }
}