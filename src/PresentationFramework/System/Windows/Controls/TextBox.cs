// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.Commands;
using MS.Internal.Telemetry.PresentationFramework;
// IEnumerator
// DefaultValue
// Binding
// CanExecuteRoutedEventArgs, ExecuteRoutedEventArgs

// TextBoxBase
// IAddChild, XamlDesignerSerializer, ContentPropertyAttribute
// Undo
// CommandHelpers

//
// Description: The stock plain text editing control.
//

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Text)]
[ContentProperty("Text")]
public partial class TextBox : TextBoxBase, IAddChild, ITextBoxViewHost
{
    public static readonly DependencyProperty TextWrappingProperty =
        TextBlock.TextWrappingProperty.AddOwner(
            typeof(TextBox),
            new FrameworkPropertyMetadata(
                TextWrapping.NoWrap,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnTextWrappingChanged));

    public static readonly DependencyProperty MinLinesProperty =
        DependencyProperty.Register(
            "MinLines", // Property name
            typeof(int), // Property type
            typeof(TextBox), // Property owner
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnMinMaxChanged),
            MinLinesValidateValue);

    public static readonly DependencyProperty MaxLinesProperty =
        DependencyProperty.Register(
            "MaxLines", // Property name
            typeof(int), // Property type
            typeof(TextBox), // Property owner
            new FrameworkPropertyMetadata(
                int.MaxValue,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnMinMaxChanged),
            MaxLinesValidateValue);

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            "Text", // Property name
            typeof(string), // Property type
            typeof(TextBox), // Property owner
            new FrameworkPropertyMetadata( // Property metadata
                string.Empty, // default value
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | // Flags
                FrameworkPropertyMetadataOptions.Journal,
                OnTextPropertyChanged, // property changed callback
                CoerceText,
                true, // IsAnimationProhibited
                UpdateSourceTrigger.LostFocus // DefaultUpdateSourceTrigger
            ));

    public static readonly DependencyProperty CharacterCasingProperty =
        DependencyProperty.Register(
            "CharacterCasing", // Property name
            typeof(CharacterCasing), // Property type
            typeof(TextBox), // Property owner
            new FrameworkPropertyMetadata(CharacterCasing.Normal /*default value*/),
            CharacterCasingValidateValue /*validation callback*/);

    public static readonly DependencyProperty MaxLengthProperty =
        DependencyProperty.Register(
            "MaxLength", // Property name
            typeof(int), // Property type
            typeof(TextBox), // Property owner
            new FrameworkPropertyMetadata(0), /*default value*/
            MaxLengthValidateValue);

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(typeof(TextBox));

    public static readonly DependencyProperty TextDecorationsProperty =
        Inline.TextDecorationsProperty.AddOwner(
            typeof(TextBox),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextDecorationCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender));

    internal static readonly DependencyProperty TemplateButtonCommandProperty = DependencyProperty.Register(
        nameof(TemplateButtonCommand),
        typeof(RoutedCommand),
        typeof(TextBox),
        new PropertyMetadata(EditingCommands.Clear)
    );


    private static readonly DependencyObjectType _dType;

    // depth of nested calls to OnTextContainerChanged.
    private int _changeEventNestingCount;

    // Flag used to prevent reentrancy between nested
    // OnTextPropertyChanged/OnTextContainerChanged callbacks.
    private bool _isInsideTextContentChange;

    // Flag used to indicate that Typography properties are not at default values
    private bool _isTypographySet;

    //  We could pack all flags into one word and save some memory per TextBox

    // This flag is set when the MinLines or MaxLines properties are invalidated, and
    // checked in MeasureOverride.  When true, MeasureOverride calls SetMinMaxHeight to
    // make sure the change in min/max height happens immediately.
    private bool _minmaxChanged;
    private object _newTextValue = DependencyProperty.UnsetValue;


    static TextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(typeof(TextBox)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(TextBox));

        // Add handlers for height properties so we can manage min/maxLines
        PropertyChangedCallback callback = OnMinMaxChanged;

        HeightProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(callback));
        MinHeightProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(callback));
        MaxHeightProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(callback));
        FontFamilyProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(callback));
        FontSizeProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(callback));

        // Registering typography properties metadata
        PropertyChangedCallback onTypographyChanged = OnTypographyChanged;
        var typographyProperties = Typography.TypographyPropertiesList;
        for (var i = 0; i < typographyProperties.Length; i++)
            typographyProperties[i]
                .OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(onTypographyChanged));

        HorizontalScrollBarVisibilityProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(
            ScrollBarVisibility.Hidden,
            OnScrollViewerPropertyChanged, // PropertyChangedCallback
            CoerceHorizontalScrollBarVisibility));

        ControlsTraceLogger.AddControl(TelemetryControls.TextBox);

        CommandHelpers.RegisterCommandHandler(typeof(TextBox), EditingCommands.Clear, OnClearCommand,
            OnCanExecuteClearCommand);
    }

    public TextBox()
    {
        // Register static editing command handlers.
        // This only has an effect that first time we make the call.
        // We don't use the static ctor because there are cases
        // where another control will want to alias our properties
        // but doesn't need this overhead.
#if !WPF_XPLAT
        TextEditor.RegisterCommandHandlers(typeof(TextBox), /*acceptsRichContent:*/false, /*readOnly*/false, /*registerEventListeners*/false);
#endif

        // Create TextContainer and TextEditor associated with it
        TextContainer container = new(this, true /* plainTextOnly */)
        {
            CollectTextChanges = true
        };
        InitializeTextContainer(container);

        // TextBox only accepts plain text, so change TextEditor's default to that.
        TextEditor.AcceptsRichContent = false;
    }

    public TextWrapping TextWrapping
    {
        get => (TextWrapping)GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    [DefaultValue(1)]
    public int MinLines
    {
        get => (int)GetValue(MinLinesProperty);
        set => SetValue(MinLinesProperty, value);
    }

    [DefaultValue(int.MaxValue)]
    public int MaxLines
    {
        get => (int)GetValue(MaxLinesProperty);
        set => SetValue(MaxLinesProperty, value);
    }

    [DefaultValue("")]
    [Localizability(LocalizationCategory.Text)]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public CharacterCasing CharacterCasing
    {
        get => (CharacterCasing)GetValue(CharacterCasingProperty);
        set => SetValue(CharacterCasingProperty, value);
    }


    [DefaultValue(0)]
    [Localizability(LocalizationCategory.None,
        Modifiability = Modifiability.Unmodifiable)] // cannot be modified by localizer
    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedText
    {
        get => TextSelectionInternal.Text;
        set
        {
            using (TextSelectionInternal.DeclareChangeBlock())
            {
                TextSelectionInternal.Text = value;
            }
        }
    }

    [DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionLength
    {
        get => TextSelectionInternal.Start.GetOffsetToPosition(TextSelectionInternal.End);
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);

            // Identify new position for selection end
            var maxLength = TextSelectionInternal.Start.GetOffsetToPosition(TextContainer.End);
            if (value > maxLength) value = maxLength;
            TextPointer newEnd = new(TextSelectionInternal.Start, value, LogicalDirection.Forward);

            // Normalize end in some particular direction to exclude ambiguity on surrogate boundaries
            newEnd = newEnd.GetInsertionPosition(LogicalDirection.Forward);

            // Set new selection
            TextSelectionInternal.Select(TextSelectionInternal.Start, newEnd);
        }
    }

    [DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionStart
    {
        get => TextSelectionInternal.Start.Offset;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);

            // Store current length of the selection
            var selectionLength = TextSelectionInternal.Start.GetOffsetToPosition(TextSelectionInternal.End);

            // Identify new position for selection Start
            var maxStart = TextContainer.SymbolCount;
            if (value > maxStart) value = maxStart;
            var newStart = TextContainer.CreatePointerAtOffset(value, LogicalDirection.Forward);

            // Normalize new start in some particular direction, to exclude ambiguity on surrogates bounndaries
            // and to start counting length from appropriate position.
            newStart = newStart.GetInsertionPosition(LogicalDirection.Forward);

            // Identify new position for selection End
            var maxLength = newStart.GetOffsetToPosition(TextContainer.End);
            if (selectionLength > maxLength) selectionLength = maxLength;
            TextPointer newEnd = new(newStart, selectionLength, LogicalDirection.Forward);

            // Normalize end in some particular direction to exclude ambiguity on surrogate boundaries
            newEnd = newEnd.GetInsertionPosition(LogicalDirection.Forward);

            // Set new selection
            TextSelectionInternal.Select(newStart, newEnd);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CaretIndex
    {
        get => SelectionStart;

        set => Select(value, 0);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int LineCount
    {
        get
        {
            if (RenderScope == null) return -1;

            return GetLineIndexFromCharacterIndex(TextContainer.SymbolCount) + 1;
        }
    }

    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }


    public Typography Typography => new(this);


    internal RoutedCommand TemplateButtonCommand => (RoutedCommand)GetValue(TemplateButtonCommandProperty);

    protected internal override IEnumerator LogicalChildren =>
        //  We don't need this type of serialization.
        // This is an atavism from TextBoxBase gereric implementation
        // We can simply return a string.
        new RangeContentEnumerator(TextContainer.Start, TextContainer.End);

    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 42;


    internal TextSelection Selection => TextSelectionInternal;

    internal TextPointer StartPosition => TextContainer.Start;

    internal TextPointer EndPosition => TextContainer.End;

    internal bool IsTypographyDefaultValue => !_isTypographySet;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        // TextBox only accepts plain text, via IAddChild.AddText.
        throw new InvalidOperationException(SR.Format(SR.TextBoxInvalidChild, value.ToString()));
    }

    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        TextContainer.End.InsertTextInRun(text);
    }

    // ITextContainer holding the Control content.
    ITextContainer ITextBoxViewHost.TextContainer => TextContainer;

    // Set true when typography property values are all default values.
    bool ITextBoxViewHost.IsTypographyDefaultValue => IsTypographyDefaultValue;

    public void Select(int start, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        // Identify new position for selection Start
        var maxStart = TextContainer.SymbolCount;
        if (start > maxStart) start = maxStart;
        var newStart = TextContainer.CreatePointerAtOffset(start, LogicalDirection.Forward);

        // Normalize new start in some particular direction, to exclude ambiguity on surrogates bounndaries
        // and to start counting length from appropriate position.
        newStart = newStart.GetInsertionPosition(LogicalDirection.Forward);

        // Identify new position for selection End
        var maxLength = newStart.GetOffsetToPosition(TextContainer.End);
        if (length > maxLength) length = maxLength;
        TextPointer newEnd = new(newStart, length, LogicalDirection.Forward);

        // Normalize end in some particular direction to exclude ambiguity on surrogate boundaries
        newEnd = newEnd.GetInsertionPosition(LogicalDirection.Forward);

        // Set new selection
        TextSelectionInternal.Select(newStart, newEnd);
#if WPF_XPLAT
        if (RenderScope is VeloraTextBoxView xplatView)
            xplatView.InvalidateVisual();
        else
            InvalidateVisual();
#endif
    }

    public void Clear()
    {
        using (TextSelectionInternal.DeclareChangeBlock())
        {
            TextContainer.DeleteContentInternal(TextContainer.Start, TextContainer.End);
            TextSelectionInternal.Select(TextContainer.Start, TextContainer.Start);
        }
    }

    public int GetCharacterIndexFromPoint(Point point, bool snapToText)
    {
#if WPF_XPLAT
        return VeloraGetCharacterIndexFromPoint(point, snapToText);
#else
        if (this.RenderScope == null)
        {
            return -1;
        }

        TextPointer textPointer = GetTextPositionFromPointInternal(point, snapToText);

        if (textPointer != null)
        {
            // offset corresponds to insertion position
            int offset = textPointer.Offset;

            // return character index based on orientation of TextPointer
            return (textPointer.LogicalDirection == LogicalDirection.Backward) ? offset - 1 : offset;
        }
        else
        {
            return -1;
        }
#endif
    }

    public int GetCharacterIndexFromLineIndex(int lineIndex)
    {
        if (RenderScope == null) return -1;

        ArgumentOutOfRangeException.ThrowIfNegative(lineIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lineIndex, LineCount);

        var textPointer = GetStartPositionOfLine(lineIndex);

        // textPointer will be null if there is no layout available.
        return textPointer == null ? 0 : textPointer.Offset;
    }

    public int GetLineIndexFromCharacterIndex(int charIndex)
    {
#if WPF_XPLAT
        return VeloraGetLineIndexFromCharacterIndex(charIndex);
#else
        if (this.RenderScope == null)
        {
            return -1;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, this.TextContainer.SymbolCount);

        int line;
        TextPointer position = this.TextContainer.CreatePointerAtOffset(charIndex, LogicalDirection.Forward);

        if (position.ValidateLayout())
        {
            TextBoxView textboxView = (TextBoxView)this.RenderScope;
            line = textboxView.GetLineIndexFromOffset(charIndex);
        }
        else
        {
            line = -1;
        }

        return line;
#endif
    }

    public int GetLineLength(int lineIndex)
    {
        if (RenderScope == null) return -1;

        ArgumentOutOfRangeException.ThrowIfNegative(lineIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lineIndex, LineCount);

        var textPointerStart = GetStartPositionOfLine(lineIndex);
        var textPointerEnd = GetEndPositionOfLine(lineIndex);
        int length;

        if (textPointerStart == null || textPointerEnd == null)
            // No layout available.
            length = -1;
        else
            length = textPointerStart.GetOffsetToPosition(textPointerEnd);

        return length;
    }

    public int GetFirstVisibleLineIndex()
    {
        if (RenderScope == null) return -1;

        // Include an epsilon in the calculation below to account for floating
        // point rounding error.  Example: suppose we're looking for line 10.
        // Because of rounding error, we calculate line 9.9999, take the
        // Floor, and get the previous line.
        const double epsilon = 0.0001;
        var lineHeight = GetLineHeight();
        return (int)Math.Floor(VerticalOffset / lineHeight + epsilon);
    }

    public int GetLastVisibleLineIndex()
    {
        double height;

        if (RenderScope == null) return -1;

        height = ((IScrollInfo)RenderScope).ExtentHeight;

        if (VerticalOffset + ViewportHeight >= height) return LineCount - 1;

        return (int)Math.Floor((VerticalOffset + ViewportHeight - 1) / GetLineHeight());
    }

    public void ScrollToLine(int lineIndex)
    {
        if (RenderScope == null) return;

        ArgumentOutOfRangeException.ThrowIfNegative(lineIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lineIndex, LineCount);

        var textPointer = GetStartPositionOfLine(lineIndex);
        if (GetRectangleFromTextPositionInternal(textPointer, false, out var rect)) RenderScope.BringIntoView(rect);
    }

    public string GetLineText(int lineIndex)
    {
        string text;
        TextPointer startOfLine;
        TextPointer endOfLine;

        if (RenderScope == null) return null; // sentinel value

        ArgumentOutOfRangeException.ThrowIfNegative(lineIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lineIndex, LineCount);

        startOfLine = GetStartPositionOfLine(lineIndex);
        endOfLine = GetEndPositionOfLine(lineIndex);

        // startOfLine/endOfLine will be null if no layout is available.
        if (startOfLine != null && endOfLine != null)
            text = TextRangeBase.GetTextInternal(startOfLine, endOfLine);
        else
            text = Text;

        return text;
    }

    public Rect GetRectFromCharacterIndex(int charIndex)
    {
        return GetRectFromCharacterIndex(charIndex, /*trailingEdge*/false);
    }

    public Rect GetRectFromCharacterIndex(int charIndex, bool trailingEdge)
    {
#if WPF_XPLAT
        return VeloraGetRectFromCharacterIndex(charIndex, trailingEdge);
#else
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, this.TextContainer.SymbolCount);

        // Start by moving to an insertion position in backward direction.
        // This ensures that when the character at charIndex is part of a surrogate pair or multi-byte character,
        // we handle leading/trailing edge correctly.

        TextPointer textPointer = TextContainer.CreatePointerAtOffset(charIndex, LogicalDirection.Backward);
        textPointer = textPointer.GetInsertionPosition(LogicalDirection.Backward);

        if (trailingEdge && charIndex < this.TextContainer.SymbolCount)
        {
            // Get next insertion position
            textPointer = textPointer.GetNextInsertionPosition(LogicalDirection.Forward);
            Invariant.Assert(textPointer != null);

            // Backward gravity for trailing edge
            textPointer = textPointer.GetPositionAtOffset(0, LogicalDirection.Backward);
        }
        else
        {
            // Forward gravity for leading edge
            textPointer = textPointer.GetPositionAtOffset(0, LogicalDirection.Forward);
        }

        // NB: rect will be Rect.Empty if no layout is available.
        Rect rect;
        GetRectangleFromTextPositionInternal(textPointer, /*relativeToTextBox*/true, out rect);
        return rect;
