// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.


using System.Threading;

using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives; // TextBoxBase
using MS.Utility;
using MS.Internal;                  // Invariant.Assert
using MS.Internal.PtsHost;
using MS.Internal.Text;
using MS.Internal.Automation;       // TextAdaptor
using MS.Internal.Documents;
using System.ComponentModel;

using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Automation;
using System.Windows.Markup;
using System;
using System.Diagnostics;

using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace System.Windows.Documents
{
    [Localizability(LocalizationCategory.TextFlow)]
    [ContentProperty("Blocks")]
    internal class TextFlow : FrameworkElement, IContentHost, IAddChild, IServiceProvider
    {

        
        IInputElement IContentHost.InputHitTest(Point point)
        {
            return this.InputHitTestCore(point);
        }
        
        ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child)
        {
            return this.GetRectanglesCore(child);
        }

        IEnumerator<IInputElement> IContentHost.HostedElements
        {
            get
            {
                return this.HostedElementsCore;
            }
        }

        void IContentHost.OnChildDesiredSizeChanged(UIElement child)
        {
            this.OnChildDesiredSizeChangedCore(child);
        }




        void IAddChild.AddChild(Object value)
        {
            ValidationHelper.ValidateChild(this, value);

            // We do not expect anything except Blocks on top level of a TextFlow. ValidationHelper is supposed to guarantee that.
            Invariant.Assert(value is Block);

            TextContainer textContainer = _structuralCache.TextContainer;
            ((Block)value).RepositionWithContent(textContainer.End);
        }

        void IAddChild.AddText(string text)
        {
            XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
        }




        protected internal override IEnumerator LogicalChildren
        {
            get
            {
                return _foreignTextContainer ? null : new RangeContentEnumerator(_structuralCache.TextContainer.Start, _structuralCache.TextContainer.End);
            }
        }





        object IServiceProvider.GetService(Type serviceType)
        {
            if (serviceType == null)
            {
                throw new ArgumentNullException("serviceType");
            }
            if (serviceType == typeof(ITextContainer))
            {
                return _structuralCache.TextContainer;
            }
            else if (serviceType == typeof(TextContainer))
            {
                return _structuralCache.TextContainer as TextContainer;
            }
            else if (serviceType == typeof(ITextView))
            {
                return this.TextView;
            }
            return null;
        }




        static TextFlow()
        {
            Style ds = new Style(typeof(TextFlow));
            ds.Setters.Add(new Setter(TextAlignmentProperty, TextAlignment.Left));
            ds.Setters.Add(new Setter(FontFamilyProperty, new FontFamily("Georgia")));
            ds.Setters.Add(new Setter(FontSizeProperty, 16.0));
            ds.Setters.Add(new Setter(TextWrappingProperty, TextWrapping.Wrap));
            ds.Setters.Add(new Setter(TextTrimmingProperty, TextTrimming.None));
            ds.Seal();
            StyleProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(ds));

            // Registering typography properties metadata
            PropertyChangedCallback typographyChanged = new PropertyChangedCallback(OnTypographyChanged);

            Typography.StandardLigaturesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.ContextualLigaturesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.DiscretionaryLigaturesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.HistoricalLigaturesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.AnnotationAlternatesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.ContextualAlternatesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.HistoricalFormsProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.KerningProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.CapitalSpacingProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.CaseSensitiveFormsProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet1Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet2Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet3Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet4Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet5Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet6Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet7Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet8Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet9Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet10Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet11Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet12Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet13Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet14Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet15Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet16Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet17Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet18Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet19Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticSet20Property.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.FractionProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.SlashedZeroProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.MathematicalGreekProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.EastAsianExpertFormsProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.VariantsProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.CapitalsProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.NumeralStyleProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.NumeralAlignmentProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.EastAsianWidthsProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.EastAsianLanguageProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StandardSwashesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.ContextualSwashesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));
            Typography.StylisticAlternatesProperty.OverrideMetadata(typeof(TextFlow), new FrameworkPropertyMetadata(typographyChanged));

            EventManager.RegisterClassHandler(typeof(TextFlow), RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
        }

        public TextFlow() 
            : base()
        {
            Initialize();
        }

        public TextFlow(Block block)
            : base()
        {
            if (block == null)
            {
                throw new ArgumentNullException("block");
            }

            Initialize();

            this.Blocks.Add(block);
        }




        public TextPointer GetPositionFromPoint(Point point, bool snapToText)
        {
            TextPointer position;

            // Change in progress is handled by TextDocumentView

            // Validate layout information on TextView.
            if (this.TextView.Validate(point))
            {
                position = (TextPointer)this.TextView.GetTextPositionFromPoint(point, snapToText);
            }
            else
            {
                position = snapToText ? new TextPointer(this.ContentStart) : null;
            }

            return position;
        }




        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public BlockCollection Blocks
        {
            get
            {
                return new BlockCollection(this);
            }
        }

        public TextPointer ContentStart
        {
            get
            {
                return _structuralCache.TextContainer.Start;
            }
        }

        public TextPointer ContentEnd
        {
            get
            {
                return _structuralCache.TextContainer.End;
            }
        }

        internal TextRange TextRange
        {
            get
            {
                return new TextRange(this.ContentStart, this.ContentEnd);
            }
        }


        public static readonly DependencyProperty FontFamilyProperty = 
                TextElement.FontFamilyProperty.AddOwner(typeof(TextFlow));

        [Localizability(
            LocalizationCategory.Font, 
            Modifiability = Modifiability.Unmodifiable
        )]
        public FontFamily FontFamily
        {
            get { return (FontFamily) GetValue(FontFamilyProperty); }
            set { SetValue(FontFamilyProperty, value); }
        }

        public static readonly DependencyProperty FontSizeProperty = 
                TextElement.FontSizeProperty.AddOwner(
                        typeof(TextFlow));

        [TypeConverter(typeof(FontSizeConverter))]
        [Localizability(LocalizationCategory.None)]        
        public double FontSize
        {
            get { return (double) GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        public static readonly DependencyProperty FontStyleProperty = 
                TextElement.FontStyleProperty.AddOwner(typeof(TextFlow));

        public FontStyle FontStyle
        {
            get { return (FontStyle) GetValue(FontStyleProperty); }
            set { SetValue(FontStyleProperty, value); }
        }

        public static readonly DependencyProperty FontWeightProperty = 
                TextElement.FontWeightProperty.AddOwner(typeof(TextFlow));

        public FontWeight FontWeight
        {
            get { return (FontWeight) GetValue(FontWeightProperty); }
            set { SetValue(FontWeightProperty, value); }
        }

        public static readonly DependencyProperty FontStretchProperty = 
                TextElement.FontStretchProperty.AddOwner(typeof(TextFlow));

        public FontStretch FontStretch
        {
            get { return (FontStretch) GetValue(FontStretchProperty); }
            set { SetValue(FontStretchProperty, value); }
        }

        public static readonly DependencyProperty ForegroundProperty = 
                TextElement.ForegroundProperty.AddOwner(
                        typeof(TextFlow));

        public Brush Foreground
        {
            get { return (Brush) GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        public static readonly DependencyProperty BackgroundProperty = 
                TextElement.BackgroundProperty.AddOwner(
                        typeof(TextFlow),
                        new FrameworkPropertyMetadata(
                                null,
                                FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush Background
        {
            get { return (Brush) GetValue(BackgroundProperty); }
            set { SetValue(BackgroundProperty, value); }
        }

        public static readonly DependencyProperty LineHeightProperty = 
                Block.LineHeightProperty.AddOwner(typeof(TextFlow));

        public double LineHeight
        {
            get { return (double) GetValue(LineHeightProperty); }
            set { SetValue(LineHeightProperty, value); }
        }

        public static readonly DependencyProperty PaddingProperty =
                Block.PaddingProperty.AddOwner(
                        typeof(TextFlow),
                        new FrameworkPropertyMetadata(
                                new Thickness(),
                                FrameworkPropertyMetadataOptions.AffectsMeasure));

        public Thickness Padding
        {
            get { return (Thickness)GetValue(PaddingProperty); }
            set { SetValue(PaddingProperty, value); }
        }

        public static readonly DependencyProperty TextAlignmentProperty = 
                Block.TextAlignmentProperty.AddOwner(typeof(TextFlow));

        public TextAlignment TextAlignment
        {
            get { return (TextAlignment) GetValue(TextAlignmentProperty); }
            set { SetValue(TextAlignmentProperty, value); }
        }

        public static readonly DependencyProperty TextTrimmingProperty =
                TextBlock.TextTrimmingProperty.AddOwner(
                        typeof(TextFlow),
                        new FrameworkPropertyMetadata(
                                TextTrimming.None,
                                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public TextTrimming TextTrimming
        {
            get { return (TextTrimming) GetValue(TextTrimmingProperty); }
            set { SetValue(TextTrimmingProperty, value); }
        }

        public static readonly DependencyProperty TextWrappingProperty =
                TextBlock.TextWrappingProperty.AddOwner(
                        typeof(TextFlow),
                        new FrameworkPropertyMetadata(
                                TextWrapping.Wrap,
                                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public TextWrapping TextWrapping
        {
            get { return (TextWrapping) GetValue(TextWrappingProperty); }
            set { SetValue(TextWrappingProperty, value); }
        }

        public static readonly DependencyProperty TextEffectsProperty = 
                TextElement.TextEffectsProperty.AddOwner(
                        typeof(TextFlow),
                        new FrameworkPropertyMetadata(
                                new FreezableDefaultValueFactory(TextEffectCollection.Empty), 
                                FrameworkPropertyMetadataOptions.AffectsRender));

        public TextEffectCollection TextEffects
        {
            get { return (TextEffectCollection) GetValue(TextEffectsProperty); }
            set { SetValue(TextEffectsProperty, value); }
        }

        public Typography Typography
        {
            get
            {
                return new Typography(this);
            }
        }

        public static readonly DependencyProperty IsHyphenationEnabledProperty = 
                Block.IsHyphenationEnabledProperty.AddOwner(typeof(TextFlow));

        public bool IsHyphenationEnabled
        {
            get { return (bool)GetValue(IsHyphenationEnabledProperty); }
            set { SetValue(IsHyphenationEnabledProperty, value); }
        }






        protected sealed override Size MeasureOverride(Size constraint)
        {

#if TEXTPANELLAYOUTDEBUG
            MS.Internal.PtsHost.TextPanelDebug.BeginScope("TextFlow.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
            MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextFlow.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif

            VerifyReentrancy();

            // Do first measure initialization
            if (!CheckFlags(Flags.FormattedOnce))
            {
                InitializeForFirstMeasure();
            }
            else
            {
                if(!CheckFlags(Flags.LastMeasureSuccessful))
                {
                    // We cannot resolve update info if last measure was unsuccessful.
                    _structuralCache.InvalidateFormatCache(true);
                }
            }

            AdjustForInfinity(ref constraint);

            if (CheckFlags(Flags.FormattedOnce) && !CheckFlags(Flags.ArrangedAfterMeasure) && 
                (!_structuralCache.ForceReformat || !_structuralCache.DestroyStructure))
            {
                // Need to clear update info by running arrange process.
                // This is necessary, because Measure may be called more than once
                // before Arrange is called. But PTS is not able to merge update info.
                // To protect against loosing incremental changes delta, need
                // to arrange the page and create all necessary visuals.
                ArrangeOverride(_documentPage.ContentSize);
            }

            SetFlags(true, Flags.FormattedOnce);
            SetFlags(false, Flags.ArrangedAfterMeasure);
            SetFlags(false, Flags.LastMeasureSuccessful);

            try
            {
                SetFlags(true, Flags.MeasureInProgress);
                _documentPage.FormatBottomless(constraint, Padding);
            }
            finally
            {
                SetFlags(false, Flags.MeasureInProgress);
            }

            SetFlags(true, Flags.LastMeasureSuccessful);

#if TEXTPANELLAYOUTDEBUG
            MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextFlow.MeasureOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
            MS.Internal.PtsHost.TextPanelDebug.EndScope(MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif
            // Add padding to content size
            return new Size(_documentPage.ContentSize.Width + Padding.Left + Padding.Right, 
                            _documentPage.ContentSize.Height + Padding.Top + Padding.Bottom);
        }

        protected sealed override Size ArrangeOverride(Size arrangeSize)
        {
            Invariant.Assert(_structuralCache.DtrList == null || _structuralCache.DtrList.Length == 0 ||
                             (_structuralCache.DtrList.Length == 1 && _structuralCache.BackgroundFormatInfo.DoesFinalDTRCoverRestOfText == true));

            VerifyReentrancy();

#if TEXTPANELLAYOUTDEBUG
            MS.Internal.PtsHost.TextPanelDebug.BeginScope("TextFlow.ArrangeOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
            MS.Internal.PtsHost.TextPanelDebug.StartTimer("TextFlow.ArrangeOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif

            AdjustForInfinity(ref arrangeSize);


            try
            {
                SetFlags(true, Flags.ArrangeInProgress);
                _documentPage.Arrange(arrangeSize);
            }
            finally
            {
                SetFlags(false, Flags.ArrangeInProgress);
            }

            SetFlags(true, Flags.ArrangedAfterMeasure);

            // TextFlow has only one child visual. If the child visual is not
            // changing, do not re-add it.
            if(_child !=  _documentPage.Visual)
            {
                this.RemoveVisualChild(_child);
                _child =  _documentPage.Visual;
                this.AddVisualChild(_child);
            }           

            // Ensure we're syncced with viewport after arrange.
            _documentPage.UpdateViewport(ref _viewport, false);

#if TEXTPANELLAYOUTDEBUG
            MS.Internal.PtsHost.TextPanelDebug.StopTimer("TextFlow.ArrangeOverride", MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
            MS.Internal.PtsHost.TextPanelDebug.EndScope(MS.Internal.PtsHost.TextPanelDebug.Category.MeasureArrange);
#endif
            return arrangeSize;
        }

        protected override Visual GetVisualChild(int index)
        {                    
            if(index != 0)
            {
                throw new ArgumentOutOfRangeException("index", index, SR.Visual_ArgumentOutOfRange);
            }

            return _child;
        }
        
        protected override int VisualChildrenCount
        {           
            get 
            {         
                return _child == null ? 0 : 1; 
            }
        }



        protected sealed override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            // Always call base.OnPropertyChanged, otherwise Property Engine will not work.
            // NOTE: base.OnPropertyChanged will invalidata Measure/Arrange if 
            //       property is affecting it. But in DPS scenarios this is unnecessary, because
            //       it will trigger CPS calls.
            //       For now there is no solution for this problem.
            base.OnPropertyChanged(e);

            if (e.IsAValueChange || e.IsASubPropertyChange)
            {
                // Skip caches invalidation if content has not been formatted yet - non of caches are valid, 
                // so they will be aquired during first formatting (full format).
                if (CheckFlags(Flags.FormattedOnce))
                {
                    FrameworkPropertyMetadata fmetadata = e.Metadata as FrameworkPropertyMetadata;
                    if (fmetadata != null)
                    {
                        bool affectsRender = (fmetadata.AffectsRender &&
                            (e.IsAValueChange || !fmetadata.SubPropertiesDoNotAffectRender));
                        if (fmetadata.AffectsMeasure || fmetadata.AffectsArrange || affectsRender)
                        {
                            // Will throw an exception, if during measure/arrange process.
                            _structuralCache.VerifyTreeIsUnlocked();

#if TEXTPANELLAYOUTDEBUG
                            TextPanelDebug.Log("TextFlow.OnPropertyInvalidated, Name = " + dp.Name, TextPanelDebug.Category.ContentChange);
#endif
                            _structuralCache.InvalidateFormatCache(/*destroy structure*/ true);
                            // None of TextFlow properties can invalidate structural caches (the NameTable),
                            // but most likely it invalidates format caches. Invalidate all
                            // format caches accumulated in the NameTable.

                            // Due to incremental update issues (update info provided by PTS),
                            // arrange is done during measure. Hence there is a need to invalidate
                            // measure, if arrange is affected.
                            // All rendering is done in arrange code, so if rendering only
                            // property is changing there is a need to invalidate arrange.
                            if (fmetadata.AffectsArrange || affectsRender)
                            {
                                InvalidateMeasure();
                                InvalidateVisual(); //ensure re-rendering
                            }
                        }
                    }
                }
            }
        }

        protected sealed override void OnChildDesiredSizeChanged(UIElement child)
        {
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            OnChildUIElementChanged(child);
        }

        protected internal sealed override void ParentLayoutInvalidated(UIElement child)
        {
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            OnChildUIElementChanged(child);
        }

        protected sealed override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            if (hitTestParameters == null)
            {
                throw new ArgumentNullException("hitTestParameters");
            }

            Rect r = new Rect(new Point(), RenderSize);

            if (r.Contains(hitTestParameters.HitPoint))
            {
                return new PointHitTestResult(this, hitTestParameters.HitPoint);
            }

            return null;
        }

        protected virtual IInputElement InputHitTestCore(Point point)
        {
            // If measure / arrange data is not valid return 'this'.
            IInputElement ie = null;
            if (IsLayoutDataValid)
            {
                ie = _documentPage.InputHitTestCore(point);
            }
            return (ie != null) ? ie : this;
        }

        protected virtual ReadOnlyCollection<Rect> GetRectanglesCore(ContentElement child)
        {
            // Access and parameter validation
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            ReadOnlyCollection<Rect> rectangles = ReadOnlyCollection<Rect>.Empty;
            if (IsLayoutDataValid)
            {
                // Here we must call the internal function on document page that tells it whether or not
                // to restrict search to only the text segments in the page. 
                rectangles = _documentPage.GetRectanglesCore(child, false);
            }

            Invariant.Assert(rectangles != null);
            return new ReadOnlyCollection<Rect>(rectangles);
        }

        protected virtual IEnumerator<IInputElement> HostedElementsCore
        {
            get
            {
                // Access and parameter validation               
                IEnumerator<IInputElement> hostedElements;
                if (IsLayoutDataValid)
                {
                    // Return data from document page
                    hostedElements = _documentPage.HostedElementsCore as IEnumerator<IInputElement>;
                    Debug.Assert(hostedElements != null);
                }
                else
                {
                    // Return empty collection
                    hostedElements = new HostedElements(ReadOnlyCollection<TextSegment>.Empty);
                }
                return hostedElements;
            }
        }

        protected virtual void OnChildDesiredSizeChangedCore(UIElement child)
        {
            this.OnChildDesiredSizeChanged(child);
        }

#if OLD_AUTOMATION
        protected virtual object GetPatternProviderCore(UIElement target, AutomationPattern pattern)
        {
            if (target == this)
            {
                if (pattern == TextPatternIdentifiers.Pattern)
                {
                    return new TextAdaptor(this);
                }
            }

            return null;
        }
#endif




        internal override string GetPlainText()
        {
            return TextRangeBase.GetTextInternal(this.ContentStart, this.ContentEnd);
        }

        internal void SetTextContainer(TextContainer textContainer)
        {
            if (_structuralCache != null && textContainer == _structuralCache.TextContainer)
            {
                return;
            }

            if (textContainer == null)
            {
                // Create text tree that contains content of the element.
                textContainer = new TextContainer(this);
            }
            else
            {
                _foreignTextContainer = true;
            }

            if (_structuralCache == null)
            {
                // Create structural cache object
                _structuralCache = new StructuralCache(this, textContainer, false);
                _structuralCache.Section = new MS.Internal.PtsHost.Section(_structuralCache);

            }
            else
            {
                _structuralCache.TextContainer.Changing -= new EventHandler(OnTextContainerChanging);
                _structuralCache.TextContainer.Change -= new TextContainerChangeEventHandler(OnTextContainerChange);
                _structuralCache.TextContainer.Highlights.Changed -= new HighlightChangedEventHandler(OnHighlightChanged);
                _structuralCache.TextContainer = textContainer;
            }

            // Initialize default page. This page is used to answer UIElement type requests.
            _documentPage = new FlowDocumentPage(_structuralCache);
            _documentPage.UseSizingWorkaroundForTextBox = UseSizingWorkaroundForTextBox;

            SetFlags(false, Flags.FormattedOnce);

            // Hookup the TextContainer with the TextView, which depends on _documentPage.
            _structuralCache.TextContainer.TextView = this.TextView;

            InvalidateMeasure();
            InvalidateVisual(); //ensure re-rendering
        }


        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool ShouldSerializeBlocks(XamlDesignerSerializationManager manager) 
        {
            return manager != null && manager.XmlWriter == null;
        }





        internal bool UseSizingWorkaroundForTextBox
        {
            get
            {
                return _useSizingWorkaroundForTextBox;
            }
            set
            {
                Invariant.Assert(!CheckFlags(Flags.FormattedOnce), "Cannot set UseSizingWorkaroundForTextBox after formatting has already happened.");
                _useSizingWorkaroundForTextBox = value;
                _documentPage.UseSizingWorkaroundForTextBox = value;
            }
        }

        internal StructuralCache StructuralCache { get { return _structuralCache; } }

        internal bool IsLayoutDataValid
        { 
            get 
            {
                // Layout is clean only when the page is calculated and it
                // is in the clean state - there are no pending changes that affect layout.
                //
                // Hittest can be called with invalid arrange. This happens in
                // following situation:
                //   Something is causing to call InvalidateTree and eventually 
                //   InvalidateAllProperties will be called in such case. In responce
                //   to that following properties are invalidated:
                //   * ClipToBounds - invalidates arrange
                //   * IsEnabled - calls MouseDevice.Synchronize and it will eventually
                //     do hittesting.
                //
                // OR
                //   TextContainer sends Changing event, which invalidates measure,
                //   but we have not yet received a matching Changed event.
                //
                // So, it is possible to receive hittesting request on dirty layout.
                bool layoutValid = _documentPage != null &&  
                    CheckFlags(Flags.FormattedOnce) &&
                    !_structuralCache.ForceReformat &&
                    (_structuralCache.DtrList == null || _structuralCache.BackgroundFormatInfo.DoesFinalDTRCoverRestOfText) &&
                    IsMeasureValid && IsArrangeValid &&
                    !CheckFlags(Flags.ContentChangeInProgress) &&
                    !CheckFlags(Flags.MeasureInProgress) &&
                    !CheckFlags(Flags.ArrangeInProgress);
                return layoutValid;
            }
        }

        internal int FormattedLinesCount { get { return (_documentPage != null) ? _documentPage.FormattedLinesCount : 0; } }

        internal TypographyProperties TypographyPropertiesGroup
        {
            get
            {
                if (_typographyPropertiesGroup == null)
                {
                    _typographyPropertiesGroup = TextElement.GetTypographyProperties(this);
                }
                return _typographyPropertiesGroup;
            }
        }

        internal Rect Viewport
        {
            get
            {
                return _viewport.FromTextDpi();
            }
        }



        private static void OnTypographyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((TextFlow) d)._typographyPropertiesGroup = null;
        }        

        private void Initialize()
        { 
            SetTextContainer(null);
            SetFlags(true, Flags.ArrangedAfterMeasure); // Initially set it to true.
        }

        private void InitializeForFirstMeasure()
        {
            _structuralCache.TextContainer.Changing += new EventHandler(OnTextContainerChanging);
            _structuralCache.TextContainer.Change += new TextContainerChangeEventHandler(OnTextContainerChange);
            _structuralCache.TextContainer.Highlights.Changed += new HighlightChangedEventHandler(OnHighlightChanged);

            LayoutUpdated += new System.EventHandler(OnLayoutUpdated);
        }

        private void OnHighlightChanged(object sender, HighlightChangedEventArgs args)
        {
            Invariant.Assert(args != null);
            Invariant.Assert(args.Ranges != null);
            Invariant.Assert(CheckFlags(Flags.FormattedOnce), "Unexpected Highlights.Changed callback before first format!");

            // The only supported highlight type for TextFlow is SpellerHightlight.
            // TextSelection and HighlightComponent are ignored, because they are handled by 
            // separate layer.
            if (args.OwnerType != typeof(SpellerHighlightLayer))
            {
                return;
            }

            // Skip caches/DTRs invalidation if one of following conditions is true:
            // a) has not been formatted yet - non of caches are valid, so they will be
            //    aquired during first formatting (full format).
            // b) there were some events forcing full reformat - all caches have been destroyed already,
            //    and they will be re-aquired during the next formatting request (full format).
            if (!_structuralCache.ForceReformat)
            {
                // Will throw an exception, if during measure/arrange process.
                _structuralCache.VerifyTreeIsUnlocked();

                IList ranges;
                TextSegment textSegment;
                int dtrStart;
                int dtrDelta;
                ITextPointer startPosition;
                int i;

                ranges = args.Ranges;
                startPosition = _structuralCache.TextContainer.Start;

                // Calculate DTRs for the change
                for (i = 0; i < ranges.Count; i++)
                {
                    textSegment = (TextSegment)ranges[i];

                    Debug.Assert(textSegment.Start.CompareTo(textSegment.End) < 0, "Unexpected empty or negative range!");

                    dtrStart = startPosition.GetOffsetToPosition(textSegment.Start);
                    dtrDelta = startPosition.GetOffsetToPosition(textSegment.End) - dtrStart;

                    _structuralCache.AddDirtyTextRange(new DirtyTextRange(dtrStart, dtrDelta, dtrDelta));
                }

                Debug.Assert(_structuralCache.DtrList != null, "Unexpected empty delta!");

                // Force remeasure process, because most likely desired size is going to change.
                InvalidateMeasure();
                InvalidateVisual(); //ensure re-rendering
            }
        }

        private void OnTextContainerChanging(object sender, EventArgs args)
        {
            Debug.Assert(sender == _structuralCache.TextContainer, "Received text change for foreign TextContainer.");
            Invariant.Assert(CheckFlags(Flags.FormattedOnce), "Unexpected TextContainer.Changing callback before first format!");

            if (!_structuralCache.ForceReformat)
            {
                // Will throw an exception, if during measure/arrange process.
                _structuralCache.VerifyTreeIsUnlocked();

                // Remember the fact that content is changing.
                // OnTextContainerChange has to be received after this event.
                SetFlags(true, Flags.ContentChangeInProgress);
            }
        }

        private void OnTextContainerChange(object sender, TextContainerChangeEventArgs args)
        {
            Invariant.Assert(args != null);
            Invariant.Assert(sender == _structuralCache.TextContainer);

            // Skip caches/DTRs invalidation if one of following conditions is true:
            // a) has not been formatted yet - non of caches are valid, so they will be
            //    aquired during first formatting (full format).
            // b) there were some events forcing full reformat - all caches have been destroed already,
            //    and they will be re-aquired during the next formatting request (full format).
            Invariant.Assert(CheckFlags(Flags.FormattedOnce), "Unexpected TextContainer.Changed callback before first format!");
            if (!_structuralCache.ForceReformat)
            {
                // Will throw an exception, if during measure/arrange process.
                _structuralCache.VerifyTreeIsUnlocked();

                // If change happens before we've been arranged, we need to do a full reformat
                if(!CheckFlags(Flags.ArrangedAfterMeasure))
                {
                    _structuralCache.InvalidateFormatCache(true);
                }
                else
                {
                    // Create new DTR for changing range and add it to DRTList.
                    DirtyTextRange dtr = new DirtyTextRange(args);
                    _structuralCache.AddDirtyTextRange(dtr);
                }
                // Invalidate measure in responce to invalidated content.
                InvalidateMeasure();
                InvalidateVisual(); //ensure re-rendering
            }
            // Content has been changed, so reset appropriate flag.
            SetFlags(false, Flags.ContentChangeInProgress);
        }

        internal void OnChildUIElementChanged(UIElement child)
        {
            // During measure/arrange process child may be recalculated and TextFlow
            // can get notified about child DesiredSize change. In such case
            // Structural cache should not be updated, because we are recalculating
            // the child anyway.
            if (CheckFlags(Flags.MeasureInProgress) || CheckFlags(Flags.ArrangeInProgress))
            {
                return;
            }

            // Skip caches/DTRs invalidation if one of following conditions is true:
            // a) has not been formatted yet - non of caches are valid, so they will be
            //    aquired during first formatting (full format).
            // b) there were some events forcing full reformat - all caches have been destroyed already,
            //    and they will be re-aquired during the next formatting request (full format).
            if (CheckFlags(Flags.FormattedOnce) && !_structuralCache.ForceReformat)
            {
                // Will throw an exception, if during measure/arrange process.
                // Disable this check, because it fails when ITextEmbeddable notifies its host about
                // baseline changes.
                //_structuralCache.VerifyTreeIsUnlocked();

#if TEXTPANELLAYOUTDEBUG
                TextPanelDebug.Log("TextFlow.OnChildUIElementChanged, Child=" + child.GetType().Name, TextPanelDebug.Category.ContentChange);
#endif

                // There might be a case when 'child' is not actually a child of TextFlow. In such case
                // ignore this notification.
                int startIndex = TextContainerHelper.GetCPFromEmbeddedObject(child, ElementEdge.BeforeStart);
                if (startIndex < 0) { return; }

                if(!CheckFlags(Flags.ArrangedAfterMeasure))
                {
                    _structuralCache.InvalidateFormatCache(true);
                }
                else
                {
                    // Create new DTR for changing UIElement and add it to DRTList.
                    DirtyTextRange dtr = new DirtyTextRange(startIndex, TextContainerHelper.EmbeddedObjectLength, TextContainerHelper.EmbeddedObjectLength);
                    _structuralCache.AddDirtyTextRange(dtr);
                }

                // Invalidate measure.
                InvalidateMeasure();
                InvalidateVisual();
            }
        }

        private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs args)
        {
            TextFlow textFlow = sender as TextFlow;
            ContentElement child = args.TargetObject as ContentElement;

            if (textFlow != null && child != null)
            {
                // Handle original event.
                args.Handled = true;
                
                // Retrieve the first rectangle representing the child and 
                // raise a new BrightIntoView event with such rectangle.
                ReadOnlyCollection<Rect> rects = textFlow.GetRectanglesCore(child);
                Invariant.Assert(rects != null, "Rect collection cannot be null.");
                if (rects.Count > 0)
                {
                    textFlow.BringIntoView(rects[0]);
                }
                else
                {
                    textFlow.BringIntoView();
                }
            }
        }

        private void SetFlags(bool value, Flags flags)
        {
            _flags = value ? (_flags | flags) : (_flags & (~flags));
        }

        private bool CheckFlags(Flags flags)
        {
            return ((_flags & flags) == flags);
        }

        internal void OnChildBaselineOffsetChanged(DependencyObject source)
        {
            // One of UIElement children has been changed. Need to 
            // notify NameTable about the change and remeasure content.
            // Treat this notification as OnChildUIElementChanged.
            UIElement uiChild = source as UIElement;
            if (uiChild != null)
            {
                OnChildUIElementChanged(uiChild);
            }
        }

        private void VerifyReentrancy()
        {
            if(CheckFlags(Flags.MeasureInProgress))
            {
                throw new InvalidOperationException(SR.MeasureReentrancyInvalid);
            }

            if(CheckFlags(Flags.ArrangeInProgress))
            {
                throw new InvalidOperationException(SR.ArrangeReentrancyInvalid);
            }

            if(CheckFlags(Flags.ContentChangeInProgress))
            {
                throw new InvalidOperationException(SR.TextContainerChangingReentrancyInvalid);
            }
        }

        private Rect CalculateViewportRect()
        {
            Rect visibleRect = new Rect(0, 0, RenderSize.Width, RenderSize.Height);

            Visual visual = VisualTreeHelper.GetParent(this) as Visual;

            while(visual != null && visibleRect != Rect.Empty)
            {                
                if(VisualTreeHelper.GetClip(visual) != null)
                {
                    GeneralTransform transform = this.TransformToAncestor(visual).Inverse;
                    
                    // Safer version of transform to descendent (doing the inverse ourself), 
                    // we want the rect inside of our space. (Which is always rectangular and much nicer to work with)
                    if(transform != null)
                    {                       
                        Rect rectBounds = VisualTreeHelper.GetClip(visual).Bounds;
                        rectBounds = transform.TransformBounds(rectBounds);
                        
                        visibleRect.Intersect(rectBounds);
                    }
                    else
                    {
                        // No visibility if non-invertable transform exists.
                        return new Rect(0, 0, 0, 0);
                    }
                }

                visual = VisualTreeHelper.GetParent(visual) as Visual;
            }

            return visibleRect;
        }

        private void OnLayoutUpdated(object sender, EventArgs args)
        {
            if(IsMeasureValid && IsArrangeValid && CheckFlags(Flags.FormattedOnce))
            {
                Rect visibleRect = CalculateViewportRect();
                PTS.FSRECT viewportRect = new PTS.FSRECT(visibleRect);

                if(viewportRect != _viewport)
                {
                    _viewport = viewportRect;

                    if (!CheckFlags(Flags.ArrangedAfterMeasure))
                    {
                        // Need to clear update info by running arrange process.
                        // This is necessary, because Measure may be called more than once
                        // before Arrange is called. But PTS is not able to merge update info.
                        // To protect against loosing incremental changes delta, need
                        // to arrange the page and create all necessary visuals.

                        // Arrange process will validate our visuals to be within appropriate viewport as needed, no
                        // separate update required.
                        ArrangeOverride(_documentPage.ContentSize);
                    }
                    else
                    {
                        _documentPage.UpdateViewport(ref _viewport, false);
                    }
                }
            }
        }

        // Change Double.PositiveInfinity to some reasonable value.  Used for unconstrained widths.
        private void AdjustForInfinity(ref Size sizeToAdjust)
        {
            if (sizeToAdjust.Width == Double.PositiveInfinity)
            {
                if (UseSizingWorkaroundForTextBox)
                {
                    sizeToAdjust.Width = _MaximumMilRenderingWidth;  // Very large rects don't get rendered by MIL.
                }
                else
                {
                    sizeToAdjust.Width = _defaultWidth;
                }
            }
        }




        // This TextFlow's TextView.
        private ITextView TextView
        {
            get
            {
                return (ITextView)((IServiceProvider)_documentPage).GetService(typeof(ITextView));
            }
        }



        private Visual _child;

        private StructuralCache _structuralCache;

        // True indicates that TextContainer does not belong logically to this TextFlow
        private bool _foreignTextContainer;

        private FlowDocumentPage _documentPage;

        private TypographyProperties _typographyPropertiesGroup;

        private PTS.FSRECT _viewport = new PTS.FSRECT();

        private Flags _flags;
        [System.Flags]
        private enum Flags
        {
            FormattedOnce = 0x1,            // Element has been formatted at least once 
            ArrangedAfterMeasure = 0x2,     // Element has been arranged after last Measure
            LastMeasureSuccessful = 0x4,    // Last measure successfully completed
            ContentChangeInProgress = 0x10, // Content change is in progress 
            MeasureInProgress = 0x20,       // Measure in progress
            ArrangeInProgress = 0x40,       // Arrange in progress
        }

        private const double _defaultWidth = 500.0;

        private bool _useSizingWorkaroundForTextBox;
        private int _MaximumMilRenderingWidth = 512000; // MIL won't render "really large" values.  Testing showed 512K was about the limit.

    }
}


