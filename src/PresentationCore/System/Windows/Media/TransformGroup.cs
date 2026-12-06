// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Markup;

namespace System.Windows.Media;

[ContentProperty("Children")]
public sealed partial class TransformGroup : Transform
{
    public override Matrix Value
    {
        get
        {
            ReadPreamble();

            var children = Children;
            if (children == null || children.Count == 0) return new Matrix();

            var transform = children.Internal_GetItem(0).Value;

            for (var i = 1; i < children.Count; i++) transform *= children.Internal_GetItem(i).Value;

            return transform;
        }
    }

    internal override bool IsIdentity
    {
        get
        {
            var children = Children;
            if (children == null || children.Count == 0) return true;

            for (var i = 0; i < children.Count; i++)
                if (!children.Internal_GetItem(i).IsIdentity)
                    return false;

            return true;
        }
    }


    internal override bool CanSerializeToString()
    {
        return false;
    }
}