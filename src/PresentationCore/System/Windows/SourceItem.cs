// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

// An item in the source context
internal struct SourceItem
{
    // Constructor for SourceItem
    internal SourceItem(int startIndex, object source)
    {
        StartIndex = startIndex;
        Source = source;
    }


    // Gettor for StartIndex
    internal int StartIndex { get; }

    // Gettor for Source
    internal object Source { get; }

    /*
    Commented out to avoid "uncalled private code" fxcop violation

    internal void Clear()
    {
        _startIndex = -1;
        _source = null;
    }
    */

    public override bool Equals(object o)
    {
        return Equals((SourceItem)o);
    }

    public bool Equals(SourceItem sourceItem)
    {
        return sourceItem.StartIndex == StartIndex &&
               sourceItem.Source == Source;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public static bool operator ==(SourceItem sourceItem1, SourceItem sourceItem2)
    {
        return sourceItem1.Equals(sourceItem2);
    }

    public static bool operator !=(SourceItem sourceItem1, SourceItem sourceItem2)
    {
        return !sourceItem1.Equals(sourceItem2);
    }
}