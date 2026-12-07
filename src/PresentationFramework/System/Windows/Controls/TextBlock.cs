// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextBlock element displays text. It is meant for UI scenarios.
//              Most text scenarios should use the FlowDocumentScrollViewer.
//

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Documents;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.Text;
using MS.Internal.PresentationFramework;
// Invariant.Assert

namespace System.Windows.Controls;

internal class TextBlockCache
{
    public LineProperties _lineProperties;
    public TextRunCache _textRunCache;
}

[ContentProperty("Inlines")]
[Localizability(LocalizationCategory.Text)]
public partial class TextBlock : FrameworkElement, IContentHost, IAddChildInternal, IServiceProvider
{
    public static readonly DependencyProperty BaselineOffsetProperty =
        DependencyProperty.RegisterAttached(
            "BaselineOffset",
            typeof(double),
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                double.NaN,
                OnBaselineOffsetChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.AffectsMeasure |
                FrameworkPropertyMetadataOptions.AffectsRender,
                OnTextChanged,
                CoerceText));

    [CommonDependencyProperty] public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty FontStyleProperty =
        TextElement.FontStyleProperty.AddOwner(typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner(typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty FontStretchProperty =
        TextElement.FontStretchProperty.AddOwner(typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(
            typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(
            typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty BackgroundProperty =
        TextElement.BackgroundProperty.AddOwner(
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    [CommonDependencyProperty] public static readonly DependencyProperty TextDecorationsProperty =
        Inline.TextDecorationsProperty.AddOwner(
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextDecorationCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender
            ));

    public static readonly DependencyProperty TextEffectsProperty =
        TextElement.TextEffectsProperty.AddOwner(
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextEffectCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LineHeightProperty =
        Block.LineHeightProperty.AddOwner(typeof(TextBlock));

    public static readonly DependencyProperty LineStackingStrategyProperty =
        Block.LineStackingStrategyProperty.AddOwner(typeof(TextBlock));

    public static readonly DependencyProperty PaddingProperty =
        Block.PaddingProperty.AddOwner(
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(typeof(TextBlock));

    [CommonDependencyProperty] public static readonly DependencyProperty TextTrimmingProperty =
        DependencyProperty.Register(
            "TextTrimming",
            typeof(TextTrimming),
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                TextTrimming.None,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidTextTrimming);

    [CommonDependencyProperty] public static readonly DependencyProperty TextWrappingProperty =
        DependencyProperty.Register(
            "TextWrapping",
            typeof(TextWrapping),
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                TextWrapping.NoWrap,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
            IsValidTextWrap);

    public static readonly DependencyProperty IsHyphenationEnabledProperty =
        Block.IsHyphenationEnabledProperty.AddOwner(typeof(TextBlock));

    private static readonly UncommonField<NaturalLanguageHyphenator> HyphenatorField = new();

    private readonly double _baselineOffset = 0;

    private ComplexContent _complexContent;

    private string _contentCache;

    private LineMetrics _firstLine;

    private Flags _flags;

    private Size _previousDesiredSize;

    private Size _referenceSize;
    private List<LineMetrics> _subsequentLines;


    private TextBlockCache _textBlockCache;

    private TextFormatter _textFormatterDisplay;

    private TextFormatter _textFormatterIdeal;


    static TextBlock()
    {
        // Required here, just for this type - Don't want anyone else to pick up this GetValueOverride
        BaselineOffsetProperty.OverrideMetadata(
            typeof(TextBlock),
            new FrameworkPropertyMetadata(
                null,
                CoerceBaselineOffset));

        // Registering typography properties metadata
        PropertyChangedCallback onTypographyChanged = OnTypographyChanged;
        var typographyProperties = Typography.TypographyPropertiesList;
        for (var i = 0; i < typographyProperties.Length; i++)
            typographyProperties[i]
                .OverrideMetadata(typeof(TextBlock), new FrameworkPropertyMetadata(onTypographyChanged));

        EventManager.RegisterClassHandler(typeof(TextBlock), RequestBringIntoViewEvent,
            new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBlock), new FrameworkPropertyMetadata(typeof(TextBlock)));

        ControlsTraceLogger.AddControl(TelemetryControls.TextBlock);
    }

    public TextBlock()
    {
        Initialize();
    }

    public TextBlock(Inline inline)
    {
        Initialize();
        ArgumentNullException.ThrowIfNull(inline);

        Inlines.Add(inline);
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (IsContentPresenterContainer)
                // We are hosting content that belongs to a ContentPresenter
                return EmptyEnumerator.Instance;

            if (_complexContent == null) return new SimpleContentEnumerator(Text);

            if (!_complexContent.ForeignTextContainer) return new RangeContentEnumerator(ContentStart, ContentEnd);

            return EmptyEnumerator.Instance; // When we do not own the text tree we may not report its children as ours.
        }
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines => new(this, /*isOwnerParent*/true);

    public TextPointer ContentStart
    {
        get
        {
            EnsureComplexContent();

            return (TextPointer)_complexContent.TextContainer.Start;
        }
    }

    public TextPointer ContentEnd
    {
        get
        {
            EnsureComplexContent();

            return (TextPointer)_complexContent.TextContainer.End;
        }
    }

    internal TextRange TextRange =>
        // NOTE: We are creating a new instance of a TextRange on each request.
        // We cannot cache the instance, because it may become incorrect
        // after collapsing TextBlock's content and insertion a new one:
        // the cached range would remain empty, which is incorrect.
        new(ContentStart, ContentEnd);

    public LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;

    public LineBreakCondition BreakAfter => LineBreakCondition.BreakDesired;

    public Typography Typography => new(this);

    public double BaselineOffset
    {
        get => (double)GetValue(BaselineOffsetProperty);
        set => SetValue(BaselineOffsetProperty, value);
    }

    [Localizability(LocalizationCategory.Text)]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    [Localizability(LocalizationCategory.Font)]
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

    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    public TextEffectCollection TextEffects
    {
        get => (TextEffectCollection)GetValue(TextEffectsProperty);
        set => SetValue(TextEffectsProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public TextTrimming TextTrimming
    {
        get => (TextTrimming)GetValue(TextTrimmingProperty);
        set => SetValue(TextTrimmingProperty, value);
    }

    public TextWrapping TextWrapping
    {
        get => (TextWrapping)GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    public bool IsHyphenationEnabled
    {
        get => (bool)GetValue(IsHyphenationEnabledProperty);
        set => SetValue(IsHyphenationEnabledProperty, value);
    }


    protected override int VisualChildrenCount => _complexContent == null ? 0 : _complexContent.VisualChildren.Count;

    protected virtual IEnumerator<IInputElement> HostedElementsCore
    {
        get
        {
            if (CheckFlags(Flags.ContentChangeInProgress))
                // IEnumerator.Current is documented to throw this exception
                throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);

            if (_complexContent == null || _complexContent.TextContainer is not Documents.TextContainer)
                // Return empty collection
                return new HostedElements(new ReadOnlyCollection<TextSegment>(new List<TextSegment>(0)));

            // Create a TextSegment from TextContainer, use it to return enumerator
            List<TextSegment> textSegmentsList = new(1);
            TextSegment textSegment = new(_complexContent.TextContainer.Start, _complexContent.TextContainer.End);
            textSegmentsList.Insert(0, textSegment);
            ReadOnlyCollection<TextSegment> textSegments = new(textSegmentsList);

            // Return enumerator created from textSegments
            return new HostedElements(textSegments);
        }
    }


    internal TextFormatter TextFormatter
    {
        get
        {
            var textFormattingMode = TextOptions.GetTextFormattingMode(this);
            if (TextFormattingMode.Display == textFormattingMode)
            {
                _textFormatterDisplay ??= TextFormatter.FromCurrentDispatcher(textFormattingMode);
                return _textFormatterDisplay;
            }

            _textFormatterIdeal ??= TextFormatter.FromCurrentDispatcher(textFormattingMode);
            return _textFormatterIdeal;
        }
    }

    internal ITextContainer TextContainer
    {
        get
        {
            EnsureComplexContent();
            return _complexContent.TextContainer;
        }
    }

    internal ITextView TextView
    {
        get
        {
            EnsureComplexContent();
            return _complexContent.TextView;
        }
    }

    internal Highlights Highlights
    {
        get
        {
            EnsureComplexContent();
            return _complexContent.Highlights;
        }
    }

    internal LineProperties ParagraphProperties
    {
        get
        {
            var lineProperties = GetLineProperties();
            return lineProperties;
        }
    }


    internal bool IsLayoutDataValid =>
        IsMeasureValid && IsArrangeValid && // Measure and Arrange are valid
        CheckFlags(Flags.HasFirstLine) &&
        !CheckFlags(Flags.ContentChangeInProgress) &&
        !CheckFlags(Flags.MeasureInProgress) &&
        !CheckFlags(Flags.ArrangeInProgress); // Content is not currently changeing

    internal bool HasComplexContent => _complexContent != null;

    internal bool IsTypographyDefaultValue => !CheckFlags(Flags.IsTypographySet);

    private ArrayList InlineObjects
    {
        get => _complexContent?.InlineObjects;
        set => _complexContent?.InlineObjects = value;
    }

    internal bool IsContentPresenterContainer
    {
        get => CheckFlags(Flags.IsContentPresenterContainer);
        set => SetFlags(value, Flags.IsContentPresenterContainer);
    }

    private int LineCount
    {
        get
        {
            if (CheckFlags(Flags.HasFirstLine)) return _subsequentLines == null ? 1 : _subsequentLines.Count + 1;

            return 0;
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 28;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        EnsureComplexContent();

        if (_complexContent.TextContainer is not Documents.TextContainer)
            throw new ArgumentException(SR.Format(SR.TextPanelIllegalParaTypeForIAddChild, "value", value.GetType()));

        // Get parent of the text container. Note that it can be not a "this" TextBlock - in case
        // when a TextBlock is used as a storage for plain TextBox - as an owner of a text container.
        var parentType = _complexContent.TextContainer.Parent.GetType();

        var valueType = value.GetType();

        // Do implicit conversion to allowed inline type - if possible
        if (!TextSchema.IsValidChildOfContainer(parentType, /*childType*/valueType))
        {
            if (value is UIElement)
                value = new InlineUIContainer((UIElement)value);
            else
                throw new ArgumentException(
                    SR.Format(SR.TextSchema_ChildTypeIsInvalid, parentType.Name, valueType.Name));
        }

        // Insert inline element into the text container
        Invariant.Assert(value is Inline,
            "Schema validation helper must guarantee that invalid element is not passed here");

        var textContainer = (TextContainer)_complexContent.TextContainer;

        textContainer.BeginChange();
        try
        {
            var endPosition = textContainer.End;
            textContainer.InsertElementInternal(endPosition, endPosition, (Inline)value);
        }
        finally
        {
            textContainer.EndChange();
        }
    }

    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (_complexContent == null)
        {
            Text += text;
        }
        else
        {
            var textContainer = (TextContainer)_complexContent.TextContainer;

            textContainer.BeginChange();
            try
            {
                var endPosition = textContainer.End;

                var implicitRun = Inline.CreateImplicitRun(this);

                textContainer.InsertElementInternal(endPosition, endPosition, implicitRun);

                implicitRun.Text = text;
            }
            finally
            {
                textContainer.EndChange();
            }
        }
    }


    IInputElement IContentHost.InputHitTest(Point point)
    {
        return InputHitTestCore(point);
    }

    ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child)
    {
        return GetRectanglesCore(child);
    }

    IEnumerator<IInputElement> IContentHost.HostedElements => HostedElementsCore;

    void IContentHost.OnChildDesiredSizeChanged(UIElement child)
    {
        OnChildDesiredSizeChangedCore(child);
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        //             VerifyAccess();

        if (serviceType == typeof(ITextView))
        {
            EnsureComplexContent();
            return _complexContent.TextView;
        }

        if (serviceType == typeof(ITextContainer))
        {
            EnsureComplexContent();
            return _complexContent.TextContainer;
        }

        if (serviceType == typeof(TextContainer))
        {
            EnsureComplexContent();
            return _complexContent.TextContainer as TextContainer;
        }

        return null;
    }

    private void Initialize()
    {
    }


    public TextPointer GetPositionFromPoint(Point point, bool snapToText)
    {
        TextPointer position;

        if (CheckFlags(Flags.ContentChangeInProgress))
            throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);

        EnsureComplexContent();

        // Validate layout information on TextView.
        if (((ITextView)_complexContent.TextView).Validate(point))
            position = (TextPointer)_complexContent.TextView.GetTextPositionFromPoint(point, snapToText);
        else
            position = snapToText ? new TextPointer((TextPointer)_complexContent.TextContainer.Start) : null;

        // BUG: We must freeze a pointer before returning.

        return position;
    }

    public static void SetBaselineOffset(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(BaselineOffsetProperty, value);
    }

    public static double GetBaselineOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (double)element.GetValue(BaselineOffsetProperty);
    }

    private static object CoerceText(DependencyObject d, object value)
    {
        var textblock = (TextBlock)d;

        value ??= string.Empty;

        if (textblock._complexContent != null &&
            !textblock.CheckFlags(Flags.TextContentChanging) &&
            (string)value == (string)textblock.GetValue(TextProperty))
            // If the new value equals the old value, then the property
            // system will optimize out the call to OnTextChanged.  We can't
            // skip this call because there's ambiguity between the TextProperty
            // view of content and actual content -- we might have a new
            // value even if strings match.
            //
            // E.g.: content = <Image/>, TextProperty == " "
            // Now setting TextProperty = " " really changes content, replacing
            // the Image with a space char.
            OnTextChanged(d, (string)value);

        return value;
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

    public static void SetLineHeight(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(LineHeightProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public static double GetLineHeight(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (double)element.GetValue(LineHeightProperty);
    }

    public static void SetLineStackingStrategy(DependencyObject element, LineStackingStrategy value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(LineStackingStrategyProperty, value);
    }

    public static LineStackingStrategy GetLineStackingStrategy(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (LineStackingStrategy)element.GetValue(LineStackingStrategyProperty);
    }

    public static void SetTextAlignment(DependencyObject element, TextAlignment value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextAlignmentProperty, value);
    }

    public static TextAlignment GetTextAlignment(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (TextAlignment)element.GetValue(TextAlignmentProperty);
    }

    protected override Visual GetVisualChild(int index)
    {
        if (_complexContent == null) throw new ArgumentOutOfRangeException(nameof(index));
        return _complexContent.VisualChildren[index];
    }

    protected sealed override Size MeasureOverride(Size constraint)
    {
#if WPF_XPLAT
        return VeloraMeasureOverride(constraint);
#else
        VerifyReentrancy();

#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.BeginScope("TextBlock.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
        MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextBlock.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif

        // Clear and repopulate our text block cache. (Handles multiple measure before arrange)
        _textBlockCache = null;

        EnsureTextBlockCache();
        LineProperties lineProperties = _textBlockCache._lineProperties;

        // Hook up our TextContainer event listeners if we haven't yet.
        if (CheckFlags(Flags.PendingTextContainerEventInit))
        {
            Invariant.Assert(_complexContent != null);
            InitializeTextContainerListeners();
            SetFlags(false, Flags.PendingTextContainerEventInit);
        }

        // Find out if we can skip measure process. Measure cannot be skipped in following situations:
        // a) content is dirty (properties or content)
        // b) there are inline objects (they may be dynamically sized)
        int lineCount = LineCount;
        if ((lineCount > 0) && IsMeasureValid && InlineObjects == null)
        {
            // Assuming that all of above conditions are true, Measure can be
            // skipped in following situations:
            // 1) TextTrimming == None and:
            //      a) Width is the same, or
            //      b) TextWrapping == NoWrap
            // 2) Width is the same and TextWrapping == NoWrap
            bool bypassMeasure;
            if (lineProperties.TextTrimming == TextTrimming.None)
            {
                bypassMeasure =
 DoubleUtil.AreClose(constraint.Width, _referenceSize.Width) || (lineProperties.TextWrapping == TextWrapping.NoWrap);
            }
            else
            {
                bypassMeasure =
                    DoubleUtil.AreClose(constraint.Width, _referenceSize.Width) &&
                    (lineProperties.TextWrapping == TextWrapping.NoWrap) &&
                    (DoubleUtil.AreClose(constraint.Height, _referenceSize.Height) || lineCount == 1);
            }
            if (bypassMeasure)
            {
                _referenceSize = constraint;
#if TEXTPANELLAYOUTDEBUG
                MS.Internal.PtsHost.TextPanelDebug.Log("MeasureOverride bypassed.", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
                MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextBlock.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
                MS.Internal.PtsHost.TextPanelDebug.EndScope(MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif
                return _previousDesiredSize;
            }
        }

        // Store constraint size, it is used when measuring inline objects.
        _referenceSize = constraint;

        // Store previous ITextEmbeddable values
        bool formattedOnce = CheckFlags(Flags.FormattedOnce);
        double baselineOffsetPrevious = _baselineOffset;

        // Reset inline objects cache and line metrics cache.
        // They will be fully updated during lines formatting.
        InlineObjects = null;

        // before erasing the line metrics, keep track of how big it was last time
        // so that we can initialize the metrics array to that size this time
        int subsequentLinesInitialSize = (_subsequentLines == null) ? 1 : _subsequentLines.Count;

        ClearLineMetrics();

        _complexContent?.TextView.Invalidate();

        // To determine natural size of the text TextAlignment has to be ignored.
        // Since for rendering/hittesting lines are recreated, it can be done without
        // any problems.
        lineProperties.IgnoreTextAlignment = true;
        SetFlags(true, Flags.RequiresAlignment); // Need to update LineMetrics.Start when FinalSize is known.
        SetFlags(true, Flags.FormattedOnce);
        SetFlags(false, Flags.HasParagraphEllipses);
        SetFlags(true, Flags.MeasureInProgress | Flags.TreeInReadOnlyMode);
        Size desiredSize = new Size();
        bool exceptionThrown = true;
        try
        {
            // Create and format lines until end of paragraph is reached.
            // Since we are disposing line object, it can be reused to format following lines.
            Line line = CreateLine(lineProperties);
            bool endOfParagraph = false;
            int dcp = 0;
            TextLineBreak textLineBreakIn = null;

            Thickness padding = this.Padding;
            Size contentSize = new Size(Math.Max(0.0, constraint.Width - (padding.Left + padding.Right)),
                                        Math.Max(0.0, constraint.Height - (padding.Top + padding.Bottom)));
            // Make sure that TextFormatter limitations are not exceeded.
            // Remove it when bug MIL Text API starts allowing Double.PositiveInfinity as ParagraphWidth
            TextDpi.EnsureValidLineWidth(ref contentSize);

            while (!endOfParagraph)
            {
                using(line)
                {
                    // Format line. Set showParagraphEllipsis flag to false because we do not know whether or not the line will have
                    // paragraph ellipsis at this time. Since TextBlock is auto-sized we do not know the RenderSize until we finish Measure
                    line.Format(dcp, contentSize.Width, GetLineProperties(dcp == 0, lineProperties), textLineBreakIn, _textBlockCache._textRunCache, /*Show paragraph ellipsis*/ false);

                    double lineHeight = CalcLineAdvance(line.Height, lineProperties);

#if DEBUG
                    LineMetrics metrics =
 new LineMetrics(contentSize.Width, line.Length, line.Width, lineHeight, line.BaselineOffset, line.HasInlineObjects(), textLineBreakIn);
#else
                    LineMetrics metrics =
 new LineMetrics(line.Length, line.Width, lineHeight, line.BaselineOffset, line.HasInlineObjects(), textLineBreakIn);
#endif

                    if (!CheckFlags(Flags.HasFirstLine))
                    {
                        SetFlags(true, Flags.HasFirstLine);
                        _firstLine = metrics;
                    }
                    else
                    {
                        if (_subsequentLines == null)
                        {
                            _subsequentLines = new List<LineMetrics>(subsequentLinesInitialSize);
                        }
                        _subsequentLines.Add(metrics);
                    }


                    // Desired width is always max of calculated line widths.
                    // Desired height is sum of all line heights. But if TextTrimming is on
                    // do not overflow the requested height with the exception for the first line.
                    desiredSize.Width = Math.Max(desiredSize.Width, line.GetCollapsedWidth());
                    if ((lineProperties.TextTrimming == TextTrimming.None) ||
                        (contentSize.Height >= (desiredSize.Height + lineHeight)) ||
                        (dcp == 0))
                    {
                        // BaselineOffset is always distance from the Text's top
                        // to the baseline offset of the last line.
                        _baselineOffset = desiredSize.Height + line.BaselineOffset;

                        desiredSize.Height += lineHeight;
                    }
                    else
                    {
                        // Note the fact that there are paragraph ellipses
                        SetFlags(true, Flags.HasParagraphEllipses);
                    }

                    textLineBreakIn = line.GetTextLineBreak();

                    endOfParagraph = line.EndOfParagraph;
                    dcp += line.Length;

                    // don't wrap a line that was artificially broken because of excessive length
                    if (!endOfParagraph &&
                        lineProperties.TextWrapping == TextWrapping.NoWrap &&
                        line.Length == MS.Internal.TextFormatting.TextStore.MaxCharactersPerLine)
                    {
                        endOfParagraph = true;
                    }
                }
            }

            desiredSize.Width += (padding.Left + padding.Right);
            desiredSize.Height += (padding.Top + padding.Bottom);

            Invariant.Assert(textLineBreakIn == null); // End of paragraph should have no line break record

            exceptionThrown = false;
        }
        finally
        {
            // Restore original line properties
            lineProperties.IgnoreTextAlignment = false;
            SetFlags(false, Flags.MeasureInProgress | Flags.TreeInReadOnlyMode);

            if(exceptionThrown)
            {
                _textBlockCache._textRunCache = null;
                ClearLineMetrics();
            }
        }

        // Notify ITextHost that ITextEmbeddable values have been changed, if necessary.
        if (!DoubleUtil.AreClose(baselineOffsetPrevious, _baselineOffset))
        {
            CoerceValue(BaselineOffsetProperty);
        }

#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextBlock.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
        MS.Internal.PtsHost.TextPanelDebug.EndScope(MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif
        _previousDesiredSize = desiredSize;

        return desiredSize;
#endif
    }

    protected sealed override Size ArrangeOverride(Size arrangeSize)
    {
#if WPF_XPLAT
        return VeloraArrangeOverride(arrangeSize);
#else
        VerifyReentrancy();

#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.BeginScope("TextBlock.ArrangeOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
        MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextBlock.ArrangeOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif
        // Remove all existing visuals. If there are inline objects, they will be added below.
        _complexContent?.VisualChildren.Clear();

        ArrayList inlineObjects = InlineObjects;
        int lineCount = LineCount;
        if (inlineObjects != null && lineCount > 0)
        {
            bool exceptionThrown = true;

            SetFlags(true, Flags.TreeInReadOnlyMode);
            SetFlags(true, Flags.ArrangeInProgress);

            try
            {
                EnsureTextBlockCache();
                LineProperties lineProperties = _textBlockCache._lineProperties;

                double wrappingWidth = CalcWrappingWidth(arrangeSize.Width);
                Vector contentOffset = CalcContentOffset(arrangeSize, wrappingWidth);

                // Position all inline objects. Recreate only lines that have inline objects
                // and call arrange on it. Line.Arrange enumerates all inline objects and
                // sets appropriate transform on them.
                Line line = CreateLine(lineProperties);
                int dcp = 0;
                Vector lineOffset = contentOffset;

                for (int i = 0; i < lineCount; i++)
                {
Debug.Assert(lineCount == LineCount);
                    LineMetrics lineMetrics = GetLine(i);

                    if (lineMetrics.HasInlineObjects)
                    {
                        using (line)
                        {
                            // Check if paragraph ellipsis are added to this line
                            bool ellipsis = ParagraphEllipsisShownOnLine(i, lineOffset.Y - contentOffset.Y);
                            Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, lineProperties), lineMetrics.TextLineBreak, _textBlockCache._textRunCache, ellipsis);

                            // Check that lineMetrics length and line length are in sync
                            // Workaround for (Crash when mouse over a Button with TextBlock). Re-enable this assert when MIL Text issue is fixed.
                            // MS.Internal.Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");

                            // We shut off text alignment for measure, ensure we treat same here.
                            // Workaround for (Crash when mouse over a Button with TextBlock). Re-enable this assert when MIL Text issue is fixed.
                            //if(lineProperties.TextAlignment != TextAlignment.Justify)
                            //{
                            //    Debug.Assert(DoubleUtil.AreClose(CalcLineAdvance(line.Height, lineProperties), lineMetrics.Height), "Line formatting is not consistent.");
                            //}
                            // Calculated line width might be different from measure width in following cases:
                            // a) dynamically sized children, when FinalSize != AvailableSize
                            // b) non-default horizontal alignment, when FinalSize != AvailableSize
                            // Hence do not assert about matching line width with cached line metrics.

                            // Add inline objects to visual children of the TextBlock visual and
                            // set appropriate transforms.
                            line.Arrange(_complexContent.VisualChildren, lineOffset);
                        }
                    }

                    lineOffset.Y += lineMetrics.Height;
                    dcp += lineMetrics.Length;
                }

                exceptionThrown = false;
            }
            finally
            {
                SetFlags(false, Flags.TreeInReadOnlyMode);
                SetFlags(false, Flags.ArrangeInProgress);
                if(exceptionThrown)
                {
                   _textBlockCache._textRunCache = null;
                   ClearLineMetrics();
                }
            }
        }

        if (_complexContent != null)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Normal,
                new DispatcherOperationCallback(OnValidateTextView), EventArgs.Empty);
        }

#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextBlock.ArrangeOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
        MS.Internal.PtsHost.TextPanelDebug.EndScope(MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif
        InvalidateVisual();
        return arrangeSize;
#endif
    }

    protected sealed override void OnRender(DrawingContext ctx)
    {
#if WPF_XPLAT
        VeloraOnRender(ctx);
#else
        VerifyReentrancy();

        ArgumentNullException.ThrowIfNull(ctx);

        // If layout data is not updated do not render the content.
        if (!IsLayoutDataValid) { return; }

        // Draw background in rectangle.
        Brush background = this.Background;
        if (background != null)
        {
            ctx.DrawRectangle(background, null, new Rect(0, 0, RenderSize.Width, RenderSize.Height));
        }

        SetFlags(false, Flags.RequiresAlignment);
        SetFlags(true, Flags.TreeInReadOnlyMode);
        try
        {
            // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
            EnsureTextBlockCache();
            LineProperties lineProperties = _textBlockCache._lineProperties;


            double wrappingWidth = CalcWrappingWidth(RenderSize.Width);
            Vector contentOffset = CalcContentOffset(RenderSize, wrappingWidth);
            Point lineOffset = new Point(contentOffset.X, contentOffset.Y);

            // NOTE: All inline objects are UIElements and all of them are direct children of
            // the TextBlock. Hence visuals for those inline objects are already attached.
            // The only responsibility of OnRender is to render text, since transforms for inline
            // objects are set during OnArrange.

            // Create / format / render all lines.
            // Since we are disposing line object, it can be reused to format following lines.
            Line line = CreateLine(lineProperties);
            int dcp = 0;
            bool showParagraphEllipsis = false;
            SetFlags(CheckFlags(Flags.HasParagraphEllipses), Flags.RequiresAlignment);


            int lineCount = LineCount;
            for (int i = 0; i < lineCount; i++)
            {
Debug.Assert(lineCount == LineCount);
                LineMetrics lineMetrics = GetLine(i);
                double contentBottom = Math.Max(0.0, RenderSize.Height - Padding.Bottom);

                // Find out if this is the last rendered line
                if (CheckFlags(Flags.HasParagraphEllipses))
                {
                    if (i + 1 < lineCount)
                    {
                        // Calculate bottom offset for next line
                        double nextLineBottomOffset = GetLine(i + 1).Height + lineMetrics.Height + lineOffset.Y;

                        // If the next line will exceed render height by a large margin, we cannot render
                        // it at all and so we should show ellipsis on this one. However if the next line
                        // almost fits, we will render it and so there should be no ellipsis
                        showParagraphEllipsis =
 DoubleUtil.GreaterThan(nextLineBottomOffset, contentBottom) && !DoubleUtil.AreClose(nextLineBottomOffset, contentBottom);
                    }
                }

                // If paragraph ellipsis are enabled, do not render lines that
                // extend computed layout size. But if the first line does not fit completely,
                // render it anyway.
                if (!CheckFlags(Flags.HasParagraphEllipses) ||
                    (DoubleUtil.LessThanOrClose(lineMetrics.Height + lineOffset.Y, contentBottom) || i == 0))
                {
                    using (line)
                    {
                        Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, showParagraphEllipsis, lineProperties), lineMetrics.TextLineBreak, _textBlockCache._textRunCache, showParagraphEllipsis);

                        // Workaround for (Crash when mouse over a Button with TextBlock). Re-enable this assert when MIL Text issue is fixed.
                        //if (!showParagraphEllipsis)
                        //{
                        //    // Check consistency of line formatting
                        //    Debug.Assert(line.Length == lineMetrics.Length, "Line length is out of sync");
                        //    // We shut off text alignment for measure, ensure we treat same here.
                        //    if(lineProperties.TextAlignment != TextAlignment.Justify)
                        //    {
                        //        Debug.Assert(DoubleUtil.AreClose(CalcLineAdvance(line.Height, lineProperties), lineMetrics.Height), "Line height is out of sync.");
                        //    }
                        //    // Calculated line width might be different from measure width in following cases:
                        //    // a) dynamically sized children, when FinalSize != AvailableSize
                        //    // b) non-default horizontal alignment, when FinalSize != AvailableSize
                        //    // Hence do not assert about matching line width with cached line metrics.
                        //}
                        if (!CheckFlags(Flags.HasParagraphEllipses))
                        {
                            lineMetrics = UpdateLine(i, lineMetrics, line.Start, line.Width);
                        }

                        line.Render(ctx, lineOffset);

                        lineOffset.Y += lineMetrics.Height;
                        dcp += lineMetrics.Length;
                    }
                }
            }
        }
        finally
        {
            SetFlags(false, Flags.TreeInReadOnlyMode);
            _textBlockCache = null;
        }
#endif
    }

    protected sealed override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        // Always call base.OnPropertyChanged, otherwise Property Engine will not work.
        base.OnPropertyChanged(e);

        if (e.IsAValueChange || e.IsASubPropertyChange)
            if (CheckFlags(Flags.FormattedOnce))
                if (e.Metadata is FrameworkPropertyMetadata fmetadata)
                {
                    var affectsRender = fmetadata.AffectsRender &&
                                        (e.IsAValueChange || !fmetadata.SubPropertiesDoNotAffectRender);

                    if (fmetadata.AffectsMeasure || fmetadata.AffectsArrange || affectsRender)
                    {
                        // Will throw an exception, if during measure/arrange/render process.
                        VerifyTreeIsUnlocked();

                        // TextRunCache stores properties for every single run fetched so far.
                        // If there are any property changes, which affect measure, arrange or
                        // render, invalidate TextRunCache. It will force TextFormatter to refetch
                        // runs and properties.
                        // _lineProperties = null;
                        _textBlockCache = null;
                    }
                }
    }

    protected sealed override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
    {
        VerifyReentrancy();

        ArgumentNullException.ThrowIfNull(hitTestParameters);

        Rect r = new(new Point(), RenderSize);

        if (r.Contains(hitTestParameters.HitPoint)) return new PointHitTestResult(this, hitTestParameters.HitPoint);
        return null;
    }

    protected virtual IInputElement InputHitTestCore(Point point)
    {
        // If layout data is not updated return 'this'.
        if (!IsLayoutDataValid) return this;

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();

        // If there is only one line and it is already cached, use it to do hit-testing.
        // Otherwise, do following:
        // a) use cached line information to find which line has been hit,
        // b) re-create the line that has been hit,
        // c) hit-test the line.
        IInputElement ie = null;
        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);
        point -= contentOffset; // // Take into account content offset.

        if (point.X < 0 || point.Y < 0) return this;

        ie = null;
        var dcp = 0;
        double lineOffset = 0;

        TextRunCache textRunCache = new();

        var lineCount = LineCount;
        for (var i = 0; i < lineCount; i++)
        {
            Debug.Assert(lineCount == LineCount);
            var lineMetrics = GetLine(i);

            if (lineOffset + lineMetrics.Height > point.Y)
            {
                // The current line has been hit. Format the line and
                // retrieve IInputElement from the hit position.
                var line = CreateLine(lineProperties);
                using (line)
                {
                    // Check if paragraph ellipsis are rendered
                    var ellipsis = ParagraphEllipsisShownOnLine(i, lineOffset);
                    Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, lineProperties),
                        lineMetrics.TextLineBreak, textRunCache, ellipsis);

                    // Verify consistency of line formatting
                    // Check that lineMetrics.Length is in sync with line.Length
                    // Workaround for (Crash when mouse over a Button with TextBlock). Re-enable this assert when MIL Text issue is fixed.
                    //MS.Internal.Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync:");

                    // Workaround for (Crash when mouse over a Button with TextBlock). Re-enable this assert when MIL Text issue is fixed.
                    //Debug.Assert(DoubleUtil.AreClose(CalcLineAdvance(line.Height, lineProperties), lineMetrics.Height), "Line height is out of sync.");
                    // Calculated line width might be different from measure width in following cases:
                    // a) dynamically sized children, when FinalSize != AvailableSize
                    // b) non-default horizontal alignment, when FinalSize != AvailableSize
                    // Hence do not assert about matching line width with cached line metrics.

                    if (line.Start <= point.X && line.Start + line.Width >= point.X) ie = line.InputHitTest(point.X);
                }

                break; // Line covering the point has been found; no need to continue.
            }

            dcp += lineMetrics.Length;
            lineOffset += lineMetrics.Height;
        }

        // If nothing has been hit, assume that element itself has been hit.
        return ie ?? this;
    }

    protected virtual ReadOnlyCollection<Rect> GetRectanglesCore(ContentElement child)
    {
        ArgumentNullException.ThrowIfNull(child);

        // If layout data is not updated we assume that we will not be able to find the element we need and throw excception
        if (!IsLayoutDataValid)
            // return empty collection
            return new ReadOnlyCollection<Rect>(new List<Rect>(0));

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();

        // Check for complex content
        if (_complexContent == null || _complexContent.TextContainer is not Documents.TextContainer)
            // return empty collection
            return new ReadOnlyCollection<Rect>(new List<Rect>(0));

        // First find the element start and end position
        var start = FindElementPosition(child);
        if (start == null) return new ReadOnlyCollection<Rect>(new List<Rect>(0));

        TextPointer end = null;
        if (child is TextElement)
        {
            end = new TextPointer(((TextElement)child).ElementEnd);
        }
        else if (child is FrameworkContentElement)
        {
            end = new TextPointer(start);
            end.MoveByOffset(+1);
        }

        if (end == null) return new ReadOnlyCollection<Rect>(new List<Rect>(0));

        var startOffset = _complexContent.TextContainer.Start.GetOffsetToPosition(start);
        var endOffset = _complexContent.TextContainer.Start.GetOffsetToPosition(end);

        var lineIndex = 0;
        var lineOffset = 0;
        double lineHeightOffset = 0;
        var lineCount = LineCount;
        while (startOffset >= lineOffset + GetLine(lineIndex).Length && lineIndex < lineCount)
        {
            Debug.Assert(lineCount == LineCount);
            lineOffset += GetLine(lineIndex).Length;
            lineIndex++;
            lineHeightOffset += GetLine(lineIndex).Height;
        }

        Debug.Assert(lineIndex < lineCount);

        var lineStart = lineOffset;
        List<Rect> rectangles = new();
        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);

        TextRunCache textRunCache = new();

        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);
        do
        {
            Debug.Assert(lineCount == LineCount);
            // Check that line index never exceeds line count
            Debug.Assert(lineIndex < lineCount);

            // Create lines as long as they are spanned by the element
            var lineMetrics = GetLine(lineIndex);

            var line = CreateLine(lineProperties);

            using (line)
            {
                // Check if paragraph ellipsis are rendered
                var ellipsis = ParagraphEllipsisShownOnLine(lineIndex, lineOffset);
                Format(line, lineMetrics.Length, lineStart, wrappingWidth,
                    GetLineProperties(lineIndex == 0, lineProperties), lineMetrics.TextLineBreak, textRunCache,
                    ellipsis);

                // Verify consistency of line formatting
                // Workaround for (Crash when mouse over a Button with TextBlock). Re-enable this assert when MIL Text issue is fixed.
                if (lineMetrics.Length == line.Length)
                {
                    //MS.Internal.Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");
                    //Debug.Assert(DoubleUtil.AreClose(CalcLineAdvance(line.Height, lineProperties), lineMetrics.Height), "Line height is out of sync.");

                    var boundStart = startOffset >= lineStart ? startOffset : lineStart;
                    var boundEnd = endOffset < lineStart + lineMetrics.Length
                        ? endOffset
                        : lineStart + lineMetrics.Length;

                    var xOffset = contentOffset.X;
                    var yOffset = contentOffset.Y + lineHeightOffset;
                    var lineBounds = line.GetRangeBounds(boundStart, boundEnd - boundStart, xOffset, yOffset);
                    Debug.Assert(lineBounds.Count > 0);
                    rectangles.AddRange(lineBounds);
                }
            }

            lineStart += lineMetrics.Length;
            lineHeightOffset += lineMetrics.Height;
            lineIndex++;
        } while (endOffset > lineStart);

        // Rectangles collection must be non-null
        Invariant.Assert(rectangles != null);
        return new ReadOnlyCollection<Rect>(rectangles);
    }

    protected virtual void OnChildDesiredSizeChangedCore(UIElement child)
    {
        OnChildDesiredSizeChanged(child);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TextBlockAutomationPeer(this);
    }


    internal void RemoveChild(Visual child)
    {
        _complexContent?.VisualChildren.Remove(child);
    }

    internal void SetTextContainer(ITextContainer textContainer)
    {
        // Detach from a previous container
        if (_complexContent != null)
        {
            _complexContent.Detach(this);
            _complexContent = null;
            SetFlags(false, Flags.PendingTextContainerEventInit);
        }

        // Attach new container
        if (textContainer != null)
        {
            _complexContent = null;
            EnsureComplexContent(textContainer);
        }

        SetFlags(false, Flags.ContentChangeInProgress);
        // Invalidate measure in responce to invalidated content.
        InvalidateMeasure();
        InvalidateVisual(); //invlaidate rendering in addition to sizing info
    }

    internal Size MeasureChild(InlineObject inlineObject)
    {
        Debug.Assert(_complexContent != null, "Inline objects are supported only in complex content.");

        Size desiredSize;
        // Measure child only during measure pass. If not during measuring
        // use RenderSize.
        if (CheckFlags(Flags.MeasureInProgress))
        {
            // Measure inline objects. Original size constraint is passed,
            // because inline object size should not be dependent on position
            // inside a text line. It should not be also bigger than Text itself.
            var padding = Padding;
            Size contentSize = new(Math.Max(0.0, _referenceSize.Width - (padding.Left + padding.Right)),
                Math.Max(0.0, _referenceSize.Height - (padding.Top + padding.Bottom)));
            inlineObject.Element.Measure(contentSize);
            desiredSize = inlineObject.Element.DesiredSize;

            // Store inline object in the cache.
            var inlineObjects = InlineObjects;
            var alreadyCached = false;
            if (inlineObjects == null)
                InlineObjects = inlineObjects = new ArrayList(1);
            else
                // Find out if inline object is already cached.
                for (var index = 0; index < inlineObjects.Count; index++)
                    if (((InlineObject)inlineObjects[index]).Dcp == inlineObject.Dcp)
                    {
                        Debug.Assert(((InlineObject)inlineObjects[index]).Element == inlineObject.Element,
                            "InlineObject cache is out of sync.");
                        alreadyCached = true;
                        break;
                    }

            if (!alreadyCached) inlineObjects.Add(inlineObject);
        }
        else
        {
            desiredSize = inlineObject.Element.DesiredSize;
        }

        return desiredSize;
    }

    internal override string GetPlainText()
    {
        if (_complexContent != null)
            return TextRangeBase.GetTextInternal(_complexContent.TextContainer.Start,
                _complexContent.TextContainer.End);

        if (_contentCache != null) return _contentCache;

        return string.Empty;
    }

    internal ReadOnlyCollection<LineResult> GetLineResults()
    {
#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.IncrementCounter("TextBlock.GetLines", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif
        Invariant.Assert(IsLayoutDataValid);

        // Proper line alignment has to be done bofore LineResults are created.
        // Owherwise Line.Start may have wrong value.
        if (CheckFlags(Flags.RequiresAlignment)) AlignContent();

        // Calculate content offset.
        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);

        // Create line results
        var lineCount = LineCount;
        List<LineResult> lines = new(lineCount);
        var dcp = 0;
        double lineOffset = 0;
        for (var lineIndex = 0; lineIndex < lineCount; lineIndex++)
        {
            Debug.Assert(lineCount == LineCount);
            var lineMetrics = GetLine(lineIndex);

            Rect layoutBox = new(contentOffset.X + lineMetrics.Start, contentOffset.Y + lineOffset, lineMetrics.Width,
                lineMetrics.Height);
            lines.Add(new TextLineResult(this, dcp, lineMetrics.Length, layoutBox, lineMetrics.Baseline, lineIndex));

            lineOffset += lineMetrics.Height;
            dcp += lineMetrics.Length;
        }

        return new ReadOnlyCollection<LineResult>(lines);
    }

    internal void GetLineDetails(int dcp, int index, double lineVOffset, out int cchContent, out int cchEllipses)
    {
        Invariant.Assert(IsLayoutDataValid);
        Invariant.Assert(index >= 0 && index < LineCount);

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);

        TextRunCache textRunCache = new();
        var lineMetrics = GetLine(index);

        // Retrieve details from the line.
        using var line = CreateLine(lineProperties);
        // Format line. Set showParagraphEllipsis flag to false
        var textLineBreak = GetLine(index).TextLineBreak;
        var ellipsis = ParagraphEllipsisShownOnLine(index, lineVOffset);
        Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, lineProperties), textLineBreak,
            textRunCache, ellipsis);

        Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");

        cchContent = line.ContentLength;
        cchEllipses = line.GetEllipsesLength();
    }

    internal ITextPointer GetTextPositionFromDistance(int dcp, double distance, double lineVOffset, int index)
    {
#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextBlock.GetTextPositionFromDistance", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif
        Invariant.Assert(IsLayoutDataValid);

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        EnsureComplexContent(); // TextOM access requires complex content.

        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);
        distance -= contentOffset.X;
        lineVOffset -= contentOffset.Y;

        TextRunCache textRunCache = new();
        var lineMetrics = GetLine(index);
        ITextPointer pos;
        using (var line = CreateLine(lineProperties))
        {
            Invariant.Assert(index >= 0 && index < LineCount);
            var textLineBreak = GetLine(index).TextLineBreak;
            var ellipsis = ParagraphEllipsisShownOnLine(index, lineVOffset);
            Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, lineProperties),
                textLineBreak, textRunCache, ellipsis);

            Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");

            var charIndex = line.GetTextPositionFromDistance(distance);
            LogicalDirection logicalDirection;

            logicalDirection = charIndex.TrailingLength > 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
            pos = _complexContent.TextContainer.Start.CreatePointer(
                charIndex.FirstCharacterIndex + charIndex.TrailingLength, logicalDirection);
        }

