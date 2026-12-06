// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using MS.Internal;

namespace System.Windows.Documents;

internal class TextElementEnumerator<TextElementType> : IEnumerator<TextElementType> where TextElementType : TextElement
{
    private readonly TextPointer _end;

    // Backing store generation when this enumerator was created.
    private readonly uint _generation;


    // Edges of the span to enumerator over.
    private readonly TextPointer _start;

    // Calculated content at the current position.
    private TextElementType _current;

    // Current position in the enumeration.
    private TextPointer _navigator;


    // Creates an enumerator instance.
    // Null start/end creates an empty enumerator.
    internal TextElementEnumerator(TextPointer start, TextPointer end)
    {
        Invariant.Assert((start != null && end != null) || (start == null && end == null),
            "If start is null end should be null!");

        _start = start;
        _end = end;

        // Remember what generation the backing store was in when we started,
        // so we can throw if this enumerator is accessed after content has
        // changed.
        if (_start != null) _generation = _start.TextContainer.Generation;
    }


    public void Dispose()
    {
        // Empty the enumerator
        _current = null;
        _navigator = null;
        GC.SuppressFinalize(this);
    }

    object IEnumerator.Current => Current;

    public TextElementType Current
    {
        get
        {
            if (_navigator == null)
                // IEnumerator.Current is documented to throw this exception
                throw new InvalidOperationException(SR.EnumeratorNotStarted);

            if (_current == null)
                // IEnumerator.Current is documented to throw this exception
                throw new InvalidOperationException(SR.EnumeratorReachedEnd);

            return _current;
        }
    }

    public bool MoveNext()
    {
        // Throw if the tree has been modified since this enumerator was created.
        if (_start != null && _generation != _start.TextContainer.Generation)
            throw new InvalidOperationException(SR.EnumeratorVersionChanged);

        // Return false if the collection is empty
        if (_start == null || _start.CompareTo(_end) == 0) return false;

        // Return false if the navigator reached the end of the collection
        if (_navigator != null && _navigator.CompareTo(_end) >= 0) return false;

        // Advance the navigator
        if (_navigator == null)
        {
            // Set it to the first element for the very first move
            _navigator = new TextPointer(_start);
            _navigator.MoveToNextContextPosition(LogicalDirection.Forward);
        }
        else
        {
            // Move to the next element in the collection
            Invariant.Assert(_navigator.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementStart,
                "Unexpected run type in TextElementEnumerator");

            _navigator.MoveToElementEdge(ElementEdge.AfterEnd);
            _navigator.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        // Update current cache
        if (_navigator.CompareTo(_end) < 0)
            _current = (TextElementType)_navigator.Parent;
        else
            _current = null;

        // Return true if the content was found
        return _current != null;
    }

    public void Reset()
    {
        // Throw if the tree has been modified since this enumerator was created.
        if (_start != null && _generation != _start.TextContainer.Generation)
            throw new InvalidOperationException(SR.EnumeratorVersionChanged);

        _navigator = null;
        _current = null;
    }
}