// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform;

namespace System.Windows.Controls;

internal sealed class VeloraTextBoxView : FrameworkElement
{
    private readonly TextBox _owner;
    private VeloraTextLayout? _layout;

    private (
        string Text,
        string FontFamily,
        double FontSize,
        int FontWeight,
        FontStyle FontStyle,
        TextWrapping Wrapping,
        TextAlignment Alignment,
        double MaxWidth) _layoutKey;

    internal VeloraTextBoxView(TextBox owner)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        ClipToBounds = true;
    }

    internal void InvalidateLayout()
    {
        _layout = null;
        InvalidateMeasure();
        InvalidateVisual();
    }

    internal VeloraTextLayout EnsureLayout(double maxContentWidth)
    {
        var text = _owner.Text ?? string.Empty;
        var family = _owner.FontFamily;
        var familySource = family?.Source;
        if (string.IsNullOrWhiteSpace(familySource)) familySource = "sans-serif";

        var fontSize = _owner.FontSize > 0 ? _owner.FontSize : 12.0;
        var weight = _owner.FontWeight;
        var style = _owner.FontStyle;
        var wrapping = _owner.TextWrapping;
        var alignment = _owner.TextAlignment;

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
            effectiveMaxWidth);

        if (_layout != null && _layoutKey.Equals(key)) return _layout;

        var typeface = new Typeface(
            family ?? new FontFamily("sans-serif"),
            style,
            weight,
            _owner.FontStretch);

        _layout = new VeloraTextLayout(
            text,
            typeface,
            fontSize,
            effectiveMaxWidth,
            wrapping,
            alignment);
        _layoutKey = key;
        return _layout;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var maxWidth = _owner.TextWrapping == TextWrapping.NoWrap || double.IsPositiveInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width);

        var layout = EnsureLayout(maxWidth);
        var width = Math.Max(layout.Bounds.Width, 8.0);
        var height = Math.Max(layout.Bounds.Height, layout.LineHeight);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        EnsureLayout(Math.Max(0, finalSize.Width));
        return finalSize;
    }

    protected override HitTestResult? HitTestCore(PointHitTestParameters? hitTestParameters)
    {
        if (hitTestParameters is not null &&
            hitTestParameters.HitPoint.X >= 0 &&
            hitTestParameters.HitPoint.Y >= 0 &&
            hitTestParameters.HitPoint.X <= RenderSize.Width &&
            hitTestParameters.HitPoint.Y <= RenderSize.Height)
            return new PointHitTestResult(this, hitTestParameters.HitPoint);

        return base.HitTestCore(hitTestParameters);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        var width = RenderSize.Width > 0 ? RenderSize.Width : ActualWidth;
        var height = RenderSize.Height > 0 ? RenderSize.Height : ActualHeight;

        var layout = EnsureLayout(width > 0 ? width : double.PositiveInfinity);
        var clipW = width > 0 ? width : Math.Max(layout.Bounds.Width + 4.0, 16.0);
        var clipH = height > 0 ? height : Math.Max(layout.Bounds.Height, layout.LineHeight);

        drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, clipW, clipH)));
        try
        {
            var foreground = _owner.Foreground ?? Brushes.Black;
            _owner.VeloraDrawSelection(drawingContext, layout, new Point(0, 0));
            layout.Render(drawingContext, new Point(0, 0), foreground);

            if (_owner.IsKeyboardFocused && _owner.SelectionLength == 0)
            {
                var caretRect = layout.GetCaretRect(_owner.CaretIndex);
                var caretWidth = caretRect.Width > 0 ? caretRect.Width : 1.5;
                var caretX = Math.Clamp(caretRect.X, 0, Math.Max(0, clipW - caretWidth));
                var caretY = caretRect.Y + 1.0;
                var caretH = Math.Max(2.0, caretRect.Height - 2.0);
                var caretBrush = _owner.CaretBrush ?? foreground;
                drawingContext.DrawRectangle(caretBrush, null, new Rect(caretX, caretY, caretWidth, caretH));
            }
        }
        finally
        {
            drawingContext.Pop();
        }
    }
}

