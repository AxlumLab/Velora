// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

//
// Description:
//      FixedPosition represents a hit-testable position in a fixed document's tree.
//

namespace System.Windows.Documents;

internal struct FixedPosition
{
    internal FixedPosition(FixedNode fixedNode, int offset)
    {
        Node = fixedNode;
        Offset = offset;
    }


#if DEBUG
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"FN[{Node}]-Offset[{Offset}]");
    }
#endif


    //
    internal int Page => Node.Page;

    //
    internal FixedNode Node { get; }

    internal int Offset { get; }
}