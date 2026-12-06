// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

#if OLD_AUTOMATION
[Automation(AccessibilityControlType = "Edit")]
#endif
[TemplatePart(Name = "PART_ContentHost", Type = typeof(FrameworkElement))]
public sealed class PasswordBox : Control, ITextBoxViewHost
#if OLD_AUTOMATION
    , IAutomationPatternProvider, IAutomationPropertyProvider
#endif
{
    static PasswordBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(typeof(PasswordBox)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(PasswordBox));

        // PasswordBox properties
        PasswordCharProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(OnPasswordCharChanged));

        // Declare listener for Padding property
        PaddingProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(OnPaddingChanged));

        // Prevent journaling
        NavigationService.NavigationServiceProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(OnParentNavigationServiceChanged));

        InputMethod.IsInputMethodEnabledProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.Inherits,
                null,
                // replace this Coerce callback with a
                // ValidateValue callback when we support VVC on override metadata
                ForceToFalse));

        // VSM
        IsEnabledProperty.OverrideMetadata(typeof(PasswordBox), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsMouseOverPropertyKey.OverrideMetadata(typeof(PasswordBox),
            new UIPropertyMetadata(OnVisualStatePropertyChanged));

        TextBoxBase.SelectionBrushProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(UpdateCaretElement));
        TextBoxBase.SelectionTextBrushProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(UpdateCaretElement));
        TextBoxBase.SelectionOpacityProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(UpdateCaretElement));
        TextBoxBase.CaretBrushProperty.OverrideMetadata(typeof(PasswordBox),
            new FrameworkPropertyMetadata(UpdateCaretElement));

        ControlsTraceLogger.AddControl(TelemetryControls.PasswordBox);
    }

    public PasswordBox()
    {
        Initialize();
    }


    public void Paste()
    {
        RoutedCommand command = ApplicationCommands.Paste;
        command.Execute(null, this);
    }

    public void SelectAll()
    {
        Selection.Select(TextContainer.Start, TextContainer.End);
    }

    public void Clear()
    {
        Password = string.Empty;
    }


    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Password
    {
        get
        {
            string password;

            using (var securePassword = SecurePassword)
            {
                var ptr = Marshal.SecureStringToBSTR(securePassword);

                try
                {
                    unsafe
                    {
                        password = new string((char*)ptr);
                    }
                }
                finally
                {
                    Marshal.ZeroFreeBSTR(ptr);
                }
            }

            return password;
        }

        set
        {
            value ??= string.Empty;

            using SecureString securePassword = new();
            for (var i = 0; i < value.Length; i++) securePassword.AppendChar(value[i]);

            SetSecurePassword(securePassword);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SecureString SecurePassword => TextContainer.GetPasswordCopy();

    public static readonly DependencyProperty PasswordCharProperty =
        DependencyProperty.RegisterAttached(
            "PasswordChar", // Property name
            typeof(char), // Property type
            typeof(PasswordBox), // Property owner
            new FrameworkPropertyMetadata('*')); // Flags

    public char PasswordChar
    {
        get => (char)GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    public static readonly DependencyProperty MaxLengthProperty =
        TextBox.MaxLengthProperty.AddOwner(typeof(PasswordBox));


    [DefaultValue(0)]
    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        TextBoxBase.SelectionBrushProperty.AddOwner(typeof(PasswordBox));

    public Brush SelectionBrush
    {
        get => (Brush)GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    public static readonly DependencyProperty SelectionTextBrushProperty =
        TextBoxBase.SelectionTextBrushProperty.AddOwner(typeof(PasswordBox));

    public Brush SelectionTextBrush
    {
        get => (Brush)GetValue(SelectionTextBrushProperty);
        set => SetValue(SelectionTextBrushProperty, value);
    }

    public static readonly DependencyProperty SelectionOpacityProperty =
        TextBoxBase.SelectionOpacityProperty.AddOwner(typeof(PasswordBox));

    public double SelectionOpacity
    {
        get => (double)GetValue(SelectionOpacityProperty);
        set => SetValue(SelectionOpacityProperty, value);
    }

    public static readonly DependencyProperty CaretBrushProperty =
        TextBoxBase.CaretBrushProperty.AddOwner(typeof(PasswordBox));

    public Brush CaretBrush
    {
        get => (Brush)GetValue(CaretBrushProperty);
        set => SetValue(CaretBrushProperty, value);
    }

    public static readonly DependencyProperty IsSelectionActiveProperty =
        TextBoxBase.IsSelectionActiveProperty.AddOwner(typeof(PasswordBox));

    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty);

    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty =
        TextBoxBase.IsInactiveSelectionHighlightEnabledProperty.AddOwner(typeof(PasswordBox));

    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty);
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }


    public static readonly RoutedEvent PasswordChangedEvent = EventManager.RegisterRoutedEvent(
        "PasswordChanged", // Event name
        RoutingStrategy.Bubble, //
        typeof(RoutedEventHandler), //
        typeof(PasswordBox)); //

    public event RoutedEventHandler PasswordChanged
    {
        add => AddHandler(PasswordChangedEvent, value);

        remove => RemoveHandler(PasswordChangedEvent, value);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else if (IsMouseOver)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateMouseOver, VisualStates.StateNormal);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        if (IsKeyboardFocused)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateFocused, VisualStates.StateUnfocused);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new PasswordBoxAutomationPeer(this);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        AttachToVisualTree();
    }

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);

        if (oldTemplate != null && newTemplate != null && oldTemplate.VisualTree != newTemplate.VisualTree)
            DetachFromVisualTree();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        //  always call base.OnPropertyChanged, otherwise Property Engine will not work.
        base.OnPropertyChanged(e);

        if (RenderScope != null)
            if (e.Property.GetMetadata(typeof(PasswordBox)) is FrameworkPropertyMetadata fmetadata)
                if (e.IsAValueChange || e.IsASubPropertyChange)
                {
                    if (fmetadata.AffectsMeasure || fmetadata.AffectsArrange ||
                        fmetadata.AffectsParentMeasure || fmetadata.AffectsParentArrange ||
                        e.Property == HorizontalContentAlignmentProperty ||
                        e.Property == VerticalContentAlignmentProperty)
                        ((TextBoxView)RenderScope).Remeasure();
                    else if (fmetadata.AffectsRender &&
                             (e.IsAValueChange || !fmetadata.SubPropertiesDoNotAffectRender))
                        ((TextBoxView)RenderScope).Rerender();
                }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled) return;

        _textEditor.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (e.Handled) return;

        _textEditor.OnKeyUp(e);
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);

        if (e.Handled) return;

        _textEditor.OnTextInput(e);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Handled) return;

        _textEditor.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (e.Handled) return;

        _textEditor.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Handled) return;

        _textEditor.OnMouseUp(e);
    }

    protected override void OnQueryCursor(QueryCursorEventArgs e)
    {
        base.OnQueryCursor(e);

        if (e.Handled) return;

        _textEditor.OnQueryCursor(e);
    }

    protected override void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        base.OnQueryContinueDrag(e);

        if (e.Handled) return;

        _textEditor.OnQueryContinueDrag(e);
    }

    protected override void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
        base.OnGiveFeedback(e);

        if (e.Handled) return;

        _textEditor.OnGiveFeedback(e);
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);

        if (e.Handled) return;

        _textEditor.OnDragEnter(e);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);

        if (e.Handled) return;

        _textEditor.OnDragOver(e);
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);

        if (e.Handled) return;

        _textEditor.OnDragLeave(e);
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);

        if (e.Handled) return;

        _textEditor.OnDrop(e);
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);

        if (e.Handled) return;

        _textEditor.OnContextMenuOpening(e);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);

        if (e.Handled) return;

        _textEditor.OnGotKeyboardFocus(e);
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);

        if (e.Handled) return;

        _textEditor.OnLostKeyboardFocus(e);
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (e.Handled) return;

        _textEditor.OnLostFocus(e);
    }


    // A TextContainer covering the PasswordBox's inner content.
    internal PasswordTextContainer TextContainer { get; private set; }

    internal FrameworkElement RenderScope => _renderScope;

    internal ScrollViewer ScrollViewer
    {
        get
        {
            if (_scrollViewer == null)
                if (_textEditor != null)
                    _scrollViewer = _textEditor._Scroller as ScrollViewer;

            return _scrollViewer;
        }
    }

    // ITextContainer holding the Control content.
    ITextContainer ITextBoxViewHost.TextContainer => TextContainer;

    // Set true when typography property values are all default values.
    bool ITextBoxViewHost.IsTypographyDefaultValue => true;


    // Worker for the ctors, initializes a new PasswordBox instance.
    private void Initialize()
    {
        // Register static editing command handlers.
        // This only has an effect that first time we make the call.
        // We don't use the static ctor because there are cases
        // where another control will want to alias our properties
        // but doesn't need this overhead.
        TextEditor.RegisterCommandHandlers(typeof(PasswordBox), /*acceptsRichContent:*/false, /*readOnly*/
            false, /*registerEventListeners*/false);

        // Create TextContainer
        InitializeTextContainer(new PasswordTextContainer(this));

        // PasswordBox only accepts plain text, so change TextEditor's default to that.
        _textEditor.AcceptsRichContent = false;

        // PasswordBox does not accepts tabs.
        _textEditor.AcceptsTab = false;
    }

    // Attaches this control to a new TextContainer.
    private void InitializeTextContainer(PasswordTextContainer textContainer)
    {
        Invariant.Assert(textContainer != null);

        // Uninitialize previous TextEditor
        if (TextContainer != null)
        {
            Invariant.Assert(_textEditor != null);
            Invariant.Assert(_textEditor.TextContainer == TextContainer);

            // Detach existing editor from VisualTree
            DetachFromVisualTree();

            // Discard TextEditor - must release text container
            _textEditor.OnDetach();
        }

        // Save text container
        TextContainer = textContainer;

        // Use static class handler
        ((ITextContainer)TextContainer).Changed += OnTextContainerChanged;

        // Create a text editor, initialize undo manager for it, and link it to text container
        _textEditor = new TextEditor(TextContainer, this, true);
    }

    // Disable IME input unconditionally.  We really can't support
    // IMEs in this control, because PasswordTextContainer doesn't
    // round-trip content, which breaks the cicero contract.
    // Additionally, from a UI standpoint, we don't want to break
    // user expectations by allowing IME input.  IMEs do cool things
    // like learn from user corrections, so the same keystroke sequence
    // might produce different text over time.
    private static object ForceToFalse(DependencyObject d, object value)
    {
        return BooleanBoxes.FalseBox;
    }

    private static void OnPasswordCharChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var passwordBox = (PasswordBox)d;

        // Force a layout refresh to display the new char.
        passwordBox._renderScope?.InvalidateMeasure();
    }

    private void OnTextContainerChanged(object sender, TextContainerChangedEventArgs e)
    {
        // If only properties on the text changed, don't fire a content change event.
        // This can happen even in a plain text TextBox if we switch logical trees.
        if (!e.HasContentAddedOrRemoved) return;

        RaiseEvent(new RoutedEventArgs(PasswordChangedEvent));
    }

    private void SetRenderScopeToContentHost(TextBoxView renderScope)
    {
        // Clear the content host from previous render scope (if any)
        ClearContentHost();

        // Find ContentHostTemplateName in the style
        _passwordBoxContentHost = GetTemplateChild(ContentHostTemplateName) as FrameworkElement;

        // Note that we allow ContentHostTemplateName to be optional.
        // This simplifies toolability of our control styling.
        // When the ContentHostTemplateName is not found or incorrect
        // PasswordBox goes into disabled state, but does not throw.

        // Add renderScope as a child of ContentHostTemplateName
        _renderScope = renderScope;
        if (_passwordBoxContentHost is ScrollViewer scrollViewer)
        {
            if (scrollViewer.Content != null)
                throw new NotSupportedException(SR.TextBoxScrollViewerMarkedAsTextBoxContentMustHaveNoContent);

            scrollViewer.Content = _renderScope;
        }
        else if (_passwordBoxContentHost is Decorator decorator)
        {
            if (decorator.Child != null)
                throw new NotSupportedException(SR.TextBoxDecoratorMarkedAsTextBoxContentMustHaveNoContent);

            decorator.Child = _renderScope; // this may replace old render scope in case of upgrade scenario in TextBox
        }
        else
        {
            // When we implement TextContainer setting via TextView interface
            // all text containing element will become allowed here.
            _renderScope = null;

            // Explicitly not throwing an exception here when content host = null
            // -- designers need us to support no content scenarios
            if (_passwordBoxContentHost != null)
            {
                _passwordBoxContentHost = null;
                //  Remove the exception
                throw new NotSupportedException(SR.PasswordBoxInvalidTextContainer);
            }
        }

        // Attach render scope to TextEditor
        InitializeRenderScope();

        FrameworkElement element = _renderScope;
        while (element != this && element != null) // checking both just to be safe
        {
            if (element is Border) _border = (Border)element;
            element = element.Parent as FrameworkElement;
        }
    }

    private void ClearContentHost()
    {
        // Detach render scope from TextEditor
        UninitializeRenderScope();

        // Render scope has been created by us,
        // so we need to extract if from visual tree.
        if (_passwordBoxContentHost is ScrollViewer)
            ((ScrollViewer)_passwordBoxContentHost).Content = null;
        else if (_passwordBoxContentHost is Decorator)
            ((Decorator)_passwordBoxContentHost).Child = null;
        else
            Invariant.Assert(_passwordBoxContentHost == null, "_passwordBoxContentHost must be null here");

        _passwordBoxContentHost = null;
    }

    // Initializes a new render scope.
    private void InitializeRenderScope()
    {
        if (_renderScope == null) return;

        // Attach the renderScope to TextEditor as its ITextView member.
        var textview = TextEditor.GetTextView(_renderScope);
        _textEditor.TextView = textview;
        TextContainer.TextView = textview;

        ScrollViewer?.CanContentScroll = true;
    }

    // Uninitializes a render scope and clears this control's reference.
    private void UninitializeRenderScope()
    {
        // Clear TextView property in TextEditor
        _textEditor.TextView = null;
    }

    // Resets the selection to the start of the content.
    // Called after non-TOM changes to the content, like
    // set_Text
    private void ResetSelection()
    {
        Select(0, 0);

        ScrollViewer?.ScrollToHome();
    }

    private void Select(int start, int length)
    {
        ITextPointer selectionStart;
        ITextPointer selectionEnd;

        //             VerifyAccess();
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        // Identify new selection start position
        selectionStart = TextContainer.Start.CreatePointer();
        while (start-- > 0 && selectionStart.MoveToNextInsertionPosition(LogicalDirection.Forward))
        {
        }

        // Identify new selection end position
        selectionEnd = selectionStart.CreatePointer();
        while (length-- > 0 && selectionEnd.MoveToNextInsertionPosition(LogicalDirection.Forward))
        {
        }

        Selection.Select(selectionStart, selectionEnd);
    }

    private static void OnPaddingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var passwordBox = (PasswordBox)d;

        if (passwordBox.ScrollViewer != null)
        {
            // translate this change into inner property set on ScrollViewer
            var padding = passwordBox.GetValue(PaddingProperty);
            if (padding is Thickness)
                passwordBox.ScrollViewer.Padding = (Thickness)padding;
            else
                passwordBox.ScrollViewer.ClearValue(PaddingProperty);
        }
    }

    // Set up listener for Navigating event
    private static void OnParentNavigationServiceChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
    {
        var passwordBox = (PasswordBox)o;
        var navService = NavigationService.GetNavigationService(o);
        passwordBox._navigationService?.Navigating -= passwordBox.OnNavigating;

        if (navService != null)
        {
            navService.Navigating += passwordBox.OnNavigating;
            passwordBox._navigationService = navService;
        }
        else
        {
            passwordBox._navigationService = null;
        }
    }

    // Clear password on navigation to prevent journaling.
    private void OnNavigating(object sender, NavigatingCancelEventArgs e)
    {
        Password = string.Empty;
    }

    private void AttachToVisualTree()
    {
        DetachFromVisualTree();

        // Walk the visual tree to find our Text element
        SetRenderScopeToContentHost(new TextBoxView(this));

        // Attach scroll handler to the new scroll viewer
        // Note that this.ScrollViewer will walk the tree from current TextEditor's render scope up to its ui scope.
        if (ScrollViewer != null)
        {
            ScrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
            ScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            ScrollViewer.Focusable = false;

            if (ScrollViewer.Background == null)
                // prevent hit-testing through padding
                ScrollViewer.Background = Brushes.Transparent;
            OnPaddingChanged(this, new DependencyPropertyChangedEventArgs());
        }

        // Set border properties
        _border?.Style = null;
    }

    private void DetachFromVisualTree()
    {
        _textEditor?.Selection.DetachFromVisualTree();

        // Invalidate our cached copy of scroll viewer.
        _scrollViewer = null;
        _border = null;

        ClearContentHost();
    }

    private void SetSecurePassword(SecureString value)
    {
        TextContainer.BeginChange();
        try
        {
            TextContainer.SetPassword(value);
            ResetSelection();
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    private static void UpdateCaretElement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var passwordBox = (PasswordBox)d;

        if (passwordBox.Selection != null)
        {
            var caretElement = passwordBox.Selection.CaretElement;
            if (caretElement != null)
            {
                if (e.Property == CaretBrushProperty)
                    caretElement.UpdateCaretBrush(TextSelection.GetCaretBrush(passwordBox.Selection.TextEditor));

                caretElement.InvalidateVisual();
            }


            // If the TextBox is rendering its own selection we need to invalidate arrange here
            // in order to ensure the selection is updated.
            var textBoxView = passwordBox?.RenderScope as TextBoxView;

            if ((textBoxView as ITextView)?.RendersOwnSelection == true) textBoxView.InvalidateArrange();
        }
    }


    private ITextSelection Selection => _textEditor.Selection;


    // TextEditor working in this control instance
    private TextEditor _textEditor;

    // Backing store for the control's content.

    // Encapsulated control that renders our TextContainer.
    private TextBoxView _renderScope;

    // ScrollViewer
    private ScrollViewer _scrollViewer;

    // Border
    private Border _border;

    // An element marked as ContentHostTemplateName which we assign our _renderScope as a child.
    private FrameworkElement _passwordBoxContentHost;

    // Default size for the control.
    private const int _defaultWidth = 100;
    private const int _defaultHeight = 20;

    // Part name used in the style. The class TemplatePartAttribute should use the same name
    private const string ContentHostTemplateName = "PART_ContentHost";


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static readonly DependencyObjectType _dType;

    private NavigationService _navigationService;
}