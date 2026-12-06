// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Empty enumerator
//

using System.Collections;

namespace MS.Internal.Controls;

internal class EmptyEnumerator : IEnumerator
{
    private static IEnumerator _instance;

    // singleton class, private ctor
    private EmptyEnumerator()
    {
    }

    public static IEnumerator Instance
    {
        get
        {
            _instance ??= new EmptyEnumerator();
            return _instance;
        }
    }

    public void Reset()
    {
    }

    public bool MoveNext()
    {
        return false;
    }

    public object Current => throw new InvalidOperationException();
}