public partial class TextBox
{
    private VeloraTextLayout? _xplatFallbackLayout;
    private TextPointer? _xplatSelectionAnchor;

    internal VeloraTextLayout GetVeloraLayout()
    {
        if (RenderScope is VeloraTextBoxView view)
        {
            var w = view.RenderSize.Width > 0 ? view.RenderSize.Width : double.PositiveInfinity;
            return view.EnsureLayout(w);
        }

        var innerW = RenderSize.Width > 0
            ? Math.Max(0,
                RenderSize.Width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right)
            : double.PositiveInfinity;

        var typeface = new Typeface(
            FontFamily ?? new FontFamily("sans-serif"),
            FontStyle,
            FontWeight,
            FontStretch);

        _xplatFallbackLayout = new VeloraTextLayout(
            Text ?? string.Empty,
            typeface,
            FontSize > 0 ? FontSize : 12.0,
            TextWrapping == TextWrapping.NoWrap ? double.PositiveInfinity : innerW,
            TextWrapping,
            TextAlignment);
        return _xplatFallbackLayout;
    }

    private FrameworkElement VeloraCreateRenderScope()
    {
        return new VeloraTextBoxView(this);
    }

    private void VeloraOnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == TextProperty ||
            e.Property == FontFamilyProperty ||
            e.Property == FontSizeProperty ||
            e.Property == FontWeightProperty ||
            e.Property == FontStyleProperty ||
            e.Property == TextWrappingProperty ||
            e.Property == TextAlignmentProperty ||
            e.Property == AcceptsReturnProperty)
        {
            _xplatFallbackLayout = null;
            if (RenderScope is VeloraTextBoxView view)
            {
                view.InvalidateLayout();
            }
            else
            {
                InvalidateMeasure();
                InvalidateVisual();
            }
        }
        else if (e.Property == ForegroundProperty ||
                 e.Property == CaretBrushProperty ||
                 e.Property == PaddingProperty)
        {
            if (RenderScope is VeloraTextBoxView view)
                view.InvalidateVisual();
            else
                InvalidateVisual();
        }
    }

    private int VeloraGetLineIndexFromCharacterIndex(int charIndex)
    {
        var text = Text ?? string.Empty;
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, text.Length);

        var layout = GetVeloraLayout();
        for (var i = 0; i < layout.Lines.Count; i++)
        {
            var line = layout.Lines[i];
            if (charIndex >= line.StartIndex && charIndex <= line.EndIndex) return i;
        }

        return Math.Max(0, layout.Lines.Count - 1);
    }

    private Rect VeloraGetRectFromCharacterIndex(int charIndex, bool trailingEdge)
    {
        var text = Text ?? string.Empty;
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, text.Length);

        var index = trailingEdge && charIndex < text.Length ? charIndex + 1 : charIndex;
        var caret = GetVeloraLayout().GetCaretRect(index);
        return new Rect(caret.X, caret.Y, 0, caret.Height);
    }

    private int VeloraGetCharacterIndexFromPoint(Point point, bool snapToText)
    {
        var layout = GetVeloraLayout();
        if (!snapToText &&
            (point.X < 0 || point.Y < 0 || point.X > layout.Bounds.Width || point.Y > layout.Bounds.Height))
            return -1;

        return layout.HitTestPoint(point);
    }

    private void VeloraInvalidateAndRequestRedraw()
    {
        _xplatFallbackLayout = null;
        if (RenderScope is VeloraTextBoxView view)
        {
            view.InvalidateLayout();
        }
        else
        {
            InvalidateMeasure();
            InvalidateVisual();
        }

        if (PresentationSource.FromVisual(this) is VeloraPresentationSource source) source.RequestRedraw();
    }

    private void VeloraUpdateTextAndCaret(string? newText, int newCaretIndex)
    {
        var normalized = newText ?? string.Empty;
        Text = normalized;
        var clampedCaret = Math.Clamp(newCaretIndex, 0, normalized.Length);
        Select(clampedCaret, 0);
        VeloraInvalidateAndRequestRedraw();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        // Fallback rendering if ControlTemplate/PART_ContentHost was not applied (e.g., headless control tests).
        if (VisualChildrenCount == 0 && RenderScope == null && drawingContext != null)
        {
            var border = BorderThickness;
            var padding = Padding;
            var w = RenderSize.Width > 0 ? RenderSize.Width : Math.Max(ActualWidth, 120.0);
            var h = RenderSize.Height > 0 ? RenderSize.Height : Math.Max(ActualHeight, 26.0);

            var bg = Background ?? Brushes.White;
            var borderPen = BorderBrush != null
                ? new Pen(BorderBrush, Math.Max(1.0, border.Left))
                : new Pen(IsKeyboardFocused ? Brushes.RoyalBlue : Brushes.Gray, 1.0);
            drawingContext.DrawRectangle(bg, borderPen, new Rect(0, 0, w, h));

            var originX = border.Left + padding.Left;
            var originY = border.Top + padding.Top;
            var layout = GetVeloraLayout();
            var foreground = Foreground ?? Brushes.Black;
            VeloraDrawSelection(drawingContext, layout, new Point(originX, originY));
            layout.Render(drawingContext, new Point(originX, originY), foreground);

            if (IsKeyboardFocused && SelectionLength == 0)
            {
                var caret = layout.GetCaretRect(CaretIndex);
                var caretBrush = CaretBrush ?? foreground;
                drawingContext.DrawRectangle(
                    caretBrush,
                    null,
                    new Rect(originX + caret.X, originY + caret.Y + 1.0, Math.Max(1.5, caret.Width),
                        Math.Max(2.0, caret.Height - 2.0)));
            }
        }
    }

    internal void VeloraDrawSelection(DrawingContext drawingContext, VeloraTextLayout layout, Point origin)
    {
        if (SelectionLength == 0 || (!IsKeyboardFocused && !IsInactiveSelectionHighlightEnabled)) return;

        var selectionStart = SelectionStart;
        var selectionEnd = selectionStart + SelectionLength;
        drawingContext.PushOpacity(SelectionOpacity);
        foreach (var line in layout.Lines)
        {
            var start = Math.Max(selectionStart, line.StartIndex);
            var end = Math.Min(selectionEnd, line.EndIndex);
            if (end <= start) continue;

            var left = line.CharOffsets[start - line.StartIndex];
            var right = line.CharOffsets[end - line.StartIndex];
            drawingContext.DrawRectangle(SelectionBrush, null, new Rect(
                origin.X + line.OffsetX + Math.Min(left, right),
                origin.Y + line.TopY, Math.Abs(right - left), line.Height));
        }
        drawingContext.Pop();
    }

    internal override void VeloraOnMouseDown(MouseButtonEventArgs? e)
    {
        if (e is null || e.ChangedButton != MouseButton.Left) return;

        if (Focusable) Focus();

        var position = VeloraGetPointerFromMouse(e);
        if (e.ClickCount == 2)
        {
            ((ITextRange)TextSelectionInternal).SelectWord(position);
        }
        else
        {
            TextSelectionInternal.Select(position, position);
            if (CaptureMouse()) _xplatSelectionAnchor = position;
        }
        VeloraInvalidateSelection();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Handled || _xplatSelectionAnchor is not { } anchor || !IsMouseCaptured ||
            e.LeftButton != MouseButtonState.Pressed) return;

        TextSelectionInternal.Select(anchor, VeloraGetPointerFromMouse(e));
        VeloraInvalidateSelection();
        e.Handled = true;
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && _xplatSelectionAnchor != null && IsMouseCaptured)
        {
            ReleaseMouseCapture();
            e.Handled = true;
        }
        base.OnMouseUp(e);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (!IsMouseCaptured) _xplatSelectionAnchor = null;
    }

    private TextPointer VeloraGetPointerFromMouse(MouseEventArgs e)
    {
        Point pt;
        if (RenderScope is VeloraTextBoxView view)
        {
            pt = e.GetPosition(view);
        }
        else
        {
            var raw = e.GetPosition(this);
            var border = BorderThickness;
            var padding = Padding;
            pt = new Point(raw.X - border.Left - padding.Left, raw.Y - border.Top - padding.Top);
        }

        var hitIndex = GetVeloraLayout().HitTestPoint(pt);
        return TextContainer.CreatePointerAtOffset(hitIndex, LogicalDirection.Forward)
            .GetInsertionPosition(LogicalDirection.Forward);
    }

    private void VeloraInvalidateSelection()
    {
        if (RenderScope is VeloraTextBoxView view) view.InvalidateVisual();
        else InvalidateVisual();
    }

    internal override void VeloraOnTextInput(TextCompositionEventArgs? e)
    {
        if (e is null || IsReadOnly || !IsEnabled) return;

        var raw = e.Text;
        if (string.IsNullOrEmpty(raw)) return;

        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (ch == '\r')
            {
                if (AcceptsReturn) sb.Append('\n');
                continue;
            }

            if (ch == '\n')
            {
                if (AcceptsReturn) sb.Append('\n');
                continue;
            }

            if (ch == '\t')
            {
                if (AcceptsTab) sb.Append('\t');
                continue;
            }

            if (!char.IsControl(ch)) sb.Append(ch);
        }

        if (sb.Length == 0) return;

        var insert = sb.ToString();
        var current = Text ?? string.Empty;
        var selStart = Math.Clamp(SelectionStart, 0, current.Length);
        var selLength = Math.Clamp(SelectionLength, 0, current.Length - selStart);
        var next = string.Concat(current.AsSpan(0, selStart), insert, current.AsSpan(selStart + selLength));

        VeloraUpdateTextAndCaret(next, selStart + insert.Length);
        e.Handled = true;
    }

    internal override void VeloraOnKeyDown(KeyEventArgs? e)
    {
        if (e is null || !IsEnabled) return;

        var mods = e.KeyboardDevice?.Modifiers ?? Keyboard.Modifiers;
        var ctrl = (mods & ModifierKeys.Control) != 0;

        var current = Text ?? string.Empty;
        var selStart = Math.Clamp(SelectionStart, 0, current.Length);
        var selLength = Math.Clamp(SelectionLength, 0, current.Length - selStart);

        if (ctrl)
            switch (e.Key)
            {
                case Key.A:
                    Select(0, current.Length);
                    VeloraInvalidateAndRequestRedraw();
                    e.Handled = true;
                    return;

                case Key.C:
                {
                    var toCopy = selLength > 0 ? current.Substring(selStart, selLength) : current;
                    if (!string.IsNullOrEmpty(toCopy)) VeloraTrySetClipboardText(toCopy);
                    e.Handled = true;
                    return;
                }

                case Key.X:
                {
                    if (selLength > 0)
                    {
                        VeloraTrySetClipboardText(current.Substring(selStart, selLength));
                        if (!IsReadOnly)
                        {
                            var cutNext = current.Remove(selStart, selLength);
                            VeloraUpdateTextAndCaret(cutNext, selStart);
                        }
                    }

                    e.Handled = true;
                    return;
                }

                case Key.V:
                {
                    if (!IsReadOnly)
                    {
                        var pasted = VeloraTryGetClipboardText();
                        if (!string.IsNullOrEmpty(pasted))
                        {
                            pasted = pasted.Replace("\r\n", AcceptsReturn ? "\n" : string.Empty,
                                    StringComparison.Ordinal)
                                .Replace("\r", AcceptsReturn ? "\n" : string.Empty, StringComparison.Ordinal);
                            if (!AcceptsReturn) pasted = pasted.Replace("\n", string.Empty, StringComparison.Ordinal);

                            if (pasted.Length > 0)
                            {
                                var next = string.Concat(current.AsSpan(0, selStart), pasted,
                                    current.AsSpan(selStart + selLength));
                                VeloraUpdateTextAndCaret(next, selStart + pasted.Length);
                            }
                        }
                    }

                    e.Handled = true;
                    return;
                }
            }

        switch (e.Key)
        {
            case Key.Back:
                if (!IsReadOnly)
                {
                    if (selLength > 0)
                    {
                        var next = current.Remove(selStart, selLength);
                        VeloraUpdateTextAndCaret(next, selStart);
                    }
                    else if (selStart > 0)
                    {
                        var removeCount =
                            selStart >= 2 && current[selStart - 2] == '\r' && current[selStart - 1] == '\n' ? 2 : 1;
                        var next = current.Remove(selStart - removeCount, removeCount);
                        VeloraUpdateTextAndCaret(next, selStart - removeCount);
                    }
                }

                e.Handled = true;
                break;

            case Key.Delete:
                if (!IsReadOnly)
                {
                    if (selLength > 0)
                    {
                        var next = current.Remove(selStart, selLength);
                        VeloraUpdateTextAndCaret(next, selStart);
                    }
                    else if (selStart < current.Length)
                    {
                        var removeCount = selStart + 1 < current.Length && current[selStart] == '\r' &&
                                          current[selStart + 1] == '\n'
                            ? 2
                            : 1;
                        var next = current.Remove(selStart, removeCount);
                        VeloraUpdateTextAndCaret(next, selStart);
                    }
                }

                e.Handled = true;
                break;

            case Key.Left:
            {
                var nextCaret = selLength > 0 ? selStart : Math.Max(0, selStart - 1);
                if (nextCaret > 0 && nextCaret < current.Length && current[nextCaret - 1] == '\r' &&
                    current[nextCaret] == '\n') nextCaret--;
                Select(nextCaret, 0);
                VeloraInvalidateAndRequestRedraw();
                e.Handled = true;
                break;
            }

            case Key.Right:
            {
                var nextCaret = selLength > 0 ? selStart + selLength : Math.Min(current.Length, selStart + 1);
                if (nextCaret > 0 && nextCaret < current.Length && current[nextCaret - 1] == '\r' &&
                    current[nextCaret] == '\n') nextCaret++;
                Select(nextCaret, 0);
                VeloraInvalidateAndRequestRedraw();
                e.Handled = true;
                break;
            }

            case Key.Home:
                Select(0, 0);
                VeloraInvalidateAndRequestRedraw();
                e.Handled = true;
                break;

            case Key.End:
                Select(current.Length, 0);
                VeloraInvalidateAndRequestRedraw();
                e.Handled = true;
                break;

            case Key.Enter:
                if (!IsReadOnly && AcceptsReturn)
                {
                    var next = string.Concat(current.AsSpan(0, selStart), "\n", current.AsSpan(selStart + selLength));
                    VeloraUpdateTextAndCaret(next, selStart + 1);
                    e.Handled = true;
                }

                break;
        }
    }

    internal override void VeloraOnGotKeyboardFocus(KeyboardFocusChangedEventArgs? e)
    {
        VeloraInvalidateAndRequestRedraw();
    }

    internal override void VeloraOnLostKeyboardFocus(KeyboardFocusChangedEventArgs? e)
    {
        VeloraInvalidateAndRequestRedraw();
    }

    private static string VeloraTryGetClipboardText()
    {
        try
        {
            if (WpfPlatform.IsInitialized) return WpfPlatform.Current.Clipboard.GetText() ?? string.Empty;
        }
        catch
        {
            // Mock or headless platform hosts may omit clipboard support.
        }

        return string.Empty;
    }

    private static void VeloraTrySetClipboardText(string text)
    {
        try
        {
            if (WpfPlatform.IsInitialized) WpfPlatform.Current.Clipboard.SetText(text);
        }
        catch
        {
            // Mock or headless platform hosts may omit clipboard support.
        }
    }
}

#endif
