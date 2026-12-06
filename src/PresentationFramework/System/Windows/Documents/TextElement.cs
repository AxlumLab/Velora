// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Base class for content in text based FrameworkElement.
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;
using MS.Internal.PresentationFramework;
// PTS restrictions

namespace System.Windows.Documents;

public abstract class TextElement : FrameworkContentElement, IAddChild
{
    internal static readonly UncommonField<TextElement> ContainerTextElementField = new();


    [CommonDependencyProperty] public static readonly DependencyProperty FontFamilyProperty =
        DependencyProperty.RegisterAttached(
            "FontFamily",
            typeof(FontFamily),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontFamily,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits),
            IsValidFontFamily);

    [CommonDependencyProperty] public static readonly DependencyProperty FontStyleProperty =
        DependencyProperty.RegisterAttached(
            "FontStyle",
            typeof(FontStyle),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontStyle,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontWeightProperty =
        DependencyProperty.RegisterAttached(
            "FontWeight",
            typeof(FontWeight),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontWeight,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontStretchProperty =
        DependencyProperty.RegisterAttached(
            "FontStretch",
            typeof(FontStretch),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                FontStretches.Normal,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontSizeProperty =
        DependencyProperty.RegisterAttached(
            "FontSize",
            typeof(double),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                SystemFonts.ThemeMessageFontSize,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.Inherits),
            IsValidFontSize);

    [CommonDependencyProperty] public static readonly DependencyProperty ForegroundProperty =
        DependencyProperty.RegisterAttached(
            "Foreground",
            typeof(Brush),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                Brushes.Black,
                FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender |
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty BackgroundProperty =
        DependencyProperty.Register("Background",
            typeof(Brush),
            typeof(TextElement),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextEffectsProperty =
        DependencyProperty.Register(
            "TextEffects",
            typeof(TextEffectCollection),
            typeof(TextElement),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextEffectCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender));


    // The node in a TextContainer representing this TextElement.

    private TypographyProperties _typographyPropertiesGroup = Typography.Default;


    static TextElement()
    {
        // For attached properties metadata specific to the type needs to be set using OverrideMetadata
        // instead of passing it during property registration. Otherwise all types will get it.
        PropertyChangedCallback typographyChanged = OnTypographyChanged;

        // Registering typography properties metadata
        var typographyProperties = Typography.TypographyPropertiesList;
        for (var i = 0; i < typographyProperties.Length; i++)
            typographyProperties[i]
                .OverrideMetadata(typeof(TextElement), new FrameworkPropertyMetadata(typographyChanged));
    }

    internal TextElement()
    {
    }

    internal TextRange TextRange
    {
        get
        {
            VerifyAccess();

            var tree = EnsureTextContainer();

            TextPointer contentStart = new(tree, TextElementNode, ElementEdge.AfterStart, LogicalDirection.Backward);
            contentStart.Freeze();

            TextPointer contentEnd = new(tree, TextElementNode, ElementEdge.BeforeEnd, LogicalDirection.Forward);
            contentEnd.Freeze();

            return new TextRange(contentStart, contentEnd);
        }
    }

    public TextPointer ElementStart
    {
        get
        {
            TextContainer tree;
            TextPointer elementStart;

            tree = EnsureTextContainer();

            elementStart = new TextPointer(tree, TextElementNode, ElementEdge.BeforeStart, LogicalDirection.Forward);
            elementStart.Freeze();

            return elementStart;
        }
    }

    internal StaticTextPointer StaticElementStart
    {
        get
        {
            var tree = EnsureTextContainer();

            return new StaticTextPointer(tree, TextElementNode, 0);
        }
    }

    public TextPointer ContentStart
    {
        get
        {
            TextContainer tree;
            TextPointer contentStart;

            tree = EnsureTextContainer();

            contentStart = new TextPointer(tree, TextElementNode, ElementEdge.AfterStart, LogicalDirection.Backward);
            contentStart.Freeze();

            return contentStart;
        }
    }

    internal StaticTextPointer StaticContentStart
    {
        get
        {
            var tree = EnsureTextContainer();

            return new StaticTextPointer(tree, TextElementNode, 1);
        }
    }

    public TextPointer ContentEnd
    {
        get
        {
            TextContainer tree;
            TextPointer contentEnd;

            tree = EnsureTextContainer();

            contentEnd = new TextPointer(tree, TextElementNode, ElementEdge.BeforeEnd, LogicalDirection.Forward);
            contentEnd.Freeze();

            return contentEnd;
        }
    }

    internal StaticTextPointer StaticContentEnd
    {
        get
        {
            var tree = EnsureTextContainer();

            return new StaticTextPointer(tree, TextElementNode, TextElementNode.SymbolCount - 1);
        }
    }

    public TextPointer ElementEnd
    {
        get
        {
            TextContainer tree;
            TextPointer elementEnd;

            tree = EnsureTextContainer();

            elementEnd = new TextPointer(tree, TextElementNode, ElementEdge.AfterEnd, LogicalDirection.Backward);
            elementEnd.Freeze();

            return elementEnd;
        }
    }

    internal StaticTextPointer StaticElementEnd
    {
        get
        {
            var tree = EnsureTextContainer();

            return new StaticTextPointer(tree, TextElementNode, TextElementNode.SymbolCount);
        }
    }

    [Localizability(
        LocalizationCategory.Font,
        Modifiability = Modifiability.Unmodifiable
    )]
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public FontStretch FontStretch
    {
        get => (FontStretch)GetValue(FontStretchProperty);
        set => SetValue(FontStretchProperty, value);
    }

    [TypeConverter(typeof(FontSizeConverter))]
    [Localizability(LocalizationCategory.None)]
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public TextEffectCollection TextEffects
    {
        get => (TextEffectCollection)GetValue(TextEffectsProperty);
        set => SetValue(TextEffectsProperty, value);
    }

    public Typography Typography => new(this);


    protected internal override IEnumerator LogicalChildren =>
        IsEmpty
            ? new RangeContentEnumerator(null, null)
            : new RangeContentEnumerator(ContentStart, ContentEnd);


    internal TextContainer TextContainer => EnsureTextContainer();

    internal bool IsEmpty
    {
        get
        {
            if (TextElementNode == null)
                return true;

            return TextElementNode.ContainedNode == null;
        }
    }

    internal bool IsInTree => TextElementNode != null;

    internal int ElementStartOffset
    {
        get
        {
            Invariant.Assert(IsInTree, "TextElement is not in any TextContainer, caller should ensure this.");
            return TextElementNode.GetSymbolOffset(EnsureTextContainer().Generation) - 1;
        }
    }

    internal int ContentStartOffset
    {
        get
        {
            Invariant.Assert(IsInTree, "TextElement is not in any TextContainer, caller should ensure this.");
            return TextElementNode.GetSymbolOffset(EnsureTextContainer().Generation);
        }
    }

    internal int ContentEndOffset
    {
        get
        {
            Invariant.Assert(IsInTree, "TextElement is not in any TextContainer, caller should ensure this.");
            return TextElementNode.GetSymbolOffset(EnsureTextContainer().Generation) + TextElementNode.SymbolCount - 2;
        }
    }

    internal int ElementEndOffset
    {
        get
        {
            Invariant.Assert(IsInTree, "TextElement is not in any TextContainer, caller should ensure this.");
            return TextElementNode.GetSymbolOffset(EnsureTextContainer().Generation) + TextElementNode.SymbolCount - 1;
        }
    }

    internal int SymbolCount => IsInTree ? TextElementNode.SymbolCount : 2;

    internal TextTreeTextElementNode TextElementNode { get; set; }

    internal TypographyProperties TypographyPropertiesGroup
    {
        get
        {
            if (_typographyPropertiesGroup == null) _typographyPropertiesGroup = GetTypographyProperties(this);
            return _typographyPropertiesGroup;
        }
    }

    internal virtual bool IsIMEStructuralElement => false;

    internal int IMELeftEdgeCharCount
    {
        get
        {
            var leftEdgeCharCount = 0;

            if (IsIMEStructuralElement)
            {
                if (!IsInTree)
                    // IMELeftEdgeCharCount depends on context, has no meaning outside a tree.
                    leftEdgeCharCount = -1;
                else
                    // The first sibling is always invisible to the IME.
                    // This ensures we don't get into trouble creating implicit
                    // content on IME SetText calls.
                    leftEdgeCharCount = TextElementNode.IsFirstSibling ? 0 : 1;
            }

            return leftEdgeCharCount;
        }
    }

    internal virtual bool IsFirstIMEVisibleSibling
    {
        get
        {
            var isFirstIMEVisibleSibling = false;

            if (IsIMEStructuralElement)
                isFirstIMEVisibleSibling = TextElementNode == null ? true : TextElementNode.IsFirstSibling;

            return isFirstIMEVisibleSibling;
        }
    }

    internal TextElement NextElement
    {
        get
        {
            if (!IsInTree) return null;

            var node = TextElementNode.GetNextNode() as TextTreeTextElementNode;
            return node?.TextElement;
        }
    }

    internal TextElement PreviousElement
    {
        get
        {
            if (!IsInTree) return null;

            var node = TextElementNode.GetPreviousNode() as TextTreeTextElementNode;
            return node?.TextElement;
        }
    }

    internal TextElement FirstChildElement
    {
        get
        {
            if (!IsInTree) return null;

            var node = TextElementNode.GetFirstContainedNode() as TextTreeTextElementNode;
            return node?.TextElement;
        }
    }

    internal TextElement LastChildElement
    {
        get
        {
            if (!IsInTree) return null;

            var node = TextElementNode.GetLastContainedNode() as TextTreeTextElementNode;
            return node?.TextElement;
        }
    }


    void IAddChild.AddChild(object value)
    {
        var valueType = value.GetType();


        if (value is TextElement te)
        {
            TextSchema.ValidateChild( /*parent:*/this, /*child:*/te, true /* throwIfIllegalChild */,
                true /* throwIfIllegalHyperlinkDescendent */);
            Append(te);
        }
        else
        {
            if (value is UIElement uie)
            {
                if (this is InlineUIContainer inlineContainer)
                {
                    if (inlineContainer.Child != null)
                        throw new ArgumentException(SR.Format(
                            SR.TextSchema_ThisInlineUIContainerHasAChildUIElementAlready, GetType().Name,
                            ((InlineUIContainer)this).Child.GetType().Name, value.GetType().Name));

                    inlineContainer.Child = uie;
                }
                else
                {
                    if (this is BlockUIContainer blockContainer)
                    {
                        if (blockContainer.Child != null)
                            throw new ArgumentException(SR.Format(
                                SR.TextSchema_ThisBlockUIContainerHasAChildUIElementAlready, GetType().Name,
                                ((BlockUIContainer)this).Child.GetType().Name, value.GetType().Name));

                        blockContainer.Child = uie;
                    }
                    else
                    {
                        if (TextSchema.IsValidChild( /*parent:*/this, /*childType:*/typeof(InlineUIContainer)))
                        {
                            // Create implicit InlineUIContainer wrapper for this UIElement
                            var implicitInlineUIContainer = Inline.CreateImplicitInlineUIContainer(this);
                            Append(implicitInlineUIContainer);
                            implicitInlineUIContainer.Child = uie;
                        }
                        else
                        {
                            throw new ArgumentException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, GetType().Name,
                                value.GetType().Name));
                        }
                    }
                }
            }
            else
            {
                throw new ArgumentException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, GetType().Name,
                    value.GetType().Name));
            }
        }
    }

    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Check if text run is allowed in this element,
        // and create implicit Run if possible.
        if (TextSchema.IsValidChild( /*parent:*/this, /*childType:*/typeof(string)))
        {
            Append(text);
        }
        else
        {
            // Implicit Run creation
            if (TextSchema.IsValidChild( /*parent:*/this, /*childType:*/typeof(Run)))
            {
                // NOTE: Do not use new Run(text) constructor to avoid TextContainer creation
                // which would hit parser perf
                var implicitRun = Inline.CreateImplicitRun(this);

                Append(implicitRun);

                implicitRun.Text = text;
            }
            else
            {
                // Otherwise text is not allowed. Throw if it is not a whitespace
                if (text.Trim().Length > 0)
                    throw new InvalidOperationException(SR.Format(SR.TextSchema_TextIsNotAllowed, GetType().Name));

                // As to whitespace - it can be simply ignored
            }
        }
    }


    internal void Reposition(TextPointer start, TextPointer end)
    {
        TextContainer tree;

        if (start != null)
            ValidationHelper.VerifyPositionPair(start, end);
        else if (end != null) throw new ArgumentException(SR.TextElement_UnmatchedEndPointer);

        if (start != null)
        {
            // start/end must be equally scoped.  But we want to discount
            // this TextElement when considering scoping -- it will be
            // extracted before the final insert.

            SplayTreeNode startNode = start.GetScopingNode();
            SplayTreeNode endNode = end.GetScopingNode();

            if (startNode == TextElementNode) startNode = TextElementNode.GetContainingNode();
            if (endNode == TextElementNode) endNode = TextElementNode.GetContainingNode();

            if (startNode != endNode) throw new ArgumentException(SR.Format(SR.InDifferentScope, "start", "end"));
        }

        if (IsInTree)
        {
            tree = EnsureTextContainer();

            if (start == null)
            {
                //
                // Case 0: Extract this element from its tree.
                //

                tree.BeginChange();
                try
                {
                    tree.ExtractElementInternal(this);
                }
                finally
                {
                    tree.EndChange();
                }
            }
            else
            {
                if (tree == start.TextContainer)
                {
                    //
                    // Case 1: extract and insert this TextElement within the same tree.
                    //

                    tree.BeginChange();
                    try
                    {
                        tree.ExtractElementInternal(this);
                        tree.InsertElementInternal(start, end, this);
                    }
                    finally
                    {
                        tree.EndChange();
                    }
                }
                else
                {
                    //
                    // Case 2: extract and insert this TextElement from one tree to another tree.
                    //

                    tree.BeginChange();
                    try
                    {
                        tree.ExtractElementInternal(this);
                    }
                    finally
                    {
                        tree.EndChange();
                    }

                    start.TextContainer.BeginChange();
                    try
                    {
                        start.TextContainer.InsertElementInternal(start, end, this);
                    }
                    finally
                    {
                        start.TextContainer.EndChange();
                    }
                }
            }
        }
        else if (start != null)
        {
            //
            // Case 3: insert this TextElement to a new tree (this is no current tree).
            //

            start.TextContainer.BeginChange();
            try
            {
                start.TextContainer.InsertElementInternal(start, end, this);
            }
            finally
            {
                start.TextContainer.EndChange();
            }
        }
    }

    internal void RepositionWithContent(TextPointer textPosition)
    {
        TextContainer tree;

        if (textPosition == null)
        {
            if (IsInTree)
            {
                tree = EnsureTextContainer();

                tree.BeginChange();
                try
                {
                    tree.DeleteContentInternal(ElementStart, ElementEnd);
                }
                finally
                {
                    tree.EndChange();
                }
            }
        }
        else
        {
            tree = textPosition.TextContainer;

            tree.BeginChange();
            try
            {
                tree.InsertElementInternal(textPosition, textPosition, this);
            }
            finally
            {
                tree.EndChange();
            }
        }
    }

    // Returns true if a position belongs to inner part of this TextElement (ContentStart and ContentEnd including).
    internal bool Contains(TextPointer position)
    {
        var tree = EnsureTextContainer();
        ValidationHelper.VerifyPosition(tree, position);
        return ContentStart.CompareTo(position) <= 0 && ContentEnd.CompareTo(position) >= 0;
    }

    public static void SetFontFamily(DependencyObject element, FontFamily value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(FontFamilyProperty, value);
    }

    public static FontFamily GetFontFamily(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontFamily)element.GetValue(FontFamilyProperty);
    }

    public static void SetFontStyle(DependencyObject element, FontStyle value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(FontStyleProperty, value);
    }

    public static FontStyle GetFontStyle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontStyle)element.GetValue(FontStyleProperty);
    }

    public static void SetFontWeight(DependencyObject element, FontWeight value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(FontWeightProperty, value);
    }

    public static FontWeight GetFontWeight(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontWeight)element.GetValue(FontWeightProperty);
    }

    public static void SetFontStretch(DependencyObject element, FontStretch value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(FontStretchProperty, value);
    }

    public static FontStretch GetFontStretch(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (FontStretch)element.GetValue(FontStretchProperty);
    }

    public static void SetFontSize(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(FontSizeProperty, value);
    }

    [TypeConverter(typeof(FontSizeConverter))]
    public static double GetFontSize(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (double)element.GetValue(FontSizeProperty);
    }

    public static void SetForeground(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ForegroundProperty, value);
    }

    public static Brush GetForeground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (Brush)element.GetValue(ForegroundProperty);
    }


    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        // Always call base.OnPropertyChanged, otherwise Property Engine will not work.
        base.OnPropertyChanged(e);

        // Note whether or not this change due to a SetValue/ClearValue call.
        var localValueChanged = e.NewValueSource == BaseValueSourceInternal.Local ||
                                e.OldValueSource == BaseValueSourceInternal.Local;

        if (localValueChanged || e.IsAValueChange || e.IsASubPropertyChange)
            if (IsInTree) // No work to do if no one's listening.
                // If the modified property affects layout we have some additional
                // bookkeeping to take care of.
                if (e.Metadata is FrameworkPropertyMetadata fmetadata)
                {
                    var affectsMeasureOrArrange = fmetadata.AffectsMeasure || fmetadata.AffectsArrange ||
                                                  fmetadata.AffectsParentMeasure || fmetadata.AffectsParentArrange;
                    var affectsRender = fmetadata.AffectsRender &&
                                        (e.IsAValueChange || !fmetadata.SubPropertiesDoNotAffectRender);
                    if (affectsMeasureOrArrange || affectsRender)
                    {
                        var textContainer = EnsureTextContainer();

                        textContainer.BeginChange();
                        try
                        {
                            if (localValueChanged) TextTreeUndo.CreatePropertyUndoUnit(this, e);

                            if (e.IsAValueChange || e.IsASubPropertyChange)
                                NotifyTypographicPropertyChanged(affectsMeasureOrArrange, localValueChanged,
                                    e.Property);
                        }
                        finally
                        {
                            textContainer.EndChange();
                        }
                    }
                }
    }

    // Notify our TextContainer that a typographic property has changed
    // value on this TextElement.
    // This has the side effect of invalidating layout.
    internal void NotifyTypographicPropertyChanged(bool affectsMeasureOrArrange, bool localValueChanged,
        DependencyProperty property)
    {
        if (!IsInTree) // No work to do if no one's listening.
            return;

        TextContainer tree;
        TextPointer beforeStart;

        tree = EnsureTextContainer();

        // Take note that something layout related has changed.
        tree.NextLayoutGeneration();

        // Notify any external listeners.
        if (tree.HasListeners)
        {
            // Get the position before the start of this element.
            beforeStart = new TextPointer(tree, TextElementNode, ElementEdge.BeforeStart, LogicalDirection.Forward);
            beforeStart.Freeze();

            // Raise ContentAffected event that spans entire TextElement (from BeforeStart to AfterEnd).
            tree.BeginChange();
            try
            {
                tree.BeforeAddChange();
                if (localValueChanged) tree.AddLocalValueChange();
                tree.AddChange(beforeStart, TextElementNode.SymbolCount, TextElementNode.IMECharCount,
                    PrecursorTextChangeType.PropertyModified, property, !affectsMeasureOrArrange);
            }
            finally
            {
                tree.EndChange();
            }
        }
    }


    internal static TypographyProperties GetTypographyProperties(DependencyObject element)
    {
        TypographyProperties group = new();

        group.SetStandardLigatures((bool)element.GetValue(Typography.StandardLigaturesProperty));
        group.SetContextualLigatures((bool)element.GetValue(Typography.ContextualLigaturesProperty));
        group.SetDiscretionaryLigatures((bool)element.GetValue(Typography.DiscretionaryLigaturesProperty));
        group.SetHistoricalLigatures((bool)element.GetValue(Typography.HistoricalLigaturesProperty));
        group.SetAnnotationAlternates((int)element.GetValue(Typography.AnnotationAlternatesProperty));
        group.SetContextualAlternates((bool)element.GetValue(Typography.ContextualAlternatesProperty));
        group.SetHistoricalForms((bool)element.GetValue(Typography.HistoricalFormsProperty));
        group.SetKerning((bool)element.GetValue(Typography.KerningProperty));
        group.SetCapitalSpacing((bool)element.GetValue(Typography.CapitalSpacingProperty));
        group.SetCaseSensitiveForms((bool)element.GetValue(Typography.CaseSensitiveFormsProperty));
        group.SetStylisticSet1((bool)element.GetValue(Typography.StylisticSet1Property));
        group.SetStylisticSet2((bool)element.GetValue(Typography.StylisticSet2Property));
        group.SetStylisticSet3((bool)element.GetValue(Typography.StylisticSet3Property));
        group.SetStylisticSet4((bool)element.GetValue(Typography.StylisticSet4Property));
        group.SetStylisticSet5((bool)element.GetValue(Typography.StylisticSet5Property));
        group.SetStylisticSet6((bool)element.GetValue(Typography.StylisticSet6Property));
        group.SetStylisticSet7((bool)element.GetValue(Typography.StylisticSet7Property));
        group.SetStylisticSet8((bool)element.GetValue(Typography.StylisticSet8Property));
        group.SetStylisticSet9((bool)element.GetValue(Typography.StylisticSet9Property));
        group.SetStylisticSet10((bool)element.GetValue(Typography.StylisticSet10Property));
        group.SetStylisticSet11((bool)element.GetValue(Typography.StylisticSet11Property));
        group.SetStylisticSet12((bool)element.GetValue(Typography.StylisticSet12Property));
        group.SetStylisticSet13((bool)element.GetValue(Typography.StylisticSet13Property));
        group.SetStylisticSet14((bool)element.GetValue(Typography.StylisticSet14Property));
        group.SetStylisticSet15((bool)element.GetValue(Typography.StylisticSet15Property));
        group.SetStylisticSet16((bool)element.GetValue(Typography.StylisticSet16Property));
        group.SetStylisticSet17((bool)element.GetValue(Typography.StylisticSet17Property));
        group.SetStylisticSet18((bool)element.GetValue(Typography.StylisticSet18Property));
        group.SetStylisticSet19((bool)element.GetValue(Typography.StylisticSet19Property));
        group.SetStylisticSet20((bool)element.GetValue(Typography.StylisticSet20Property));
        group.SetFraction((FontFraction)element.GetValue(Typography.FractionProperty));
        group.SetSlashedZero((bool)element.GetValue(Typography.SlashedZeroProperty));
        group.SetMathematicalGreek((bool)element.GetValue(Typography.MathematicalGreekProperty));
        group.SetEastAsianExpertForms((bool)element.GetValue(Typography.EastAsianExpertFormsProperty));
        group.SetVariants((FontVariants)element.GetValue(Typography.VariantsProperty));
        group.SetCapitals((FontCapitals)element.GetValue(Typography.CapitalsProperty));
        group.SetNumeralStyle((FontNumeralStyle)element.GetValue(Typography.NumeralStyleProperty));
        group.SetNumeralAlignment((FontNumeralAlignment)element.GetValue(Typography.NumeralAlignmentProperty));
        group.SetEastAsianWidths((FontEastAsianWidths)element.GetValue(Typography.EastAsianWidthsProperty));
        group.SetEastAsianLanguage((FontEastAsianLanguage)element.GetValue(Typography.EastAsianLanguageProperty));
        group.SetStandardSwashes((int)element.GetValue(Typography.StandardSwashesProperty));
        group.SetContextualSwashes((int)element.GetValue(Typography.ContextualSwashesProperty));
        group.SetStylisticAlternates((int)element.GetValue(Typography.StylisticAlternatesProperty));

        return group;
    }

    // ........................................................................
    //
    // Helpers for Text Flow Initialization
    //
    // ........................................................................

    // Recursively calls EndInit for this element and for all its descendants
    internal void DeepEndInit()
    {
        if (!IsInitialized)
        {
            if (!IsEmpty)
            {
                var children = LogicalChildren;

                while (children.MoveNext())
                {
                    // child.Current could be FrameworkElement, FrameworkContentElement,
                    //  or anything else.  Only recursively call self for FE & FCE.
                    var child = children.Current as TextElement;
                    child?.DeepEndInit();
                }
            }

            // Mark the end of the initialization phase
            EndInit();
            Invariant.Assert(IsInitialized);
        }
    }

    // Returns the common TextElement ancestor of two TextElements.
    internal static TextElement GetCommonAncestor(TextElement element1, TextElement element2)
    {
        if (element1 != element2)
        {
            var depth1 = 0;
            var depth2 = 0;
            TextElement element;

            // Calculate the depths of each TextElement within the tree.
            for (element = element1; element.Parent is TextElement; element = (TextElement)element.Parent) depth1++;
            for (element = element2; element.Parent is TextElement; element = (TextElement)element.Parent) depth2++;

            // Then walk up until we reach an equal depth.

            while (depth1 > depth2 && element1 != element2)
            {
                element1 = (TextElement)element1.Parent;
                depth1--;
            }

            while (depth2 > depth1 && element1 != element2)
            {
                element2 = (TextElement)element2.Parent;
                depth2--;
            }

            // Then, if necessary, keep going up to the root looking for a match.
            while (element1 != element2)
            {
                element1 = element1.Parent as TextElement;
                element2 = element2.Parent as TextElement;
            }
        }

        Invariant.Assert(element1 == element2);
        return element1;
    }


    internal virtual void OnTextUpdated()
    {
    }

    internal virtual void BeforeLogicalTreeChange()
    {
    }

    internal virtual void AfterLogicalTreeChange()
    {
    }

    private static void OnTypographyChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        ((TextElement)element)._typographyPropertiesGroup = null;
    }


    private void Append(string textData)
    {
        TextContainer tree;

        ArgumentNullException.ThrowIfNull(textData);

        tree = EnsureTextContainer();

        tree.BeginChange();
        try
        {
            // don't allocate a TextPointer, we shouldn't have to.
            // Change InsertTextInternal to take a node/edge pair instead.
            tree.InsertTextInternal(new TextPointer(tree, TextElementNode, ElementEdge.BeforeEnd), textData);
        }
        finally
        {
            tree.EndChange();
        }
    }

    private void Append(TextElement element)
    {
        TextContainer tree;
        TextPointer position;

        ArgumentNullException.ThrowIfNull(element);

        tree = EnsureTextContainer();

        tree.BeginChange();
        try
        {
            // don't allocate a TextPointer, we shouldn't have to.
            // Change InsertElementInternal to take a node/edge pair instead.
            position = new TextPointer(tree, TextElementNode, ElementEdge.BeforeEnd);
            tree.InsertElementInternal(position, position, element);
        }
        finally
        {
            tree.EndChange();
        }
    }

    // Demand creates a TextContainer if no tree is associated with this instance.
    // Otherwise returns the exisiting tree, and clears the tree's DeadPositionList.
    private TextContainer EnsureTextContainer()
    {
        TextContainer tree;
        TextPointer start;

        if (IsInTree)
        {
            tree = TextElementNode.GetTextTree();
            tree.EmptyDeadPositionList();
        }
        else
        {
            tree = new TextContainer(null, false /* plainTextOnly */);
            start = tree.Start;

            tree.BeginChange();
            try
            {
                tree.InsertElementInternal(start, start, this);
            }
            finally
            {
                // No event will be raised, since we know there are no listeners yet!
                tree.EndChange();
            }

            Invariant.Assert(IsInTree);
        }

        return tree;
    }

    private static bool IsValidFontFamily(object o)
    {
        return o is FontFamily value;
    }

    private static bool IsValidFontSize(object value)
    {
        var fontSize = (double)value;
        var minFontSize = TextDpi.MinWidth;
        double maxFontSize = Math.Min(1000000, PTS.MaxFontSize);

        if (double.IsNaN(fontSize)) return false;
        if (fontSize < minFontSize) return false;
        if (fontSize > maxFontSize) return false;
        return true;
    }
}