// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media.Animation;

internal struct WeakRefEnumerator<T>
{
    internal WeakRefEnumerator(List<WeakReference> list)
    {
        _list = list;
        _readIndex = 0;
        _writeIndex = 0;
        _current = default;

#if DEBUG
        _valid = false;
#endif // DEBUG
    }


    internal T Current
    {
        get
        {
#if DEBUG
            Debug.Assert(_valid);
#endif // DEBUG

            return _current;
        }
    }

    internal int CurrentIndex
    {
        get
        {
#if DEBUG
            Debug.Assert(_valid);
#endif // DEBUG

            return _writeIndex - 1;
        }
    }


    internal void Dispose()
    {
        // Remove only those elements that we've previously seen.
        // This means removing the range between the read and write
        // indices, as that's dead space in the collection.
        if (_readIndex != _writeIndex)
        {
            _list.RemoveRange(_writeIndex, _readIndex - _writeIndex);
            _readIndex = _writeIndex = _list.Count;
        }

        _current = default;

#if DEBUG
        _valid = false;
#endif // DEBUG
    }

    internal bool MoveNext()
    {
        // Get a reference to the next element that has not yet been
        // garbage-collected
        while (_readIndex < _list.Count)
        {
            var currentRef = _list[_readIndex];
            _current = (T)currentRef.Target;
            if (_current != null)
            {
                // Found a live object. First compress the list, which
                // is necessary if we've previously seen GC'ed objects.
                if (_writeIndex != _readIndex) _list[_writeIndex] = currentRef;

                // Update internal state and return the found element
                _readIndex++;
                _writeIndex++;

#if DEBUG
                _valid = true;
#endif // DEBUG

                return true;
            }

            // This object was garbage-collected, so keep looking
            _readIndex++;
        }

        // If we get here we didn't have any more live elements in the
        // collection, so we should return false. This is also a good
        // opportunity to clean up the list as necessary.
        Dispose();

        return false;
    }


    private readonly List<WeakReference> _list;
    private T _current;
    private int _readIndex;
    private int _writeIndex;

#if DEBUG
    private bool _valid;
#endif // DEBUG
}