// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
// TextEditor
// MouseButtonEventArgs

// Undo

// VisualTreeHelper

//
// Description: The base class for TextBox and RichTextBox.
//

namespace System.Windows.Controls.Primitives;

[Localizability(LocalizationCategory.Text)]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(FrameworkElement))]
public abstract class TextBoxBase : Control
{
    static TextBoxBase()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBoxBase),
            new FrameworkPropertyMetadata(typeof(TextBoxBase)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(TextBoxBase));

        // Declaree listener for Padding property
        PaddingProperty.OverrideMetadata(typeof(TextBoxBase),
            new FrameworkPropertyMetadata(OnScrollViewerPropertyChanged));

        // Listner for InputMethod enabled/disabled property
        // TextEditor needs to set the document manager focus.
        InputMethod.IsInputMethodEnabledProperty.OverrideMetadata(typeof(TextBoxBase),
            new FrameworkPropertyMetadata(OnInputMethodEnabledPropertyChanged));

        IsEnabledProperty.OverrideMetadata(typeof(TextBoxBase), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsMouseOverPropertyKey.OverrideMetadata(typeof(TextBoxBase),
            new UIPropertyMetadata(OnVisualStatePropertyChanged));
    }

    internal TextBoxBase()
    {
        // Subclass is expected to do three things:
        // a) Register class command handlers
        // b) create TextContainer and call InitializeTextContainer
        // c) configure TextEditor by setting appropriate properties
        CoerceValue(HorizontalScrollBarVisibilityProperty);
    }


    public void AppendText(string textData)
    {
        if (textData == null) return;

        TextRange range = new(TextContainer.End, TextContainer.End)
        {
            Text = textData // Note that in RichTextBox this assignment will convert NewLines into Paragraphs
        };
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        AttachToVisualTree();
    }

    public void Copy()
    {
        TextEditorCopyPaste.Copy(TextEditor, false);
    }

    public void Cut()
    {
        TextEditorCopyPaste.Cut(TextEditor, false);
    }

    public void Paste()
    {
        TextEditorCopyPaste.Paste(TextEditor);
    }

    public void SelectAll()
    {
        using (TextSelectionInternal.DeclareChangeBlock())
        {
            TextSelectionInternal.Select(TextContainer.Start, TextContainer.End);
        }
    }

    public void LineLeft()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.LineLeft();
        }
    }

    public void LineRight()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.LineRight();
        }
    }

    public void PageLeft()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.PageLeft();
        }
    }

    public void PageRight()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.PageRight();
        }
    }

    public void LineUp()
    {
        UpdateLayout();
        DoLineUp();
    }

    public void LineDown()
    {
        UpdateLayout();
        DoLineDown();
    }

    public void PageUp()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.PageUp();
        }
    }

    public void PageDown()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.PageDown();
        }
    }

    public void ScrollToHome()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.ScrollToHome();
        }
    }

    public void ScrollToEnd()
    {
        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.ScrollToEnd();
        }
    }

    public void ScrollToHorizontalOffset(double offset)
    {
        if (double.IsNaN(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.ScrollToHorizontalOffset(offset);
        }
    }

    public void ScrollToVerticalOffset(double offset)
    {
        if (double.IsNaN(offset)) throw new ArgumentOutOfRangeException(nameof(offset));

        if (ScrollViewer != null)
        {
            UpdateLayout();
            ScrollViewer.ScrollToVerticalOffset(offset);
        }
    }

    public bool Undo()
    {
        var undoManager = UndoManager.GetUndoManager(this);
        if (undoManager != null && undoManager.UndoCount > undoManager.MinUndoStackCount)
        {
            TextEditor.Undo();
            return true;
        }

        return false;
    }

    public bool Redo()
    {
        var undoManager = UndoManager.GetUndoManager(this);
        if (undoManager != null && undoManager.RedoCount > 0)
        {
            TextEditor.Redo();
            return true;
        }

        return false;
    }

    public void LockCurrentUndoUnit()
    {
        var undoManager = UndoManager.GetUndoManager(this);
        if (undoManager != null)
        {
            // find the deepest open unit, and lock the last unit added to it
            var openedUnit = undoManager.OpenedUnit;
            if (openedUnit != null)
            {
                while (openedUnit.OpenedUnit != null) openedUnit = openedUnit.OpenedUnit;
                if (openedUnit.LastUnit is IParentUndoUnit) openedUnit.OnNextAdd();
            }
            else if (undoManager.LastUnit is IParentUndoUnit)
            {
                ((IParentUndoUnit)undoManager.LastUnit)
                    .OnNextAdd(); // Should IParentUndoUnit have a Lock() instead, now that Undo is internal?
            }
        }
    }

    //.........................................................
    //
    //  Change Notifications
    //
    //.........................................................

    public void BeginChange()
    {
        TextEditor.Selection.BeginChange();
    }

    public void EndChange()
    {
        if (TextEditor.Selection.ChangeBlockLevel == 0)
            throw new InvalidOperationException(SR.TextBoxBase_UnmatchedEndChange);

        TextEditor.Selection.EndChange();
    }

    public IDisposable DeclareChangeBlock()
    {
        return TextEditor.Selection.DeclareChangeBlock();
    }


    public static readonly DependencyProperty IsReadOnlyProperty =
        TextEditor.IsReadOnlyProperty.AddOwner(
            typeof(TextBoxBase),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.Inherits,
                OnVisualStatePropertyChanged));

    public bool IsReadOnly
    {
        get => (bool)GetValue(TextEditor.IsReadOnlyProperty);
        set => SetValue(TextEditor.IsReadOnlyProperty, value);
    }

    public static readonly DependencyProperty IsReadOnlyCaretVisibleProperty =
        DependencyProperty.Register("IsReadOnlyCaretVisible",
            typeof(bool),
            typeof(TextBoxBase),
            new FrameworkPropertyMetadata(false, OnIsReadOnlyCaretVisiblePropertyChanged));

    public bool IsReadOnlyCaretVisible
    {
        get => (bool)GetValue(IsReadOnlyCaretVisibleProperty);
        set => SetValue(IsReadOnlyCaretVisibleProperty, value);
    }

    public static readonly DependencyProperty AcceptsReturnProperty =
        KeyboardNavigation.AcceptsReturnProperty.AddOwner(typeof(TextBoxBase));

    public bool AcceptsReturn
    {
        get => (bool)GetValue(AcceptsReturnProperty);
        set => SetValue(AcceptsReturnProperty, value);
    }

    public static readonly DependencyProperty AcceptsTabProperty =
        DependencyProperty.Register(
            "AcceptsTab", // Property name
            typeof(bool), // Property type
            typeof(TextBoxBase), // Property owner
            new FrameworkPropertyMetadata(false /*default value*/));

    public bool AcceptsTab
    {
        get => (bool)GetValue(AcceptsTabProperty);
        set => SetValue(AcceptsTabProperty, value);
    }

    public SpellCheck SpellCheck => new(this);

    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty =
        ScrollViewer.HorizontalScrollBarVisibilityProperty.AddOwner(
            typeof(TextBoxBase),
            new FrameworkPropertyMetadata(
                ScrollBarVisibility.Hidden,
                OnScrollViewerPropertyChanged)); // PropertyChangedCallback

    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty =
        ScrollViewer.VerticalScrollBarVisibilityProperty.AddOwner(
            typeof(TextBoxBase),
            new FrameworkPropertyMetadata(ScrollBarVisibility.Hidden,
                OnScrollViewerPropertyChanged));

    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    public double ExtentWidth => ScrollViewer != null ? ScrollViewer.ExtentWidth : 0.0;

    public double ExtentHeight => ScrollViewer != null ? ScrollViewer.ExtentHeight : 0.0;

    public double ViewportWidth => ScrollViewer != null ? ScrollViewer.ViewportWidth : 0.0;

    public double ViewportHeight => ScrollViewer != null ? ScrollViewer.ViewportHeight : 0.0;


    public double HorizontalOffset => ScrollViewer != null ? ScrollViewer.HorizontalOffset : 0.0;

    public double VerticalOffset => ScrollViewer != null ? ScrollViewer.VerticalOffset : 0.0;

    public bool CanUndo
    {
        get
        {
            UndoManager undoManager;

            undoManager = UndoManager.GetUndoManager(this);
            if (undoManager != null && PendingUndoAction != UndoAction.Clear &&
                (undoManager.UndoCount > undoManager.MinUndoStackCount ||
                 (undoManager.State != UndoState.Undo && PendingUndoAction == UndoAction.Create)))
                return true;

            return false;
        }
    }

    public bool CanRedo
    {
        get
        {
            UndoManager undoManager;

            undoManager = UndoManager.GetUndoManager(this);
            if (undoManager != null && PendingUndoAction != UndoAction.Clear &&
                (undoManager.RedoCount > 0 ||
                 (undoManager.State == UndoState.Undo && PendingUndoAction == UndoAction.Create)))
                return true;

            return false;
        }
    }

    public static readonly DependencyProperty IsUndoEnabledProperty =
        DependencyProperty.Register("IsUndoEnabled", typeof(bool), typeof(TextBoxBase),
            new FrameworkPropertyMetadata(true, OnIsUndoEnabledChanged));

    public bool IsUndoEnabled
    {
        get => (bool)GetValue(IsUndoEnabledProperty);

        set => SetValue(IsUndoEnabledProperty, value);
    }

    public static readonly DependencyProperty UndoLimitProperty =
        DependencyProperty.Register("UndoLimit", typeof(int), typeof(TextBoxBase),
            new FrameworkPropertyMetadata(UndoManager.UndoLimitDefaultValue, OnUndoLimitChanged),
            UndoLimitValidateValue);

    public int UndoLimit
    {
        get => (int)GetValue(UndoLimitProperty);

        set => SetValue(UndoLimitProperty, value);
    }

    public static readonly DependencyProperty AutoWordSelectionProperty =
        DependencyProperty.Register(
            "AutoWordSelection", // Property name
            typeof(bool), // Property type
            typeof(TextBoxBase), // Property owner
            new FrameworkPropertyMetadata(false));

    public bool AutoWordSelection
    {
        get => (bool)GetValue(AutoWordSelectionProperty);

        set => SetValue(AutoWordSelectionProperty, value);
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register("SelectionBrush", typeof(Brush), typeof(TextBoxBase),
            new FrameworkPropertyMetadata(GetDefaultSelectionBrush(), UpdateCaretElement));

    public Brush SelectionBrush
    {
        get => (Brush)GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    public static readonly DependencyProperty SelectionTextBrushProperty =
        DependencyProperty.Register("SelectionTextBrush", typeof(Brush), typeof(TextBoxBase),
            new FrameworkPropertyMetadata(GetDefaultSelectionTextBrush(), UpdateCaretElement));

    public Brush SelectionTextBrush
    {
        get => (Brush)GetValue(SelectionTextBrushProperty);
        set => SetValue(SelectionTextBrushProperty, value);
    }

    internal const double AdornerSelectionOpacityDefaultValue = 0.4;
    internal const double NonAdornerSelectionOpacityDefaultValue = 1;

    private static readonly double SelectionOpacityDefaultValue =
        FrameworkAppContextSwitches.UseAdornerForTextboxSelectionRendering
            ? AdornerSelectionOpacityDefaultValue
            : NonAdornerSelectionOpacityDefaultValue;

    public static readonly DependencyProperty SelectionOpacityProperty =
        DependencyProperty.Register("SelectionOpacity", typeof(double), typeof(TextBoxBase),
            new FrameworkPropertyMetadata(SelectionOpacityDefaultValue,
                UpdateCaretElement));

    public double SelectionOpacity
    {
        get => (double)GetValue(SelectionOpacityProperty);
        set => SetValue(SelectionOpacityProperty, value);
    }

    public static readonly DependencyProperty CaretBrushProperty =
        DependencyProperty.Register("CaretBrush", typeof(Brush), typeof(TextBoxBase),
            new FrameworkPropertyMetadata(null, UpdateCaretElement));

    public Brush CaretBrush
    {
        get => (Brush)GetValue(CaretBrushProperty);
        set => SetValue(CaretBrushProperty, value);
    }

    internal static readonly DependencyPropertyKey IsSelectionActivePropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "IsSelectionActive",
            typeof(bool),
            typeof(TextBoxBase),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsSelectionActiveProperty =
        IsSelectionActivePropertyKey.DependencyProperty;

    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty);

    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty =
        DependencyProperty.Register("IsInactiveSelectionHighlightEnabled", typeof(bool), typeof(TextBoxBase));

    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty);
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }


    public static readonly RoutedEvent TextChangedEvent = EventManager.RegisterRoutedEvent(
        "TextChanged", // Event name
        RoutingStrategy.Bubble, //
        typeof(TextChangedEventHandler), //
        typeof(TextBoxBase)); //

    public event TextChangedEventHandler TextChanged
    {
        add => AddHandler(TextChangedEvent, value);

        remove => RemoveHandler(TextChangedEvent, value);
    }

    public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
        "SelectionChanged", // Event name
        RoutingStrategy.Bubble, //
        typeof(RoutedEventHandler), //
        typeof(TextBoxBase)); //

    public event RoutedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);

        remove => RemoveHandler(SelectionChangedEvent, value);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // See ButtonBase.ChangeVisualState.
        // This method should be exactly like it, except we have a ReadOnly state instead of Pressed
        if (!IsEnabled)
            VisualStateManager.GoToState(this, VisualStates.StateDisabled, useTransitions);
        else if (IsReadOnly)
            VisualStateManager.GoToState(this, VisualStates.StateReadOnly, useTransitions);
        else if (IsMouseOver)
            VisualStateManager.GoToState(this, VisualStates.StateMouseOver, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        if (IsKeyboardFocused)
            VisualStateManager.GoToState(this, VisualStates.StateFocused, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected virtual void OnTextChanged(TextChangedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnSelectionChanged(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);

        if (oldTemplate != null && newTemplate != null && oldTemplate.VisualTree != newTemplate.VisualTree)
            DetachFromVisualTree();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (ScrollViewer != null)
            // Only raise the event on ScrollViewer if we're actually going to scroll
            if ((e.Delta > 0 && VerticalOffset != 0) /* scrolling up */ ||
                (e.Delta < 0 && VerticalOffset < ScrollViewer.ScrollableHeight) /* scrolling down */)
            {
                Invariant.Assert(RenderScope is IScrollInfo);
                if (e.Delta > 0)
                    ((IScrollInfo)RenderScope).MouseWheelUp();
                else
                    ((IScrollInfo)RenderScope).MouseWheelDown();
                e.Handled = true;
            }

        base.OnMouseWheel(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (e.Handled)
        {
        }

#if !WPF_XPLAT
        _textEditor?.OnPreviewKeyDown(e);
#endif
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled) return;

#if WPF_XPLAT
        VeloraOnKeyDown(e);
#else
        _textEditor?.OnKeyDown(e);
#endif
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (e.Handled)
        {
        }

#if !WPF_XPLAT
        _textEditor?.OnKeyUp(e);
#endif
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);

        if (e.Handled) return;

#if WPF_XPLAT
        VeloraOnTextInput(e);
#else
        _textEditor?.OnTextInput(e);
#endif
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Handled) return;

#if WPF_XPLAT
        VeloraOnMouseDown(e);
#else
        _textEditor?.OnMouseDown(e);
#endif
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (e.Handled)
        {
        }

#if !WPF_XPLAT
        _textEditor?.OnMouseMove(e);
#endif
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Handled) return;

        TextEditor?.OnMouseUp(e);
    }

    protected override void OnQueryCursor(QueryCursorEventArgs e)
    {
        base.OnQueryCursor(e);

        if (e.Handled) return;

        TextEditor?.OnQueryCursor(e);
    }

    protected override void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        base.OnQueryContinueDrag(e);

        if (e.Handled) return;

        TextEditor?.OnQueryContinueDrag(e);
    }

    protected override void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
        base.OnGiveFeedback(e);

        if (e.Handled) return;

        TextEditor?.OnGiveFeedback(e);
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);

        if (e.Handled) return;

        TextEditor?.OnDragEnter(e);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);

        if (e.Handled) return;

        TextEditor?.OnDragOver(e);
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);

        if (e.Handled) return;

        TextEditor?.OnDragLeave(e);
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);

        if (e.Handled) return;

        TextEditor?.OnDrop(e);
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);

        if (e.Handled) return;

        TextEditor?.OnContextMenuOpening(e);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);

        if (e.Handled) return;

