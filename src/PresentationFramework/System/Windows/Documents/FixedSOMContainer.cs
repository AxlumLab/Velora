// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
    Description:
       Abstract class that provides a common base class for all semantic containers
--*/

namespace System.Windows.Documents;

internal abstract class FixedSOMContainer : FixedSOMSemanticBox, IComparable
{
    protected List<FixedNode> _fixedNodes;


    protected List<FixedSOMSemanticBox> _semanticBoxes;

    protected FixedSOMContainer()
    {
        _semanticBoxes = new List<FixedSOMSemanticBox>();
    }


    internal virtual FixedElement.ElementType[] ElementTypes => [];

    public List<FixedSOMSemanticBox> SemanticBoxes
    {
        get => _semanticBoxes;
        set => _semanticBoxes = value;
    }

    public List<FixedNode> FixedNodes
    {
        get
        {
            if (_fixedNodes == null) _ConstructFixedNodes();
            return _fixedNodes;
        }
    }

    int IComparable.CompareTo(object comparedObj)
    {
        var result = int.MinValue;

        var compared = comparedObj as FixedSOMPageElement;
        var This = this as FixedSOMPageElement;

        Debug.Assert(compared != null);
        Debug.Assert(This != null);
        if (compared == null)
            throw new ArgumentException(
                SR.Format(SR.UnexpectedParameterType, comparedObj.GetType(), typeof(FixedSOMContainer)),
                nameof(comparedObj));
        var compareHor = _CompareHorizontal(compared, false);
        var compareVer = _CompareVertical(compared);

        Debug.Assert(compareHor != SpatialComparison.None);
        Debug.Assert(compareVer != SpatialComparison.None);

        switch (compareHor)
        {
            case SpatialComparison.Before:
                if (compareVer != SpatialComparison.After) result = -1;
                break;

            case SpatialComparison.After:
                if (compareVer != SpatialComparison.Before) result = 1;
                break;

            case SpatialComparison.OverlapBefore:
                if (compareVer == SpatialComparison.Before)
                    result = -1;
                else if (compareVer == SpatialComparison.After) result = 1;
                break;

            case SpatialComparison.OverlapAfter:
                if (compareVer == SpatialComparison.After)
                    result = 1;
                else if (compareVer == SpatialComparison.Before) result = -1;
                break;

            case SpatialComparison.Equal:
                switch (compareVer)
                {
                    case SpatialComparison.After:
                    case SpatialComparison.OverlapAfter:
                        result = 1;
                        break;
                    case SpatialComparison.Before:
                    case SpatialComparison.OverlapBefore:
                        result = -1;
                        break;
                    case SpatialComparison.Equal:
                        result = 0;
                        break;
                    default:
                        Debug.Assert(false);
                        break;
                }

                break;

            default:
                //Shouldn't happen
                Debug.Assert(false);
                break;
        }

        if (result == int.MinValue)
        {
            //Indecisive. Does markup order help?

            if (This.FixedNodes.Count == 0 || compared.FixedNodes.Count == 0)
            {
                result = 0;
            }
            else
            {
                var thisObjFirstNode = This.FixedNodes[0];
                var thisObjLastNode = This.FixedNodes[^1];

                var otherObjFirstNode = compared.FixedNodes[0];
                var otherObjLastNode = compared.FixedNodes[^1];

                if (This.FixedSOMPage.MarkupOrder.IndexOf(otherObjFirstNode) -
                    This.FixedSOMPage.MarkupOrder.IndexOf(thisObjLastNode) == 1)
                {
                    result = -1;
                }
                else if (This.FixedSOMPage.MarkupOrder.IndexOf(otherObjLastNode) -
                         This.FixedSOMPage.MarkupOrder.IndexOf(thisObjFirstNode) == 1)
                {
                    result = 1;
                }
                else
                {
                    //Indecisive. Whichever is below comes after; if same whichever is on the right comes after
                    var absVerComparison = _SpatialToAbsoluteComparison(compareVer);
                    result = absVerComparison != 0 ? absVerComparison : _SpatialToAbsoluteComparison(compareHor);
                }
            }
        }

        return result;
    }

    protected void AddSorted(FixedSOMSemanticBox box)
    {
        var i = _semanticBoxes.Count - 1;
        for (; i >= 0; i--)
            if (box.CompareTo(_semanticBoxes[i]) == 1)
                break;

        _semanticBoxes.Insert(i + 1, box);

        _UpdateBoundingRect(box.BoundingRect);
    }

    protected void Add(FixedSOMSemanticBox box)
    {
        _semanticBoxes.Add(box);
        _UpdateBoundingRect(box.BoundingRect);
    }


    private void _ConstructFixedNodes()
    {
        _fixedNodes = new List<FixedNode>();
        foreach (var box in _semanticBoxes)
            if (box is FixedSOMElement element)
            {
                _fixedNodes.Add(element.FixedNode);
            }
            else
            {
                var container = box as FixedSOMContainer;
                Debug.Assert(container != null);
                var nodes = container.FixedNodes;
                foreach (var node in nodes) _fixedNodes.Add(node);
            }
    }

    private void _UpdateBoundingRect(Rect rect)
    {
        if (_boundingRect.IsEmpty)
            _boundingRect = rect;
        else
            _boundingRect.Union(rect);
    }
}