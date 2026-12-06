// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* Description:
*
*
\***************************************************************************/

using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class Transform : GeneralTransform
{
    internal Transform()
    {
    }

    public static Transform Identity { get; } = MakeIdentityTransform();

    public abstract Matrix Value { get; }

    internal abstract bool IsIdentity { get; }


    public override GeneralTransform Inverse
    {
        get
        {
            ReadPreamble();

            var matrix = Value;

            if (!matrix.HasInverse) return null;

            matrix.Invert();
            return new MatrixTransform(matrix);
        }
    }

    internal override Transform AffineTransform => this;

    private static Transform MakeIdentityTransform()
    {
        Transform identity = new MatrixTransform(Matrix.Identity);
        identity.Freeze();
        return identity;
    }

    internal virtual bool CanSerializeToString()
    {
        return false;
    }


    internal virtual void TransformRect(ref Rect rect)
    {
        var matrix = Value;
        MatrixUtil.TransformRect(ref rect, ref matrix);
    }

    internal virtual void MultiplyValueByMatrix(ref Matrix result, ref Matrix matrixToMultiplyBy)
    {
        result = Value;
        MatrixUtil.MultiplyMatrix(ref result, ref matrixToMultiplyBy);
    }

    internal virtual unsafe void ConvertToD3DMATRIX( /* out */ D3DMATRIX* milMatrix)
    {
        var matrix = Value;
        MILUtilities.ConvertToD3DMATRIX(&matrix, milMatrix);
    }


    internal static void GetTransformValue(
        Transform transform,
        out Matrix currentTransformValue
    )
    {
        if (transform != null)
            currentTransformValue = transform.Value;
        else
            currentTransformValue = Matrix.Identity;
    }

    public override bool TryTransform(Point inPoint, out Point result)
    {
        var m = Value;
        result = m.Transform(inPoint);
        return true;
    }

    public override Rect TransformBounds(Rect rect)
    {
        TransformRect(ref rect);
        return rect;
    }
}