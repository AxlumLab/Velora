// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using MS.Win32;
// ArrayList
// Brush, Transform
// TextBoxBase
// InputLanguageManager
// TextServices

// Invariant

//
// Description: Composition adorner to render the composition display attribute.
// 

namespace System.Windows.Documents;

internal class CompositionAdorner : Adorner
{
    // Composition line's dot length
    private const double DotLength = 1.2;

    // Ratio of the composition line
    private const double NormalLineHeightRatio = 0.06;

    // Ratio of the bold composition line
    private const double BoldLineHeightRatio = 0.08;

    // Ratio of the composition line of dot
    private const double NormalDotLineHeightRatio = 0.08;

    // Ratio of the bold composition line of dot
    private const double BoldDotLineHeightRatio = 0.10;

    // Ratio of the composition line's dash 
    private const double NormalDashRatio = 0.27;

    // Ratio of the bold composition line's dash 
    private const double BoldDashRatio = 0.39;

    // Ratio of the composition line's clause gap 
    private const double ClauseGapRatio = 0.09;

    // Ratio of the composition line's dash gap 
    private const double NormalDashGapRatio = 0.04;

    // Ratio of the bold composition line's dash gap 
    private const double BoldDashGapRatio = 0.06;

    // The culture name for Chinese Pinyin
    private const string chinesePinyin = "zh-CN";

    // ArrayList for the composition attribute ranges
    private readonly ArrayList _attributeRanges;

    // TextView to which this CompositionAdorner is attached as adorner
    private readonly ITextView _textView;


    // AdornerLayer holding this CompositionAdorner visual
    private AdornerLayer _adornerLayer;


    static CompositionAdorner()
    {
        // Provide a new default value for the composition adorner so that it is not hit-testable.
        IsEnabledProperty.OverrideMetadata(typeof(CompositionAdorner), new FrameworkPropertyMetadata(false));
    }

    internal CompositionAdorner(ITextView textView) : this(textView, new ArrayList())
    {
    }

    internal CompositionAdorner(ITextView textView, ArrayList attributeRanges)
        : base(textView.RenderScope)
    {
        Debug.Assert(textView != null && textView.RenderScope != null);

        // TextView to which this CompositionAdorner is attached as adorner and it will
        // als be used for GetRectangleFromTextPosition/GetLineRange
        _textView = textView;

        // Create ArrayList for the composition attribute ranges and composition lines
        _attributeRanges = attributeRanges;
    }


    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        TranslateTransform translation;
        GeneralTransformGroup group = new();

        // Get the matrix transform out, skip all non affine transforms
        var t = transform.AffineTransform;
        t ??= Transform.Identity;

        // Translate the adorner to (0, 0) point
        translation = new TranslateTransform(-t.Value.OffsetX, -t.Value.OffsetY);

        group.Children.Add(translation);

        if (transform != null) group.Children.Add(transform);

