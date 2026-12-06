// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


// Primary root namespace for TabletPC/Ink/Handwriting/Recognition in .NET

namespace MS.Internal.Ink.InkSerializedFormat;

internal class TransformDescriptor
{
    public KnownTagCache.KnownTagIndex Tag { get; set; } = KnownTagCache.KnownTagIndex.Unknown;

    public uint Size { get; set; }

    public double[] Transform { get; } = new double[6];

    public bool Compare(TransformDescriptor that)
    {
        if (that.Tag == Tag)
        {
            if (that.Size == Size)
            {
                for (var i = 0; i < Size; i++)
                    if (!DoubleUtil.AreClose(that.Transform[i], Transform[i]))
                        return false;
                return true;
            }

            return false;
        }

        return false;
    }
}