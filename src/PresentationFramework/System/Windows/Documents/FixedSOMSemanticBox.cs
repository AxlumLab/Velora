// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;
using MS.Internal.FontCache;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;

/*++
    Description:
        This class is the abstract base class for all the objects in SOM. It consists of a bounding rectangle, and
        implements IComparable interface to figure out content ordering on the page
--*/

namespace System.Windows.Documents;

internal abstract class FixedSOMSemanticBox : IComparable
{
    protected Rect _boundingRect;

    public FixedSOMSemanticBox()
    {
        _boundingRect = Rect.Empty;
    }

    public FixedSOMSemanticBox(Rect boundingRect)
    {
        _boundingRect = boundingRect;
    }


    public Rect BoundingRect
    {
        get => _boundingRect;
        set => _boundingRect = value;
    }


    int IComparable.CompareTo(object o)
    {
        return CompareTo(o);
    }

    public virtual void SetRTFProperties(FixedElement element)
    {
    }

    public int CompareTo(object o)
    {
        Debug.Assert(o != null);

        if (o is not FixedSOMSemanticBox)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, o.GetType(), typeof(FixedSOMSemanticBox)),
                nameof(o));

        var compareHor = _CompareHorizontal(o as FixedSOMSemanticBox, false);

        var compareVer = _CompareVertical(o as FixedSOMSemanticBox);
        Debug.Assert(compareHor != SpatialComparison.None && compareVer != SpatialComparison.None);

        int result;
        if (compareHor == SpatialComparison.Equal && compareVer == SpatialComparison.Equal)
        {
            result = 0;
        }
        else if (compareHor == SpatialComparison.Equal)
        {
            if (compareVer is SpatialComparison.Before or SpatialComparison.OverlapBefore)
                result = -1;
            else
                result = 1;
        }
        else if (compareVer == SpatialComparison.Equal)
        {
            if (compareHor is SpatialComparison.Before or SpatialComparison.OverlapBefore)
                result = -1;
            else
                result = 1;
        }
        else if (compareHor == SpatialComparison.Before)
        {
            result = -1;
        }
        else if (compareHor == SpatialComparison.After)
        {
            result = 1;
        }
        else
        {
            //Objects overlap
            if (compareVer == SpatialComparison.Before)
                result = -1;
            else if (compareVer == SpatialComparison.After)
                result = 1;
            //These objects intersect.
            else if (compareHor == SpatialComparison.OverlapBefore)
                result = -1;
            else
                result = 1;
        }

        return result;
    }


    //Method that compares horizontally according to specific reading order
    protected SpatialComparison _CompareHorizontal(FixedSOMSemanticBox otherBox, bool RTL)
    {
        var result = SpatialComparison.None;

        var thisRect = BoundingRect;
        var otherRect = otherBox.BoundingRect;

        var thisRectRefX = RTL ? thisRect.Right : thisRect.Left;
        var otherRectRefX = RTL ? otherRect.Right : otherRect.Left;

        if (thisRectRefX == otherRectRefX)
        {
            result = SpatialComparison.Equal;
        }
        //Easiest way: calculate as if it's LTR and invert the result if RTL
        else if (thisRect.Right < otherRect.Left)
        {
            //Clearly before the other object
            result = SpatialComparison.Before;
        }
        else if (otherRect.Right < thisRect.Left)
        {
            //Clearly after the other object
            result = SpatialComparison.After;
        }
        else
        {
            var overlap = Math.Abs(thisRectRefX - otherRectRefX);
            var longerWidth = thisRect.Width > otherRect.Width ? thisRect.Width : otherRect.Width;

            if (overlap / longerWidth < 0.1)
                //If less than 10% overlap then assume these are equal in horizontal comparison
                result = SpatialComparison.Equal;

            //Objects overlap
            else if (thisRect.Left < otherRect.Left)
                result = SpatialComparison.OverlapBefore;
            else
                result = SpatialComparison.OverlapAfter;
        }

        if (RTL && result != SpatialComparison.Equal) result = _InvertSpatialComparison(result);
        return result;
    }

    //Method that compares horizontally according to specific reading order
    //In the future we should take into account the document language and plug it into this algorithm
    protected SpatialComparison _CompareVertical(FixedSOMSemanticBox otherBox)
    {
        var result = SpatialComparison.None;

        var thisRect = BoundingRect;
        var otherRect = otherBox.BoundingRect;

        if (thisRect.Top == otherRect.Top)
        {
            result = SpatialComparison.Equal;
        }
        else if (thisRect.Bottom <= otherRect.Top)
        {
            //Clearly before the other object
            result = SpatialComparison.Before;
        }
        else if (otherRect.Bottom <= thisRect.Top)
        {
            //Clearly after the other object
            result = SpatialComparison.After;
        }
        else
        {
            //Objects overlap
            if (thisRect.Top < otherRect.Top)
                result = SpatialComparison.OverlapBefore;
            else
                result = SpatialComparison.OverlapAfter;
        }

        return result;
    }

    protected int _SpatialToAbsoluteComparison(SpatialComparison comparison)
    {
        var result = 0;

        switch (comparison)
        {
            case SpatialComparison.Before:
            case SpatialComparison.OverlapBefore:
                result = -1;
                break;

            case SpatialComparison.After:
            case SpatialComparison.OverlapAfter:
                result = 1;
                break;
            case SpatialComparison.Equal:
                result = 0;
                break;
            default:
                Debug.Assert(false);
                break;
        }

        return result;
    }

    protected SpatialComparison _InvertSpatialComparison(SpatialComparison comparison)
    {
        var result = comparison;
        switch (comparison)
        {
            case SpatialComparison.Before:
                result = SpatialComparison.After;
                break;
            case SpatialComparison.After:
                result = SpatialComparison.Before;
                break;
            case SpatialComparison.OverlapBefore:
                result = SpatialComparison.OverlapAfter;
                break;
            case SpatialComparison.OverlapAfter:
                result = SpatialComparison.OverlapBefore;
                break;
        }

        return result;
    }


    protected enum SpatialComparison
    {
        None = 0,
        Before,
        OverlapBefore,
        Equal,
        OverlapAfter,
        After
    }


#if DEBUG
    //For visualization purposes
    public abstract void Render(DrawingContext dc, string label, DrawDebugVisual debugVisuals);
    public void RenderLabel(DrawingContext dc, string label)
    {
        // This code only runs in DEBUG mode, and looks like has been abandoned for a while.
        // Initializing PixelsPerDip to system dpi as a safeguard, however, doesn't look like this is going to be used at all.
        FormattedText ft = new(label,
            TypeConverterHelper.InvariantEnglishUS,
            FlowDirection.LeftToRight,
            new Typeface("Arial"),
            10,
            Brushes.White,
            Util.PixelsPerDip);

        Point labelLocation = new(_boundingRect.Left - 25, (_boundingRect.Bottom + _boundingRect.Top) / 2 - 10);
        var geom = ft.BuildHighlightGeometry(labelLocation);
        Pen backgroundPen = new(Brushes.Black, 1);
        dc.DrawGeometry(Brushes.Black, backgroundPen, geom);
        dc.DrawText(ft, labelLocation);
    }
#endif
}