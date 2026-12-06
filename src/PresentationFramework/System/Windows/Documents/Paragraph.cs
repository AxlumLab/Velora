// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Paragraph element. 
//

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.PtsHost.UnsafeNativeMethods;
// TypeConverter, DesignerSerializationVisibility
// ContentProperty

// PTS restrictions

namespace System.Windows.Documents;

[ContentProperty("Inlines")]
public class Paragraph : Block
{
    public static readonly DependencyProperty TextDecorationsProperty =
        Inline.TextDecorationsProperty.AddOwner(
            typeof(Paragraph),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextDecorationCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender
            ));

    public static readonly DependencyProperty TextIndentProperty =
        DependencyProperty.Register(
            "TextIndent",
            typeof(double),
            typeof(Paragraph),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidTextIndent);

    public static readonly DependencyProperty MinOrphanLinesProperty =
        DependencyProperty.Register(
            "MinOrphanLines",
            typeof(int),
            typeof(Paragraph),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidMinOrphanLines);

    public static readonly DependencyProperty MinWidowLinesProperty =
        DependencyProperty.Register(
            "MinWidowLines",
            typeof(int),
            typeof(Paragraph),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidMinWidowLines);

    public static readonly DependencyProperty KeepWithNextProperty =
        DependencyProperty.Register(
            "KeepWithNext",
            typeof(bool),
            typeof(Paragraph),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static readonly DependencyProperty KeepTogetherProperty =
        DependencyProperty.Register(
            "KeepTogether",
            typeof(bool),
            typeof(Paragraph),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));


    static Paragraph()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Paragraph), new FrameworkPropertyMetadata(typeof(Paragraph)));
    }

    public Paragraph()
    {
    }

    public Paragraph(Inline inline)
    {
        ArgumentNullException.ThrowIfNull(inline);

        Inlines.Add(inline);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines => new(this, /*isOwnerParent*/true);

    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double TextIndent
    {
        get => (double)GetValue(TextIndentProperty);
        set => SetValue(TextIndentProperty, value);
    }

    public int MinOrphanLines
    {
        get => (int)GetValue(MinOrphanLinesProperty);
        set => SetValue(MinOrphanLinesProperty, value);
    }

    public int MinWidowLines
    {
        get => (int)GetValue(MinWidowLinesProperty);
        set => SetValue(MinWidowLinesProperty, value);
    }

    public bool KeepWithNext
    {
        get => (bool)GetValue(KeepWithNextProperty);
        set => SetValue(KeepWithNextProperty, value);
    }

    public bool KeepTogether
    {
        get => (bool)GetValue(KeepTogetherProperty);
        set => SetValue(KeepTogetherProperty, value);
    }


    internal void GetDefaultMarginValue(ref Thickness margin)
    {
        var lineHeight = LineHeight;
        if (IsLineHeightAuto(lineHeight)) lineHeight = FontFamily.LineSpacing * FontSize;
        margin = new Thickness(0, lineHeight, 0, lineHeight);
    }

    internal static bool IsMarginAuto(Thickness margin)
    {
        return double.IsNaN(margin.Left) && double.IsNaN(margin.Right) && double.IsNaN(margin.Top) &&
               double.IsNaN(margin.Bottom);
    }

    internal static bool IsLineHeightAuto(double lineHeight)
    {
        return double.IsNaN(lineHeight);
    }

    // Returns true if there is no text/embedded element content in passed paragraph, 
    // it may have zero or more inline formatting tags with no text.
    internal static bool HasNoTextContent(Paragraph paragraph)
    {
        ITextPointer navigator = paragraph.ContentStart.CreatePointer();
        ITextPointer end = paragraph.ContentEnd;

        while (navigator.CompareTo(end) < 0)
        {
            var symbolType = navigator.GetPointerContext(LogicalDirection.Forward);
            if (symbolType == TextPointerContext.Text ||
                symbolType == TextPointerContext.EmbeddedElement ||
                typeof(LineBreak).IsAssignableFrom(navigator.ParentType) ||
                typeof(AnchoredBlock).IsAssignableFrom(navigator.ParentType))
                return false;
            navigator.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        return true;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInlines(XamlDesignerSerializationManager manager)
    {
        return manager != null && manager.XmlWriter == null;
    }


    private static bool IsValidMinOrphanLines(object o)
    {
        var value = (int)o;
        const int maxLines = PTS.Restrictions.tscLineInParaRestriction;
        return value is >= 0 and <= maxLines;
    }

    private static bool IsValidMinWidowLines(object o)
    {
        var value = (int)o;
        const int maxLines = PTS.Restrictions.tscLineInParaRestriction;
        return value is >= 0 and <= maxLines;
    }

    private static bool IsValidTextIndent(object o)
    {
        var indent = (double)o;
        double maxIndent = Math.Min(1000000, PTS.MaxPageSize);
        var minIndent = -maxIndent;
        if (double.IsNaN(indent)) return false;
        if (indent < minIndent || indent > maxIndent) return false;
        return true;
    }
}