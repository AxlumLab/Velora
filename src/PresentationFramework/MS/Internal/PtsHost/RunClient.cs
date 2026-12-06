// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: RunClient represents opaque data storage associated with runs
//              consumed by TextFormatter.
//


using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class InlineObjectRun : TextEmbeddedObject
{
    private readonly TextParagraph _host;

    private readonly InlineUIContainer _inlineUIContainer;

    internal InlineObjectRun(int cch, UIElement element, TextRunProperties textProps, TextParagraph host)
    {
        Length = cch;
        Properties = textProps;
        _host = host;

        _inlineUIContainer = (InlineUIContainer)LogicalTreeHelper.GetParent(element);
    }

    public override CharacterBufferReference CharacterBufferReference => new(string.Empty, 0);

    public override int Length { get; }

    public override TextRunProperties Properties { get; }

    public override LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;

    public override LineBreakCondition BreakAfter => LineBreakCondition.BreakDesired;

    public override bool HasFixedSize =>
        // Size of inline object is not dependent on position in the line.
        true;

    internal UIElementIsland UIElementIsland => _inlineUIContainer.UIElementIsland;

    public override TextEmbeddedObjectMetrics Format(double remainingParagraphWidth)
    {
        var desiredSize = _host.MeasureChild(this);

        // Make sure that LS/PTS limitations are not exceeded for object's size.
        TextDpi.EnsureValidObjSize(ref desiredSize);

        var baseline = desiredSize.Height;
        var baselineOffsetValue = (double)UIElementIsland.Root.GetValue(TextBlock.BaselineOffsetProperty);

        if (!double.IsNaN(baselineOffsetValue)) baseline = baselineOffsetValue;
        return new TextEmbeddedObjectMetrics(desiredSize.Width, desiredSize.Height, baseline);
    }

    public override Rect ComputeBoundingBox(bool rightToLeft, bool sideways)
    {
        // Initially assume that bounding box is the same as layout box.
        // NOTE: PTS requires bounding box during line formatting. This eventually triggers
        //       TextFormatter to call this function.
        //       But at that time computed size is not available yet. Use desired size instead.
        var size = UIElementIsland.Root.DesiredSize;
        var baseline = !sideways ? size.Height : size.Width;
        var baselineOffsetValue = (double)UIElementIsland.Root.GetValue(TextBlock.BaselineOffsetProperty);

        if (!sideways && !double.IsNaN(baselineOffsetValue)) baseline = baselineOffsetValue;

        return new Rect(0, -baseline, sideways ? size.Height : size.Width, sideways ? size.Width : size.Height);
    }

    public override void Draw(DrawingContext drawingContext, Point origin, bool rightToLeft, bool sideways)
    {
        // Inline object has its own visual and it is attached to a visual
        // tree during arrange process.
        // Do nothing here.
    }
}

internal sealed class FloatingRun : TextHidden
{
    internal FloatingRun(int length, bool figure) : base(length)
    {
        Figure = figure;
    }

    internal bool Figure { get; }
}

internal sealed class ParagraphBreakRun : TextEndOfParagraph
{
    internal readonly PTS.FSFLRES BreakReason;

    internal ParagraphBreakRun(int length, PTS.FSFLRES breakReason) : base(length)
    {
        BreakReason = breakReason;
    }
}

internal sealed class LineBreakRun : TextEndOfLine
{
    internal readonly PTS.FSFLRES BreakReason;

    internal LineBreakRun(int length, PTS.FSFLRES breakReason) : base(length)
    {
        BreakReason = breakReason;
    }
}