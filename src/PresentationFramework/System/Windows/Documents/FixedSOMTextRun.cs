// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;
// for XmlLanguage

/*++
    Description:
        This class represents a (partial) Glyphs element on the page. Most of the time it will be a full glyphs element
        Partial elements are necessary when we decide that a single Glyphs element represents multiple semantic entitites such as table cells
--*/

namespace System.Windows.Documents;

//a set of characters that have the same font, face and size
internal sealed class FixedSOMTextRun : FixedSOMElement, IComparable
{
    private int _bidiLevel;

    private string _fontFamily;
#pragma warning disable CS0414 // Private field is assigned but its value is never used
    private Uri _fontUri;
#pragma warning restore CS0414 // Private field is assigned but its value is never used


    private FixedSOMTextRun(Rect boundingRect, GeneralTransform trans, FixedNode fixedNode, int startIndex,
        int endIndex) : base(fixedNode, startIndex, endIndex, trans)
    {
        _boundingRect = trans.TransformBounds(boundingRect);
    }


    public double DefaultCharWidth { get; private set; }

    public bool IsSideways { get; private set; }

    public bool IsWhiteSpace { get; private set; }

    public CultureInfo CultureInfo { get; private set; }

    public bool IsLTR => (_bidiLevel & 1) == 0 && !IsReversed;

    public bool IsRTL => !IsLTR;

    public string Text { get; set; }

    public FixedSOMFixedBlock FixedBlock { get; set; }

    public string FontFamily => _fontFamily;

    public FontStyle FontStyle { get; private set; }

    public FontWeight FontWeight { get; private set; }

    public FontStretch FontStretch { get; private set; }

    public double FontRenderingEmSize { get; private set; }

    public Brush Foreground { get; private set; }

    public bool IsReversed { get; private set; }


    internal int LineIndex { get; set; }


    int IComparable.CompareTo(object comparedObj)
    {
        var otherRun = comparedObj as FixedSOMTextRun;
        Debug.Assert(otherRun != null);
        var result = 0;

        if (FixedBlock.IsRTL)
        {
            var thisRect = BoundingRect;
            var otherRect = otherRun.BoundingRect;

            if (!Matrix.IsIdentity)
            {
                var inversionMat = _mat;
                inversionMat.Invert();
                thisRect.Transform(inversionMat);
                thisRect.Offset(_mat.OffsetX, _mat.OffsetY);

                otherRect.Transform(inversionMat);
                otherRect.Offset(_mat.OffsetX, _mat.OffsetY);
            }

            thisRect.Offset(_mat.OffsetX, _mat.OffsetY);
            otherRect.Offset(otherRun.Matrix.OffsetX, otherRun.Matrix.OffsetY);

            if (FixedTextBuilder.IsSameLine(otherRect.Top - thisRect.Top, thisRect.Height, otherRect.Height))
                result = thisRect.Left < otherRect.Left ? 1 : -1;
            else
                result = thisRect.Top < otherRect.Top ? -1 : +1;
        }

        else
        {
            //Markup order for LTR languages

            var markupOrder = FixedBlock.FixedSOMPage.MarkupOrder;
            result = markupOrder.IndexOf(FixedNode) - markupOrder.IndexOf(otherRun.FixedNode);
        }

        return result;
    }


