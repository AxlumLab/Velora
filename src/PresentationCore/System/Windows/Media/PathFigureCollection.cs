// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

public sealed partial class PathFigureCollection : Animatable, IList, IList<PathFigure>
{
    internal bool CanSerializeToString()
    {
        var canSerializeToString = true;

        for (var i = 0; i < _collection.Count && canSerializeToString; i++)
            canSerializeToString &= _collection[i].CanSerializeToString();

        return canSerializeToString;
    }
}