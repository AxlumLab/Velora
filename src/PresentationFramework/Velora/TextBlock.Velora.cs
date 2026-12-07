// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Text;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Velora;

namespace System.Windows.Controls;

public partial class TextBlock
{
    private (
        string Text,
        string FontFamily,
        double FontSize,
        int FontWeight,
        FontStyle FontStyle,
        TextWrapping Wrapping,
        TextAlignment Alignment,
        double MaxWidth,
        double LineHeight,
        TextTrimming Trimming,
        double MaxHeight) _xplatLayoutKey;

    private VeloraTextLayout? _xplatTextLayout;

    private VeloraTextLayout EnsureVeloraTextLayout(double maxContentWidth, double maxContentHeight = double.PositiveInfinity)
    {
        var text = ResolveVeloraText();
        var family = FontFamily;
        var familySource = family?.Source;
        if (string.IsNullOrWhiteSpace(familySource)) familySource = "sans-serif";

        var fontSize = FontSize > 0 ? FontSize : 12.0;
        var weight = FontWeight;
        var style = FontStyle;
        var wrapping = TextWrapping;
        var alignment = TextAlignment;
        var lineHeight = LineHeight;

        var effectiveMaxWidth = wrapping == TextWrapping.NoWrap && TextTrimming == TextTrimming.None
            ? alignment == TextAlignment.Left || double.IsPositiveInfinity(maxContentWidth)
                ? double.PositiveInfinity
                : Math.Max(0, maxContentWidth)
            : double.IsPositiveInfinity(maxContentWidth)
                ? double.PositiveInfinity
                : Math.Max(0, maxContentWidth);

        var key = (
            text,
            familySource,
            fontSize,
            weight.ToOpenTypeWeight(),
            style,
            wrapping,
            alignment,
            effectiveMaxWidth,
            lineHeight,
            TextTrimming,
            maxContentHeight);

        if (_xplatTextLayout != null && _xplatLayoutKey.Equals(key)) return _xplatTextLayout;

        var typeface = new Typeface(
            family ?? new FontFamily("sans-serif"),
            style,
            weight,
            FontStretch);

        _xplatTextLayout = new VeloraTextLayout(
            text,
            typeface,
            fontSize,
            effectiveMaxWidth,
            wrapping,
            alignment,
            lineHeight,
            trimming: TextTrimming,
            maxHeight: maxContentHeight);
        _xplatLayoutKey = key;
        return _xplatTextLayout;
    }

    private string ResolveVeloraText()
    {
        var direct = Text;
        if (!string.IsNullOrEmpty(direct)) return direct;

        if (HasComplexContent && _complexContent?.TextContainer != null)
        {
            var sb = new StringBuilder();
            foreach (var inline in Inlines) AppendInlineText(inline, sb);
            if (sb.Length > 0) return sb.ToString();
        }

        return direct ?? string.Empty;
    }

    private static void AppendInlineText(Inline inline, StringBuilder sb)
    {
        if (inline is Run run)
        {
            if (!string.IsNullOrEmpty(run.Text)) sb.Append(run.Text);
        }
        else if (inline is LineBreak)
        {
            sb.Append('\n');
        }
        else if (inline is Span span)
        {
            foreach (var child in span.Inlines) AppendInlineText(child, sb);
        }
    }

    private Size VeloraMeasureOverride(Size constraint)
    {
        var padding = Padding;
        var padW = padding.Left + padding.Right;
        var padH = padding.Top + padding.Bottom;

        var innerConstraintWidth = double.IsPositiveInfinity(constraint.Width)
            ? double.PositiveInfinity
            : Math.Max(0, constraint.Width - padW);

        var layout = EnsureVeloraTextLayout(
            TextWrapping == TextWrapping.NoWrap && TextTrimming == TextTrimming.None ? double.PositiveInfinity : innerConstraintWidth);

        var width = layout.Bounds.Width + padW;
        var height = layout.Bounds.Height + padH;
        return new Size(
            double.IsNaN(width) ? 0 : Math.Max(0, width),
            double.IsNaN(height) ? 0 : Math.Max(0, height));
    }

    private Size VeloraArrangeOverride(Size arrangeSize)
    {
        var padding = Padding;
        var padW = padding.Left + padding.Right;
        var innerArrangeWidth = Math.Max(0, arrangeSize.Width - padW);

        EnsureVeloraTextLayout(innerArrangeWidth, Math.Max(0, arrangeSize.Height - padding.Top - padding.Bottom));
        return arrangeSize;
    }

    private void VeloraOnRender(DrawingContext ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        var background = Background;
        if (background != null)
            ctx.DrawRectangle(background, null, new Rect(0, 0, RenderSize.Width, RenderSize.Height));

        var padding = Padding;
        var padW = padding.Left + padding.Right;
        var innerWidth = Math.Max(0, RenderSize.Width - padW);

        var layout = EnsureVeloraTextLayout(innerWidth, Math.Max(0, RenderSize.Height - padding.Top - padding.Bottom));
        var foreground = Foreground ?? Brushes.Black;
        var origin = new Point(padding.Left, padding.Top);
        layout.Render(ctx, origin, foreground, TextDecorations);
        if (HasComplexContent && _complexContent?.TextContainer != null)
        {
            var index = 0;
            var decorations = new List<TextDecorationCollection>();
            foreach (var inline in Inlines)
                RenderInlineDecorations(inline, ctx, layout, origin, decorations, ref index);
        }
    }
    private void RenderInlineDecorations(Inline inline, DrawingContext ctx, VeloraTextLayout layout, Point origin,
        List<TextDecorationCollection> decorations, ref int index)
    {
        var own = inline.TextDecorations;
        var added = own != null && own.Count > 0 && !ReferenceEquals(own, TextDecorations) && !decorations.Contains(own);
        if (added) decorations.Add(own!);
        if (inline is Run run)
        {
            var length = run.Text?.Length ?? 0;
            foreach (var collection in decorations)
                layout.RenderDecorations(ctx, origin, run.Foreground ?? Foreground ?? Brushes.Black, collection, index, length);
            index += length;
        }
        else if (inline is LineBreak) index++;
        else if (inline is Span span)
            foreach (var child in span.Inlines) RenderInlineDecorations(child, ctx, layout, origin, decorations, ref index);
        if (added) decorations.RemoveAt(decorations.Count - 1);
    }

}

#endif