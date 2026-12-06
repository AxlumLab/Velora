// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Hosts and formats text with advanced document features.
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Documents;
using MS.Internal.FontCache;
using MS.Internal.PtsHost;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.Text;
// AutomationPeer
// DoubleUtil
// PTS restrictions

namespace System.Windows.Documents;

[Localizability(LocalizationCategory.Inherit, Readability = Readability.Unreadable)]
[ContentProperty("Blocks")]
public class FlowDocument : FrameworkContentElement, IDocumentPaginatorSource, IServiceProvider, IAddChild
{
    private static readonly Type _typeofThis = typeof(FlowDocument);


    public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty FontStyleProperty =
        TextElement.FontStyleProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty FontStretchProperty =
        TextElement.FontStretchProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(
            _typeofThis);

    public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(
            _typeofThis);

    public static readonly DependencyProperty BackgroundProperty =
        TextElement.BackgroundProperty.AddOwner(
            _typeofThis,
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextEffectsProperty =
        TextElement.TextEffectsProperty.AddOwner(
            _typeofThis,
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextEffectCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty FlowDirectionProperty =
        Block.FlowDirectionProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty LineHeightProperty =
        Block.LineHeightProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty LineStackingStrategyProperty =
        Block.LineStackingStrategyProperty.AddOwner(_typeofThis);

    public static readonly DependencyProperty ColumnWidthProperty =
        DependencyProperty.Register(
            "ColumnWidth",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ColumnGapProperty =
        DependencyProperty.Register(
            "ColumnGap",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidColumnGap);

    public static readonly DependencyProperty IsColumnWidthFlexibleProperty =
        DependencyProperty.Register(
            "IsColumnWidthFlexible",
            typeof(bool),
            _typeofThis,
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ColumnRuleWidthProperty =
        DependencyProperty.Register(
            "ColumnRuleWidth",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidColumnRuleWidth);

    public static readonly DependencyProperty ColumnRuleBrushProperty =
        DependencyProperty.Register(
            "ColumnRuleBrush",
            typeof(Brush),
            _typeofThis,
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsOptimalParagraphEnabledProperty =
        DependencyProperty.Register(
            "IsOptimalParagraphEnabled",
            typeof(bool),
            _typeofThis,
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty PageWidthProperty =
        DependencyProperty.Register(
            "PageWidth",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnPageMetricsChanged,
                CoercePageWidth),
            IsValidPageSize);

    public static readonly DependencyProperty MinPageWidthProperty =
        DependencyProperty.Register(
            "MinPageWidth",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnMinPageWidthChanged),
            IsValidMinPageSize);

    public static readonly DependencyProperty MaxPageWidthProperty =
        DependencyProperty.Register(
            "MaxPageWidth",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                double.PositiveInfinity,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnMaxPageWidthChanged,
                CoerceMaxPageWidth),
            IsValidMaxPageSize);

    public static readonly DependencyProperty PageHeightProperty =
        DependencyProperty.Register(
            "PageHeight",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnPageMetricsChanged,
                CoercePageHeight),
            IsValidPageSize);

    public static readonly DependencyProperty MinPageHeightProperty =
        DependencyProperty.Register(
            "MinPageHeight",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnMinPageHeightChanged),
            IsValidMinPageSize);

    public static readonly DependencyProperty MaxPageHeightProperty =
        DependencyProperty.Register(
            "MaxPageHeight",
            typeof(double),
            _typeofThis,
            new FrameworkPropertyMetadata(
                double.PositiveInfinity,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnMaxPageHeightChanged,
                CoerceMaxPageHeight),
            IsValidMaxPageSize);

    public static readonly DependencyProperty PagePaddingProperty =
        DependencyProperty.Register(
            "PagePadding",
            typeof(Thickness),
            _typeofThis,
            new FrameworkPropertyMetadata(
                new Thickness(double.NaN),
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnPageMetricsChanged),
            IsValidPagePadding);

    public static readonly DependencyProperty IsHyphenationEnabledProperty =
        Block.IsHyphenationEnabledProperty.AddOwner(_typeofThis);


    private TypographyProperties _typographyPropertiesGroup; // Cache for typography properties.


    static FlowDocument()
    {
        PropertyChangedCallback typographyChanged = OnTypographyChanged;

        // Registering typography properties metadata
        var typographyProperties = Typography.TypographyPropertiesList;
        for (var i = 0; i < typographyProperties.Length; i++)
            typographyProperties[i].OverrideMetadata(_typeofThis, new FrameworkPropertyMetadata(typographyChanged));

        DefaultStyleKeyProperty.OverrideMetadata(_typeofThis, new FrameworkPropertyMetadata(_typeofThis));
        FocusableProperty.OverrideMetadata(_typeofThis, new FrameworkPropertyMetadata(true));

        ControlsTraceLogger.AddControl(TelemetryControls.FlowDocument);
    }

    public FlowDocument()
    {
        Initialize(null); // null means to create its own TextContainer
    }

    public FlowDocument(Block block)
    {
        Initialize(null); // null means to create its own TextContainer

        ArgumentNullException.ThrowIfNull(block);

        Blocks.Add(block);
    }

    internal FlowDocument(TextContainer textContainer)
    {
        Initialize(textContainer);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => new(this, /*isOwnerParent*/true);

    internal TextRange TextRange => new(ContentStart, ContentEnd);

    public TextPointer ContentStart => StructuralCache.TextContainer.Start;

    public TextPointer ContentEnd => StructuralCache.TextContainer.End;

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

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public FlowDirection FlowDirection
    {
        get => (FlowDirection)GetValue(FlowDirectionProperty);
        set => SetValue(FlowDirectionProperty, value);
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

    [TypeConverter(typeof(LengthConverter))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public double ColumnWidth
    {
        get => (double)GetValue(ColumnWidthProperty);
        set => SetValue(ColumnWidthProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public double ColumnGap
    {
        get => (double)GetValue(ColumnGapProperty);
        set => SetValue(ColumnGapProperty, value);
    }

    public bool IsColumnWidthFlexible
    {
        get => (bool)GetValue(IsColumnWidthFlexibleProperty);
        set => SetValue(IsColumnWidthFlexibleProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public double ColumnRuleWidth
    {
        get => (double)GetValue(ColumnRuleWidthProperty);
        set => SetValue(ColumnRuleWidthProperty, value);
    }

    public Brush ColumnRuleBrush
    {
        get => (Brush)GetValue(ColumnRuleBrushProperty);
        set => SetValue(ColumnRuleBrushProperty, value);
    }

    public bool IsOptimalParagraphEnabled
    {
        get => (bool)GetValue(IsOptimalParagraphEnabledProperty);
        set => SetValue(IsOptimalParagraphEnabledProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double PageWidth
    {
        get => (double)GetValue(PageWidthProperty);
        set => SetValue(PageWidthProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MinPageWidth
    {
        get => (double)GetValue(MinPageWidthProperty);
        set => SetValue(MinPageWidthProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MaxPageWidth
    {
        get => (double)GetValue(MaxPageWidthProperty);
        set => SetValue(MaxPageWidthProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double PageHeight
    {
        get => (double)GetValue(PageHeightProperty);
        set => SetValue(PageHeightProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MinPageHeight
    {
        get => (double)GetValue(MinPageHeightProperty);
        set => SetValue(MinPageHeightProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double MaxPageHeight
    {
        get => (double)GetValue(MaxPageHeightProperty);
        set => SetValue(MaxPageHeightProperty, value);
    }

    public Thickness PagePadding
    {
        get => (Thickness)GetValue(PagePaddingProperty);
        set => SetValue(PagePaddingProperty, value);
    }

    public Typography Typography => new(this);

    public bool IsHyphenationEnabled
    {
        get => (bool)GetValue(IsHyphenationEnabledProperty);
        set => SetValue(IsHyphenationEnabledProperty, value);
    }


    protected internal override IEnumerator LogicalChildren =>
        new RangeContentEnumerator(StructuralCache.TextContainer.Start, StructuralCache.TextContainer.End);

    protected override bool IsEnabledCore
    {
        get
        {
            if (!base.IsEnabledCore) return false;


            return Parent is not RichTextBox parentRichTextBox ? true : parentRichTextBox.IsDocumentEnabled;
        }
    }


    internal FlowDocumentFormatter BottomlessFormatter
    {
        get
        {
            if (Formatter is not null and not FlowDocumentFormatter)
            {
                Formatter.Suspend();
                Formatter = null;
            }

            Formatter ??= new FlowDocumentFormatter(this);
            return (FlowDocumentFormatter)Formatter;
        }
    }

    internal StructuralCache StructuralCache { get; private set; }

    internal TypographyProperties TypographyPropertiesGroup
    {
        get
        {
            if (_typographyPropertiesGroup == null)
                _typographyPropertiesGroup = TextElement.GetTypographyProperties(this);
            return _typographyPropertiesGroup;
        }
    }

    internal TextWrapping TextWrapping { get; set; } = TextWrapping.Wrap;

    internal IFlowDocumentFormatter Formatter { get; private set; }

    internal bool IsLayoutDataValid
    {
        get
        {
            if (Formatter != null) return Formatter.IsLayoutDataValid;

            return false;
        }
    }

    internal TextContainer TextContainer => StructuralCache.TextContainer;

    internal double PixelsPerDip { get; set; } = Util.PixelsPerDip;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!TextSchema.IsValidChildOfContainer( /*parentType:*/_typeofThis, /*childType:*/value.GetType()))
            throw new ArgumentException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, _typeofThis.Name,
                value.GetType().Name));

        // Checking that the element inserted does not have a parent
        if (value is TextElement && ((TextElement)value).Parent != null)
            throw new ArgumentException(SR.Format(SR.TextSchema_TheChildElementBelongsToAnotherTreeAlready,
                value.GetType().Name));

        if (value is Block)
        {
            var textContainer = StructuralCache.TextContainer;
            ((Block)value).RepositionWithContent(textContainer.End);
        }
        else
        {
            Invariant.Assert(false); // We do not expect anything except Blocks on top level of a FlowDocument
        }
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    DocumentPaginator IDocumentPaginatorSource.DocumentPaginator
    {
        get
        {
            if (Formatter is not null and not FlowDocumentPaginator)
            {
                Formatter.Suspend();
                Formatter = null;
            }

            Formatter ??= new FlowDocumentPaginator(this);
            return (FlowDocumentPaginator)Formatter;
        }
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        if (serviceType == typeof(ITextContainer)) return StructuralCache.TextContainer;

        if (serviceType == typeof(TextContainer)) return StructuralCache.TextContainer;
        return null;
    }


    public void SetDpi(DpiScale dpiInfo)
    {
        if (dpiInfo.PixelsPerDip != PixelsPerDip)
        {
            PixelsPerDip = dpiInfo.PixelsPerDip;
            if (StructuralCache.HasPtsContext()) StructuralCache.TextFormatterHost.PixelsPerDip = PixelsPerDip;
            // Notify formatter about content invalidation.
            Formatter?.OnContentInvalidated(true);
        }
    }


    protected sealed override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        // Always call base.OnPropertyChanged, otherwise Property Engine will not work.
        base.OnPropertyChanged(e);

        if (e.IsAValueChange || e.IsASubPropertyChange)
            // Skip caches invalidation if content has not been formatted yet - non of caches are valid,
            // so they will be aquired during first formatting (full format).
            if (StructuralCache != null && StructuralCache.IsFormattedOnce)
                if (e.Metadata is FrameworkPropertyMetadata fmetadata)
                {
                    var affectsRender = fmetadata.AffectsRender &&
                                        (e.IsAValueChange || !fmetadata.SubPropertiesDoNotAffectRender);
                    if (fmetadata.AffectsMeasure || fmetadata.AffectsArrange || affectsRender ||
                        fmetadata.AffectsParentMeasure || fmetadata.AffectsParentArrange)
                    {
                        // Detect invalid content change operations.
                        if (StructuralCache.IsFormattingInProgress)
                        {
                            StructuralCache.OnInvalidOperationDetected();
                            throw new InvalidOperationException(SR.FlowDocumentInvalidContnetChange);
                        }

                        // None of FlowDocument properties can invalidate structural caches (the NameTable),
                        // but most likely it invalidates format caches. Invalidate all format caches
                        // accumulated in the NameTable.
                        StructuralCache.InvalidateFormatCache(!affectsRender);

                        // Notify formatter about content invalidation.
                        Formatter?.OnContentInvalidated(!affectsRender);
                    }
                }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DocumentAutomationPeer(this);
    }


    internal ContentPosition GetObjectPosition(object element)
    {
        TextPointer flowContentPosition;
        ITextPointer textPointer = null;
        DependencyObject parentOfEmbeddedElement;

        // If element is 'this', return ContentPosition representing ContentStart.
        if (element == this)
        {
            textPointer = ContentStart;
        }
        // If element is a TextElement, return its ContentStart.
        else if (element is TextElement)
        {
            textPointer = ((TextElement)element).ContentStart;
        }
        // Otherwise we are dealing with embedded element. Find its position in the
        // TextContainer and return it.
        // It is possible that somebody asks for FrameworkElement that is not an immediate
        // child of FlowDocument's content. In such case walk up the parent chain and
        // get FrameworkElement that is directly embedded within FlowDocument's content.
        else if (element is FrameworkElement)
        {
            parentOfEmbeddedElement = null;
            while (element is FrameworkElement)
            {
                parentOfEmbeddedElement = LogicalTreeHelper.GetParent((DependencyObject)element);
                parentOfEmbeddedElement ??= VisualTreeHelper.GetParent((Visual)element);
                if (parentOfEmbeddedElement is not FrameworkElement) break;
                element = parentOfEmbeddedElement;
            }

            if (parentOfEmbeddedElement is BlockUIContainer or InlineUIContainer)
                textPointer = TextContainerHelper.GetTextPointerForEmbeddedObject((FrameworkElement)element);
        }

        // Check if the TextPointer belongs to our tree.
        if (textPointer != null && textPointer.TextContainer != StructuralCache.TextContainer) textPointer = null;
        flowContentPosition = textPointer as TextPointer;
        return flowContentPosition ?? ContentPosition.Missing;
    }

    internal void OnChildDesiredSizeChanged(UIElement child)
    {
        if (StructuralCache != null && StructuralCache.IsFormattedOnce && !StructuralCache.ForceReformat)
        {
            // If executed during formatting process, delay invalidation.
            // This may happen during formatting when text host notifies its about
            // baseline changes.
            if (StructuralCache.IsFormattingInProgress)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Normal,
                    new DispatcherOperationCallback(OnChildDesiredSizeChangedAsync), child);
                return;
            }

            // Get start and end positions
            var childStartIndex = TextContainerHelper.GetCPFromEmbeddedObject(child, ElementEdge.BeforeStart);
            if (childStartIndex < 0) return;

            TextPointer childStart = new(StructuralCache.TextContainer.Start);
            childStart.MoveByOffset(childStartIndex);
            TextPointer childEnd = new(childStart);
            childEnd.MoveByOffset(TextContainerHelper.EmbeddedObjectLength);

            // Create new DTR for changing UIElement and add it to DRTList.
            DirtyTextRange dtr = new(childStartIndex, TextContainerHelper.EmbeddedObjectLength,
                TextContainerHelper.EmbeddedObjectLength);
            StructuralCache.AddDirtyTextRange(dtr);

            // Notify formatter about content invalidation.
            Formatter?.OnContentInvalidated(true, childStart, childEnd);
        }
    }

    internal void InitializeForFirstFormatting()
    {
        StructuralCache.TextContainer.Changing += OnTextContainerChanging;
        StructuralCache.TextContainer.Change += OnTextContainerChange;
        StructuralCache.TextContainer.Highlights.Changed += OnHighlightChanged;
    }

    internal void Uninitialize()
    {
        StructuralCache.TextContainer.Changing -= OnTextContainerChanging;
        StructuralCache.TextContainer.Change -= OnTextContainerChange;
        StructuralCache.TextContainer.Highlights.Changed -= OnHighlightChanged;
        StructuralCache.IsFormattedOnce = false;
    }

    internal Thickness ComputePageMargin()
    {
        var lineHeight = DynamicPropertyReader.GetLineHeightValue(this);
        var pageMargin = PagePadding;

        // If Padding value is 'Auto', treat it as 1*LineHeight.
        if (double.IsNaN(pageMargin.Left)) pageMargin.Left = lineHeight;
        if (double.IsNaN(pageMargin.Top)) pageMargin.Top = lineHeight;
        if (double.IsNaN(pageMargin.Right)) pageMargin.Right = lineHeight;
        if (double.IsNaN(pageMargin.Bottom)) pageMargin.Bottom = lineHeight;
        return pageMargin;
    }

    internal override void OnNewParent(DependencyObject newParent)
    {
        var oldParent = Parent;
        base.OnNewParent(newParent);

        if (newParent is RichTextBox || oldParent is RichTextBox) CoerceValue(IsEnabledProperty);
    }


    internal event EventHandler PageSizeChanged;


    private static void OnTypographyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((FlowDocument)d)._typographyPropertiesGroup = null;
    }

    private object OnChildDesiredSizeChangedAsync(object arg)
    {
        OnChildDesiredSizeChanged(arg as UIElement);
        return null;
    }

    private void Initialize(TextContainer textContainer)
    {
        // Create text tree that contains content of the element.
        textContainer ??= new TextContainer(this, false /* plainTextOnly */);

        // Create structural cache object
        StructuralCache = new StructuralCache(this, textContainer);

        // Get rid of the current formatter.
        Formatter?.Suspend();
        Formatter = null;
    }

    private static void OnPageMetricsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var fd = (FlowDocument)d;
        if (fd.StructuralCache != null && fd.StructuralCache.IsFormattedOnce)
        {
            // Notify formatter about content invalidation.
            // Any change of page metrics invalidates the layout.
            // Hence page metrics change is treated in the same way as ContentChanged
            // spanning entire content.
            fd.Formatter?.OnContentInvalidated(true);

            // Fire notification about the PageSize change - needed in RichTextBox
            if (fd.PageSizeChanged != null)
                // NOTE: May execute external code, so it is possible to get
                //       an exception here.
                fd.PageSizeChanged(fd, EventArgs.Empty);
        }
    }

    private static void OnMinPageWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(MaxPageWidthProperty);
        d.CoerceValue(PageWidthProperty);
    }

    private static void OnMinPageHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(MaxPageHeightProperty);
        d.CoerceValue(PageHeightProperty);
    }

    private static void OnMaxPageWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(PageWidthProperty);
    }

    private static void OnMaxPageHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(PageHeightProperty);
    }

    private static object CoerceMaxPageWidth(DependencyObject d, object value)
    {
        var fd = (FlowDocument)d;
        var max = (double)value;
        var min = fd.MinPageWidth;
        if (max < min) return min;
        return value;
    }

    private static object CoerceMaxPageHeight(DependencyObject d, object value)
    {
        var fd = (FlowDocument)d;
        var max = (double)value;
        var min = fd.MinPageHeight;
        if (max < min) return min;
        return value;
    }

    private static object CoercePageWidth(DependencyObject d, object value)
    {
        var fd = (FlowDocument)d;
        var width = (double)value;

        if (!double.IsNaN(width))
        {
            var max = fd.MaxPageWidth;
            if (width > max) width = max;

            var min = fd.MinPageWidth;
            if (width < min) width = min;
        }

        return value;
    }

    private static object CoercePageHeight(DependencyObject d, object value)
    {
        var fd = (FlowDocument)d;
        var height = (double)value;

        if (!double.IsNaN(height))
        {
            var max = fd.MaxPageHeight;
            if (height > max) height = max;

            var min = fd.MinPageHeight;
            if (height < min) height = min;
        }

        return value;
    }

    private void OnHighlightChanged(object sender, HighlightChangedEventArgs args)
    {
        TextSegment textSegment;
        int i;

        Invariant.Assert(args != null);
        Invariant.Assert(args.Ranges != null);
        Invariant.Assert(StructuralCache != null && StructuralCache.IsFormattedOnce,
            "Unexpected Highlights.Changed callback before first format!");

        // Detect invalid content change operations.
        if (StructuralCache.IsFormattingInProgress)
        {
            StructuralCache.OnInvalidOperationDetected();
            throw new InvalidOperationException(SR.FlowDocumentInvalidContnetChange);
        }

        // The only supported highlight type for FlowDocument is SpellerHightlight.
        // TextSelection and HighlightComponent are ignored, because they are handled by
        // separate layer.
        if (args.OwnerType != typeof(SpellerHighlightLayer)) return;

        if (args.Ranges.Count > 0)
        {
            // Invalidate affected pages and break records.
            // We DTR invalidate if we're using a formatter as well for incremental update.
            if (Formatter is null or not FlowDocumentFormatter)
                StructuralCache.InvalidateFormatCache( /*Clear structure*/false);

            // Notify formatter about content invalidation.
            if (Formatter != null)
                for (i = 0; i < args.Ranges.Count; i++)
                {
                    textSegment = args.Ranges[i];
                    Formatter.OnContentInvalidated(false, textSegment.Start, textSegment.End);

                    if (Formatter is FlowDocumentFormatter)
                    {
                        DirtyTextRange dtr = new(textSegment.Start.Offset,
                            textSegment.Start.GetOffsetToPosition(textSegment.End),
                            textSegment.Start.GetOffsetToPosition(textSegment.End)
                        );
                        StructuralCache.AddDirtyTextRange(dtr);
                    }
                }
        }
    }

    private void OnTextContainerChanging(object sender, EventArgs args)
    {
        Invariant.Assert(sender == StructuralCache.TextContainer, "Received text change for foreign TextContainer.");
        Invariant.Assert(StructuralCache != null && StructuralCache.IsFormattedOnce,
            "Unexpected TextContainer.Changing callback before first format!");

        // Detect invalid content change operations.
        if (StructuralCache.IsFormattingInProgress)
        {
            StructuralCache.OnInvalidOperationDetected();
            throw new InvalidOperationException(SR.FlowDocumentInvalidContnetChange);
        }

        // Remember the fact that content is changing.
        // OnTextContainerChange has to be received after this event.
        StructuralCache.IsContentChangeInProgress = true;
    }

    private void OnTextContainerChange(object sender, TextContainerChangeEventArgs args)
    {
        DirtyTextRange dtr;
        ITextPointer segmentEnd;

        Invariant.Assert(args != null);
        Invariant.Assert(sender == StructuralCache.TextContainer);
        Invariant.Assert(StructuralCache != null && StructuralCache.IsFormattedOnce,
            "Unexpected TextContainer.Change callback before first format!");

        if (args.Count == 0)
            // A no-op for this control.  Happens when IMECharCount updates happen
            // without corresponding SymbolCount changes.
            return;

        try
        {
            // Detect invalid content change operations.
            if (StructuralCache.IsFormattingInProgress)
            {
                StructuralCache.OnInvalidOperationDetected();
                throw new InvalidOperationException(SR.FlowDocumentInvalidContnetChange);
            }

            // Since content is changeing, do partial invalidation of BreakRecordTable.
            if (args.TextChange != TextChangeType.ContentRemoved)
                segmentEnd = args.ITextPosition.CreatePointer(args.Count, LogicalDirection.Forward);
            else
                segmentEnd = args.ITextPosition;

            // Invalidate affected pages and break records.
            // We DTR invalidate if we're using a formatter as well for incremental update.
            if (!args.AffectsRenderOnly || (Formatter != null && Formatter is FlowDocumentFormatter))
            {
                // Create new DTR for changing range and add it to DRTList.
                dtr = new DirtyTextRange(args);
                StructuralCache.AddDirtyTextRange(dtr);
            }
            else
            {
                // Clear format caches.
                StructuralCache.InvalidateFormatCache( /*Clear structure*/ false);
            }

            // Notify formatter about content invalidation.
            Formatter?.OnContentInvalidated(!args.AffectsRenderOnly, args.ITextPosition, segmentEnd);
        }
        finally
        {
            // Content has been changed, so reset appropriate flag.
            StructuralCache.IsContentChangeInProgress = false;
        }
    }


    private static bool IsValidPageSize(object o)
    {
        var value = (double)o;
        double maxSize = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(value)) return true;
        if (value < 0 || value > maxSize) return false;
        return true;
    }

    private static bool IsValidMinPageSize(object o)
    {
        var value = (double)o;
        double maxSize = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(value)) return false;
        if (!double.IsNegativeInfinity(value) && (value < 0 || value > maxSize)) return false;
        return true;
    }

    private static bool IsValidMaxPageSize(object o)
    {
        var value = (double)o;
        double maxSize = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(value)) return false;
        if (!double.IsPositiveInfinity(value) && (value < 0 || value > maxSize)) return false;
        return true;
    }

    private static bool IsValidPagePadding(object o)
    {
        var value = (Thickness)o;
        return Block.IsValidThickness(value, /*allow NaN*/true);
    }

    private static bool IsValidColumnRuleWidth(object o)
    {
        var ruleWidth = (double)o;
        double maxRuleWidth = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(ruleWidth) || ruleWidth < 0 || ruleWidth > maxRuleWidth) return false;
        return true;
    }

    private static bool IsValidColumnGap(object o)
    {
        var gap = (double)o;
        double maxGap = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(gap))
            // Default value.
            return true;
        if (gap < 0 || gap > maxGap) return false;
        return true;
    }
}