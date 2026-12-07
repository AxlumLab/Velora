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
        double LineHeight) _xplatLayoutKey;

    private VeloraTextLayout? _xplatTextLayout;

    private VeloraTextLayout EnsureVeloraTextLayout(double maxContentWidth)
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

        var effectiveMaxWidth = wrapping == TextWrapping.NoWrap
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
            lineHeight);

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
            lineHeight);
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
            TextWrapping == TextWrapping.NoWrap ? double.PositiveInfinity : innerConstraintWidth);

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

        EnsureVeloraTextLayout(innerArrangeWidth);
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

        var layout = EnsureVeloraTextLayout(innerWidth);
        var foreground = Foreground ?? Brushes.Black;
        layout.Render(ctx, new Point(padding.Left, padding.Top), foreground);
    }
}

#endif