#endif
    }

    public SpellingError GetSpellingError(int charIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, TextContainer.SymbolCount);

        var position = TextContainer.CreatePointerAtOffset(charIndex, LogicalDirection.Forward);
        var spellingError = TextEditor.GetSpellingErrorAtPosition(position, LogicalDirection.Forward);

        if (spellingError == null && charIndex < TextContainer.SymbolCount - 1)
        {
            position = TextContainer.CreatePointerAtOffset(charIndex + 1, LogicalDirection.Forward);
            spellingError = TextEditor.GetSpellingErrorAtPosition(position, LogicalDirection.Backward);
        }

        return spellingError;
    }

    public int GetSpellingErrorStart(int charIndex)
    {
        var spellingError = GetSpellingError(charIndex);

        return spellingError == null ? -1 : spellingError.Start.Offset;
    }

    public int GetSpellingErrorLength(int charIndex)
    {
        var spellingError = GetSpellingError(charIndex);

        return spellingError == null ? 0 : spellingError.End.Offset - spellingError.Start.Offset;
    }

    public int GetNextSpellingErrorCharacterIndex(int charIndex, LogicalDirection direction)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, TextContainer.SymbolCount);

        if (TextContainer.SymbolCount == 0)
            // Early out on an empty doc to keep logic simpler below.
            return -1;

        ITextPointer position = TextContainer.CreatePointerAtOffset(charIndex, direction);

        position = TextEditor.GetNextSpellingErrorPosition(position, direction);

        return position == null ? -1 : position.Offset;
    }


    private static void OnClearCommand(object target, ExecutedRoutedEventArgs args)
    {
        if (target is TextBox textBox)
            textBox.OnClearButtonClick();
    }

    private static void OnCanExecuteClearCommand(object target, CanExecuteRoutedEventArgs args)
    {
        if (target is TextBox textBox)
            args.CanExecute = !textBox.IsReadOnly
                              && textBox.IsEnabled
                              && textBox.Text.Length > 0;
    }

    private void OnClearButtonClick()
    {
        if (Text.Length > 0)
            Text = string.Empty;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TextBoxAutomationPeer(this);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        //  always call base.OnPropertyChanged, otherwise Property Engine will not work.
        base.OnPropertyChanged(e);

#if WPF_XPLAT
        VeloraOnPropertyChanged(e);
#else
        if (this.RenderScope != null)
        {
            FrameworkPropertyMetadata fmetadata = e.Property.GetMetadata(typeof(TextBox)) as FrameworkPropertyMetadata;
            if (fmetadata != null)
            {
                // We need to check for TextAlignmentProperty specifically since a local value change might require a render
                // update even though e.IsAValueChange is false (see TextBoxView.CalculatedTextAlignment).
                if (e.IsAValueChange || e.IsASubPropertyChange || e.Property == TextBox.TextAlignmentProperty)
                {
                    if (fmetadata.AffectsMeasure || fmetadata.AffectsArrange ||
                        fmetadata.AffectsParentMeasure || fmetadata.AffectsParentArrange ||
                        e.Property == Control.HorizontalContentAlignmentProperty || e.Property == Control.VerticalContentAlignmentProperty)
                    {
                        ((TextBoxView)this.RenderScope).Remeasure();
                    }
                    else if (fmetadata.AffectsRender &&
                            (e.IsAValueChange || !fmetadata.SubPropertiesDoNotAffectRender))
                    {
                        ((TextBoxView)this.RenderScope).Rerender();
                    }

                    if (Speller.IsSpellerAffectingProperty(e.Property) &&
                        this.TextEditor.Speller != null)
                    {
                        this.TextEditor.Speller.ResetErrors();
                    }
                }
            }
        }
#endif

        if (UIElementAutomationPeer.FromElement(this) is TextBoxAutomationPeer peer)
        {
            if (e.Property == TextProperty) peer.RaiseValuePropertyChangedEvent((string)e.OldValue, (string)e.NewValue);

            if (e.Property == IsReadOnlyProperty)
                peer.RaiseIsReadOnlyPropertyChangedEvent((bool)e.OldValue, (bool)e.NewValue);
        }
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (MinLines > 1 && MaxLines < MinLines) throw new Exception(SR.TextBoxMinMaxLinesMismatch);

        var size = base.MeasureOverride(constraint);

        if (_minmaxChanged)
        {
            // If there is a scrollViewer, we'll listen to the ScrollChanged event and
            // handle min/maxLines there.
            if (ScrollViewer == null)
                SetRenderScopeMinMaxHeight();
            else
                SetScrollViewerMinMaxHeight();
            _minmaxChanged = false;
        }

        return size;
    }

    // Called every time after Wrap property gets new value
    internal void OnTextWrappingChanged()
    {
        CoerceValue(HorizontalScrollBarVisibilityProperty);
    }

    // Allocates the initial render scope for this control.
    internal override FrameworkElement CreateRenderScope()
    {
#if WPF_XPLAT
        return VeloraCreateRenderScope();
#else
        return new TextBoxView(this);
#endif
    }


    internal override void AttachToVisualTree()
    {
        base.AttachToVisualTree();

        if (RenderScope == null) return;

        // Set TextWrapping property for the new renderScope
        OnTextWrappingChanged();

        // We need to recalculate our min/max story.
        _minmaxChanged = true;
    }

    internal override string GetPlainText()
    {
        return Text;
    }

    internal override void DoLineUp()
    {
        if (ScrollViewer != null) ScrollViewer.ScrollToVerticalOffset(VerticalOffset - GetLineHeight());
    }

    internal override void DoLineDown()
    {
        if (ScrollViewer != null) ScrollViewer.ScrollToVerticalOffset(VerticalOffset + GetLineHeight());
    }

    internal override void OnTextContainerChanged(object sender, TextContainerChangedEventArgs e)
    {
        var resetText = false;
        string newTextValue = null;

        try
        {
            // if there are re-entrant changes, only raise public events
            // after the outermost change completes
            _changeEventNestingCount++;

            // Ignore property changes that originate from OnTextPropertyChange.
            if (!_isInsideTextContentChange)
            {
                _isInsideTextContentChange = true;

                // Use a DeferredTextReference instead of calculating the new
                // value now for better performance.  Most of the time no
                // one cares what the new value is, and loading our content into a
                // string can be extremely expensive.
                DeferredTextReference dtr = new(TextContainer);
                _newTextValue = dtr;
                SetCurrentDeferredValue(TextProperty, dtr);
            }
        }
        finally
        {
            _changeEventNestingCount--;
            if (_changeEventNestingCount == 0)
            {
                // when Text is data-bound, _newTextValue is converted from a
                // deferred reference to a string.  The binding writes the string
                // back to the source, then computes a new value for Text (which
                // may be different, either because the source normalizes the value
                // or because of conversion and formatting).  Usually this raises
                // a change notification for Text, which brings the Text property and
                // the text container into sync.  But this doesn't happen in one
                // case:  when the normalized value is the same as the original
                // value for Text.  The property engine thinks that Text hasn't
                // changed, and doesn't raise the notification.  It's true that
                // Text hasn't changed, but we still need to update the text container,
                // which now displays the wrong value.
                // We detect that case by checking whether _newTextValue (the
                // text container value) agrees with Text.
                if (FrameworkCompatibilityPreferences.GetKeepTextBoxDisplaySynchronizedWithTextProperty())
                {
                    newTextValue = _newTextValue as string;
                    resetText = newTextValue != null && newTextValue != Text;
                }

                _isInsideTextContentChange = false;
                _newTextValue = DependencyProperty.UnsetValue;
            }
        }

        if (resetText)
            // The text container holds a new value which round-trips to the
            // old value of Text.  We need to bring the text container into sync.
            try
            {
                _newTextValue = newTextValue;
                _isInsideTextContentChange = true;
                ++_changeEventNestingCount;

                OnTextPropertyChanged(newTextValue, Text);
            }
            finally
            {
                --_changeEventNestingCount;
                _isInsideTextContentChange = false;
                _newTextValue = DependencyProperty.UnsetValue;
            }


        if (_changeEventNestingCount == 0)
            // Let base raise the public TextBoxBase.TextChanged event.
            base.OnTextContainerChanged(sender, e);
    }

    // if the DeferredTextReference is resolved to a string during the previous
    // method, track that here
    internal void OnDeferredTextReferenceResolved(DeferredTextReference dtr, string s)
    {
        if (dtr == _newTextValue) _newTextValue = s;
    }

    internal override void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        base.OnScrollChanged(sender, e);

        if (e.ViewportHeightChange != 0) SetScrollViewerMinMaxHeight();
    }

    // this method is called by an editable ComboBox to raise a TextChanged event after
    // ComboBox.Text is changed outside the scope of a TextBox.Text change
    // (e.g. when an IME text composition has completed).   It's a courtesy to
    // controls and apps that assume every change to ComboBox.Text will be
    // followed by a TextBox.TextChanged event from the combobox's editable TextBox.
    internal void RaiseCourtesyTextChangedEvent()
    {
        OnTextChanged(new TextChangedEventArgs(TextChangedEvent, UndoAction.None));
    }


    // Returns false if no layout is available.
    private bool GetRectangleFromTextPositionInternal(TextPointer position, bool relativeToTextBox, out Rect rect)
    {
        if (RenderScope == null)
        {
            rect = Rect.Empty;
            return false;
        }

        if (position.ValidateLayout())
            rect = TextPointerBase.GetCharacterRect(position, position.LogicalDirection, relativeToTextBox);
        else
            rect = Rect.Empty;

        return rect != Rect.Empty;
    }

    // Returns null if no layout is available.
    private TextPointer GetStartPositionOfLine(int lineIndex)
    {
        if (RenderScope == null) return null;

        Point point = new();

        // all lines in TextBox are the same height, so get the line height and multiply...
        var lineHeight = GetLineHeight();
        point.Y = lineHeight * lineIndex + lineHeight / 2 -
                  VerticalOffset; // use a point in the middle of the line, to be safe
        point.X = -HorizontalOffset;

        TextPointer textPointer;

        if (TextEditor.GetTextView(RenderScope).Validate(point))
        {
            textPointer = (TextPointer)TextEditor.GetTextView(RenderScope)
                .GetTextPositionFromPoint(point, /* snap to text */ true);
            textPointer = (TextPointer)TextEditor.GetTextView(RenderScope).GetLineRange(textPointer).Start
                .CreatePointer(textPointer.LogicalDirection);
        }
        else
        {
            textPointer = null;
        }

        return textPointer;
    }

    private TextPointer GetEndPositionOfLine(int lineIndex)
    {
        if (RenderScope == null) return null;

        // all lines in TextBox are the same height, so get the line height and multiply...
        Point point = new();

        var lineHeight = GetLineHeight();
        point.Y = lineHeight * lineIndex + lineHeight / 2 -
                  VerticalOffset; // use a point in the middle of the line, to be safe
        point.X = 0;

        TextPointer textPointer;

        if (TextEditor.GetTextView(RenderScope).Validate(point))
        {
            textPointer = (TextPointer)TextEditor.GetTextView(RenderScope)
                .GetTextPositionFromPoint(point, /* snap to text */ true);
            textPointer = (TextPointer)TextEditor.GetTextView(RenderScope).GetLineRange(textPointer).End
                .CreatePointer(textPointer.LogicalDirection);

            // Hit testing ignores line breaks, so the position returned will be between the last visible character
            // and the line break, if any.  We want the position AFTER the line break.
            if (TextPointerBase.IsNextToPlainLineBreak(textPointer, LogicalDirection.Forward))
                textPointer.MoveToNextInsertionPosition(LogicalDirection.Forward);
        }
        else
        {
            textPointer = null;
        }

        return textPointer;
    }

    private static object CoerceHorizontalScrollBarVisibility(DependencyObject d, object value)
    {
        if (d is TextBox textBox && (textBox.TextWrapping == TextWrapping.Wrap ||
                                     textBox.TextWrapping == TextWrapping.WrapWithOverflow))
            return ScrollBarVisibility.Disabled;
        return value;
    }

    private static bool MaxLengthValidateValue(object value)
    {
        return (int)value >= 0;
    }

    private static bool CharacterCasingValidateValue(object value)
    {
        return (CharacterCasing)value is >= CharacterCasing.Normal and <= CharacterCasing.Upper;
    }

    private static bool MinLinesValidateValue(object value)
    {
        return (int)value > 0;
    }

    private static bool MaxLinesValidateValue(object value)
    {
        return (int)value > 0;
    }

    private static void OnMinMaxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBox = (TextBox)d;

        textBox._minmaxChanged = true;
    }

    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBox = (TextBox)d;

        if (textBox._isInsideTextContentChange)
            // Ignore property changes that originate from OnTextContainerChanged,
            // unless they contain a different value (indicating that a
            // re-entrant call changed the value)
            if (textBox._newTextValue == DependencyProperty.UnsetValue ||
                textBox._newTextValue is DeferredTextReference)
                // in this case, no re-entrant call could have happened, (it
                // would have set _newTextValue to a string).
                return;

        // Otherwise we still need to check if the re-entrant call actually
        // changed the value.  That's done in the instance OnTextPropertyChanged method.
        // if we get here, it's OK to ask for e.NewValue, which inflates the
        // deferred reference, because either (a) there is no deferred reference
        // (e.g. user set Text directly), or (b) it came from a re-entrant
        // change and we'll need the actual string anyway.
        textBox.OnTextPropertyChanged((string)e.OldValue, (string)e.NewValue);
    }

    private void OnTextPropertyChanged(string oldText, string newText)
    {
        var inReentrantChange = false;
        var savedCaretIndex = 0;
        var resetCaret = false;

        if (_isInsideTextContentChange)
        {
            // Ignore property changes that originate from OnTextContainerChanged,
            // unless they contain a different value (indicating that a
            // re-entrant call changed the value)
            if (Equals(_newTextValue, newText)) return;

            // If we get this far, we're being called re-entrantly with a value
            // different from the one set by OnTextContainerChanged.  We should
            // honor this new value.
            inReentrantChange = true;
        }

        // CoerceText will have already converted null -> String.Empty,
        // but our default CoerceValueCallback could be overridden by a
        // derived class.  So check again here.
        newText ??= string.Empty;

        var hasExpression = HasExpression(LookupEntry(TextProperty.GlobalIndex), TextProperty);
        var oldTextForCaretIndexComputation = oldText;

        // A data-bound textbox sometimes has to display a value different from what
        // the user typed - when the value is changed by the data source or a converter
        // (this is the so-called "$10 feature").  When this happens, we should reposition
        // the caret within the new text at a position matching where it was in the old text,
        // so that the user can continue typing.  This can arise in two ways:
        //  a) re-entrant change (typing causes write-back which produces changed text)
        //  b) delayed change (binding with Delay writes back, producing changed text)
        // The old text is obtained differently in each case - this is handled by the callers.
        if (inReentrantChange)
        {
            resetCaret = true;

            // If this is a re-entrant change then the TextContainer has previously been updated
            // and the CaretIndex corresponds to the Text represented by the TextContainer.
            // Eg. If someone had an IntConverter on the two-way Binding for the TextProperty
            // which converted the string into an int and back, then this roundtripping operation
            // would automatically trim all leading zeros. So if the user typed "01" then the call
            // leading here from OnTextContainerChange's SetDeferredCurrentValue call will have
            // - the oldText as "0"
            // - the newText as "1" (after the conversion)
            // - the _newTextValue as "01" which is what the user typed in
            // - the CaretIndex here as 2 which corresponds to the _newTextValue not the oldText
            oldTextForCaretIndexComputation = (string)_newTextValue;
        }
        else if (hasExpression)
        {
            BindingExpressionBase beb = BindingOperations.GetBindingExpression(this, TextProperty);
            resetCaret = beb != null && beb.IsInUpdate && beb.IsInTransfer;
        }

        if (resetCaret) savedCaretIndex = ChooseCaretIndex(CaretIndex, oldTextForCaretIndexComputation, newText);

        if (inReentrantChange)
            // we're about to change text container to hold newText.
            // update the cached proposed value accordingly
            _newTextValue = newText;

        _isInsideTextContentChange = true;
        try
        {
            using (TextSelectionInternal.DeclareChangeBlock())
            {
                // Update the text content with new TextProperty value.
                TextContainer.DeleteContentInternal(TextContainer.Start, TextContainer.End);
                TextContainer.End.InsertTextInRun(newText);

                // Collapse selection to the beginning of a text box
                Select(savedCaretIndex, 0);
            }
        }
        finally
        {
            if (!inReentrantChange) _isInsideTextContentChange = false;
        }

        // We need to clear undo stack in case when the value comes from
        // databinding or some other expression.
        if (hasExpression)
        {
            var undoManager = TextEditor._GetUndoManager();
            if (undoManager != null)
                if (undoManager.IsEnabled)
                    undoManager.Clear();
        }
    }

    // return an index within newText that best approximates the old index
    // within oldText.   Called when the text container's content is changed
    // re-entrantly.
    private int ChooseCaretIndex(int oldIndex, string oldText, string newText)
    {
        // There is no exact algorithm for this.  Instead we use some heuristics.
        //   First handle some frequent special cases

        // oldText appears within newText, translate the index
        var index = newText.IndexOf(oldText, StringComparison.Ordinal);
        if (oldText.Length > 0 && index >= 0)
            return index + oldIndex;

        // caret was at one edge of oldText, return corresponding edge
        if (oldIndex == 0)
            return 0;
        if (oldIndex == oldText.Length)
            return newText.Length;

        // newText differs from oldText by a small replacement
        // (this is common when doing conversions to numeric types - adding
        // leading or trailing zeros, decimal separators, thousand separators,
        // etc.).
        // The two strings share a common prefix and suffix - find those
        int prefix, suffix;
        for (prefix = 0;
             prefix < oldText.Length && prefix < newText.Length;
             ++prefix)
            if (oldText[prefix] != newText[prefix])
                break;
        for (suffix = 0;
             suffix < oldText.Length && suffix < newText.Length;
             ++suffix)
            if (oldText[oldText.Length - 1 - suffix] != newText[newText.Length - 1 - suffix])
                break;
        // if the prefix and suffix account for enough of the text, treat the
        // rest as a small replacement
        if (2 * (prefix + suffix) >= Math.Min(oldText.Length, newText.Length))
        {
            // if the caret was in or next to the prefix or suffix, return the
            // corresponding position in newText
            if (oldIndex <= prefix)
                return oldIndex;
            if (oldIndex >= oldText.Length - suffix)
                return newText.Length - (oldText.Length - oldIndex);
        }

        // we're left with the hard case - newText is substantially different
        // from oldText.  Look for the longest matching substring that includes
        // the character just before the (old) caret - this is what the user
        // just typed, so it should participate in the match.
        var anchor = oldText[oldIndex - 1];
        var anchorIndex = newText.IndexOf(anchor);
        var bestIndex = -1;
        var bestLength = 1; // match at least 2 chars

        while (anchorIndex >= 0)
        {
            var matchLength = 1;

            // match backward from the anchor position
            for (index = anchorIndex - 1;
                 index >= 0 && oldIndex - (anchorIndex - index) >= 0;
                 --index)
            {
                if (newText[index] != oldText[oldIndex - (anchorIndex - index)])
                    break;
                ++matchLength;
            }

            // match forward from the anchor position
            for (index = anchorIndex + 1;
                 index < newText.Length && oldIndex + (index - anchorIndex) < oldText.Length;
                 ++index)
            {
                if (newText[index] != oldText[oldIndex + (index - anchorIndex)])
                    break;
                ++matchLength;
            }

            // remember the best match
            if (matchLength > bestLength)
            {
                bestIndex = anchorIndex + 1;
                bestLength = matchLength;
            }

            // advance to the next occurrence of the anchor character
            anchorIndex = newText.IndexOf(anchor, anchorIndex + 1);
        }

        // return the index of the best match.  If none found, put the cursor at the end
        return bestIndex < 0 ? newText.Length : bestIndex;
    }

    private static void OnTextWrappingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBox) ((TextBox)d).OnTextWrappingChanged();
    }

    private void SetScrollViewerMinMaxHeight()
    {
        if (RenderScope == null) return;

        if (ReadLocalValue(HeightProperty) != DependencyProperty.UnsetValue ||
            ReadLocalValue(MaxHeightProperty) != DependencyProperty.UnsetValue ||
            ReadLocalValue(MinHeightProperty) != DependencyProperty.UnsetValue)
        {
            // scrub ScrollViewer's min/max height if any height values are set on TextBox
            ScrollViewer.ClearValue(MinHeightProperty);
            ScrollViewer.ClearValue(MaxHeightProperty);
            return;
        }

        var chrome = ScrollViewer.ActualHeight - ViewportHeight;
        var lineHeight = GetLineHeight();
        var value = chrome + lineHeight * MinLines;

        if (MinLines > 1 && ScrollViewer.MinHeight != value) ScrollViewer.MinHeight = value;

        value = chrome + lineHeight * MaxLines;

        if (MaxLines < int.MaxValue && ScrollViewer.MaxHeight != value) ScrollViewer.MaxHeight = value;
    }


    private void SetRenderScopeMinMaxHeight()
    {
        if (RenderScope == null) return;

        if (ReadLocalValue(HeightProperty) != DependencyProperty.UnsetValue ||
            ReadLocalValue(MaxHeightProperty) != DependencyProperty.UnsetValue ||
            ReadLocalValue(MinHeightProperty) != DependencyProperty.UnsetValue)
        {
            RenderScope.ClearValue(MinHeightProperty);
            RenderScope.ClearValue(MaxHeightProperty);
        }
        else
        {
            var lineHeight = GetLineHeight();
            var value = lineHeight * MinLines;

            if (MinLines > 1 && RenderScope.MinHeight != value) RenderScope.MinHeight = value;

            value = lineHeight * MaxLines;

            if (MaxLines < int.MaxValue && RenderScope.MaxHeight != value) RenderScope.MaxHeight = value;
        }
    }

    //
    // Called by MeasureOverride to get the height of one line of text in the current font.
    //
    private double GetLineHeight()
    {
#if WPF_XPLAT
        return GetVeloraLayout().LineHeight;
#else
        // change Text height based on line size
        FontFamily fontFamily = (FontFamily)this.GetValue(FontFamilyProperty);
        double fontSize = (double)this.GetValue(TextElement.FontSizeProperty);

        // If Ps Task 25254 is completed (not likely in V1), LineStackingStrategy
        // won't be constant and we'll need to call some sort of CalcLineAdvance method.
        double lineHeight;

        if (TextOptions.GetTextFormattingMode(this) == TextFormattingMode.Ideal)
        {
            lineHeight = fontFamily.LineSpacing * fontSize;
        }
        else
        {
            lineHeight = fontFamily.GetLineSpacingForDisplayMode(fontSize, GetDpi().DpiScaleY);
        }

        return lineHeight;
#endif
    }


    //
    // Only serialize Text when not using the XamlTextHostSerializer
    //
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeText(XamlDesignerSerializationManager manager)
    {
        return manager.XmlWriter == null;
    }

    //
    // Callback for command system to verify that the LineUp / LineDown commands should be enabled.
    // ScrollViewer always returns true, so we follow suit.
    //
    private static void OnQueryScrollCommand(object target, CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = true;
    }

    // Callback from the property system, after a new value is set to the TextProperty.
    // Note we cannot assume value is a string here -- it may be a DeferredTextReference.
    private static object CoerceText(DependencyObject d, object value)
    {
        if (value == null) return string.Empty;

        return value;
    }

    //  typography properties changed, no cache for this, just reset the flag
    private static void OnTypographyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textbox = (TextBox)d;

        textbox._isTypographySet = true;
    }
}