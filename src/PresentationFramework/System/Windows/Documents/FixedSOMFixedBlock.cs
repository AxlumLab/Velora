// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Text;
using System.Windows.Media;

/*++
    Description:
        This class reprsents a table row on the page. It would contain several table cells
--*/

namespace System.Windows.Documents;

internal sealed class FixedSOMFixedBlock : FixedSOMPageElement
{
    private int _LTRCount;


    private int _RTLCount;
    private Matrix _matrix; //This matrix is to keep track of rotation and scale. Offsets are not stored

    public FixedSOMFixedBlock(FixedSOMPage page) : base(page)
    {
    }


    public double LineHeight
    {
        get
        {
            var lastRun = LastTextRun;
            if (lastRun != null)
            {
                //Need to check for edge case - subscript or superscript at the end of a line
                if (SemanticBoxes.Count > 1)
                    if (SemanticBoxes[^2] is FixedSOMTextRun run &&
                        lastRun.BoundingRect.Height / run.BoundingRect.Height < 0.75 &&
                        run.BoundingRect.Left != lastRun.BoundingRect.Left &&
                        run.BoundingRect.Right != lastRun.BoundingRect.Right &&
                        run.BoundingRect.Top != lastRun.BoundingRect.Top &&
                        run.BoundingRect.Bottom != lastRun.BoundingRect.Bottom)
                        return run.BoundingRect.Height;

                return lastRun.BoundingRect.Height;
            }

            return 0;
        }
    }

    //return true if this FixedBlock is a wrapper around a floating image
    public bool IsFloatingImage => _semanticBoxes.Count == 1 && _semanticBoxes[0] is FixedSOMImage;

    internal override FixedElement.ElementType[] ElementTypes => [FixedElement.ElementType.Paragraph];

    public bool IsWhiteSpace
    {
        get
        {
            if (_semanticBoxes.Count == 0) return false;
            foreach (var box in _semanticBoxes)
                if (box is not FixedSOMTextRun run ||
                    !run.IsWhiteSpace)
                    return false;

            return true;
        }
    }

    public override bool IsRTL => _RTLCount > _LTRCount;


    public Matrix Matrix => _matrix;


    private FixedSOMTextRun LastTextRun
    {
        get
        {
            FixedSOMTextRun run = null;
            for (var i = _semanticBoxes.Count - 1; i >= 0 && run == null; i--)
                run = _semanticBoxes[i] as FixedSOMTextRun;

            return run;
        }
    }


#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        Pen pen = new(Brushes.Blue, 2);
        var rect = _boundingRect;
        rect.Inflate(3, 3);
        dc.DrawRectangle(null, pen, rect);

        if (debugVisual == DrawDebugVisual.Paragraphs && label != null) RenderLabel(dc, label);

        for (var i = 0; i < SemanticBoxes.Count; i++)
        {
            Debug.Assert(SemanticBoxes[i] is FixedSOMTextRun or FixedSOMImage);
            SemanticBoxes[i].Render(dc, i.ToString(), debugVisual);
        }
    }
#endif
    public void CombineWith(FixedSOMFixedBlock block)
    {
        foreach (var box in block.SemanticBoxes)
            if (box is FixedSOMTextRun run)
                AddTextRun(run);
            else
                Add(box);
    }

    public void AddTextRun(FixedSOMTextRun textRun)
    {
        _AddElement(textRun);
        textRun.FixedBlock = this;

        if (!textRun.IsWhiteSpace)
        {
            if (textRun.IsLTR)
                _LTRCount++;
            else
                _RTLCount++;
        }
    }

    public void AddImage(FixedSOMImage image)
    {
        _AddElement(image);
    }

    public override void SetRTFProperties(FixedElement element)
    {
        if (IsRTL) element.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.RightToLeft);
    }


#if DEBUG
    public override string ToString()
    {
        StringBuilder builder = new();
        foreach (var box in _semanticBoxes)
            if (box is FixedSOMTextRun run)
            {
                builder.Append(run.Text);
                builder.Append(' ');
            }

        return builder.ToString();
    }
#endif


    private void _AddElement(FixedSOMElement element)
    {
        Add(element);

        if (_semanticBoxes.Count == 1)
        {
            _matrix = element.Matrix;
            _matrix.OffsetX = 0;
            _matrix.OffsetY = 0;
        }
    }
}