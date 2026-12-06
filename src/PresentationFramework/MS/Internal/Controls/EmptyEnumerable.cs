// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Empty enumerable
//

using System.Collections;

namespace MS.Internal.Controls;

internal class EmptyEnumerable : IEnumerable
{
    private static IEnumerable _instance;

    // singleton class, private ctor
    private EmptyEnumerable()
    {
    }

    public static IEnumerable Instance
    {
        get
        {
            _instance ??= new EmptyEnumerable();
            return _instance;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return EmptyEnumerator.Instance;
    }
}