#if WPF_XPLAT
        VeloraOnGotKeyboardFocus(e);
#else
        _textEditor?.OnGotKeyboardFocus(e);
#endif
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);

        if (e.Handled) return;

#if WPF_XPLAT
        VeloraOnLostKeyboardFocus(e);
#else
        _textEditor?.OnLostKeyboardFocus(e);
#endif
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (e.Handled) return;

        TextEditor?.OnLostFocus(e);
    }

    // Allocates the initial render scope for this control.
    internal abstract FrameworkElement CreateRenderScope();

#if WPF_XPLAT
    internal virtual void VeloraOnKeyDown(KeyEventArgs e)
    {
    }

    internal virtual void VeloraOnTextInput(TextCompositionEventArgs e)
    {
    }

    internal virtual void VeloraOnMouseDown(MouseButtonEventArgs e)
    {
    }

    internal virtual void VeloraOnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    internal virtual void VeloraOnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }
#endif

    internal virtual void OnTextContainerChanged(object sender, TextContainerChangedEventArgs e)
    {
        // If only properties on the text changed, don't fire a content change event.
        // This can happen even in a plain text TextBox if we switch logical trees.
        if (!e.HasContentAddedOrRemoved && !e.HasLocalPropertyValueChange) return;

        var undoManager = UndoManager.GetUndoManager(this);

        UndoAction undoAction;
        if (undoManager != null) // Will be null for controls like PasswordBox that don't use undo.
        {
            if (TextEditor.UndoState == UndoState.Redo)
                undoAction = UndoAction.Redo;
            else if (TextEditor.UndoState == UndoState.Undo)
                undoAction = UndoAction.Undo;
            else if (undoManager.OpenedUnit == null)
                undoAction = UndoAction.Clear;
            else if (undoManager.LastReopenedUnit == undoManager.OpenedUnit)
                undoAction = UndoAction.Merge;
            else
                undoAction = UndoAction.Create;
        }
        else
        {
            undoAction = UndoAction.Create;
        }

        // The undo stack hasn't yet been modified by this change, so CanUndo will not
        // necessarily yield the correct result if queried during the TextChange event.
        // Store the undo action in the uiScope, so CanUndo can
        // reference it to provide the correct result.
        PendingUndoAction = undoAction;
        try
        {
            OnTextChanged(new TextChangedEventArgs(TextChangedEvent, undoAction,
                new ReadOnlyCollection<TextChange>(e.Changes.Values)));
        }
        finally
        {
            PendingUndoAction = UndoAction.None;
        }
    }


    // Attaches this control to a new TextContainer.
    internal void InitializeTextContainer(TextContainer textContainer)
    {
        Invariant.Assert(textContainer != null);
        Invariant.Assert(textContainer.TextSelection == null);

        // Uninitialize previous TextEditor
        if (TextContainer != null)
        {
            Invariant.Assert(TextEditor != null);
            Invariant.Assert(TextEditor.TextContainer == TextContainer);
            Invariant.Assert(TextEditor.TextContainer.TextSelection == TextEditor.Selection);

            // Detach existing editor from VisualTree
            DetachFromVisualTree();

            // Discard TextEditor - must release text container
            TextEditor.OnDetach();
        }

        // Save text container
        TextContainer = textContainer;
        TextContainer.Changed += OnTextContainerChanged;

        // Create a text editor, initialize undo manager for it, and link it to text container
        TextEditor = new TextEditor(TextContainer, this, true);
        TextEditor.Selection.Changed += OnSelectionChangedInternal;

        // Init a default undo limit.
        var undoManager = UndoManager.GetUndoManager(this);
        undoManager?.UndoLimit = UndoLimit;

        // Delay raising automation events until the automation subsystem is activated by a client.
        // ISSUE-2005/01/23-vsmirnov - Adding an event listener to AutomationProvider apparently
        // causes memory leaks because TextBoxBase is never released. I comment it out for now just
        // to fix the build break (perf DRT failure). Need to find a right fix later.
        // AutomationProvider.Activated += new AutomationActivatedEventHandler(OnAutomationActivated);
    }

    internal TextPointer GetTextPositionFromPointInternal(Point point, bool snapToText)
    {
        TextPointer position;

        // Transform to content coordinates.
        var transform = TransformToDescendant(RenderScope);

        transform?.TryTransform(point, out point);

        if (TextEditor.GetTextView(RenderScope).Validate(point))
            position = (TextPointer)TextEditor.GetTextView(RenderScope).GetTextPositionFromPoint(point, snapToText);
        else
            position = snapToText ? TextContainer.Start : null;

        return position;
    }

    internal bool GetRectangleFromTextPosition(TextPointer position, out Rect rect)
    {
        Point offset;

        ArgumentNullException.ThrowIfNull(position);

        // Validate layout information on TextView
        if (TextEditor.GetTextView(RenderScope).Validate(position))
        {
            // Get the rect in local content coordinates.
            rect = TextEditor.GetTextView(RenderScope).GetRectangleFromTextPosition(position);

            // Transform to RichTextBox control coordinates.
            offset = new Point(0, 0);
            var transform = TransformToDescendant(RenderScope);
            transform?.TryTransform(offset, out offset);
            rect.X -= offset.X;
            rect.Y -= offset.Y;
        }
        else
        {
            rect = Rect.Empty;
        }

        return rect != Rect.Empty;
    }

    internal virtual void AttachToVisualTree()
    {
        DetachFromVisualTree();

        // Walk the visual tree to find our Text element
        SetRenderScopeToContentHost();

        // Set properties on ScrollViewer
        // Note that this.ScrollViewer will walk the tree from current TextEditor's render scope up to its ui scope.
        if (ScrollViewer != null)
        {
            ScrollViewer.ScrollChanged += OnScrollChanged;

            //  We may delete the TextEditor.PageHeightProperty and use _Scroller.ViewportHeight direction
            SetValue(TextEditor.PageHeightProperty, ScrollViewer.ViewportHeight);

            // Need to make scroll viewer non-focusable, otherwise it will eat keyboard navigation from editor
            ScrollViewer.Focusable = false;

            // Prevent mouse wheel scrolling from breaking when there's no more content in the direction of the scroll
            ScrollViewer.HandlesMouseWheelScrolling = false;

            if (ScrollViewer.Background == null)
                // prevent hit-testing through padding
                ScrollViewer.Background = Brushes.Transparent;

            OnScrollViewerPropertyChanged(this,
                new DependencyPropertyChangedEventArgs(ScrollViewer.HorizontalScrollBarVisibilityProperty,
                    null /* old value */, GetValue(HorizontalScrollBarVisibilityProperty)));
            OnScrollViewerPropertyChanged(this,
                new DependencyPropertyChangedEventArgs(ScrollViewer.VerticalScrollBarVisibilityProperty,
                    null /* old value */, GetValue(VerticalScrollBarVisibilityProperty)));
            OnScrollViewerPropertyChanged(this,
                new DependencyPropertyChangedEventArgs(PaddingProperty, null /* old value */,
                    GetValue(PaddingProperty)));
        }
        else
        {
            ClearValue(TextEditor.PageHeightProperty);
        }
    }

    // Do the work of line up.  Can be overridden by subclass to implement true line up.
    internal virtual void DoLineUp()
    {
        ScrollViewer?.LineUp();
    }

    // Do the work of line down.  Can be overridden by subclass to implement true line down.
    internal virtual void DoLineDown()
    {
        ScrollViewer?.LineDown();
    }

    internal override void AddToEventRouteCore(EventRoute route, RoutedEventArgs args)
    {
        base.AddToEventRouteCore(route, args);

        // Walk up the tree from the RenderScope to this, adding each element to the route
        Visual visual = RenderScope;
        while (visual != this && visual != null)
        {
            if (visual is UIElement) ((UIElement)visual).AddToEventRoute(route, args);
            visual = VisualTreeHelper.GetParent(visual) as Visual;
        }
    }


    internal void ChangeUndoEnabled(bool value)
    {
        // REVIEW:benwest:9/1/2005: does throwing exceptions here really work?
        // Isn't the property value already changed?  We don't want the property value
        // to change....
        if (TextSelectionInternal.ChangeBlockLevel > 0)
            throw new InvalidOperationException(SR.TextBoxBase_CantSetIsUndoEnabledInsideChangeBlock);

        var undoManager = UndoManager.GetUndoManager(this);
        if (undoManager != null)
        {
            if (!value && undoManager.IsEnabled) undoManager.Clear();
            undoManager.IsEnabled = value;
        }
    }

    internal void ChangeUndoLimit(object value)
    {
        var undoManager = UndoManager.GetUndoManager(this);
        if (undoManager != null)
        {
            if (undoManager.OpenedUnit != null)
                // the exception text isn't exactly right, but we can't
                // introduce new strings in v3.5.
                throw new InvalidOperationException(SR.TextBoxBase_CantSetIsUndoEnabledInsideChangeBlock);

            int limit;

            if (value == DependencyProperty.UnsetValue)
                limit = UndoManager.UndoLimitDefaultValue;
            else
                limit = (int)value;

            undoManager.UndoLimit = limit;
        }
    }


    internal ScrollViewer ScrollViewer
    {
        get
        {
            if (_scrollViewer == null)
            {
                if (TextEditor != null)
                    // TextEditor's _Scroller property finds a ScrollViewer found
                    // by a tree walk from the editor's render scope within ui scope.
                    _scrollViewer = TextEditor._Scroller as ScrollViewer;
#if WPF_XPLAT
                _scrollViewer ??= _textBoxContentHost as ScrollViewer;
#endif
            }

            return _scrollViewer;
        }
    }

    internal TextSelection TextSelectionInternal => (TextSelection)TextEditor.Selection;

    internal TextContainer TextContainer { get; private set; }

    internal FrameworkElement RenderScope { get; private set; }

    // Expose _pendingUndoAction for DrtEditing.exe, via reflection.
    internal UndoAction PendingUndoAction { get; set; }

    // TextEditor attached to this control.
    internal TextEditor TextEditor { get; private set; }

    // True if style has been applied to the control and
    // ContentHostTemplateName was successfully found in it.
    internal bool IsContentHostAvailable => _textBoxContentHost != null;


    private void DetachFromVisualTree()
    {
        TextEditor?.Selection.DetachFromVisualTree();

        // Detach scroll handler from old scroll viewer.
        // Note that this.ScrollViewer will walk the tree from current TextEditor's render scope up to its ui scope.
        ScrollViewer?.ScrollChanged -= OnScrollChanged;

        // Invalidate our cached copy of scroll viewer.
        _scrollViewer = null;

        ClearContentHost();
    }

    // Initializes a new render scope.
    private void InitializeRenderScope()
    {
        if (RenderScope == null) return;

        // Map the TextContainer and TextView.
#if WPF_XPLAT
        if (RenderScope is not IServiceProvider serviceProvider) return;

        var textView = (ITextView)serviceProvider.GetService(typeof(ITextView));
#else
        ITextView textView = (ITextView)((IServiceProvider)_renderScope).GetService(typeof(ITextView));
#endif

        TextContainer.TextView = textView;
        TextEditor.TextView =
            textView; // REVIEW:benwest: this is redundant!  TextEditor already has a ref to TextContainer!

        ScrollViewer?.CanContentScroll = true;
    }

    // Uninitializes a render scope and clears this control's reference.
    private void UninitializeRenderScope()
    {
        // Clear TextView property in TextEditor
        TextEditor.TextView = null;

        // Remove our content from the renderScope
        if (RenderScope is TextBoxView tbv)
        {
            tbv.RemoveTextContainerListeners();
        }
        else if (RenderScope is FlowDocumentView fdv)
        {
            fdv.Document?.Uninitialize();
            fdv.Document = null;
        }
        else
        {
            Invariant.Assert(RenderScope == null, "_renderScope must be null here");
        }
    }

    private static Brush GetDefaultSelectionBrush()
    {
        Brush selectionBrush = new SolidColorBrush(SystemColors.HighlightColor);
        selectionBrush.Freeze();
        return selectionBrush;
    }

    private static Brush GetDefaultSelectionTextBrush()
    {
        Brush selectionTextBrush = new SolidColorBrush(SystemColors.HighlightTextColor);
        selectionTextBrush.Freeze();
        return selectionTextBrush;
    }

    private static object OnPageHeightGetValue(DependencyObject d)
    {
        return ((TextBoxBase)d).ViewportHeight;
    }

    private void SetRenderScopeToContentHost()
    {
        var renderScope = CreateRenderScope();

        // Clear the content host from previous render scope (if any)
        ClearContentHost();

        // Find ContentHostTemplateName in the style
        _textBoxContentHost = GetTemplateChild(ContentHostTemplateName) as FrameworkElement;
        // Note that we allow ContentHostTemplateName to be optional.
        // This simplifies toolability of our control styling.
        // When the ContentHostTemplateName is not found or incorrect
        // TextBox goes into disabled state, but not throw.

        // Add renderScope as a child of ContentHostTemplateName
        RenderScope = renderScope;
        if (_textBoxContentHost is ScrollViewer scrollViewer)
        {
            if (scrollViewer.Content != null)
            {
                RenderScope = null;
                _textBoxContentHost = null;
                //  Do not throw exception
                throw new NotSupportedException(SR.TextBoxScrollViewerMarkedAsTextBoxContentMustHaveNoContent);
            }

            scrollViewer.Content =
                RenderScope; // this may replace old render scope in case of upgrade scenario in TextBox
        }
        else if (_textBoxContentHost is Decorator decorator)
        {
            if (decorator.Child != null)
            {
                RenderScope = null;
                _textBoxContentHost = null;
                //  Do not throw exception
                throw new NotSupportedException(SR.TextBoxDecoratorMarkedAsTextBoxContentMustHaveNoContent);
            }

            decorator.Child = RenderScope; // this may replace old render scope in case of upgrade scenario in TextBox
        }
        else
        {
            // When we implement TextContainer setting via TextView interface
            // all text containing element will become allowed here.
            RenderScope = null;

            // Explicitly not throwing an exception here when content host = null
            // -- designers need us to support no content scenarios
            if (_textBoxContentHost != null)
            {
                _textBoxContentHost = null;
                //  Remove the exception
                throw new NotSupportedException(SR.TextBoxInvalidTextContainer);
            }
        }

        // Attach render scope to TextEditor
        InitializeRenderScope();
    }

    private void ClearContentHost()
    {
        // Detach render scope from TextEditor
        UninitializeRenderScope();

        // Render scope has been created by us,
        // so we need to extract if from visual tree.
        if (_textBoxContentHost is ScrollViewer)
            ((ScrollViewer)_textBoxContentHost).Content = null;
        else if (_textBoxContentHost is Decorator)
            ((Decorator)_textBoxContentHost).Child = null;
        else
            Invariant.Assert(_textBoxContentHost == null, "_textBoxContentHost must be null here");

        _textBoxContentHost = null;
    }

    private static void OnIsReadOnlyCaretVisiblePropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var textBox = (TextBoxBase)d;
        textBox.TextSelectionInternal.UpdateCaretState(CaretScrollMethod.None);
        ((ITextSelection)textBox.TextSelectionInternal).RefreshCaret();
    }

    internal virtual void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        //  We should avoid adding per-instance handlers in TextBox
        if (e.ViewportHeightChange != 0) SetValue(TextEditor.PageHeightProperty, e.ViewportHeight);
    }

    private void OnSelectionChangedInternal(object sender, EventArgs e)
    {
#if OLD_AUTOMATION
        // It the automation subsystem is active, notify automation clients
        // about the selection change.
        if (AutomationProvider.IsActive)
        {
            RaiseSelectionChangedEvent();
        }
#endif
        OnSelectionChanged(new RoutedEventArgs(SelectionChangedEvent));
    }