        return group;
    }


    protected override void OnRender(DrawingContext drawingContext)
    {
        // Get the matrix from AdornedElement to the visual parent to get the transformed
        // start/end point
        if (VisualTreeHelper.GetParent(AdornedElement) is not Visual parent2d) return;

        var transform = AdornedElement.TransformToAncestor(parent2d);
        if (transform == null) return;

        // Please note that we do the highlight adornment for the CONVERTED text only 
        // for Simplified Chinese IMEs. Doing this uniformly across all IMEs wasnt possible 
        // because it was noted that some of them (viz. Japanese) werent being consistent 
        // about this attribute.

        var isChinesePinyin = chinesePinyin.Equals(InputLanguageManager.Current.CurrentInputLanguage.IetfLanguageTag);

        // Render the each of the composition string attribute from the attribute ranges.
        for (var i = 0; i < _attributeRanges.Count; i++)
        {
            DoubleCollection dashArray;

            // Get the composition attribute range from the attribute range lists
            var attributeRange = (AttributeRange)_attributeRanges[i];

            // Skip the rendering composition lines if the composition line doesn't exist.
            if (attributeRange.CompositionLines.Count == 0) continue;

            // Set the line bold and squiggle
            var lineBold = attributeRange.TextServicesDisplayAttribute.IsBoldLine ? true : false;
            var squiggle = false;
            var hasVirtualSelection = (attributeRange.TextServicesDisplayAttribute.AttrInfo &
                                       UnsafeNativeMethods.TF_DA_ATTR_INFO.TF_ATTR_TARGET_CONVERTED) != 0;

            Brush selectionBrush = null;
            double selectionOpacity = -1;
            Pen selectionPen = null;

            if (isChinesePinyin && hasVirtualSelection)
            {
                var owner = _textView.TextContainer.Parent;
                selectionBrush = (Brush)owner.GetValue(TextBoxBase.SelectionBrushProperty);
                selectionOpacity = (double)owner.GetValue(TextBoxBase.SelectionOpacityProperty);
            }

            // Set the line height and cluse gap value that base on the ratio of text height
            var height = attributeRange.Height;
            var lineHeight = height * (lineBold ? BoldLineHeightRatio : NormalLineHeightRatio);
            var clauseGap = height * ClauseGapRatio;

            // Create Pen for drawing the composition lines with the specified line color
            Pen pen = new(new SolidColorBrush(Colors.Black), lineHeight);

            // Set the pen style that based on IME's composition line style
            switch (attributeRange.TextServicesDisplayAttribute.LineStyle)
            {
                case UnsafeNativeMethods.TF_DA_LINESTYLE.TF_LS_DOT:
                    // Add the dot length and specify the start/end line cap as the round
                    dashArray = new DoubleCollection();
                    dashArray.Add(DotLength);
                    dashArray.Add(DotLength);

                    pen.DashStyle = new DashStyle(dashArray, 0);
                    pen.DashCap = PenLineCap.Round;
                    pen.StartLineCap = PenLineCap.Round;
                    pen.EndLineCap = PenLineCap.Round;

                    // Update the line height for the dot line. Dot line will be more thickness than
                    // other line to show it clearly.
                    lineHeight = height * (lineBold ? BoldDotLineHeightRatio : NormalDotLineHeightRatio);

                    break;

                case UnsafeNativeMethods.TF_DA_LINESTYLE.TF_LS_DASH:
                    var dashLength = height * (lineBold ? BoldDashRatio : NormalDashRatio);
                    var dashGapLength = height * (lineBold ? BoldDashGapRatio : NormalDashGapRatio);

                    // Add the dash and dash gap legth
                    dashArray = new DoubleCollection();
                    dashArray.Add(dashLength);
                    dashArray.Add(dashGapLength);

                    pen.DashStyle = new DashStyle(dashArray, 0);
                    pen.DashCap = PenLineCap.Round;
                    pen.StartLineCap = PenLineCap.Round;
                    pen.EndLineCap = PenLineCap.Round;

                    break;

                case UnsafeNativeMethods.TF_DA_LINESTYLE.TF_LS_SOLID:
                    pen.StartLineCap = PenLineCap.Round;
                    pen.EndLineCap = PenLineCap.Round;

                    break;

                case UnsafeNativeMethods.TF_DA_LINESTYLE.TF_LS_SQUIGGLE:
                    squiggle = true;
                    break;
            }

            var halfLineHeight = lineHeight / 2;

            // Draw the each of the composition line
            for (var j = 0; j < attributeRange.CompositionLines.Count; j++)
            {
                var compositionLine = (CompositionLine)attributeRange.CompositionLines[j];

                // Get the start/end point for composition adorner.
                // Currently Text doesn't aware of the spaceroom for the drawing of the composition 
                // adorner(like as normal/bold dot/line/squggle), so we should draw the composition adorners
                // to the closest area of the bottom text.
                Point startPoint = new(compositionLine.StartPoint.X + clauseGap,
                    compositionLine.StartPoint.Y - halfLineHeight);
                Point endPoint = new(compositionLine.EndPoint.X - clauseGap,
                    compositionLine.EndPoint.Y - halfLineHeight);

                // Apply composition line color which is actually the foreground of text as well
                pen.Brush = new SolidColorBrush(compositionLine.LineColor);

                // Apply matrix to start/end point
                // REVIEW: if the points can't be transformed, should we not draw anything?
                transform.TryTransform(startPoint, out startPoint);
                transform.TryTransform(endPoint, out endPoint);

                if (isChinesePinyin && hasVirtualSelection)
                {
                    var rect = Rect.Union(compositionLine.StartRect, compositionLine.EndRect);
                    rect = transform.TransformBounds(rect);

                    drawingContext.PushOpacity(selectionOpacity);

                    drawingContext.DrawRectangle(selectionBrush, selectionPen, rect);

                    drawingContext.Pop();
                }

                if (squiggle)
                {
                    // Draw the squiggle line with using of the PathFigure and DrawGemetry.
                    // We may revisit this logic to render the smooth squiggle line.
                    Point pathPoint = new(startPoint.X, startPoint.Y - halfLineHeight);

                    var squiggleGap = halfLineHeight;

                    PathFigure pathFigure = new()
                    {
                        StartPoint = pathPoint
                    };

                    var indexPoint = 0;

                    while (indexPoint < (endPoint.X - startPoint.X) / squiggleGap)
                    {
                        if (indexPoint % 4 is 0 or 3)
                        {
                            pathPoint = new Point(pathPoint.X + squiggleGap, pathPoint.Y + halfLineHeight);
                            pathFigure.Segments.Add(new LineSegment(pathPoint, true));
                        }
                        else if (indexPoint % 4 is 1 or 2)
                        {
                            pathPoint = new Point(pathPoint.X + squiggleGap, pathPoint.Y - halfLineHeight);
                            pathFigure.Segments.Add(new LineSegment(pathPoint, true));
                        }

                        indexPoint++;
                    }

                    PathGeometry pathGeometry = new();
                    pathGeometry.Figures.Add(pathFigure);

                    // Draw the composition line with the squiggle
                    drawingContext.DrawGeometry(null, pen, pathGeometry);
                }
                else
                {
                    drawingContext.DrawLine(pen, startPoint, endPoint);
                }
            }
        }
    }


    internal void AddAttributeRange(ITextPointer start, ITextPointer end,
        TextServicesDisplayAttribute textServiceDisplayAttribute)
    {
        // Set the range start/end point's logical direction
        var rangeStart = start.CreatePointer(LogicalDirection.Forward);
        var rangeEnd = end.CreatePointer(LogicalDirection.Backward);

        // Add the composition attribute range
        _attributeRanges.Add(new AttributeRange(_textView, rangeStart, rangeEnd, textServiceDisplayAttribute));
    }

    internal void InvalidateAdorner()
    {
        for (var i = 0; i < _attributeRanges.Count; i++)
        {
            // Get the composition attribute range from the attribute range lists
            var attributeRange = (AttributeRange)_attributeRanges[i];

            // Add the composition lines for rendering the composition lines
            attributeRange.AddCompositionLines();
        }

        // Invalidate the CompositionAdorner to update the rendering.
        if (VisualTreeHelper.GetParent(this) is AdornerLayer adornerLayer)
        {
            adornerLayer.Update(AdornedElement);
            adornerLayer.InvalidateArrange();
        }
    }

    internal void Initialize(ITextView textView)
    {
        Debug.Assert(_adornerLayer == null, "Attempt to overwrite existing AdornerLayer!");

        _adornerLayer = AdornerLayer.GetAdornerLayer(textView.RenderScope);

        // Add the CompositionAdorner to the scoping of AdornerLayer
        _adornerLayer?.Add(this);
    }

    internal void Uninitialize()
    {
        // Remove CompositionAdorner form the socping of AdornerLayer
        _adornerLayer?.Remove(this);
        _adornerLayer = null;
    }


    private class AttributeRange
    {
        // ArrayList for the composition lines

        // End position offset of the composition attribute range
        private readonly int _endOffset;

        // Start position offset of the composition attribute range
        private readonly int _startOffset;

        // Composition display attribute that is specified from IME


        // TextView to which this CompositionAdorner is attached as adorner
        private readonly ITextView _textView;

        // End rect of the composition attribute range
        private Rect _endRect;

        // Start rect of the composition attribute range
        private Rect _startRect;


        internal AttributeRange(ITextView textView, ITextPointer start, ITextPointer end,
            TextServicesDisplayAttribute textServicesDisplayAttribute)
        {
            _textView = textView;
            _startOffset = start.Offset;
            _endOffset = end.Offset;

            TextServicesDisplayAttribute = textServicesDisplayAttribute;

            CompositionLines = new ArrayList(1);
        }


        internal double Height => _startRect.Bottom - _startRect.Top;

        internal ArrayList CompositionLines { get; }

        internal TextServicesDisplayAttribute TextServicesDisplayAttribute { get; }


        // Add the composition lines for rendering the composition lines.
        internal void AddCompositionLines()
        {
            // Erase any current lines.
            CompositionLines.Clear();

            var start = _textView.TextContainer.Start.CreatePointer(_startOffset, LogicalDirection.Forward);
            var end = _textView.TextContainer.Start.CreatePointer(_endOffset, LogicalDirection.Backward);

            while (start.CompareTo(end) < 0 &&
                   start.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
                start.MoveToNextContextPosition(LogicalDirection.Forward);

            Invariant.Assert(start.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text);

            if (end.HasValidLayout)
            {
                // Get the rectangle for start/end position
                _startRect = _textView.GetRectangleFromTextPosition(start);
                _endRect = _textView.GetRectangleFromTextPosition(end);

                // Check whether the composition line is single or multiple lines
                if (_startRect.Top != _endRect.Top)
                {
                    // Add the composition lines to be rendered for the composition string
                    AddMultipleCompositionLines(start, end);
                }
                else
                {
                    // Set the start/end pointer to draw the line
                    var lineColor = TextServicesDisplayAttribute.GetLineColor(start);
                    // Add the composition line to be rendered
                    CompositionLines.Add(new CompositionLine(_startRect, _endRect, lineColor));
                }
            }
        }


        private void AddMultipleCompositionLines(ITextPointer start, ITextPointer end)
        {
            // Initalize the start/end line pointer
            var startLinePointer = start;
            var endLinePointer = startLinePointer;

            // Get all composition lines that includes the start/end pointer
            while (endLinePointer.CompareTo(end) < 0)
            {
                var textSegment = _textView.GetLineRange(endLinePointer);

                if (textSegment.IsNull)
                {
                    // endLinePointer is not within the TextView's definition of a line.
                    // Skip ahead to text on the next iteration.
                    startLinePointer = endLinePointer;
                }
                else
                {
                    Debug.Assert(start.CompareTo(startLinePointer) <= 0,
                        "The start pointer is positioned after the composition start line pointer!");

                    if (startLinePointer.CompareTo(textSegment.Start) < 0)
                        // Update the start line pointer
                        startLinePointer = textSegment.Start;

                    if (endLinePointer.CompareTo(textSegment.End) < 0)
                    {
                        if (end.CompareTo(textSegment.End) < 0)
                            // Update the end line pointer
                            endLinePointer = end.CreatePointer();
                        else
                            // Update the end line pointer
                            endLinePointer = textSegment.End.CreatePointer(LogicalDirection.Backward);
                    }
                    else
                    {
                        Debug.Assert(endLinePointer.CompareTo(textSegment.End) == 0,
                            "The end line pointer is positioned after the composition text range end pointer!");
                    }

                    // Get the rectangle for start/end position
                    var startRect = _textView.GetRectangleFromTextPosition(startLinePointer);
                    var endRect = _textView.GetRectangleFromTextPosition(endLinePointer);

                    // Add the composition line to be rendered
                    CompositionLines.Add(new CompositionLine(startRect, endRect,
                        TextServicesDisplayAttribute.GetLineColor(startLinePointer)));

                    startLinePointer = textSegment.End.CreatePointer(LogicalDirection.Forward);
                }

                // Move the start pointer to the next text line. startLinePointer must be a pointer to start 
                // text.
                while (startLinePointer.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.None &&
                       startLinePointer.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
                    startLinePointer.MoveToNextContextPosition(LogicalDirection.Forward);
                endLinePointer = startLinePointer;
            }
        }
    }

    private class CompositionLine
    {
        // Color of the composition line draw

        // End point of the composition line draw
        private Rect _endRect;


        // Start point of the composition line draw
        private Rect _startRect;


        internal CompositionLine(Rect startRect, Rect endRect, Color lineColor)
        {
            _startRect = startRect;
            _endRect = endRect;
            LineColor = lineColor;
        }


        internal Point StartPoint => _startRect.BottomLeft;

        internal Point EndPoint => _endRect.BottomRight;

        internal Rect StartRect => _startRect;

        internal Rect EndRect => _endRect;

        internal Color LineColor { get; }
    }
}