// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Text line formatter. 
//


using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal.Documents;
using MS.Internal.PtsHost;

namespace MS.Internal.Text;

internal sealed class ComplexLine : Line
{
    private static readonly int _elementEdgeCharacterLength = 1;


    internal ComplexLine(TextBlock owner) : base(owner)
    {
    }


    public override TextRun GetTextRun(int dcp)
    {
        TextRun run = null;
        var position = _owner.TextContainer.CreateStaticPointerAtOffset(dcp);

        switch (position.GetPointerContext(LogicalDirection.Forward))
        {
            case TextPointerContext.Text:
                run = HandleText(position);
                break;

            case TextPointerContext.ElementStart:
                run = HandleElementStartEdge(position);
                break;

            case TextPointerContext.ElementEnd:
                run = HandleElementEndEdge(position);
                break;

            case TextPointerContext.EmbeddedElement:
                run = HandleInlineObject(position, dcp);
                break;

            case TextPointerContext.None:
                run = new TextEndOfParagraph(_syntheticCharacterLength);
                break;
        }

        Debug.Assert(run != null, "TextRun has not been created.");
        Debug.Assert(run.Length > 0, "TextRun has to have positive length.");
        run.Properties?.PixelsPerDip = PixelsPerDip;

        return run;
    }

    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int dcp)
    {
        // Parameter validation
        Debug.Assert(dcp >= 0);

        var nonTextLength = 0;
        var precedingText = CharacterBufferRange.Empty;
        CultureInfo culture = null;

        if (dcp > 0)
        {
            // Create TextPointer at dcp 
            var position = _owner.TextContainer.CreatePointerAtOffset(dcp, LogicalDirection.Backward);

            // Move backward until we find a position at the end of a text run, or reach start of TextContainer
            while (position.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.Text &&
                   position.CompareTo(_owner.TextContainer.Start) != 0)
            {
                position.MoveByOffset(-1);
                nonTextLength++;
            }

            // Return text in run. If it is at start of TextContainer this will return an empty string                        
            var precedingTextString = position.GetTextInRun(LogicalDirection.Backward);
            precedingText = new CharacterBufferRange(precedingTextString, 0, precedingTextString.Length);

            var pointer = position.CreateStaticPointer();
            var element = pointer.Parent ?? _owner;
            culture = DynamicPropertyReader.GetCultureInfo(element);
        }

        return new TextSpan<CultureSpecificCharacterBufferRange>(
            nonTextLength + precedingText.Length,
            new CultureSpecificCharacterBufferRange(culture, precedingText)
        );
    }

    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(
        int textSourceCharacterIndex
    )
    {
        return textSourceCharacterIndex;
    }

    internal override void Arrange(VisualCollection vc, Vector lineOffset)
    {
        // Arrange inline objects
        var runDcp = _dcp;
        var runs = _line.GetTextRunSpans();
        Debug.Assert(runs != null, "Cannot retrieve runs collection.");

        // Calculate offset shift due to trailing spaces
        var adjustedXOffset = lineOffset.X + CalculateXOffsetShift();
        foreach (var textSpan in runs)
        {
            var run = textSpan.Value;
            if (run is InlineObject)
            {
                var inlineObject = run as InlineObject;

                // Disconnect visual from its old parent, if necessary.
                if (VisualTreeHelper.GetParent(inlineObject.Element) is Visual currentParent)
                {
                    var parent = currentParent as ContainerVisual;
                    Invariant.Assert(parent != null, "parent should always derives from ContainerVisual");
                    parent.Children.Remove(inlineObject.Element);
                }

                // Get position of inline object withing the text line.
                var rect = GetBoundsFromPosition(runDcp, inlineObject.Length, out var flowDirection);
                Debug.Assert(DoubleUtil.GreaterThanOrClose(rect.Width, 0), "Negative inline object's width.");

                ContainerVisual proxyVisual = new();
                if (inlineObject.Element is FrameworkElement)
                {
                    var parentFlowDirection = _owner.FlowDirection;
                    // Check parent's FlowDirection to determine if mirroring is needed

                    var parent = ((FrameworkElement)inlineObject.Element).Parent;
                    if (parent != null)
                        parentFlowDirection = (FlowDirection)parent.GetValue(FrameworkElement.FlowDirectionProperty);

                    PtsHelper.UpdateMirroringTransform(_owner.FlowDirection, parentFlowDirection, proxyVisual,
                        rect.Width);
                }

                vc.Add(proxyVisual);

                if (_owner.UseLayoutRounding)
                {
                    // If using layout rounding, check whether rounding needs to compensate for high DPI
                    var dpi = _owner.GetDpi();
                    proxyVisual.Offset = new Vector(UIElement.RoundLayoutValue(lineOffset.X + rect.Left, dpi.DpiScaleX),
                        UIElement.RoundLayoutValue(lineOffset.Y + rect.Top, dpi.DpiScaleY));
                }
                else
                {
                    proxyVisual.Offset = new Vector(lineOffset.X + rect.Left, lineOffset.Y + rect.Top);
                }

                proxyVisual.Children.Add(inlineObject.Element);

                // Combine text line offset (relative to the Text control) with inline object 
                // offset (relative to the line) and set transorm on the visual. Trailing spaces
                // shift is not added here because it is returned by GetBoundsFromPosition
                inlineObject.Element.Arrange(new Rect(inlineObject.Element.DesiredSize));
            }

            // Do not use TextRun.Length, because it gives total length of the run.
            // So, if the run is broken between lines, it gives incorrect value.
            // Use length of the TextSpan instead, which gives the correct length here.
            runDcp += textSpan.Length;
        }
    }

    internal override bool HasInlineObjects()
    {
        var hasInlineObjects = false;

        var runs = _line.GetTextRunSpans();
        Debug.Assert(runs != null, "Cannot retrieve runs collection.");
        foreach (var textSpan in runs)
            if (textSpan.Value is InlineObject)
            {
                hasInlineObjects = true;
                break;
            }

        return hasInlineObjects;
    }

    internal override IInputElement InputHitTest(double offset)
    {
        TextContainer tree;
        DependencyObject element;
        CharacterHit charHit;
        TextPointer position;
        var type = TextPointerContext.None;

        element = null;

        // We can only support hittesting text elements in a TextContainer.
        // If the TextContainer is not a TextContainer, return null which higher up the stack
        // will be converted into a reference to the control itself.
        tree = _owner.TextContainer as TextContainer;

        // Adjusted offset for shift due to trailing spaces rendering
        var delta = CalculateXOffsetShift();
        if (tree != null)
        {
            if (_line.HasOverflowed && _owner.ParagraphProperties.TextTrimming != TextTrimming.None)
            {
                // We should not shift offset in this case
                Invariant.Assert(DoubleUtil.AreClose(delta, 0));
                var line = _line.Collapse(GetCollapsingProps(_wrappingWidth, _owner.ParagraphProperties));
                Invariant.Assert(line.HasCollapsed, "Line has not been collapsed");

                // Get TextPointer from specified distance.
                charHit = line.GetCharacterHitFromDistance(offset);
            }
            else
            {
                charHit = _line.GetCharacterHitFromDistance(offset - delta);
            }

            position = new TextPointer(_owner.ContentStart, CalcPositionOffset(charHit), LogicalDirection.Forward);

            if (position != null)
            {
                if (charHit.TrailingLength == 0)
                    // Start of character. Look forward
                    type = position.GetPointerContext(LogicalDirection.Forward);
                else
                    // End of character. Look backward
                    type = position.GetPointerContext(LogicalDirection.Backward);

                // Get element only for Text & Start/End element, for all other positions
                // return null (it means that the line owner has been hit).
                if (type is TextPointerContext.Text or TextPointerContext.ElementEnd)
                    element = position.Parent as TextElement;
                else if (type == TextPointerContext.ElementStart)
                    element = position.GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);
            }
        }

        return element as IInputElement;
    }


    private TextRun HandleText(StaticTextPointer position)
    {
        DependencyObject element;
        StaticTextPointer endOfRunPosition;

        Debug.Assert(position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text,
            "TextPointer does not point to characters.");
        if (position.Parent != null)
            element = position.Parent;
        else
            element = _owner;

        // Extract the aggregated properties into something that the textrun can use.
        //      For properties that can be applied to Highlight services,
        //      need to use 'textHighlights'.
        //      Right now only background is properly retrieved.
        TextRunProperties textProps = new TextProperties(element, position, false /* inline objects */,
            true /* get background */, PixelsPerDip);

        // Calculate the end of the run by finding either:
        //      a) the next intersection of highlight ranges, or
        //      b) the natural end of this textrun
        endOfRunPosition = _owner.Highlights.GetNextPropertyChangePosition(position, LogicalDirection.Forward);

        // Clamp the text run at an arbitrary limit, so we don't make
        // an unbounded allocation.
        if (position.GetOffsetToPosition(endOfRunPosition) > 4096) endOfRunPosition = position.CreatePointer(4096);

        // Get character buffer for the text run.
        var textBuffer = new char[position.GetOffsetToPosition(endOfRunPosition)];

        // Copy characters from text run into buffer. Note the actual number of characters copied,
        // which may be different than the buffer's length. Buffer length only specifies the maximum
        // number of characters
        var charactersCopied = position.GetTextInRun(LogicalDirection.Forward, textBuffer, 0, textBuffer.Length);

        // Create text run, using characters copied as length
        return new TextCharacters(textBuffer, 0, charactersCopied, textProps);
    }

    private TextRun HandleElementStartEdge(StaticTextPointer position)
    {
        Debug.Assert(position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart,
            "TextPointer does not point to element start edge.");

        //      Need to Handle visibility collapsed.
        TextRun run = null;
        var element = (TextElement)position.GetAdjacentElement(LogicalDirection.Forward);
        Debug.Assert(element != null, "Cannot use ITextContainer that does not provide TextElement instances.");

        if (element is LineBreak)
        {
            run = new TextEndOfLine(_elementEdgeCharacterLength * 2);
        }
        else if (element.IsEmpty)
        {
            // Empty TextElement should affect line metrics.
            // TextFormatter does not support this feature right now, so as workaround
            // TextRun with ZERO WIDTH SPACE is used.
            TextRunProperties textProps = new TextProperties(element, position, false /* inline objects */,
                true /* get background */, PixelsPerDip);
            var textBuffer = new char[_elementEdgeCharacterLength * 2];
            textBuffer[0] = (char)0x200B;
            textBuffer[1] = (char)0x200B;
            run = new TextCharacters(textBuffer, 0, textBuffer.Length, textProps);
        }
        else
        {
            if (element is not Inline inline)
            {
                run = new TextHidden(_elementEdgeCharacterLength);
            }
            else
            {
                var parent = inline.Parent;
                var inlineFlowDirection = inline.FlowDirection;
                var parentFlowDirection = inlineFlowDirection;

                if (parent != null)
                    parentFlowDirection = (FlowDirection)parent.GetValue(FrameworkElement.FlowDirectionProperty);

                var inlineTextDecorations = DynamicPropertyReader.GetTextDecorations(inline);

                if (inlineFlowDirection != parentFlowDirection)
                {
                    // Inline's flow direction is different from its parent. Need to create new TextSpanModifier with flow direction
                    if (inlineTextDecorations == null || inlineTextDecorations.Count == 0)
                        run = new TextSpanModifier(
                            _elementEdgeCharacterLength,
                            null,
                            null,
                            inlineFlowDirection
                        );
                    else
                        run = new TextSpanModifier(
                            _elementEdgeCharacterLength,
                            inlineTextDecorations,
                            inline.Foreground,
                            inlineFlowDirection
                        );
                }
                else
                {
                    if (inlineTextDecorations == null || inlineTextDecorations.Count == 0)
                        run = new TextHidden(_elementEdgeCharacterLength);
                    else
                        run = new TextSpanModifier(
                            _elementEdgeCharacterLength,
                            inlineTextDecorations,
                            inline.Foreground
                        );
                }
            }
        }

        return run;
    }

    private TextRun HandleElementEndEdge(StaticTextPointer position)
    {
        Debug.Assert(position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementEnd,
            "TextPointer does not point to element end edge.");

        TextRun run = null;

        var element = (TextElement)position.GetAdjacentElement(LogicalDirection.Forward);
        Debug.Assert(element != null, "Element should be here.");
        if (element is not Inline inline)
        {
            run = new TextHidden(_elementEdgeCharacterLength);
        }
        else
        {
            var parent = inline.Parent;
            var parentFlowDirection = inline.FlowDirection;

            if (parent != null)
                parentFlowDirection = (FlowDirection)parent.GetValue(FrameworkElement.FlowDirectionProperty);

            if (inline.FlowDirection != parentFlowDirection)
            {
                run = new TextEndOfSegment(_elementEdgeCharacterLength);
            }
            else
            {
                var textDecorations = DynamicPropertyReader.GetTextDecorations(inline);
                if (textDecorations == null || textDecorations.Count == 0)
                    // (2) End of inline element, hide CloseEdge character and continue
                    run = new TextHidden(_elementEdgeCharacterLength);
                else
                    run = new TextEndOfSegment(_elementEdgeCharacterLength);
            }
        }

        return run;
    }

    private TextRun HandleInlineObject(StaticTextPointer position, int dcp)
    {
        Debug.Assert(position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.EmbeddedElement,
            "TextPointer does not point to embedded object.");

        TextRun run = null;
        var element = position.GetAdjacentElement(LogicalDirection.Forward) as DependencyObject;
        if (element is UIElement)
        {
            //  Need to Handle visibility collapsed.

            TextRunProperties textProps = new TextProperties(element, position, true /* inline objects */,
                true /* get background */, PixelsPerDip);

            // Create object run.
            run = new InlineObject(dcp, TextContainerHelper.EmbeddedObjectLength, (UIElement)element, textProps,
                _owner);
        }
        else
        {
            // If the embedded object is of an unknown type (not UIElement),
            // treat it as element edge.
            run = HandleElementEndEdge(position);
        }

        return run;
    }

    private int CalcPositionOffset(CharacterHit charHit)
    {
        var offset = charHit.FirstCharacterIndex + charHit.TrailingLength;
        if (EndOfParagraph) offset = Math.Min(_dcp + Length, offset);
        return offset;
    }
}