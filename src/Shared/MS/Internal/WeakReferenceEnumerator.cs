// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace MS.Internal;

internal struct WeakReferenceListEnumerator : IEnumerator
{
    public WeakReferenceListEnumerator(ArrayList List)
    {
        _i = 0;
        _List = List;
        _StrongReference = null;
    }

    object IEnumerator.Current => Current;

    public object Current
    {
        get
        {
            if (null == _StrongReference) throw new InvalidOperationException(SR.Enumerator_VerifyContext);
            return _StrongReference;
        }
    }

    public bool MoveNext()
    {
        object obj = null;
        while (_i < _List.Count)
        {
            var weakRef = (WeakReference)_List[_i++];
            obj = weakRef.Target;
            if (null != obj)
                break;
        }

        _StrongReference = obj;
        return null != obj;
    }

    public void Reset()
    {
        _i = 0;
        _StrongReference = null;
    }

    private int _i;
    private readonly ArrayList _List;
    private object _StrongReference;
}