// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal;

internal static class TraceLevelStore
{
    //
    //  Private Fields
    //

    private static readonly Dictionary<Key, PresentationTraceLevel> _dictionary = new();

    //
    //  Constructors
    //


    //
    //  Internal Methods
    //

    internal static PresentationTraceLevel GetTraceLevel(object element)
    {
        PresentationTraceLevel result;

        if (element == null || _dictionary.Count == 0)
            result = PresentationTraceLevel.None;
        else
            lock (_dictionary)
            {
                Key key = new(element);
                if (!_dictionary.TryGetValue(key, out result)) result = PresentationTraceLevel.None;
            }

        return result;
    }

    internal static void SetTraceLevel(object element, PresentationTraceLevel traceLevel)
    {
        if (element == null)
            return;

        lock (_dictionary)
        {
            Key key = new(element, true);

            if (traceLevel > PresentationTraceLevel.None)
                _dictionary[key] = traceLevel;
            else
                _dictionary.Remove(key);
        }
    }


    // the key for the dictionary:  <((element)), hashcode>
    private struct Key
    {
        internal Key(object element, bool useWeakRef)
        {
            _element = new WeakReference(element);
            _hashcode = element.GetHashCode();
        }

        internal Key(object element)
        {
            _element = element;
            _hashcode = element.GetHashCode();
        }

        public override int GetHashCode()
        {
#if DEBUG
            var element = _element is WeakReference wr ? wr.Target : _element;
            if (element != null)
            {
                var hashcode = element.GetHashCode();
                Debug.Assert(hashcode == _hashcode, "hashcodes disagree");
            }
#endif

            return _hashcode;
        }

        public override bool Equals(object o)
        {
            if (o is Key)
            {
                WeakReference wr;
                var that = (Key)o;

                if (_hashcode != that._hashcode)
                    return false;

                wr = _element as WeakReference;
                var s1 = wr != null ? wr.Target : _element;
                wr = that._element as WeakReference;
                var s2 = wr != null ? wr.Target : that._element;

                if (s1 != null && s2 != null)
                    return s1 == s2;
                return _element == that._element;
            }

            return false;
        }

        public static bool operator ==(Key key1, Key key2)
        {
            return key1.Equals(key2);
        }

        public static bool operator !=(Key key1, Key key2)
        {
            return !key1.Equals(key2);
        }

        private readonly object _element; // lookup: direct ref.  In table: WeakRef
        private readonly int _hashcode; // cached, in case source is GC'd
    }
}