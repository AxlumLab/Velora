// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;

/*++
    Description:
       A concrete container that can be used to put together to group different or same types of containers
--*/

namespace System.Windows.Documents;

internal class FixedSOMGroup : FixedSOMPageElement, IComparable
{
    private int _LTRCount;

    private int _RTLCount;

    public FixedSOMGroup(FixedSOMPage page) : base(page)
    {
    }


    public override bool IsRTL => _RTLCount > _LTRCount;


    int IComparable.CompareTo(object comparedObj)
    {
        var result = int.MinValue;

        var compared = comparedObj as FixedSOMGroup;

        Debug.Assert(compared != null);

        if (compared == null)
            throw new ArgumentException(
                SR.Format(SR.UnexpectedParameterType, comparedObj.GetType(), typeof(FixedSOMGroup)),
                nameof(comparedObj));

        var RTL = IsRTL && compared.IsRTL;
        var compareHor = _CompareHorizontal(compared, RTL);
        var compareVer = _CompareVertical(compared);

        Debug.Assert(compareHor != SpatialComparison.None);
        Debug.Assert(compareVer != SpatialComparison.None);

        switch (compareVer)
        {
            case SpatialComparison.Before:
                result = -1;
                break;

            case SpatialComparison.After:
                result = 1;
                break;

            case SpatialComparison.OverlapBefore:
                if ((int)compareHor <= (int)SpatialComparison.Equal)
                    result = -1;
                else
                    result = 1;
                break;

            case SpatialComparison.OverlapAfter:
                if ((int)compareHor >= (int)SpatialComparison.Equal)
                    result = 1;
                else
                    result = -1;
                break;


            case SpatialComparison.Equal:
                switch (compareHor)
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

        return result;
    }


    public void AddContainer(FixedSOMPageElement pageElement)
    {
        if (pageElement is not FixedSOMFixedBlock block || (!block.IsFloatingImage && !block.IsWhiteSpace))
        {
            if (pageElement.IsRTL)
                _RTLCount++;
            else
                _LTRCount++;
        }

        _semanticBoxes.Add(pageElement);

        if (_boundingRect.IsEmpty)
            _boundingRect = pageElement.BoundingRect;
        else
            _boundingRect.Union(pageElement.BoundingRect);
    }

#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        Pen pen = new(Brushes.Maroon, 3);
        var rect = _boundingRect;
        rect.Inflate(5, 5);
        dc.DrawRectangle(null, pen, rect);

        if (label != null)
        {
            if (IsRTL) label += "R";
            RenderLabel(dc, label);
        }

        foreach (var box in _semanticBoxes) box.Render(dc, "", debugVisual);
    }

#endif
}