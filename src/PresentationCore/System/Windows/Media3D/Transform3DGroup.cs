// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D transform collection.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//


using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

[ContentProperty("Children")]
public sealed partial class Transform3DGroup : Transform3D
{
    public override Matrix3D Value
    {
        get
        {
            ReadPreamble();

            Matrix3D transform = new();
            Append(ref transform);

            return transform;
        }
    }

    public override bool IsAffine
    {
        get
        {
            ReadPreamble();

            var children = Children;
            if (children != null)
                for (int i = 0, count = children.Count; i < count; ++i)
                {
                    var transform = children.Internal_GetItem(i);
                    if (!transform.IsAffine) return false;
                }

            return true;
        }
    }


    internal override void Append(ref Matrix3D matrix)
    {
        var children = Children;
        if (children != null)
            for (int i = 0, count = children.Count; i < count; i++)
                children.Internal_GetItem(i).Append(ref matrix);
    }
}