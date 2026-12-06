// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

//
// Description:
//      FixedLineResult represents a per-line layout info for a fixe page
//

namespace System.Windows.Documents;

internal sealed class FixedLineResult : IComparable
{
    internal FixedLineResult(FixedNode[] nodes, Rect layoutBox)
    {
        Nodes = nodes;
        LayoutBox = layoutBox;
    }


    //
    internal FixedNode Start => Nodes[0];

    internal FixedNode End => Nodes[^1];

    internal FixedNode[] Nodes { get; }

    internal double BaseLine => LayoutBox.Bottom;

    internal Rect LayoutBox { get; }


    // IComparable Override
    public int CompareTo(object o)
    {
        ArgumentNullException.ThrowIfNull(o);

        if (o.GetType() != typeof(FixedLineResult))
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, o.GetType(), typeof(FixedLineResult)),
                nameof(o));

        var lineResult = (FixedLineResult)o;
        return BaseLine.CompareTo(lineResult.BaseLine);
    }


#if DEBUG
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"FLR[{Start}:{End}][{BaseLine}][{LayoutBox}]");
    }
#endif
}