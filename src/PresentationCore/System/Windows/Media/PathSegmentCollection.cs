// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections;
using System.Text;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class PathSegmentCollection : Animatable, IList, IList<PathSegment>
{
    internal bool CanSerializeToString()
    {
        var canSerialize = true;

        for (var i = 0; i < _collection.Count; i++)
            if (!_collection[i].IsStroked)
            {
                canSerialize = false;
                break;
            }

        return canSerialize;
    }

    internal string ConvertToString(string format, IFormatProvider provider)
    {
        if (_collection.Count == 0) return string.Empty;

        StringBuilder str = new();

        for (var i = 0; i < _collection.Count; i++) str.Append(_collection[i].ConvertToString(format, provider));

        return str.ToString();
    }
}