#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextBlock.GetTextPositionFromDistance", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif
        return pos;
    }

    internal Rect GetRectangleFromTextPosition(ITextPointer orientedPosition)
    {
#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextBlock.GetRectangleFromTextPosition", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif
        Invariant.Assert(IsLayoutDataValid);
        Invariant.Assert(orientedPosition != null);

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        EnsureComplexContent();

        // From TextFormatter get rectangle of a single character.
        // If orientation is Backward, get the length of th previous character.
        var characterIndex = _complexContent.TextContainer.Start.GetOffsetToPosition(orientedPosition);
        var originalCharacterIndex = characterIndex;
        if (orientedPosition.LogicalDirection == LogicalDirection.Backward && characterIndex > 0) --characterIndex;

        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);

        double lineOffset = 0;
        var dcp = 0;

        TextRunCache textRunCache = new();

        var rect = Rect.Empty;
        var flowDirection = FlowDirection.LeftToRight;

        var lineCount = LineCount;
        for (var i = 0; i < lineCount; i++)
        {
            Debug.Assert(lineCount == LineCount);
            var lineMetrics = GetLine(i);

            // characterIndex needs to be within line range. If position points to
            // dcp + line.Length, it means that the next line starts from such position,
            // hence go to the next line.
            // But if this is the last line (EOP character), get rectangle form the last
            // character of the line.
            if (dcp + lineMetrics.Length > characterIndex ||
                (dcp + lineMetrics.Length == characterIndex && i == lineCount - 1))
            {
                using var line = CreateLine(lineProperties);
                var ellipsis = ParagraphEllipsisShownOnLine(i, lineOffset);
                Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, lineProperties),
                    lineMetrics.TextLineBreak, textRunCache, ellipsis);

                // Check consistency of line length
                Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");

                rect = line.GetBoundsFromTextPosition(characterIndex, out flowDirection);

                break;
            }

            dcp += lineMetrics.Length;
            lineOffset += lineMetrics.Height;
        }

        if (!rect.IsEmpty) // Empty rects can't be modified
        {
            rect.X += contentOffset.X;
            rect.Y += contentOffset.Y + lineOffset;

            // Return only TopLeft and Height.
            // Adjust rect.Left by taking into account flow direction of the
            // content and orientation of input position.
            if (lineProperties.FlowDirection != flowDirection)
            {
                if (orientedPosition.LogicalDirection == LogicalDirection.Forward || originalCharacterIndex == 0)
                    rect.X = rect.Right;
            }
            else
            {
                // NOTE: check for 'originalCharacterIndex > 0' is only required for position at the beginning
                //       content with Backward orientation. This should not be a valid position.
                //       Remove it later
                if (orientedPosition.LogicalDirection == LogicalDirection.Backward && originalCharacterIndex > 0)
                    rect.X = rect.Right;
            }

            rect.Width = 0;
        }
