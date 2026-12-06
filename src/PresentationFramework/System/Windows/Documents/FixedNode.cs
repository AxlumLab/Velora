// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Text;

//
// Description:
//      FixedNode is an immutable type that represents a fast and
//      efficient way to orderly locate an element in a fixed document
//      It is inserted into Fixed Order, which provides a linear view
//      of the fixed document.
//

namespace System.Windows.Documents;

internal struct FixedNode : IComparable
{
    // Factory method to create a fixed node from its path
    // Avoiding create ArrayList if possible
    // Most common case childLevel is either 1, 2  level deep.
    // level 0 is always the page
    internal static FixedNode Create(int pageIndex, int childLevels, int level1Index, int level2Index, int[] childPath)
    {
        Debug.Assert(childLevels >= 1);
        return childLevels switch
        {
            1 => new FixedNode(pageIndex, level1Index),
            2 => new FixedNode(pageIndex, level1Index, level2Index),
            _ => Create(pageIndex, childPath)
        };
    }

    internal static FixedNode Create(int pageIndex, int[] childPath)
    {
        Debug.Assert(childPath != null);
        var completePath = new int[childPath.Length + 1];
        completePath[0] = pageIndex;
        childPath.CopyTo(completePath, 1);

        return new FixedNode(completePath);
    }


    private FixedNode(int page, int level1Index)
    {
        _path = new int[2];
        _path[0] = page;
        _path[1] = level1Index;
    }


    // Ctor for common case Level 2 leaf node
    private FixedNode(int page, int level1Index, int level2Index)
    {
        _path = new int[3];
        _path[0] = page;
        _path[1] = level1Index;
        _path[2] = level2Index;
    }

    // Ctor for deep nesting case
    private FixedNode(int[] path)
    {
        Debug.Assert(path != null && path.Length >= 2); // At least a page index and an element index
        _path = path;
    }


    // IComparable Override
    public int CompareTo(object o)
    {
        ArgumentNullException.ThrowIfNull(o);

        if (o.GetType() != typeof(FixedNode))
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, o.GetType(), typeof(FixedNode)),
                nameof(o));

        var fixedp = (FixedNode)o;
        return CompareTo(fixedp);
    }


    // Strongly typed compare function to avoid boxing
    // This function wil return 0 if two nodes are parent
    // and child relationship.
    // Positive means this node is before the input node.
    // Negative means this node is after the input node.
    public int CompareTo(FixedNode fixedNode)
    {
        var comp = Page.CompareTo(fixedNode.Page);
        if (comp == 0)
        {
            // compare index when two FixedNodes are in the same page
            var level = 1;
            while (level <= ChildLevels && level <= fixedNode.ChildLevels)
            {
                var thisIndex = this[level];
                var fixedNodeIndex = fixedNode[level];
                if (thisIndex == fixedNodeIndex)
                {
                    level++;
                    continue;
                }

                return thisIndex.CompareTo(fixedNodeIndex);
            }
        }

        return comp;
    }

    internal int ComparetoIndex(int[] childPath)
    {
        for (var i = 0; i < childPath.Length && i < _path.Length - 1; i++)
        {
            if (childPath[i] == _path[i + 1])
                continue;

            return childPath[i].CompareTo(_path[i + 1]);
        }

        return 0;
    }

    public static bool operator <(FixedNode fp1, FixedNode fp2)
    {
        return fp1.CompareTo(fp2) < 0;
    }

    public static bool operator <=(FixedNode fp1, FixedNode fp2)
    {
        return fp1.CompareTo(fp2) <= 0;
    }

    public static bool operator >(FixedNode fp1, FixedNode fp2)
    {
        return fp1.CompareTo(fp2) > 0;
    }

    public static bool operator >=(FixedNode fp1, FixedNode fp2)
    {
        return fp1.CompareTo(fp2) >= 0;
    }


    public override bool Equals(object o)
    {
        if (o is FixedNode) return Equals((FixedNode)o);

        return false;
    }


    // Strongly typed version of Equals to avoid boxing
    public bool Equals(FixedNode fixedp)
    {
        return CompareTo(fixedp) == 0;
    }


    public static bool operator ==(FixedNode fp1, FixedNode fp2)
    {
        return fp1.Equals(fp2);
    }

    public static bool operator !=(FixedNode fp1, FixedNode fp2)
    {
        return !fp1.Equals(fp2);
    }


    public override int GetHashCode()
    {
        //return _path.GetHashCode();
        var hash = 0;
        foreach (var i in _path) hash = 43 * hash + i;
        return hash;
    }

#if DEBUG
    public override string ToString()
    {
        StringBuilder sb = new();
        sb.Append(CultureInfo.InvariantCulture, $"P{_path[0]}-");
        for (var i = 1; i < _path.Length; i++) sb.Append(CultureInfo.InvariantCulture, $"[{_path[i]}]");
        return sb.ToString();
    }
#endif


    internal int Page => _path[0];

    // Accessor to different level of the path
    // Level 0 is always the page index.
    // element index inside the page start from Level 1.
    internal int this[int level]
    {
        get
        {
            Debug.Assert(level < _path.Length);
            return _path[level];
        }
    }

    // element path levels
    // it is always greater than 1.
    internal int ChildLevels
    {
        get
        {
            Debug.Assert(_path.Length >= 2);
            return _path.Length - 1;
        }
    }


    private readonly int[] _path; // path (including PageIndex) to the leaf node
}