    public static FixedSOMTextRun Create(Rect boundingRect, GeneralTransform transform, Glyphs glyphs,
        FixedNode fixedNode, int startIndex, int endIndex, bool allowReverseGlyphs)
    {
        if (string.IsNullOrEmpty(glyphs.UnicodeString) ||
            glyphs.FontRenderingEmSize <= 0)
            return null;
        FixedSOMTextRun run = new(boundingRect, transform, fixedNode, startIndex, endIndex)
        {
            _fontUri = glyphs.FontUri,
            CultureInfo = glyphs.Language.GetCompatibleCulture(),
            _bidiLevel = glyphs.BidiLevel,
            IsSideways = glyphs.IsSideways,
            FontRenderingEmSize = glyphs.FontRenderingEmSize
        };

        var glyphRun = glyphs.ToGlyphRun();

        var gtf = glyphRun.GlyphTypeface;

        // Find font family
        // glyphs.FontUri, glyphRun.glyphTypeface

        gtf.FamilyNames.TryGetValue(run.CultureInfo, out run._fontFamily);
        if (run._fontFamily == null)
            //Try getting the English name
            gtf.FamilyNames.TryGetValue(TypeConverterHelper.InvariantEnglishUS, out run._fontFamily);

        // Find font style (normal, italics, Oblique)
        // need to open Font file.
        run.FontStyle = gtf.Style;

        // Find font weight (bold, semibold, ExtraLight)
        run.FontWeight = gtf.Weight;

        // Find font stretch (UltraCondensed, SemiExpanded, etc)
        run.FontStretch = gtf.Stretch;

        //Height and width should be the same for x character
        run.DefaultCharWidth =
            gtf.XHeight > 0 ? gtf.XHeight * glyphs.FontRenderingEmSize : glyphRun.AdvanceWidths[startIndex];

        var trans = transform.AffineTransform;
        if (trans != null &&
            !trans.Value.IsIdentity)
        {
            var mat = trans.Value;
            var yScale = Math.Sqrt(mat.M12 * mat.M12 + mat.M22 * mat.M22);
            var xScale = Math.Sqrt(mat.M11 * mat.M11 + mat.M21 * mat.M21);
            run.FontRenderingEmSize *= yScale;
            run.DefaultCharWidth *= xScale;
        }

        run.Foreground = glyphs.Fill;
        var s = glyphs.UnicodeString;
        run.Text = s[startIndex..endIndex];

        if (allowReverseGlyphs && run._bidiLevel == 0 && !run.IsSideways &&
            startIndex == 0 && endIndex == s.Length
            && string.IsNullOrEmpty(glyphs.CaretStops)
            && FixedTextBuilder.MostlyRTL(s))
        {
            run.IsReversed = true;
            run.Text = string.Create(run.Text.Length, run.Text, (destination, runText) =>
            {
                for (var i = 0; i < destination.Length; i++) destination[i] = runText[runText.Length - 1 - i];
            });
        }

        if (s == "" && glyphs.Indices != null && glyphs.Indices.Length > 0)
        {
            run.IsWhiteSpace = false;
        }
        else
        {
            run.IsWhiteSpace = true;
            for (var i = 0; i < s.Length; i++)
                if (!char.IsWhiteSpace(s[i]))
                {
                    run.IsWhiteSpace = false;
                    break;
                }
        }

        return run;
    }

    public bool HasSameRichProperties(FixedSOMTextRun run)
    {
        if (run.FontRenderingEmSize == FontRenderingEmSize &&
            run.CultureInfo.Equals(CultureInfo) &&
            run.FontStyle.Equals(FontStyle) &&
            run.FontStretch.Equals(FontStretch) &&
            run.FontWeight.Equals(FontWeight) &&
            run.FontFamily == FontFamily &&
            run.IsRTL == IsRTL)
        {
            var thisBrush = Foreground as SolidColorBrush;
            var otherBrush = run.Foreground as SolidColorBrush;
            if ((run.Foreground == null && Foreground == null) ||
                (thisBrush != null && otherBrush != null && thisBrush.Color == otherBrush.Color &&
                 thisBrush.Opacity == otherBrush.Opacity))
                return true;
        }

        return false;
    }

    public override void SetRTFProperties(FixedElement element)
    {
        if (CultureInfo != null)
            element.SetValue(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(CultureInfo.IetfLanguageTag));
        element.SetValue(TextElement.FontSizeProperty, FontRenderingEmSize);
        element.SetValue(TextElement.FontWeightProperty, FontWeight);
        element.SetValue(TextElement.FontStretchProperty, FontStretch);
        element.SetValue(TextElement.FontStyleProperty, FontStyle);
        if (IsRTL)
            element.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.RightToLeft);
        else
            element.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);

        if (_fontFamily != null) element.SetValue(TextElement.FontFamilyProperty, new FontFamily(_fontFamily));
        element.SetValue(TextElement.ForegroundProperty, Foreground);
    }

#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        Pen pen = new(Brushes.Blue, 1);
        var rect = _boundingRect;
        rect.Inflate(-1, -1);
        dc.DrawRectangle(null, pen, rect);
        if (label != null && debugVisual == DrawDebugVisual.TextRuns) RenderLabel(dc, label);
    }

    public override string ToString()
    {
        return Text;
    }
#endif
}