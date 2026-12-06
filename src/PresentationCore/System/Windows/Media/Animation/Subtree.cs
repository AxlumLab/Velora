// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//                                             

namespace System.Windows.Media.Animation;

[Flags]
internal enum SubtreeFlag
{
    Reset = 1,
    ProcessRoot = 2,
    SkipSubtree = 4
}

internal struct PrefixSubtreeEnumerator
{
    internal PrefixSubtreeEnumerator(Clock root, bool processRoot)
    {
        _rootClock = root;
        Current = null;
        _flags = processRoot ? SubtreeFlag.Reset | SubtreeFlag.ProcessRoot : SubtreeFlag.Reset;
    }


    internal void SkipSubtree()
    {
        _flags |= SubtreeFlag.SkipSubtree;
    }

    public bool MoveNext()
    {
        // Get the iteration started in the right place, if we are just starting
        if ((_flags & SubtreeFlag.Reset) != 0)
        {
            // We are just getting started. The first clock is either the root
            // or its first child
            if ((_flags & SubtreeFlag.ProcessRoot) != 0)
            {
                // Start with the root
                Current = _rootClock;
            }
            else
            {
                // Start with the root's first child
                if (_rootClock != null)
                {
                    if (_rootClock is ClockGroup rootClockGroup)
                        Current = rootClockGroup.FirstChild;
                    else
                        Current = null;
                }
            }

            // Next time we won't be getting started anymore
            _flags &= ~SubtreeFlag.Reset;
        }
        else if (Current != null)
        {
            // The next clock is possibly the first child of the current clock
            var currentClockGroup = Current as ClockGroup;

            var nextClock = currentClockGroup?.FirstChild;

            // Skip the children if explicitly asked to do so, or if there aren't any
            if ((_flags & SubtreeFlag.SkipSubtree) != 0 || nextClock == null)
            {
                // Pop back to the first ancestor that has siblings (current clock included). Don't
                // go back further than the root of the subtree. At the end of this loop, nextClock
                // will point to the proper next clock.
                while (Current != _rootClock && (nextClock = Current.NextSibling) == null)
                    Current = Current.InternalParent;

                // Don't process siblings of the root
                if (Current == _rootClock) nextClock = null;

                _flags &= ~SubtreeFlag.SkipSubtree;
            }

            Current = nextClock;
        }

        return Current != null;
    }

    public void Reset()
    {
        Current = null;
        _flags = (_flags & SubtreeFlag.ProcessRoot) | SubtreeFlag.Reset;
    }


    internal Clock Current { get; private set; }


    private readonly Clock _rootClock;
    private SubtreeFlag _flags;
}

internal struct PostfixSubtreeEnumerator
{
    internal PostfixSubtreeEnumerator(Clock root, bool processRoot)
    {
        _rootClock = root;
        Current = null;
        _flags = processRoot ? SubtreeFlag.Reset | SubtreeFlag.ProcessRoot : SubtreeFlag.Reset;
    }


    public bool MoveNext()
    {
        // Get started in the right place
        if ((_flags & SubtreeFlag.Reset) != 0)
        {
            Current = _rootClock;
            _flags &= ~SubtreeFlag.Reset;
        }
        else if (Current == _rootClock)
        {
            // We last saw the root clock, so we are done
            Current = null;
        }

        // Skip trying to iterate if we are already past the end
        if (Current != null)
        {
            var nextClock = Current;

            // The next clock is either our next sibling's first leaf
            // or, if we don't have a sibling, our parent. If the current
            // clock is null, however, we are just starting, so skip this
            // move and go straight to the descent part
            if (Current != _rootClock && (nextClock = Current.NextSibling) == null)
            {
                // We have no siblings, so the next clock is our parent
                Current = Current.InternalParent;
            }
            else
            {
                // We have a next sibling or we are the root. In either case, find the
                // first leaf clock under this subtree
                ClockGroup currentClockGroup;
                do
                {
                    Current = nextClock;
                    currentClockGroup = Current as ClockGroup;
                } while ((nextClock = Current.FirstChild) != null);
            }

            // Don't process the root, unless specifically requested
            if (Current == _rootClock && (_flags & SubtreeFlag.ProcessRoot) == 0) Current = null;
        }

        return Current != null;
    }


    internal Clock Current { get; private set; }


    private readonly Clock _rootClock;
    private SubtreeFlag _flags;
}