#if OLD_AUTOMATION
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private void RaiseSelectionChangedEvent()
    {
        AutomationProvider.RaiseAutomationEvent(TextPatternIdentifiers.TextSelectionChangedEvent, this);
    }
#endif
    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    internal static void OnScrollViewerPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxBase textBox && textBox.ScrollViewer != null)
        {
            var value = e.NewValue;
            if (value == DependencyProperty.UnsetValue)
                textBox.ScrollViewer.ClearValue(e.Property);
            else
                textBox.ScrollViewer.SetValue(e.Property, value);
        }
    }

    // Callback for IsUndoEnabledProperty changes.
    private static void OnIsUndoEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBox = (TextBoxBase)d;
        textBox.ChangeUndoEnabled((bool)e.NewValue);
    }

    private static bool UndoLimitValidateValue(object value)
    {
        return (int)value >= -1;
    }

    // Callback for UndoLimitProperty changes.
    private static void OnUndoLimitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBox = (TextBoxBase)d;
        textBox.ChangeUndoLimit(e.NewValue);
    }

    private static void OnInputMethodEnabledPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBox = (TextBoxBase)d;

        if (textBox.TextEditor != null && textBox.TextEditor.TextStore != null)
        {
            var value = (bool)e.NewValue;
            if (value)
                if (Keyboard.FocusedElement == textBox)
                    // Call TextStore.OnGotFocus() to set up the focus dim correctly.
                    textBox.TextEditor.TextStore.OnGotFocus();
        }
    }

    private static void UpdateCaretElement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var textBoxBase = (TextBoxBase)d;

        if (textBoxBase.TextSelectionInternal != null)
        {
            var caretElement = textBoxBase.TextSelectionInternal.CaretElement;
            if (caretElement != null)
            {
                if (e.Property == CaretBrushProperty)
                    caretElement.UpdateCaretBrush(TextSelection.GetCaretBrush(textBoxBase.TextEditor));

                caretElement.InvalidateVisual();
            }


            // If the TextBox is rendering its own selection we need to invalidate arrange here
            // in order to ensure the selection is updated.
            var textBoxView = textBoxBase?.RenderScope as TextBoxView;

            if ((textBoxView as ITextView)?.RendersOwnSelection == true) textBoxView.InvalidateArrange();
        }
    }


    private static readonly DependencyObjectType _dType;

    // Text content owned by this TextBox.
    //  we could get this off _textEditor.TextContainer, it's redundant state.

    // Text editor

    // An element marked as TextBoxContentto which we assign our _renderScope as a anonymous child.
    // In case when TextBoxContent is not an anonymouse child this member is null.
    private FrameworkElement _textBoxContentHost;

    // Encapsulated control that holds/implements our TextContainer.

    // ScrollViewer
    private ScrollViewer _scrollViewer;

    // Part name used in the style. The class TemplatePartAttribute should use the same name
    internal const string ContentHostTemplateName = "PART_ContentHost";
}