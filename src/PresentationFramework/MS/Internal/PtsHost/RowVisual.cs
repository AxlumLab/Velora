// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: Row visual is used to group cell visuals of cells 
//              belonging to the row. 
//              The only reason for RowVisual existence is keeping 
//              a reference to the associated row object. 
//
//

using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.PtsHost;

internal sealed class RowVisual : ContainerVisual
{
    internal RowVisual(TableRow row)
    {
        Row = row;
    }


    internal TableRow Row { get; }
}