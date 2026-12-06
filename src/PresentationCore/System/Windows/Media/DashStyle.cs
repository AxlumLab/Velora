// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implementation of the class DashStyle
//
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public partial class DashStyle : Animatable, DUCE.IResource
{
    public DashStyle()
    {
    }

    public DashStyle(IEnumerable<double> dashes, double offset)
    {
        Offset = offset;

        if (dashes != null) Dashes = new DoubleCollection(dashes);
    }


    internal unsafe void GetDashData(MIL_PEN_DATA* pData, out double[] dashArray)
    {
        var vDashes = Dashes;
        var count = 0;

        if (vDashes != null) count = vDashes.Count;

        pData->DashArraySize = (uint)count * sizeof(double);
        pData->DashOffset = Offset;

        if (count > 0)
            dashArray = vDashes._collection.ToArray();
        else
            dashArray = null;
    }
}