#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextBlock.GetRectangleFromTextPosition", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif

        return rect;
    }

    internal Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextBlock.GetTightBoundingGeometryFromTextPositions", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif
        Invariant.Assert(IsLayoutDataValid);
        Invariant.Assert(startPosition != null);
        Invariant.Assert(endPosition != null);
        Invariant.Assert(startPosition.CompareTo(endPosition) <= 0);

        Geometry geometry = null;

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        EnsureComplexContent(); // TextOM access requires complex content.

        var dcpPositionStart = _complexContent.TextContainer.Start.GetOffsetToPosition(startPosition);
        var dcpPositionEnd = _complexContent.TextContainer.Start.GetOffsetToPosition(endPosition);

        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);

        TextRunCache textRunCache = new();
        var line = CreateLine(lineProperties);

        var dcpLineStart = 0;
        var endOfLineTextPointer = _complexContent.TextContainer.Start.CreatePointer(0);
        double lineOffset = 0;

        var lineCount = LineCount;
        for (int i = 0, count = lineCount; i < count; ++i)
        {
            var lineMetrics = GetLine(i);

            if (dcpPositionEnd <= dcpLineStart)
                //  this line starts after the range's end.
                //  safe to break from the loop.
                break;

            var dcpLineEnd = dcpLineStart + lineMetrics.Length;
            endOfLineTextPointer.MoveByOffset(lineMetrics.Length);

            if (dcpPositionStart < dcpLineEnd)
                using (line)
                {
                    var ellipsis = ParagraphEllipsisShownOnLine(i, lineOffset);
                    Format(line, lineMetrics.Length, dcpLineStart, wrappingWidth,
                        GetLineProperties(dcpLineStart == 0, lineProperties), lineMetrics.TextLineBreak, textRunCache,
                        ellipsis);

                    if (Invariant.Strict)
                        // Check consistency of line formatting
                        Invariant.Assert(GetLine(i).Length == line.Length, "Line length is out of sync");

                    var dcpStart = Math.Max(dcpLineStart, dcpPositionStart);
                    var dcpEnd = Math.Min(dcpLineEnd, dcpPositionEnd);

                    if (dcpStart != dcpEnd)
                    {
                        IList<Rect> aryTextBounds = line.GetRangeBounds(dcpStart, dcpEnd - dcpStart, contentOffset.X,
                            contentOffset.Y + lineOffset);

                        if (aryTextBounds.Count > 0)
                        {
                            var j = 0;
                            var c = aryTextBounds.Count;

                            do
                            {
                                var rect = aryTextBounds[j];

                                if (j == c - 1
                                    && dcpPositionEnd >= dcpLineEnd
                                    && TextPointerBase.IsNextToAnyBreak(endOfLineTextPointer,
                                        LogicalDirection.Backward))
                                {
                                    var endOfParaGlyphWidth = FontSize * CaretElement.c_endOfParaMagicMultiplier;
                                    rect.Width += endOfParaGlyphWidth;
                                }

                                RectangleGeometry rectGeometry = new(rect);
                                CaretElement.AddGeometry(ref geometry, rectGeometry);
                            } while (++j < c);
                        }
                    }
                }

            dcpLineStart += lineMetrics.Length;
            lineOffset += lineMetrics.Height;
        }

