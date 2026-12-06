// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Cached metrics of an inline objects. 
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal sealed class InlineObject : TextEmbeddedObject
{
    private readonly TextBlock _host;

    internal InlineObject(int dcp, int cch, UIElement element, TextRunProperties textProps, TextBlock host)
    {
        Dcp = dcp;
        Length = cch;
        Element = element;
        Properties = textProps;
        _host = host;
    }

    public override CharacterBufferReference CharacterBufferReference => new(string.Empty, 0);

    public override int Length { get; }

    public override TextRunProperties Properties { get; }

    public override LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;

    public override LineBreakCondition BreakAfter => LineBreakCondition.BreakDesired;

    public override bool HasFixedSize =>
        // Size of inline object is not dependent on position in the line.
        true;

    internal int Dcp { get; }

    internal UIElement Element { get; }

    public override TextEmbeddedObjectMetrics Format(double remainingParagraphWidth)
    {
        var desiredSize = _host.MeasureChild(this);

        // Make sure that LS/PTS limitations are not exceeded for object's size.
        TextDpi.EnsureValidObjSize(ref desiredSize);

        var baseline = desiredSize.Height;
        var baselineOffsetValue = (double)Element.GetValue(TextBlock.BaselineOffsetProperty);

        if (!double.IsNaN(baselineOffsetValue)) baseline = baselineOffsetValue;
        return new TextEmbeddedObjectMetrics(desiredSize.Width, desiredSize.Height, baseline);
    }

    public override Rect ComputeBoundingBox(bool rightToLeft, bool sideways)
    {
        if (Element.IsArrangeValid)
        {
            // Initially assume that bounding box is the same as layout box.
            var size = Element.DesiredSize;
            var baseline = !sideways ? size.Height : size.Width;
            var baselineOffsetValue = (double)Element.GetValue(TextBlock.BaselineOffsetProperty);

            if (!sideways && !double.IsNaN(baselineOffsetValue)) baseline = baselineOffsetValue;
            return new Rect(0, -baseline, sideways ? size.Height : size.Width, sideways ? size.Width : size.Height);
        }

        return Rect.Empty;
    }

    public override void Draw(DrawingContext drawingContext, Point origin, bool rightToLeft, bool sideways)
    {
        // Inline object has its own visual and it is attached to a visual
        // tree during arrange process.
        // Do nothing here.
    }
}