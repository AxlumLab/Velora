// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Documents;
using MS.Internal.Telemetry.PresentationFramework;
// KeyboardNavigation
// DefaultValue
// TextBoxBase
// TextEditor
// AutomationPattern
// IAddChild
// IEnumerator
// EmptyEnumerator

//
// Description: The stock rich text editing control.
//

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Inherit)]
[ContentProperty("Document")]
public class RichTextBox : TextBoxBase, IAddChild
{
    public static readonly DependencyProperty IsDocumentEnabledProperty =
        DependencyProperty.Register("IsDocumentEnabled", typeof(bool), typeof(RichTextBox),
            new FrameworkPropertyMetadata(false, OnIsDocumentEnabledChanged));

    private static readonly DependencyObjectType _dType; // Needed for property system optimization


    private FlowDocument _document;

    private bool
        _implicitDocument; // true if Document property was set by AddChild or Document setter (not in constructor)


    static RichTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RichTextBox),
            new FrameworkPropertyMetadata(typeof(RichTextBox)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(RichTextBox));

        // Default value for AcceptsReturn is true
        KeyboardNavigation.AcceptsReturnProperty.OverrideMetadata(typeof(RichTextBox),
            new FrameworkPropertyMetadata(true));

        // Default value for AutoWordSelection is false.  We want true.
        AutoWordSelectionProperty.OverrideMetadata(typeof(RichTextBox), new FrameworkPropertyMetadata(true));

        if (!FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering)
            // Override the default selection opacity so if FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering
            // is false, we still get the appropriate value.
            SelectionOpacityProperty.OverrideMetadata(typeof(RichTextBox),
                new FrameworkPropertyMetadata(AdornerSelectionOpacityDefaultValue));

        // We need to transfer all character formatting properties and some behavioral inheriting properties
        // from RichTextBox level into its FlowDocument.
        // For this purpose we set listeners for all these properties:
        HookupInheritablePropertyListeners();

        ControlsTraceLogger.AddControl(TelemetryControls.RichTextBox);
    }

    public RichTextBox()
        : this(null)
    {
    }

    public RichTextBox(FlowDocument document)
    {
        // Register static editing command handlers.
        // This only has an effect that first time we make the call.
        // We don't use the static ctor because there are cases
        // where another control will want to alias our properties
        // but doesn't need this overhead.
        TextEditor.RegisterCommandHandlers(typeof(RichTextBox), /*acceptsRichContent:*/true, /*readOnly*/
            false, /*registerEventListeners*/false);

        // Create TextContainer and TextEditor associated with it
        if (document == null)
        {
            document = new FlowDocument();
            document.Blocks.Add(new Paragraph());

            // Mark the document as implicit.
            // This flag will affect these behaviors:
            //  a) RichTextBox serialization will not output FlowDocument child if it is implicit and still empty
            //  b) IAddChild will allow adding the first child (which will become non-implicit, and would not allow the subsecuent additions)
            //  c) Property inheritance from RichTextBox to its FlowDocument will work only for implicit document
            // This call must be done after Document assignment, as it always clears the _implicitDocument field.
            _implicitDocument = true;
        }

        // Initialize the Document property.
        // Note that _implicitDocument flag was set to true/false just before that.
        // The peemptive flag setting has its effect only when _document is null (this case only),
        // otherwise the new document would be considered as explicit (so flag would be cleared by the Document property assignment).
        Document = document;

        // Values that must be set as a side effect of Document assignment,
        // that are required for the RichTextBox instance functioning.
        Invariant.Assert(TextContainer != null);
        Invariant.Assert(TextEditor != null);
        Invariant.Assert(TextEditor.TextContainer == TextContainer);
    }


    public FlowDocument Document
    {
        get
        {
            Invariant.Assert(_document != null);
            return _document;
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (value != _document &&
                value.StructuralCache != null && value.StructuralCache.TextContainer != null &&
                value.StructuralCache.TextContainer.TextSelection != null)
                throw new ArgumentException(SR.RichTextBox_DocumentBelongsToAnotherRichTextBoxAlready);

            if (_document != null && TextSelectionInternal.ChangeBlockLevel > 0)
                throw new InvalidOperationException(SR.RichTextBox_CantSetDocumentInsideChangeBlock);

            if (value == _document)
                // Same document nothing to do.
                return;

            // Identify the case for the _document initialization
            var initialSetting = _document == null;

            // Detach existing FlowDocument
            if (_document != null)
            {
                // Detach PageSize change listener
                _document.PageSizeChanged -= OnPageSizeChangedHandler;

                // Remove the document from the logical tree
                RemoveLogicalChild(_document);

                // Stop collecting text changes
                _document.TextContainer.CollectTextChanges = false;

                // Clear thereference to a document
                _document = null;
            }

            // Clear the implicitDocument flag.
            // Any assignment to the Document property clears the _implicitDocument flag
            // expect for the initial one, which may happen from a RichTextBox constructor which
            // can create an empolicit document and sets _implicitDocument flag before
            // the Document property assignment.
            if (!initialSetting) _implicitDocument = false;

            // Store the document for future use - just for comparing when it changes and detaching from it
            _document = value;
            _document.SetDpi(GetDpi());

            // Save existing renderScope before calling TextBoxBase.InitializeTextContainer,
            // because it will discard it.
            UIElement renderScope = RenderScope;

            // Start collecting text changes
            _document.TextContainer.CollectTextChanges = true;

            // Attach to new text container and re-create TextEditor instance
            InitializeTextContainer(_document.TextContainer);

            // Add listener for PageSize - to redirect it to inner renderScope.Width
            _document.PageSizeChanged += OnPageSizeChangedHandler;

            // Add the document as a child to the logical tree
            AddLogicalChild(_document);

            // Re-attach to visual tree
            if (renderScope != null)
                // Re-atach to visual tree if we have a new TextContainer.
                AttachToVisualTree();

            // Make sure that all inherited properties properly transferred
            // to the new document according to its Standalone/Inherited status.
            TransferInheritedPropertiesToFlowDocument();

            // Raise a TextChanged event for all assignments except initializing one.
            if (!initialSetting)
            {
                //Re-apply the cached undo properties
                ChangeUndoLimit(UndoLimit);
                ChangeUndoEnabled(IsUndoEnabled);

                Invariant.Assert(PendingUndoAction == UndoAction.None);
                PendingUndoAction = UndoAction.Clear;
                try
                {
                    OnTextChanged(new TextChangedEventArgs(TextChangedEvent, UndoAction.Clear));
                }
                finally
                {
                    PendingUndoAction = UndoAction.None;
                }
            }
        }
    }

    public bool IsDocumentEnabled
    {
        get => (bool)GetValue(IsDocumentEnabledProperty);

        set => SetValue(IsDocumentEnabledProperty, value);
    }

    // ...........................................................
    //
    // Content Accessing Properties
    //
    // ..........................................................


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (_document == null)
                // Using _document (not .Document),as it can be null on destruction scenarios 
                // (even though .Document cannot be null) - it is called for property invalidation reasons...
                return EmptyEnumerator.Instance;

            return new SingleChildEnumerator(_document);
        }
    }

    public TextSelection Selection => TextSelectionInternal;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextPointer CaretPosition
    {
        get => Selection.MovingPosition;

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!Selection.Start.IsInSameDocument(value))
                throw new ArgumentException(SR.RichTextBox_PointerNotInSameDocument, nameof(value));
            Selection.SetCaretToPosition(value, value.LogicalDirection, /*allowStopAtLineEnd:*/
                true, /*allowStopNearSpace:*/false);
        }
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not FlowDocument)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(FlowDocument)),
                nameof(value));

        if (!_implicitDocument)
            throw new ArgumentException(SR.Format(SR.CanOnlyHaveOneChild, GetType(), value.GetType()));

        Document = (FlowDocument)value;
    }

    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    public TextPointer GetPositionFromPoint(Point point, bool snapToText)
    {
        if (RenderScope == null) return null;

        return GetTextPositionFromPointInternal(point, snapToText);
    }

    public SpellingError GetSpellingError(TextPointer position)
    {
        ValidationHelper.VerifyPosition(TextContainer, position);

        return TextEditor.GetSpellingErrorAtPosition(position, position.LogicalDirection);
    }

    public TextRange GetSpellingErrorRange(TextPointer position)
    {
        ValidationHelper.VerifyPosition(TextContainer, position);

        var spellingError = TextEditor.GetSpellingErrorAtPosition(position, position.LogicalDirection);

        return spellingError == null ? null : new TextRange(spellingError.Start, spellingError.End);
    }

    public TextPointer GetNextSpellingErrorPosition(TextPointer position, LogicalDirection direction)
    {
        ValidationHelper.VerifyPosition(TextContainer, position);

        return (TextPointer)TextEditor.GetNextSpellingErrorPosition(position, direction);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new RichTextBoxAutomationPeer(this);
    }

    protected override void OnDpiChanged(DpiScale oldDpiScaleInfo, DpiScale newDpiScaleInfo)
    {
        Document?.SetDpi(newDpiScaleInfo);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (constraint.Width == double.PositiveInfinity)
            // If we're sized to infinity, we won't behave the same way TextBox does under
            // the same conditions.  So, we fake it.
            constraint.Width = MinWidth;
        return base.MeasureOverride(constraint);
    }

    // Allocates the initial render scope for this control.
    internal override FrameworkElement CreateRenderScope()
    {
        FlowDocumentView renderScope = new()
        {
            Document = Document
        };

        // Set a margin so that the BiDi Or Italic caret has room to render at the edges of content.
        // Otherwise, anti-aliasing or italic causes the caret to be partially clipped.
        renderScope.Document.PagePadding =
            new Thickness(CaretElement.CaretPaddingWidth, 0, CaretElement.CaretPaddingWidth, 0);

        // We want current style to ignore all properties from theme style for renderScope.
        renderScope.OverridesDefaultStyle = true;

        return renderScope;
    }

    // According to the contract with the serializer the (private) method named as
    // ShouldSerialize<PropertyName> tells the serializer whether it should serialize the
    // property for this instance or not.
    // We want to avoid serializing implicitly created document if it does not have any meaningful content.
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeDocument()
    {
        var firstBlock = _document.Blocks.FirstBlock;

        if (_implicitDocument &&
            (firstBlock == null
             ||
             (firstBlock == _document.Blocks.LastBlock &&
              firstBlock is Paragraph)))
        {
            var firstInline = firstBlock == null ? null : ((Paragraph)firstBlock).Inlines.FirstInline;
            if (firstInline == null
                ||
                (firstInline == ((Paragraph)firstBlock).Inlines.LastInline &&
                 firstInline is Run &&
                 firstInline.ContentStart.CompareTo(firstInline.ContentEnd) == 0))
                // We have implicit document without any text content.
                return false;
        }

        // In all other cases we should serialize the FlowDocument child.
        return true;
    }


    // ...........................................................
    //
    // Transferring Properties from RichTextBox down to FlowDocument
    //
    // ...........................................................

    // We need to transfer all character formatting properties from RichTextBox level into its FlowDocument.
    //
    // Note that we have to set all properties explicitly - not even trying
    // to bypass some of them when using assumptions about their default values (for non-implicit document)
    // or a coincidence with the current context values (for implicit document) -
    // the FlowDocument mast have all properties explicitly set to keep them intact
    // after being moved to another contextual location (both in Save-Load and in Print scenarios).

    // For this purpose we set listeners for all these properties:
    private static void HookupInheritablePropertyListeners()
    {
        // All inhgeriting formatting properties need to be transferred over the implicit document boundary.
        // This is required for treating UIContext as default setting for implicit document.
        // Note that mechanism is not applied to explicit document.
        PropertyChangedCallback formattingPropertyCallback = OnFormattingPropertyChanged;
        var inheritableFormattingProperties = TextSchema.GetInheritableProperties(typeof(FlowDocument));
        for (var i = 0; i < inheritableFormattingProperties.Length; i++)
            inheritableFormattingProperties[i].OverrideMetadata(typeof(RichTextBox),
                new FrameworkPropertyMetadata(formattingPropertyCallback));

        // Inheriting behavioral properties need to be transferred over any Standalone document boundary.
        PropertyChangedCallback behavioralPropertyCallback = OnBehavioralPropertyChanged;
        var inheritableBehavioralProperties = TextSchema.BehavioralProperties;
        for (var i = 0; i < inheritableBehavioralProperties.Length; i++)
            inheritableBehavioralProperties[i].OverrideMetadata(typeof(RichTextBox),
                new FrameworkPropertyMetadata(behavioralPropertyCallback));
    }

    // Transfer all properties from the current context to this
    // implicit document - to simulate inheritance.
    // This is how implicit document gets its initial values -
    // from the context.
    // After that RichTextBox will maintain such inheritance simulation
    // (for implicit document only) by listening for property
    // change notifications.
    private void TransferInheritedPropertiesToFlowDocument()
    {
        // Implicit document needs all formatting properties be transferred to it
        if (_implicitDocument)
        {
            var inheritableFormattingProperties = TextSchema.GetInheritableProperties(typeof(FlowDocument));
            for (var i = 0; i < inheritableFormattingProperties.Length; i++)
            {
                var property = inheritableFormattingProperties[i];
                TransferFormattingProperty(property, GetValue(property));
            }
        }

        // Behavioral properties must be transferred to any document whether it has Standalone
        // or Inherited FormattingDefaults. All such values are set as local values even
        // in case when they are equal to the ones inherited from the UI context
        // (see TransferBehavioralProperty method implementation).
        // Such strong logic is needed to work correctly in any sequence of
        // setting FormattingDefaults property and adding children.
        var inheritableBehavioralProperties = TextSchema.BehavioralProperties;
        for (var i = 0; i < inheritableBehavioralProperties.Length; i++)
        {
            var property = inheritableBehavioralProperties[i];
            TransferBehavioralProperty(property, GetValue(property));
        }
    }

    private static void OnFormattingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var richTextBox = (RichTextBox)d;

        if (richTextBox._implicitDocument) richTextBox.TransferFormattingProperty(e.Property, e.NewValue);
    }

    // Transfers single formatting property from this RichTextBox to its implicit document
    private void TransferFormattingProperty(DependencyProperty property, object inheritedValue)
    {
        Invariant.Assert(_implicitDocument, "We only supposed to do this for implicit documents");

        var defaultValue = _document.GetValue(property);
        if (!TextSchema.ValuesAreEqual(inheritedValue, defaultValue))
        {
            _document.ClearValue(property);
            defaultValue = _document.GetValue(property);
            if (!TextSchema.ValuesAreEqual(inheritedValue, defaultValue)) _document.SetValue(property, inheritedValue);
        }
    }

    private static void OnBehavioralPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var richTextBox = (RichTextBox)d;

        richTextBox.TransferBehavioralProperty(e.Property, e.NewValue);
    }

    private void TransferBehavioralProperty(DependencyProperty property, object inheritedValue)
    {
        // Set the value unconditionally as explicit local value
        _document.SetValue(property, inheritedValue);
    }

    // ...........................................................
    //
    // TextEditor Parameterization Properties Access
    //
    // ...........................................................


    private void OnPageSizeChangedHandler(object sender, EventArgs e)
    {
        if (RenderScope == null) return;

        // Make sure that the TextWrapping property is set correctly
        Document?.TextWrapping = TextWrapping.Wrap;

        // The Document does not have explicit PageWidth set OR Wrap/WrapWithOverflow is requested.
        // The RenderScope must occupy as much space as its content required (no wrapping)
        // We could set Width to positive infinity, but that would make horizontal scrollbar
        // look wrong. So we need to make sure that render scope has a size of
        // its actual content. For that we clear loal value of Width property
        // from RenderScope.

        // To let RenderScope occupy all space we clear Width local value on it.
        RenderScope.ClearValue(WidthProperty);

        // Set alighment to Stretch - for RenderScope to occupy the whole viewport.
        RenderScope.ClearValue(HorizontalAlignmentProperty);
        // Normally TextBox style does not set any balue for HorizontalAlignment property,
        // so clearing would set it to a required default - Stretch.
        // However, if style author sets some other value - it will be set as a result of ClearValue,
        // so we need to enforce that.
        // Note, that trying to clear first saves a memory for inline property application.
        if (RenderScope.HorizontalAlignment != HorizontalAlignment.Stretch)
            RenderScope.HorizontalAlignment = HorizontalAlignment.Stretch;
    }


    // Callback for IsDocumentEnabledProperty changes.
    // Forces a coercion of the child FlowDocument, with the new setting.
    private static void OnIsDocumentEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var richTextBox = (RichTextBox)d;

        richTextBox.Document?.CoerceValue(IsEnabledProperty);
    }
}