#if TEXTPANELLAYOUTDEBUG
        MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextBlock.GetTightBoundingGeometryFromTextPositions", MS.Internal.PtsHost.TextPanelDebug.Category.TextView);
#endif
        return geometry;
    }

    internal bool IsAtCaretUnitBoundary(ITextPointer position, int dcp, int lineIndex)
    {
        Invariant.Assert(IsLayoutDataValid);
        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        EnsureComplexContent();

        TextRunCache textRunCache = new();
        var isAtCaretUnitBoundary = false;

        var characterIndex = _complexContent.TextContainer.Start.GetOffsetToPosition(position);
        CharacterHit charHit = new();
        if (position.LogicalDirection == LogicalDirection.Backward)
        {
            if (characterIndex > dcp)
                // Go to trailing edge of previous character
                charHit = new CharacterHit(characterIndex - 1, 1);
            else
                // We should not be at line's start dcp with backward context, except in case this is the first line. This is not
                // a unit boundary
                return false;
        }
        else if (position.LogicalDirection == LogicalDirection.Forward)
        {
            // Get leading edge of this character index
            charHit = new CharacterHit(characterIndex, 0);
        }

        var lineMetrics = GetLine(lineIndex);
        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);

        using (var line = CreateLine(lineProperties))
        {
            // Format line. Set showParagraphEllipsis flag to false since we are not using information about
            // ellipsis to change line offsets in this case.
            Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(lineIndex == 0, lineProperties),
                lineMetrics.TextLineBreak, textRunCache, false);

            // Check consistency of line formatting
            Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");
            isAtCaretUnitBoundary = line.IsAtCaretCharacterHit(charHit);
        }

        return isAtCaretUnitBoundary;
    }

    internal ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction, int dcp,
        int lineIndex)
    {
        Invariant.Assert(IsLayoutDataValid);

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        EnsureComplexContent();

        var characterIndex = _complexContent.TextContainer.Start.GetOffsetToPosition(position);

        // Process special cases
        if (characterIndex == dcp && direction == LogicalDirection.Backward)
        {
            // Start of line
            if (lineIndex == 0)
                // First line. Cannot go back any further
                return position;

            // Change lineIndex and dcp
            Debug.Assert(lineIndex > 0);
            --lineIndex;
            dcp -= GetLine(lineIndex).Length;
            Debug.Assert(dcp >= 0);
        }
        else if (characterIndex == dcp + GetLine(lineIndex).Length && direction == LogicalDirection.Forward)
        {
            // End of line
            var lineCount = LineCount;
            if (lineIndex == lineCount - 1)
                // Cannot go down any further
                return position;

            // Change lineIndex and dcp to next line
            Debug.Assert(lineIndex < lineCount - 1);
            dcp += GetLine(lineIndex).Length;
            ++lineIndex;
        }

        TextRunCache textRunCache = new();

        // Creat CharacterHit from characterIndex and call line APIs
        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        CharacterHit textSourceCharacterIndex = new(characterIndex, 0);

        CharacterHit nextCharacterHit;
        var lineMetrics = GetLine(lineIndex);

        using (var line = CreateLine(lineProperties))
        {
            // Format line. Set showParagraphEllipsis flag to false since we are not using information about
            // ellipsis to change line offsets in this case.
            Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(lineIndex == 0, lineProperties),
                lineMetrics.TextLineBreak, textRunCache, false);

            // Check consistency of line formatting
            Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");

            if (direction == LogicalDirection.Forward)
                // Get the next caret position from the line
                nextCharacterHit = line.GetNextCaretCharacterHit(textSourceCharacterIndex);
            else
                // Get previous caret position from the line
                nextCharacterHit = line.GetPreviousCaretCharacterHit(textSourceCharacterIndex);
        }

        // Determine logical direction for next caret index and create TextPointer from it
        LogicalDirection logicalDirection;
        if (nextCharacterHit.FirstCharacterIndex + nextCharacterHit.TrailingLength == dcp + GetLine(lineIndex).Length &&
            direction == LogicalDirection.Forward)
        {
            // Going forward brought us to the end of a line, context must be forward for next line
            if (lineIndex == LineCount - 1)
                // last line so context must stay backward
                logicalDirection = LogicalDirection.Backward;
            else
                logicalDirection = LogicalDirection.Forward;
        }
        else if (nextCharacterHit.FirstCharacterIndex + nextCharacterHit.TrailingLength == dcp &&
                 direction == LogicalDirection.Backward)
        {
            // Going forward brought us to the start of a line, context must be backward for previous line
            if (dcp == 0)
                // First line, so we will stay forward
                logicalDirection = LogicalDirection.Forward;
            else
                logicalDirection = LogicalDirection.Backward;
        }
        else
        {
            logicalDirection = nextCharacterHit.TrailingLength > 0
                ? LogicalDirection.Backward
                : LogicalDirection.Forward;
        }

        var nextCaretPosition =
            _complexContent.TextContainer.Start.CreatePointer(
                nextCharacterHit.FirstCharacterIndex + nextCharacterHit.TrailingLength, logicalDirection);


        // Return nextCaretPosition
        return nextCaretPosition;
    }

    internal ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position, int dcp, int lineIndex)
    {
        Invariant.Assert(IsLayoutDataValid);

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();
        EnsureComplexContent();

        // Get character index for position
        var characterIndex = _complexContent.TextContainer.Start.GetOffsetToPosition(position);

        // Process special cases
        if (characterIndex == dcp)
        {
            if (lineIndex == 0)
                // Cannot go back any further
                return position;

            // Change lineIndex and dcp to previous line
            Debug.Assert(lineIndex > 0);
            --lineIndex;
            dcp -= GetLine(lineIndex).Length;
            Debug.Assert(dcp >= 0);
        }

        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        CharacterHit textSourceCharacterIndex = new(characterIndex, 0);
        CharacterHit backspaceCharacterHit;
        var lineMetrics = GetLine(lineIndex);

        TextRunCache textRunCache = new();
        // Create and Format line
        using (var line = CreateLine(lineProperties))
        {
            // Format line. Set showParagraphEllipsis flag to false since we are not using information about
            // ellipsis to change line offsets in this case.
            Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(lineIndex == 0, lineProperties),
                lineMetrics.TextLineBreak, textRunCache, false);

            // Check consistency of line formatting
            Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");

            backspaceCharacterHit = line.GetBackspaceCaretCharacterHit(textSourceCharacterIndex);
        }
        // Get CharacterHit and call line API

        // Determine logical direction for next caret index and create TextPointer from it
        LogicalDirection logicalDirection;
        if (backspaceCharacterHit.FirstCharacterIndex + backspaceCharacterHit.TrailingLength == dcp)
        {
            // Going forward brought us to the start of a line, context must be backward for previous line
            if (dcp == 0)
                // First line, so we will stay forward
                logicalDirection = LogicalDirection.Forward;
            else
                logicalDirection = LogicalDirection.Backward;
        }
        else
        {
            logicalDirection = backspaceCharacterHit.TrailingLength > 0
                ? LogicalDirection.Backward
                : LogicalDirection.Forward;
        }

        var backspaceCaretPosition = _complexContent.TextContainer.Start.CreatePointer(
            backspaceCharacterHit.FirstCharacterIndex + backspaceCharacterHit.TrailingLength, logicalDirection);

        // Return backspaceCaretPosition
        return backspaceCaretPosition;
    }

    //  typography properties changed, no cache for this, just reset the flag
    private static void OnTypographyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TextBlock)d).SetFlags(true, Flags.IsTypographySet);
    }


    private object OnValidateTextView(object arg)
    {
        if (IsLayoutDataValid && _complexContent != null) _complexContent.TextView.OnUpdated();
        return null;
    }

    // Inserts text run into TextBlock in a form consistent with flow schema requirements.
    //
    // TextBlock has dual role as a text container -
    // plain text for TextBox and rich inline-collection content for everything else.
    // In case of plain text we insert only string into the text container,
    // in all other cases we must wrap eact rext run by Run inline element.
    private static void InsertTextRun(ITextPointer position, string text, bool whitespacesIgnorable)
    {
        // We distinguish these two cases by parent of TextContainer:
        // for plain text case it is TextBox.
        if (position is not TextPointer || ((TextPointer)position).Parent == null ||
            ((TextPointer)position).Parent is TextBox)
        {
            position.InsertTextInRun(text);
        }
        else
        {
            if (!whitespacesIgnorable || text.Trim().Length > 0)
            {
                var implicitRun = Inline.CreateImplicitRun(((TextPointer)position).Parent);

                ((TextPointer)position).InsertTextElement(implicitRun);
                implicitRun.Text = text;
            }
        }
    }

    private Line CreateLine(LineProperties lineProperties)
    {
        Line line;
        if (_complexContent == null)
            line = new SimpleLine(this, Text, lineProperties.DefaultTextRunProperties);
        else
            line = new ComplexLine(this);
        return line;
    }

    private void EnsureComplexContent()
    {
        EnsureComplexContent(null);
    }

    private void EnsureComplexContent(ITextContainer textContainer)
    {
        if (_complexContent == null)
        {
            textContainer ??= new TextContainer(IsContentPresenterContainer ? null : this, false /* plainTextOnly */);

            _complexContent = new ComplexContent(this, textContainer, false, Text);
            _contentCache = null;

            if (CheckFlags(Flags.FormattedOnce))
            {
                // If we've already measured at least once, hook up the TextContainer
                // listeners now.
                Invariant.Assert(!CheckFlags(Flags.PendingTextContainerEventInit));
                InitializeTextContainerListeners();

                // Line layout data cached up to this point will become invalid
                // becasue of content structure change (implicit Run added).
                // So we need to clear the cache - we call InvalidateMeasure for this
                // purpose. However, we do not want to produce a side effect
                // of making layout invalid as a result of touching ContentStart/ContentEnd
                // and other properties. For that we need to UpdateLayout when it was
                // dirtied by our switch.
                var wasLayoutValid = IsMeasureValid && IsArrangeValid;
                InvalidateMeasure();
                InvalidateVisual(); //ensure re-rendering too
                if (wasLayoutValid) UpdateLayout();
            }
            else
            {
                // Otherwise, wait until our first measure.
                // This lets us skip the work for all content invalidation
                // during load, before the first measure.
                SetFlags(true, Flags.PendingTextContainerEventInit);
            }
        }
    }

    private void ClearComplexContent()
    {
        if (_complexContent != null)
        {
            _complexContent.Detach(this);
            _complexContent = null;
            Invariant.Assert(_contentCache == null, "Content cache should be null when complex content exists.");
        }
    }

    private void OnHighlightChanged(object sender, HighlightChangedEventArgs args)
    {
        Invariant.Assert(args != null);
        Invariant.Assert(args.Ranges != null);
        Invariant.Assert(CheckFlags(Flags.FormattedOnce),
            "Unexpected Highlights.Changed callback before first format!");

        // The only supported highlight type for TextBlock is SpellerHightlight.
        // TextSelection and HighlightComponent are ignored, because they are handled by
        // separate layer.
        if (args.OwnerType != typeof(SpellerHighlightLayer)) return;

        // NOTE: Assuming that only rendering only properties are changeing
        //       through highlights.
        InvalidateVisual();
    }

    private void OnTextContainerChanging(object sender, EventArgs args)
    {
        Debug.Assert(sender == _complexContent.TextContainer, "Received text change for foreign TextContainer.");

        if (CheckFlags(Flags.FormattedOnce))
        {
            // Will throw an exception, if during measure/arrange/render process.
            VerifyTreeIsUnlocked();

            // Remember the fact that content is changing.
            // OnTextContainerEndChanging has to be received after this event.
            SetFlags(true, Flags.ContentChangeInProgress);
        }
    }

    private void OnTextContainerChange(object sender, TextContainerChangeEventArgs args)
    {
        Invariant.Assert(args != null);

        if (_complexContent == null)
            // This shouldn't ever happen (we only hook up this handler when we have complex
            // content)... except that it does happen, in cases where TextBlock is part of
            // a style that gets changed in response to TextContainer.Changed events.  In such a case,
            // we're an obsolete text control and we don't want to do anything, so just return.
            return;
        Invariant.Assert(sender == _complexContent.TextContainer, "Received text change for foreign TextContainer.");

        if (args.Count == 0)
            // A no-op for this control.  Happens when IMECharCount updates happen
            // without corresponding SymbolCount changes.
            return;

        if (CheckFlags(Flags.FormattedOnce))
        {
            // Will throw an exception, if during measure/arrange/render process.
            VerifyTreeIsUnlocked();
            // Content has been changed, so reset appropriate flag.
            SetFlags(false, Flags.ContentChangeInProgress);
            // Invalidate measure in responce to invalidated content.
            InvalidateMeasure();
        }

        if (!CheckFlags(Flags.TextContentChanging) && args.TextChange != TextChangeType.PropertyModified)
        {
            SetFlags(true, Flags.TextContentChanging);
            try
            {
                // Use a DeferredTextReference instead of calculating the new
                // value now for better performance.  Most of the time no
                // one cares what the new is, and loading our content into a
                // string can be expensive.
                SetDeferredValue(TextProperty, new DeferredTextReference(TextContainer));
            }
            finally
            {
                SetFlags(false, Flags.TextContentChanging);
            }
        }
    }

    private void EnsureTextBlockCache()
    {
        if (null == _textBlockCache)
            _textBlockCache = new TextBlockCache
            {
                _lineProperties = GetLineProperties(),
                _textRunCache = new TextRunCache()
            };
    }

    private LineProperties GetLineProperties()
    {
        // For default text properties always set background to null.
        // REASON: If element associated with the text run is TextBlock element, ignore background
        //         brush, because it is handled outside as FrameworkElement's background.

        TextProperties defaultTextProperties = new(this, IsTypographyDefaultValue);

        // Do not allow hyphenation for plain Text so always pass null for IHyphenate.
        // Pass page width and height as double.MaxValue when creating LineProperties, since TextBlock does not restrict
        // TextIndent or LineHeight
        LineProperties lineProperties = new(this, this, defaultTextProperties, null);

        var isHyphenationEnabled = (bool)GetValue(IsHyphenationEnabledProperty);
        if (isHyphenationEnabled) lineProperties.Hyphenator = EnsureHyphenator();


        return lineProperties;
    }

    private TextParagraphProperties GetLineProperties(bool firstLine, LineProperties lineProperties)
    {
        return GetLineProperties(firstLine, false, lineProperties);
    }

    private TextParagraphProperties GetLineProperties(bool firstLine, bool showParagraphEllipsis,
        LineProperties lineProperties)
    {
        GetLineProperties();
        firstLine = firstLine && lineProperties.HasFirstLineProperties;
        if (!showParagraphEllipsis) return firstLine ? lineProperties.FirstLineProps : lineProperties;

        return lineProperties.GetParaEllipsisLineProps(firstLine);
    }

    private double CalcLineAdvance(double lineHeight, LineProperties lineProperties)
    {
        return lineProperties.CalcLineAdvance(lineHeight);
    }

    private Vector CalcContentOffset(Size computedSize, double wrappingWidth)
    {
        Vector contentOffset = new();

        var padding = Padding;
        Size contentSize = new(Math.Max(0.0, computedSize.Width - (padding.Left + padding.Right)),
            Math.Max(0.0, computedSize.Height - (padding.Top + padding.Bottom)));

        switch (TextAlignment)
        {
            case TextAlignment.Right:
                contentOffset.X = contentSize.Width - wrappingWidth;
                break;

            case TextAlignment.Center:
                contentOffset.X = (contentSize.Width - wrappingWidth) / 2;
                break;

            // Default is Left alignment, in this case offset is 0.
        }

        contentOffset.X += padding.Left;
        contentOffset.Y += padding.Top;

        return contentOffset;
    }

    private bool ParagraphEllipsisShownOnLine(int lineIndex, double lineVOffset)
    {
        if (lineIndex >= LineCount - 1)
            // Last line. No paragraph ellipses
            return false;

        // Find out if this is the last rendered line
        if (!CheckFlags(Flags.HasParagraphEllipses)) return false;

        // Calculate bottom offset for next line
        var nextLineBottomOffset = GetLine(lineIndex + 1).Height + GetLine(lineIndex).Height + lineVOffset;
        // If the next line will exceed render height by a large margin, we cannot render
        // it at all and so we should show ellipsis on this one. However if the next line
        // almost fits, we will render it and so there should be no ellipsis
        var contentBottom = Math.Max(0.0, RenderSize.Height - Padding.Bottom);
        if (DoubleUtil.GreaterThan(nextLineBottomOffset, contentBottom) &&
            !DoubleUtil.AreClose(nextLineBottomOffset, contentBottom)) return true;

        return false;
    }

    private double CalcWrappingWidth(double width)
    {
        // Reflowing will not happen when Width is between _previousDesiredSize.Width and ReferenceWidth.
        // In some cases _previousDesiredSize.Width > ReferenceSize, use ReferenceSize in those scenarios.
        if (width < _previousDesiredSize.Width) width = _previousDesiredSize.Width;
        if (width > _referenceSize.Width) width = _referenceSize.Width;

        var usingReferenceWidth = DoubleUtil.AreClose(width, _referenceSize.Width);
        var paddingWidth = Padding.Left + Padding.Right;

        width = Math.Max(0.0, width - paddingWidth);

        // We want FormatLine to make the same decisions it made during Measure,
        // otherwise text can be truncated or trimmed when it shouldn't be.
        // The problem arises when the TextBox has no declared width, so its
        // render size is the same as its desired size.
        //
        // During Measure, LineServices computes the text width in "ideal"
        // coordinates (integer), TextLine converts this to "real" coordinates
        // (double-precision floating-point), and TextBlock then adds the
        // padding to yield the desired size.  At render time (or hit-test,
        // or others), this is reversed:  starting with the render size,
        // subtract the padding, then convert from "real" to "ideal".  We want
        // the result to be the same as the original text width, but there are
        // two ways this can fail:
        //   a) in display-mode, conversion from ideal to real involves rounding
        //      to a multiple of the pixel size.  This can cause the final
        //      width to fall short of the original by as much as half a pixel.
        //   b) (width - padding) + padding  might be different from width,
        //      due to floating-point arithmetic error.
        // In either case, if the final width is even slightly smaller than the
        // original text width, LineServices might think there is not enough
        // room to format the entire line.
        //
        // The following code protects against these errors by adjusting
        // the wrapping width upward by a slight amount.  But only if there
        // may have been some loss.

        // No adjustment is needed if we're starting with the same width
        // Measure was given, or if the width is zero
        if (!usingReferenceWidth && width != 0.0)
        {
            var textFormattingMode = TextOptions.GetTextFormattingMode(this);
            if (textFormattingMode == TextFormattingMode.Display)
                // case a: rounding to pixel boundaries can lose up to half a pixel,
                // as adjusted for the current DPI setting
                width += 0.5 / GetDpi().DpiScaleY;

            if (paddingWidth != 0.0)
                // case b: if padding is involved, add a tiny amount to
                // protect against roundoff error
                width += 0.00000000001;
        }

        // Make sure that TextFormatter limitations are not exceeded.
        TextDpi.EnsureValidLineWidth(ref width);

        return width;
    }

    private void Format(Line line, int length, int dcp, double wrappingWidth,
        TextParagraphProperties paragraphProperties, TextLineBreak textLineBreak, TextRunCache textRunCache,
        bool ellipsis)
    {
        line.Format(dcp, wrappingWidth, paragraphProperties, textLineBreak, textRunCache, ellipsis);

        // line.Format can reflow (make a different line-break
        // decision than it did during measure), contrary to the comment
        // in CalcWrappingWidth "Reflowing will not happen when Width is
        // between _previousDesiredSize.Width and ReferenceWidth", if the
        // line contains text that gets shaped in a way that reduces the
        // total width.  Here is an example.
        //  Text="ABCDE IAATA Corp."  TextWrapping=Wrap  ReferenceWidth=115
        //  1. Measure calls FormatLine(115), which determines that the full
        //      text is wider than 115 and breaks it after the second word.
        //      The resulting desired width is 83.3167 - the length of
        //      the first line "ABCDE IAATA"
        //  2. Render, HitTest, et al. call FormatLine(83.3167), which determines
        //      that the first two words are already wider than 83.3167 and
        //      breaks after the first word.
        //  3. FormatLine uses unshaped glyph widths to determine how much text
        //      to consider in line-breaking decisions.  But it reports the
        //      width of the lines it produces using shaped glyph widths.
        //      In the example, the sequence "ATA" gets kerned closer together,
        //      making the shaped width of the first two words (83.3167)
        //      about 2.6 pixels less than the unshaped width (85.96).
        //      This is enough to produce the "reflowing".
        // The consequences of reflowing are bad.  In the example, the second
        // word is not rendered, and programmatic editing crashes with FailFast.
        //
        // In light of this, we need to work harder to ensure that reflowing
        // doesn't happen.  The obvious idea to accomplish this is to change
        // FormatLine to use shaped widths throughout, but that would mean
        // changing the callbacks from LineServices and DWrite, and asserting
        // that the changes have no unforseen consequences - out of scope.
        // Instead, we'll call FormatLine with a target width large enough
        // to produce the right line-break.
        //
        // This has consequences, especially when TextAlignment=Justify -
        // the line is justified to the larger width rather than to wrappingWidth,
        // which makes the text extend past the arrange-rect.  To mitigate this,
        // use the smallest width between wrappingWidth and ReferenceWidth that produces the
        // right line-break.
        //
        // This fixes the cases of missing text and FailFast, at the cost of
        //      1. more calls to FormatLine (perf hit)
        //      2. justified text sticks out of the arrange-rect
        // It's pay-for-play - we only do it on lines that reflow.

        if (line.Length < length) // reflow happened
        {
            var goodWidth = _referenceSize.Width; // no reflow at this width
            var badWidth = wrappingWidth; // reflow at this width
            // Make sure that TextFormatter limitations are not exceeded.
            TextDpi.EnsureValidLineWidth(ref goodWidth); // wrappingWidth is already valid, per CalcWrappingWidth

            // The smallest good width can't be calcluated in advance, as it's
            // dependent on the shaped and unshaped glyph-widths and the available
            // width in a complicated way.  Instead, binary search.
            const double tolerance = 0.01; // allow a small overshoot, to limit the number of iterations

            // In practice, the smallest good width is quite close to wrappingWidth,
            // so start with "bottom-up binary search".
            for (var delta = tolerance; /* goodWidth not found */; delta *= 2.0)
            {
                var width = badWidth + delta;
                if (width > goodWidth)
                    break; // don't increase goodWidth

                line.Format(dcp, width, paragraphProperties, textLineBreak, textRunCache, ellipsis);
                if (line.Length < length)
                {
                    badWidth = width;
                }
                else
                {
                    goodWidth = width;
                    break;
                }
            }

            // now do a regular binary search on the remaining interval
            for (var delta = (goodWidth - badWidth) / 2.0; delta > tolerance; delta /= 2.0)
            {
                var width = badWidth + delta;
                line.Format(dcp, width, paragraphProperties, textLineBreak, textRunCache, ellipsis);
                if (line.Length < length)
                    badWidth = width;
                else
                    goodWidth = width;
            }

            // now format at goodwidth, with no reflow
            line.Format(dcp, goodWidth, paragraphProperties, textLineBreak, textRunCache, ellipsis);
        }
    }

    private void VerifyTreeIsUnlocked()
    {
        if (CheckFlags(Flags.TreeInReadOnlyMode)) throw new InvalidOperationException(SR.IllegalTreeChangeDetected);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeText()
    {
        // We have to allow Text property serialization (at least for simple content)
        // to preserve data-binding expressions. If we totally disable serialization
        // data binding expression will be lost.
        var shouldSerialize = false;

        if (_complexContent == null)
        {
            var localValue = ReadLocalValue(TextProperty);

            if (localValue != null &&
                localValue != DependencyProperty.UnsetValue &&
                localValue as string != string.Empty)
                // if the value is not null AND is not an unset value AND is EITHER an
                // Expression OR a non-empty string (the last condition covers both of these
                // possibilities) then we should serialize the text.
                shouldSerialize = true;
        }

        return shouldSerialize;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInlines(XamlDesignerSerializationManager manager)
    {
        return _complexContent != null && manager != null && manager.XmlWriter == null;
    }

    private void AlignContent()
    {
        Debug.Assert(IsLayoutDataValid);
        Debug.Assert(CheckFlags(Flags.RequiresAlignment));

        // Line props may be invalid, even if Measure/Arrange is valid - rendering only props are changing.
        var lineProperties = GetLineProperties();

        var wrappingWidth = CalcWrappingWidth(RenderSize.Width);
        var contentOffset = CalcContentOffset(RenderSize, wrappingWidth);

        // Create / format all lines.
        // Since we are disposing line object, it can be reused to format following lines.
        var line = CreateLine(lineProperties);
        TextRunCache textRunCache = new();

        var dcp = 0;
        double lineOffset = 0;
        var lineCount = LineCount;
        for (var i = 0; i < lineCount; i++)
        {
            Debug.Assert(lineCount == LineCount);
            var lineMetrics = GetLine(i);

            using (line)
            {
                var ellipsis = ParagraphEllipsisShownOnLine(i, lineOffset);
                Format(line, lineMetrics.Length, dcp, wrappingWidth, GetLineProperties(dcp == 0, lineProperties),
                    lineMetrics.TextLineBreak, textRunCache, ellipsis);
                var lineHeight = CalcLineAdvance(line.Height, lineProperties);

                // Check consistency of line formatting
                Invariant.Assert(lineMetrics.Length == line.Length, "Line length is out of sync");
                Debug.Assert(DoubleUtil.AreClose(lineHeight, lineMetrics.Height), "Line height is out of sync.");

                // Calculated line width might be different from measure width in following cases:
                // a) dynamically sized children, when FinalSize != AvailableSize
                // b) non-default horizontal alignment, when FinalSize != AvailableSize
                // Hence do not assert about matching line width with cached line metrics.

                lineMetrics = UpdateLine(i, lineMetrics, line.Start, line.Width);
                dcp += lineMetrics.Length;
                lineOffset += lineHeight;
            }
        }

        SetFlags(false, Flags.RequiresAlignment);
    }

    private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs args)
    {
        if (sender is TextBlock textBlock && args.TargetObject is ContentElement child)
            if (ContainsContentElement(textBlock, child))
            {
                // Handle original event.
                args.Handled = true;

                // Retrieve the first rectangle representing the child and
                // raise a new BrightIntoView event with such rectangle.
                var rects = textBlock.GetRectanglesCore(child);
                Invariant.Assert(rects != null, "Rect collection cannot be null.");
                if (rects.Count > 0)
                    textBlock.BringIntoView(rects[0]);
                else
                    textBlock.BringIntoView();
            }
    }

    private static bool ContainsContentElement(TextBlock textBlock, ContentElement element)
    {
        if (textBlock._complexContent == null ||
            textBlock._complexContent.TextContainer is not Documents.TextContainer) return false;

        if (element is TextElement)
        {
            if (textBlock._complexContent.TextContainer != ((TextElement)element).TextContainer) return false;

            return true;
        }

        return false;
    }

    private LineMetrics GetLine(int index)
    {
        return index == 0 ? _firstLine : _subsequentLines[index - 1];
    }

    private LineMetrics UpdateLine(int index, LineMetrics metrics, double start, double width)
    {
        metrics = new LineMetrics(metrics, start, width);

        if (index == 0)
            _firstLine = metrics;
        else
            _subsequentLines[index - 1] = metrics;

        return metrics;
    }

    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    private bool CheckFlags(Flags flags)
    {
        return (_flags & flags) == flags;
    }

    private void VerifyReentrancy()
    {
        if (CheckFlags(Flags.MeasureInProgress)) throw new InvalidOperationException(SR.MeasureReentrancyInvalid);

        if (CheckFlags(Flags.ArrangeInProgress)) throw new InvalidOperationException(SR.ArrangeReentrancyInvalid);

        if (CheckFlags(Flags.ContentChangeInProgress))
            throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);
    }

    private int GetLineIndexFromDcp(int dcpLine)
    {
        Invariant.Assert(dcpLine >= 0);
        var lineIndex = 0;
        var lineStartOffset = 0;

        var lineCount = LineCount;
        while (lineIndex < lineCount)
        {
            Debug.Assert(lineCount == LineCount);
            if (lineStartOffset == dcpLine)
                // Found line that starts at given dcp
                return lineIndex;

            lineStartOffset += GetLine(lineIndex).Length;
            ++lineIndex;
        }

        // No line found starting at this position. Return -1.
        // We should never hit this code
        Invariant.Assert(false, "Dcp passed is not at start of any line in TextBlock");
        return -1;
    }


    private TextPointer FindElementPosition(IInputElement e)
    {
        // Parameter validation
        Debug.Assert(e != null);

        // Validate that this function is only called when a TextContainer exists as complex content
        Debug.Assert(_complexContent.TextContainer is TextContainer);

        TextPointer position;

        // If e is a TextElement we can optimize by checking its TextContainer
        if (e is TextElement)
            if ((e as TextElement).TextContainer == _complexContent.TextContainer)
            {
                // Element found
                position = new TextPointer((e as TextElement).ElementStart);
                return position;
            }

        // Else: search for e in the complex content
        position = new TextPointer((TextPointer)_complexContent.TextContainer.Start);
        while (position.CompareTo((TextPointer)_complexContent.TextContainer.End) < 0)
        {
            // Search each position in _complexContent.TextContainer for the element
            switch (position.GetPointerContext(LogicalDirection.Forward))
            {
                case TextPointerContext.EmbeddedElement:
                    var embeddedObject = position.GetAdjacentElement(LogicalDirection.Forward);
                    if (embeddedObject is ContentElement or UIElement)
                        if (embeddedObject == e as ContentElement || embeddedObject == e as UIElement)
                            return position;

                    break;
            }

            position.MoveByOffset(+1);
        }

        // Reached end of complex content without finding the element
        return null;
    }

    internal void OnChildBaselineOffsetChanged(DependencyObject source)
    {
        // Ignore this notification, if currently in the measure process.
        if (!CheckFlags(Flags.MeasureInProgress))
        {
            // BaselineOffset,  may affect the
            // size. Hence invalidate measure.
            // There is no need to invalidate TextRunCache, since TextFormatter
            // regets inline object information even if TextRunCache is clean.
            InvalidateMeasure();
            InvalidateVisual(); //ensure re-rendering
        }
    }


    private static void OnBaselineOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        //Set up our baseline changed event

        //fire event!
        var te = TextElement.ContainerTextElementField.GetValue(d);

        if (te != null)
        {
            var parent = te.TextContainer.Parent;
            if (parent is TextBlock tb)
            {
                tb.OnChildBaselineOffsetChanged(d);
            }
            else
            {
                if (parent is FlowDocument fd && d is UIElement) fd.OnChildDesiredSizeChanged((UIElement)d);
            }
        }
    }

    private void InitializeTextContainerListeners()
    {
        _complexContent.TextContainer.Changing += OnTextContainerChanging;
        _complexContent.TextContainer.Change += OnTextContainerChange;
        _complexContent.Highlights.Changed += OnHighlightChanged;
    }

    private void ClearLineMetrics()
    {
        if (CheckFlags(Flags.HasFirstLine))
        {
            if (_subsequentLines != null)
            {
                var subsequentLineCount = _subsequentLines.Count;
                for (var i = 0; i < subsequentLineCount; i++) _subsequentLines[i].Dispose(false);

                _subsequentLines = null;
            }

            _firstLine = _firstLine.Dispose(true);
            SetFlags(false, Flags.HasFirstLine);
        }
    }

    private NaturalLanguageHyphenator EnsureHyphenator()
    {
        if (CheckFlags(Flags.IsHyphenatorSet)) return HyphenatorField.GetValue(this);

        // initialize hyphenator
        NaturalLanguageHyphenator hyphenator = new();

        HyphenatorField.SetValue(this, hyphenator);
        SetFlags(true, Flags.IsHyphenatorSet);
        return hyphenator;
    }

    private static bool IsValidTextTrimming(object o)
    {
        var value = (TextTrimming)o;
        return value is TextTrimming.CharacterEllipsis
            or TextTrimming.None
            or TextTrimming.WordEllipsis;
    }

    private static bool IsValidTextWrap(object o)
    {
        var value = (TextWrapping)o;
        return value is TextWrapping.Wrap
            or TextWrapping.NoWrap
            or TextWrapping.WrapWithOverflow;
    }


    private static object CoerceBaselineOffset(DependencyObject d, object value)
    {
        var tb = (TextBlock)d;

        if (double.IsNaN((double)value)) return tb._baselineOffset;

        return value;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBaselineOffset()
    {
        var localBaseline = ReadLocalValue(BaselineOffsetProperty);
        return localBaseline != DependencyProperty.UnsetValue && !double.IsNaN((double)localBaseline);
    }


    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        OnTextChanged(d, (string)e.NewValue);
    }

    private static void OnTextChanged(DependencyObject d, string newText)
    {
        var text = (TextBlock)d;

        if (text.CheckFlags(Flags.TextContentChanging))
            // The update originated in a TextContainer change -- don't update
            // the TextContainer a second time.
            return;

        if (text._complexContent == null)
        {
            text._contentCache = newText ?? string.Empty;
        }
        else
        {
            text.SetFlags(true, Flags.TextContentChanging);
            try
            {
                var exceptionThrown = true;

                Invariant.Assert(text._contentCache == null,
                    "Content cache should be null when complex content exists.");

                text._complexContent.TextContainer.BeginChange();
                try
                {
                    ((TextContainer)text._complexContent.TextContainer).DeleteContentInternal(
                        (TextPointer)text._complexContent.TextContainer.Start,
                        (TextPointer)text._complexContent.TextContainer.End);
                    InsertTextRun(text._complexContent.TextContainer.End, newText, /*whitespacesIgnorable:*/true);
                    exceptionThrown = false;
                }
                finally
                {
                    text._complexContent.TextContainer.EndChange();

                    if (exceptionThrown) text.ClearLineMetrics();
                }
            }
            finally
            {
                text.SetFlags(false, Flags.TextContentChanging);
            }
        }
    }

    [Flags]
    private enum Flags
    {
        FormattedOnce = 0x1, // Element has been formatted at least once.
        MeasureInProgress = 0x2, // Measure is in progress.
        TreeInReadOnlyMode = 0x4, // Tree (content) is in read only mode.
        RequiresAlignment = 0x8, // Content requires alignment process.
        ContentChangeInProgress = 0x10, // Content change is in progress

        //(it has been started, but is is not completed yet).
        IsContentPresenterContainer = 0x20, // Is this Text control being used by a ContentPresenter to host its content
        HasParagraphEllipses = 0x40, // Has paragraph ellipses
        PendingTextContainerEventInit = 0x80, // Needs TextContainer event hookup on next Measure call.
        ArrangeInProgress = 0x100, // Arrange is in progress.
        IsTypographySet = 0x200, // Typography properties are not at default values
        TextContentChanging = 0x400, // TextProperty update in progress.
        IsHyphenatorSet = 0x800, // used to indicate when HyphenatorField has been set
        HasFirstLine = 0x1000
    }


    private class ComplexContent
    {
        internal readonly bool ForeignTextContainer;

        internal readonly ITextContainer TextContainer;

        internal readonly TextParagraphView TextView;

        internal readonly VisualCollection VisualChildren;

        internal ArrayList InlineObjects;

        internal ComplexContent(TextBlock owner, ITextContainer textContainer, bool foreignTextContianer,
            string content)
        {
            // Paramaters validation
            Debug.Assert(owner != null);
            Debug.Assert(textContainer != null);

            VisualChildren = new VisualCollection(owner);

            // Store TextContainer that contains content of the element.
            TextContainer = textContainer;
            ForeignTextContainer = foreignTextContianer;

            // Add content
            if (content != null && content.Length > 0)
                InsertTextRun(TextContainer.End, content, /*whitespacesIgnorable:*/ false);

            // Create TextView associated with TextContainer.
            TextView = new TextParagraphView(owner, TextContainer);

            // Hookup TextContainer to TextView.
            TextContainer.TextView = TextView;
        }

        internal Highlights Highlights => TextContainer.Highlights;

        internal void Detach(TextBlock owner)
        {
            Highlights.Changed -= owner.OnHighlightChanged;
            TextContainer.Changing -= owner.OnTextContainerChanging;
            TextContainer.Change -= owner.OnTextContainerChange;
        }
    }

    private class SimpleContentEnumerator : IEnumerator
    {
        private readonly string _content;
        private bool _initialized;
        private bool _invalidPosition;

        internal SimpleContentEnumerator(string content)
        {
            _content = content;
            _initialized = false;
            _invalidPosition = false;
        }

        void IEnumerator.Reset()
        {
            _initialized = false;
            _invalidPosition = false;
        }

        bool IEnumerator.MoveNext()
        {
            if (!_initialized)
            {
                _initialized = true;
                return true;
            }

            _invalidPosition = true;
            return false;
        }

        object IEnumerator.Current
        {
            get
            {
                if (!_initialized || _invalidPosition) throw new InvalidOperationException();
                return _content;
            }
        }
    }
}