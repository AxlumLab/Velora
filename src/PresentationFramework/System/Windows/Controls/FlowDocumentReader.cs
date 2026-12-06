// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.Commands;
using MS.Internal.Controls;
using MS.Internal.Documents;
using MS.Internal.KnownBoxes;
// IEnumerator
// AutomationPeer
// BindingOperations
// PlacementMode
// FlowDocument
// KeyEventArgs
// ScaleTransform, VisualTreeHelper
// IAddChild
// Invariant, DoubleUtil
// CommandHelpers
// EmptyEnumerator
// FindToolBar
// BooleanBoxes

// IJournalState

namespace System.Windows.Controls;

[TemplatePart(Name = "PART_ContentHost", Type = typeof(Decorator))]
[TemplatePart(Name = "PART_FindToolBarHost", Type = typeof(Decorator))]
[ContentProperty("Document")]
public class FlowDocumentReader : Control, IAddChild, IJournalState
{
    private const string _contentHostTemplateName = "PART_ContentHost"; // Name for ContentHost
    private const string _findToolBarHostTemplateName = "PART_FindToolBarHost"; // Name for the Find ToolBar host
    private const string _findButtonTemplateName = "FindButton"; // Name for the Find Button

    private const string KeySwitchViewingMode = "Ctrl+M";
    private const string Switch_ViewingMode = "_Switch ViewingMode";


    public static readonly DependencyProperty ViewingModeProperty =
        DependencyProperty.Register(
            "ViewingMode",
            typeof(FlowDocumentReaderViewingMode),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                FlowDocumentReaderViewingMode.Page,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                ViewingModeChanged),
            IsValidViewingMode);

    public static readonly DependencyProperty IsPageViewEnabledProperty =
        DependencyProperty.Register(
            "IsPageViewEnabled",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                ViewingModeEnabledChanged));

    public static readonly DependencyProperty IsTwoPageViewEnabledProperty =
        DependencyProperty.Register(
            "IsTwoPageViewEnabled",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                ViewingModeEnabledChanged));

    public static readonly DependencyProperty IsScrollViewEnabledProperty =
        DependencyProperty.Register(
            "IsScrollViewEnabled",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                ViewingModeEnabledChanged));

    private static readonly DependencyPropertyKey PageCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "PageCount",
            typeof(int),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(0));

    public static readonly DependencyProperty PageCountProperty = PageCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey PageNumberPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "PageNumber",
            typeof(int),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(0));

    public static readonly DependencyProperty PageNumberProperty = PageNumberPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanGoToPreviousPagePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanGoToPreviousPage",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty CanGoToPreviousPageProperty =
        CanGoToPreviousPagePropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanGoToNextPagePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanGoToNextPage",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty CanGoToNextPageProperty = CanGoToNextPagePropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsFindEnabledProperty =
        DependencyProperty.Register(
            "IsFindEnabled",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                IsFindEnabledChanged));

    public static readonly DependencyProperty IsPrintEnabledProperty =
        DependencyProperty.Register(
            "IsPrintEnabled",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                IsPrintEnabledChanged));

    public static readonly DependencyProperty DocumentProperty =
        DependencyProperty.Register(
            "Document",
            typeof(FlowDocument),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                null,
                DocumentChanged));

    public static readonly DependencyProperty ZoomProperty =
        FlowDocumentPageViewer.ZoomProperty.AddOwner(
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                100d,
                ZoomChanged,
                CoerceZoom));

    public static readonly DependencyProperty MaxZoomProperty =
        FlowDocumentPageViewer.MaxZoomProperty.AddOwner(
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                200d,
                MaxZoomChanged,
                CoerceMaxZoom));

    public static readonly DependencyProperty MinZoomProperty =
        FlowDocumentPageViewer.MinZoomProperty.AddOwner(
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(
                80d,
                MinZoomChanged));

    public static readonly DependencyProperty ZoomIncrementProperty =
        FlowDocumentPageViewer.ZoomIncrementProperty.AddOwner(
            typeof(FlowDocumentReader));

    private static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanIncreaseZoom",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

    public static readonly DependencyProperty CanIncreaseZoomProperty = CanIncreaseZoomPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanDecreaseZoom",
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

    public static readonly DependencyProperty CanDecreaseZoomProperty = CanDecreaseZoomPropertyKey.DependencyProperty;

    public static readonly DependencyProperty SelectionBrushProperty =
        TextBoxBase.SelectionBrushProperty.AddOwner(typeof(FlowDocumentReader));

    public static readonly DependencyProperty SelectionOpacityProperty =
        TextBoxBase.SelectionOpacityProperty.AddOwner(typeof(FlowDocumentReader));

    public static readonly DependencyProperty IsSelectionActiveProperty =
        TextBoxBase.IsSelectionActiveProperty.AddOwner(typeof(FlowDocumentReader));

    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty =
        TextBoxBase.IsInactiveSelectionHighlightEnabledProperty.AddOwner(typeof(FlowDocumentReader));


    public static readonly RoutedUICommand SwitchViewingModeCommand =
        new(Switch_ViewingMode, "SwitchViewingMode", typeof(FlowDocumentReader), null);

    private static readonly DependencyObjectType _dType;


    private static ComponentResourceKey _pageViewStyleKey;
    private static ComponentResourceKey _twoPageViewStyleKey;
    private static ComponentResourceKey _scrollViewStyleKey;


    private Decorator _contentHost; // Host for content viewer
    private bool _documentAsLogicalChild; // Is Document part of logical tree
    private ToggleButton _findButton; // Find toggle button
    private Decorator _findToolBarHost; // Host for FindToolBar
    private ReaderPageViewer _pageViewer; // Viewer for Page viewing mode
    private bool _printInProgress; // Whether print is currently in progress.
    private ReaderScrollViewer _scrollViewer; // Viewer for Scroll viewing mode
    private ReaderTwoPageViewer _twoPageViewer; // Viewer for TwoPage viewing mode


    static FlowDocumentReader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources),
                "PUIFlowDocumentReader")));

        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(FlowDocumentReader));

        TextBoxBase.SelectionBrushProperty.OverrideMetadata(typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(UpdateCaretElement));
        TextBoxBase.SelectionOpacityProperty.OverrideMetadata(typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(TextBoxBase.AdornerSelectionOpacityDefaultValue, UpdateCaretElement));

        CreateCommandBindings();

        EventManager.RegisterClassHandler(typeof(FlowDocumentReader), Keyboard.KeyDownEvent,
            new KeyEventHandler(KeyDownHandler), true);
    }


    public FlowDocumentReaderViewingMode ViewingMode
    {
        get => (FlowDocumentReaderViewingMode)GetValue(ViewingModeProperty);
        set => SetValue(ViewingModeProperty, value);
    }

    public TextSelection Selection
    {
        get
        {
            TextSelection result = null;
            IFlowDocumentViewer viewer;
            if (_contentHost != null)
            {
                viewer = _contentHost.Child as IFlowDocumentViewer;
                if (viewer != null) result = viewer.TextSelection as TextSelection;
            }

            return result;
        }
    }

    public bool IsPageViewEnabled
    {
        get => (bool)GetValue(IsPageViewEnabledProperty);
        set => SetValue(IsPageViewEnabledProperty, BooleanBoxes.Box(value));
    }

    public bool IsTwoPageViewEnabled
    {
        get => (bool)GetValue(IsTwoPageViewEnabledProperty);
        set => SetValue(IsTwoPageViewEnabledProperty, BooleanBoxes.Box(value));
    }

    public bool IsScrollViewEnabled
    {
        get => (bool)GetValue(IsScrollViewEnabledProperty);
        set => SetValue(IsScrollViewEnabledProperty, BooleanBoxes.Box(value));
    }

    public int PageCount => (int)GetValue(PageCountProperty);

    public int PageNumber => (int)GetValue(PageNumberProperty);

    public bool CanGoToPreviousPage => (bool)GetValue(CanGoToPreviousPageProperty);

    public bool CanGoToNextPage => (bool)GetValue(CanGoToNextPageProperty);

    public bool IsFindEnabled
    {
        get => (bool)GetValue(IsFindEnabledProperty);
        set => SetValue(IsFindEnabledProperty, BooleanBoxes.Box(value));
    }

    public bool IsPrintEnabled
    {
        get => (bool)GetValue(IsPrintEnabledProperty);
        set => SetValue(IsPrintEnabledProperty, BooleanBoxes.Box(value));
    }

    public FlowDocument Document
    {
        get => (FlowDocument)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public double MaxZoom
    {
        get => (double)GetValue(MaxZoomProperty);
        set => SetValue(MaxZoomProperty, value);
    }

    public double MinZoom
    {
        get => (double)GetValue(MinZoomProperty);
        set => SetValue(MinZoomProperty, value);
    }

    public double ZoomIncrement
    {
        get => (double)GetValue(ZoomIncrementProperty);
        set => SetValue(ZoomIncrementProperty, value);
    }

    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty);

    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty);

    public Brush SelectionBrush
    {
        get => (Brush)GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    public double SelectionOpacity
    {
        get => (double)GetValue(SelectionOpacityProperty);
        set => SetValue(SelectionOpacityProperty, value);
    }

    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty);

    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty);
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (HasLogicalChildren && Document != null) return new SingleChildEnumerator(Document);
            return EmptyEnumerator.Instance;
        }
    }


    private bool CanShowFindToolBar => _findToolBarHost != null && IsFindEnabled && Document != null;

    private TextEditor TextEditor
    {
        get
        {
            TextEditor textEditor = null;
            var currentViewer = CurrentViewer;
            if (currentViewer != null && currentViewer.TextSelection != null)
                textEditor = currentViewer.TextSelection.TextEditor;
            return textEditor;
        }
    }

    private FindToolBar FindToolBar => _findToolBarHost != null ? _findToolBarHost.Child as FindToolBar : null;

    private IFlowDocumentViewer CurrentViewer
    {
        get
        {
            if (_contentHost != null) return (IFlowDocumentViewer)_contentHost.Child;
            return null;
        }
    }


    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    private static ResourceKey PageViewStyleKey
    {
        get
        {
            _pageViewStyleKey ??= new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIPageViewStyleKey");

            return _pageViewStyleKey;
        }
    }

    private static ResourceKey TwoPageViewStyleKey
    {
        get
        {
            _twoPageViewStyleKey ??=
                new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUITwoPageViewStyleKey");

            return _twoPageViewStyleKey;
        }
    }

    private static ResourceKey ScrollViewStyleKey
    {
        get
        {
            _scrollViewStyleKey ??=
                new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIScrollViewStyleKey");

            return _scrollViewStyleKey;
        }
    }


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        // Check if Content has already been set.
        if (Document != null) throw new ArgumentException(SR.FlowDocumentReaderCanHaveOnlyOneChild);
        if (value is not FlowDocument)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(FlowDocument)),
                nameof(value));
        Document = value as FlowDocument;
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    CustomJournalStateInternal IJournalState.GetJournalState(JournalReason journalReason)
    {
        var cp = -1;
        var cpDirection = LogicalDirection.Forward;
        var viewer = CurrentViewer;
        if (viewer != null)
            if (viewer.ContentPosition is TextPointer contentPosition)
            {
                cp = contentPosition.Offset;
                cpDirection = contentPosition.LogicalDirection;
            }

        return new JournalState(cp, cpDirection, Zoom, ViewingMode);
    }

    void IJournalState.RestoreJournalState(CustomJournalStateInternal state)
    {
        var viewerState = state as JournalState;
        if (state != null)
        {
            SetCurrentValueInternal(ZoomProperty, viewerState.Zoom);
            SetCurrentValueInternal(ViewingModeProperty, viewerState.ViewingMode);
            if (viewerState.ContentPosition != -1)
            {
                var viewer = CurrentViewer;
                var document = Document;
                if (viewer != null && document != null)
                {
                    var textContainer = document.StructuralCache.TextContainer;
                    if (viewerState.ContentPosition <= textContainer.SymbolCount)
                    {
                        var contentPosition = textContainer.CreatePointerAtOffset(viewerState.ContentPosition,
                            viewerState.ContentPositionDirection);
                        viewer.ContentPosition = contentPosition;
                    }
                }
            }
        }
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Initialize ContentHost.
        // If old ContentHost is enabled, disable it first to ensure appropriate cleanup.
        if (CurrentViewer != null)
        {
            DetachViewer(CurrentViewer);
            _contentHost.Child = null;
        }

        _contentHost = GetTemplateChild(_contentHostTemplateName) as Decorator;
        if (_contentHost != null)
        {
            if (_contentHost.Child != null)
                throw new NotSupportedException(SR.FlowDocumentReaderDecoratorMarkedAsContentHostMustHaveNoContent);

            SwitchViewingModeCore(ViewingMode);
        }

        // Initialize FindTooBar host.
        // If old FindToolBar is enabled, disable it first to ensure appropriate cleanup.
        if (FindToolBar != null) ToggleFindToolBar(false);
        _findToolBarHost = GetTemplateChild(_findToolBarHostTemplateName) as Decorator;
        _findButton = GetTemplateChild(_findButtonTemplateName) as ToggleButton;
    }

    public bool CanGoToPage(int pageNumber)
    {
        var canGoToPage = false;
        if (CurrentViewer != null) canGoToPage = CurrentViewer.CanGoToPage(pageNumber);
        return canGoToPage;
    }

    public void Find()
    {
        OnFindCommand();
    }

    public void Print()
    {
        OnPrintCommand();
    }

    public void CancelPrint()
    {
        OnCancelPrintCommand();
    }

    public void IncreaseZoom()
    {
        OnIncreaseZoomCommand();
    }

    public void DecreaseZoom()
    {
        OnDecreaseZoomCommand();
    }

    public void SwitchViewingMode(FlowDocumentReaderViewingMode viewingMode)
    {
        OnSwitchViewingModeCommand(viewingMode);
    }


    protected virtual void OnPrintCompleted()
    {
        if (_printInProgress)
        {
            _printInProgress = false;
            // Since _printInProgress value is used to determine CanExecute state, we must invalidate that state.
            CommandManager.InvalidateRequerySuggested();
        }
    }

    protected virtual void OnFindCommand()
    {
        if (CanShowFindToolBar)
            // Toggle on the FindToolBar between visible and hidden state.
            ToggleFindToolBar(FindToolBar == null);
    }

    protected virtual void OnPrintCommand()
    {
        CurrentViewer?.Print();
    }

    protected virtual void OnCancelPrintCommand()
    {
        CurrentViewer?.CancelPrint();
    }

    protected virtual void OnIncreaseZoomCommand()
    {
        // If can zoom in, increase zoom by the zoom increment value.
        if (CanIncreaseZoom) SetCurrentValueInternal(ZoomProperty, Math.Min(Zoom + ZoomIncrement, MaxZoom));
    }

    protected virtual void OnDecreaseZoomCommand()
    {
        // If can zoom out, decrease zoom by the zoom increment value.
        if (CanDecreaseZoom) SetCurrentValueInternal(ZoomProperty, Math.Max(Zoom - ZoomIncrement, MinZoom));
    }

    protected virtual void OnSwitchViewingModeCommand(FlowDocumentReaderViewingMode viewingMode)
    {
        SwitchViewingModeCore(viewingMode);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);

        // Defer the Is*ViewEnabled & ViewingMode conflict exception.
        // Otherwise <FlowDocumentReader IsPageViewEnabled="false" ViewingMode="TwoPage"/> won't work.
        if (IsInitialized && !CanSwitchToViewingMode(ViewingMode))
            throw new ArgumentException(SR.FlowDocumentReaderViewingModeEnabledConflict);
    }

    protected override void OnDpiChanged(DpiScale oldDpiScaleInfo, DpiScale newDpiScaleInfo)
    {
        Document?.SetDpi(newDpiScaleInfo);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new FlowDocumentReaderAutomationPeer(this);
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        // In order to enable selection rendering and other similar services, the embedded viewer
        // needs to get focus, when any part of the control gets focused.
        // But if the focus is within the Document, do not change it. Otherwise it
        // will interfere with input handling inside the Document.
        if (IsKeyboardFocusWithin && CurrentViewer != null)
        {
            var isFocusWithinDocument = IsFocusWithinDocument();
            if (!isFocusWithinDocument) ((FrameworkElement)CurrentViewer).Focus();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled) return;

        switch (e.Key)
        {
            // Esc -- Close FindToolBar
            case Key.Escape:
                if (FindToolBar != null)
                {
                    ToggleFindToolBar(false);
                    e.Handled = true;
                }

                break;

            // F3 -- Invoke Find
            case Key.F3:
                if (CanShowFindToolBar)
                {
                    if (FindToolBar != null)
                    {
                        // If the Shift key is also pressed, then search up.
                        FindToolBar.SearchUp = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
                        OnFindInvoked(this, EventArgs.Empty);
                    }
                    else
                    {
                        // Make the FindToolBar visible
                        ToggleFindToolBar(true);
                    }

                    e.Handled = true;
                }

                break;
        }

        // If not handled, do default handling.
        if (!e.Handled) base.OnKeyDown(e);
    }


    internal override bool BuildRouteCore(EventRoute route, RoutedEventArgs args)
    {
        // Do not add intermediate ContentElements to the route,
        // because they were added by embedded viewer.
        return BuildRouteCoreHelper(route, args, false);
    }

    internal override bool InvalidateAutomationAncestorsCore(Stack<DependencyObject> branchNodeStack,
        out bool continuePastCoreTree)
    {
        var shouldInvalidateIntermediateElements = false;
        return InvalidateAutomationAncestorsCoreHelper(branchNodeStack, out continuePastCoreTree,
            shouldInvalidateIntermediateElements);
    }


    protected virtual void SwitchViewingModeCore(FlowDocumentReaderViewingMode viewingMode)
    {
        ITextSelection textSelection = null;
        ContentPosition contentPosition = null;
        IFlowDocumentViewer viewer;
        FrameworkElement feViewer;
        bool isKeyboardFocusWithin;
        DependencyObject focusedElement = null;

        if (_contentHost != null)
        {
            // Remember the current keyboard focus state.
            isKeyboardFocusWithin = IsKeyboardFocusWithin;

            // Detach old viewer
            viewer = _contentHost.Child as IFlowDocumentViewer;
            if (viewer != null)
            {
                // Remember focused element, if the focus is within the Document.
                // After switching to a different viewer, this focus needs to be restored.
                if (isKeyboardFocusWithin)
                {
                    var isFocusWithinDocument = IsFocusWithinDocument();
                    if (isFocusWithinDocument) focusedElement = Keyboard.FocusedElement as DependencyObject;
                }

                // Retrieve the current viewing state from the old viewer.
                textSelection = viewer.TextSelection;
                contentPosition = viewer.ContentPosition;

                // Detach old viewer
                DetachViewer(viewer);
            }

            viewer = GetViewerFromMode(viewingMode);
            feViewer = (FrameworkElement)viewer;
            if (viewer != null)
            {
                // Attach new viewer
                _contentHost.Child = feViewer;
                AttachViewer(viewer);

                // Restore viewing state.
                viewer.TextSelection = textSelection;
                viewer.ContentPosition = contentPosition;

                // Bring the focus to previously focused element within the document
                // or to the current viewer.
                if (isKeyboardFocusWithin)
                {
                    if (focusedElement is UIElement)
                        ((UIElement)focusedElement).Focus();
                    else if (focusedElement is ContentElement)
                        ((ContentElement)focusedElement).Focus();
                    else
                        feViewer.Focus();
                }
            }

            // Viewer changes invalidates following properties:
            //      - PageCount
            //      - PageNumber
            //      - CanGoToPreviousPage
            //      - CanGoToNextPage
            UpdateReadOnlyProperties(true, true);
        }
    }

    private bool IsFocusWithinDocument()
    {
        var focusedElement = Keyboard.FocusedElement as DependencyObject;
        while (focusedElement != null && focusedElement != Document)
            // Skip elements in the control's template (if such exists) and
            // walk up logical tree to find if the focused element is within
            // the document.
            if (focusedElement is FrameworkElement fe && fe.TemplatedParent != null)
                focusedElement = fe.TemplatedParent;
            else
                focusedElement = LogicalTreeHelper.GetParent(focusedElement);

        return focusedElement != null;
    }

    private void DocumentChanged(FlowDocument oldDocument, FlowDocument newDocument)
    {
        // Cleanup state associated with the old document.
        if (oldDocument != null)
            // If Document was added to logical tree before, remove it.
            if (_documentAsLogicalChild)
                RemoveLogicalChild(oldDocument);

        // If FlowDocumentReader was created through style, then do not modify
        // the logical tree. Instead, set "core parent" for the Document.
        if (TemplatedParent != null && newDocument != null && LogicalTreeHelper.GetParent(newDocument) != null)
        {
            // Set the "core parent" back to us.
            ContentOperations.SetParent(newDocument, this);
            _documentAsLogicalChild = false;
        }
        else
        {
            _documentAsLogicalChild = true;
        }

        // Initialize state associated with the new document.
        if (newDocument != null)
        {
            newDocument.SetDpi(GetDpi());
            // If Document should be part of DocumentViewer's logical tree, add it.
            if (_documentAsLogicalChild) AddLogicalChild(newDocument);
        }

        // Attach document to the current viewer.
        CurrentViewer?.SetDocument(newDocument);

        // Document invalidation invalidates following properties:
        //      - PageCount
        //      - PageNumber
        //      - CanGoToPreviousPage
        //      - CanGoToNextPage
        UpdateReadOnlyProperties(true, true);

        // Update the toolbar with our current document state.
        if (!CanShowFindToolBar)
            // Disable FindToolBar, if the content does not support it.
            if (FindToolBar != null)
                ToggleFindToolBar(false);

        // Document is also represented as Automation child. Need to invalidate peer to force update.
        var peer = UIElementAutomationPeer.FromElement(this) as FlowDocumentReaderAutomationPeer;
        peer?.InvalidatePeer();
    }

    private void DetachViewer(IFlowDocumentViewer viewer)
    {
        Invariant.Assert(viewer is not null and FrameworkElement);
        var feViewer = (FrameworkElement)viewer;
        // Clear property bindings.
        BindingOperations.ClearBinding(feViewer, ZoomProperty);
        BindingOperations.ClearBinding(feViewer, MaxZoomProperty);
        BindingOperations.ClearBinding(feViewer, MinZoomProperty);
        BindingOperations.ClearBinding(feViewer, ZoomIncrementProperty);
        // Unregister event handlers.
        viewer.PageCountChanged -= OnPageCountChanged;
        viewer.PageNumberChanged -= OnPageNumberChanged;
        viewer.PrintStarted -= OnViewerPrintStarted;
        viewer.PrintCompleted -= OnViewerPrintCompleted;
        // Clear TemplatedParent
        //feViewer._templatedParent = null;
        // Detach document
        viewer.SetDocument(null);
    }

    private void AttachViewer(IFlowDocumentViewer viewer)
    {
        Invariant.Assert(viewer is not null and FrameworkElement);
        var feViewer = (FrameworkElement)viewer;
        // Set document
        viewer.SetDocument(Document);
        // Set TemplatedParent
        //feViewer._templatedParent = TemplatedParent;
        // Register event handlers.
        viewer.PageCountChanged += OnPageCountChanged;
        viewer.PageNumberChanged += OnPageNumberChanged;
        viewer.PrintStarted += OnViewerPrintStarted;
        viewer.PrintCompleted += OnViewerPrintCompleted;
        // Create property bindings.
        CreateTwoWayBinding(feViewer, ZoomProperty, "Zoom");
        CreateTwoWayBinding(feViewer, MaxZoomProperty, "MaxZoom");
        CreateTwoWayBinding(feViewer, MinZoomProperty, "MinZoom");
        CreateTwoWayBinding(feViewer, ZoomIncrementProperty, "ZoomIncrement");
    }

    private void CreateTwoWayBinding(FrameworkElement fe, DependencyProperty dp, string propertyPath)
    {
        Binding binding = new(propertyPath)
        {
            Mode = BindingMode.TwoWay,
            Source = this
        };
        fe.SetBinding(dp, binding);
    }

    private bool CanSwitchToViewingMode(FlowDocumentReaderViewingMode mode)
    {
        var canSwitch = false;
        switch (mode)
        {
            case FlowDocumentReaderViewingMode.Page:
                canSwitch = IsPageViewEnabled;
                break;
            case FlowDocumentReaderViewingMode.TwoPage:
                canSwitch = IsTwoPageViewEnabled;
                break;
            case FlowDocumentReaderViewingMode.Scroll:
                canSwitch = IsScrollViewEnabled;
                break;
        }

        return canSwitch;
    }

    private IFlowDocumentViewer GetViewerFromMode(FlowDocumentReaderViewingMode mode)
    {
        IFlowDocumentViewer viewer = null;
        switch (mode)
        {
            case FlowDocumentReaderViewingMode.Page:
                if (_pageViewer == null)
                {
                    _pageViewer = new ReaderPageViewer();
                    _pageViewer.SetResourceReference(StyleProperty, PageViewStyleKey);
                    _pageViewer.Name = "PageViewer";
                    CommandManager.AddPreviewCanExecuteHandler(_pageViewer, PreviewCanExecuteRoutedEventHandler);
                }

                viewer = _pageViewer;
                break;
            case FlowDocumentReaderViewingMode.TwoPage:
                if (_twoPageViewer == null)
                {
                    _twoPageViewer = new ReaderTwoPageViewer();
                    _twoPageViewer.SetResourceReference(StyleProperty, TwoPageViewStyleKey);
                    _twoPageViewer.Name = "TwoPageViewer";
                    CommandManager.AddPreviewCanExecuteHandler(_twoPageViewer, PreviewCanExecuteRoutedEventHandler);
                }

                viewer = _twoPageViewer;
                break;
            case FlowDocumentReaderViewingMode.Scroll:
                if (_scrollViewer == null)
                {
                    _scrollViewer = new ReaderScrollViewer();
                    _scrollViewer.SetResourceReference(StyleProperty, ScrollViewStyleKey);
                    _scrollViewer.Name = "ScrollViewer";
                    CommandManager.AddPreviewCanExecuteHandler(_scrollViewer, PreviewCanExecuteRoutedEventHandler);
                }

                viewer = _scrollViewer;
                break;
        }

        return viewer;
    }

    private void UpdateReadOnlyProperties(bool pageCountChanged, bool pageNumberChanged)
    {
        if (pageCountChanged) SetValue(PageCountPropertyKey, CurrentViewer != null ? CurrentViewer.PageCount : 0);

        if (pageNumberChanged)
        {
            SetValue(PageNumberPropertyKey, CurrentViewer != null ? CurrentViewer.PageNumber : 0);
            SetValue(CanGoToPreviousPagePropertyKey, CurrentViewer != null ? CurrentViewer.CanGoToPreviousPage : false);
        }

        if (pageCountChanged || pageNumberChanged)
            SetValue(CanGoToNextPagePropertyKey, CurrentViewer != null ? CurrentViewer.CanGoToNextPage : false);
    }

    private void OnPageCountChanged(object sender, EventArgs e)
    {
        Invariant.Assert(CurrentViewer != null && sender == CurrentViewer);
        UpdateReadOnlyProperties(true, false);
    }

    private void OnPageNumberChanged(object sender, EventArgs e)
    {
        Invariant.Assert(CurrentViewer != null && sender == CurrentViewer);
        UpdateReadOnlyProperties(false, true);
    }

    private void OnViewerPrintStarted(object sender, EventArgs e)
    {
        Invariant.Assert(CurrentViewer != null && sender == CurrentViewer);
        _printInProgress = true;
        // Since _printInProgress value is used to determine CanExecute state, we must invalidate that state.
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnViewerPrintCompleted(object sender, EventArgs e)
    {
        Invariant.Assert(CurrentViewer != null && sender == CurrentViewer);
        OnPrintCompleted();
    }

    private bool ConvertToViewingMode(object value, out FlowDocumentReaderViewingMode mode)
    {
        bool success;
        if (value is FlowDocumentReaderViewingMode)
        {
            mode = (FlowDocumentReaderViewingMode)value;
            success = true;
        }
        else if (value is string str)
        {
            if (str == FlowDocumentReaderViewingMode.Page.ToString())
            {
                mode = FlowDocumentReaderViewingMode.Page;
                success = true;
            }
            else if (str == FlowDocumentReaderViewingMode.TwoPage.ToString())
            {
                mode = FlowDocumentReaderViewingMode.TwoPage;
                success = true;
            }
            else if (str == FlowDocumentReaderViewingMode.Scroll.ToString())
            {
                mode = FlowDocumentReaderViewingMode.Scroll;
                success = true;
            }
            else
            {
                mode = FlowDocumentReaderViewingMode.Page;
                success = false;
            }
        }
        else
        {
            mode = FlowDocumentReaderViewingMode.Page;
            success = false;
        }

        return success;
    }

    private void ToggleFindToolBar(bool enable)
    {
        Invariant.Assert(enable == (FindToolBar == null));

        // Command event for toggle button is only fired in OnClick - Therefore we just need to change the state
        if (_findButton != null && _findButton.IsChecked.HasValue && _findButton.IsChecked.Value != enable)
            _findButton.IsChecked = enable;
        DocumentViewerHelper.ToggleFindToolBar(_findToolBarHost, OnFindInvoked, enable);
    }


    private static void CreateCommandBindings()
    {
        ExecutedRoutedEventHandler executedHandler;
        CanExecuteRoutedEventHandler canExecuteHandler;

        // Create our generic ExecutedRoutedEventHandler.
        executedHandler = ExecutedRoutedEventHandler;
        // Create our generic CanExecuteRoutedEventHandler
        canExecuteHandler = CanExecuteRoutedEventHandler;

        // Command: SwitchViewingMode
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), SwitchViewingModeCommand,
            executedHandler, canExecuteHandler,
            KeyGesture.CreateFromResourceStrings(KeySwitchViewingMode, nameof(SR.KeySwitchViewingModeDisplayString)));

        // Command: ApplicationCommands.Find
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), ApplicationCommands.Find,
            executedHandler, canExecuteHandler);

        // Command: ApplicationCommands.Print
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), ApplicationCommands.Print,
            executedHandler, canExecuteHandler);

        // Command: ApplicationCommands.CancelPrint
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), ApplicationCommands.CancelPrint,
            executedHandler, canExecuteHandler);

        // Command: NavigationCommands.PreviousPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), NavigationCommands.PreviousPage,
            executedHandler, canExecuteHandler);

        // Command: NavigationCommands.NextPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), NavigationCommands.NextPage,
            executedHandler, canExecuteHandler);

        // Command: NavigationCommands.FirstPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), NavigationCommands.FirstPage,
            executedHandler, canExecuteHandler);

        // Command: NavigationCommands.LastPage
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), NavigationCommands.LastPage,
            executedHandler, canExecuteHandler);

        // Command: NavigationCommands.IncreaseZoom
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), NavigationCommands.IncreaseZoom,
            executedHandler, canExecuteHandler, new KeyGesture(Key.OemPlus, ModifierKeys.Control));

        // Command: NavigationCommands.DecreaseZoom
        CommandHelpers.RegisterCommandHandler(typeof(FlowDocumentReader), NavigationCommands.DecreaseZoom,
            executedHandler, canExecuteHandler, new KeyGesture(Key.OemMinus, ModifierKeys.Control));
    }

    private static void CanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var viewer = target as FlowDocumentReader;
        Invariant.Assert(viewer != null, "Target of CanExecuteRoutedEventHandler must be FlowDocumentReader.");
        Invariant.Assert(args != null, "args cannot be null.");

        // FlowDocumentReader is capable of execution of the majority of its commands.
        // Special rules:
        // a) during printing only CancelPrint is enabled.
        // b) Find command is enabled only when FindToolBar is enabled.
        // c) Print command is enabled when Document is attached and printing is enabled.
        // d) CancelPrint command is enabled only during printing.
        // e) SwitchViewingMode command is enabled if the viewing mode is enabled, or
        //    the command has no parameters (will switch to the next available view).
        if (!viewer._printInProgress)
        {
            if (args.Command == SwitchViewingModeCommand)
            {
                // This command is enabled if the viewing mode is enabled, or the command
                // has no parameters (will switch to the next available view).
                if (viewer.ConvertToViewingMode(args.Parameter, out var mode))
                    args.CanExecute = viewer.CanSwitchToViewingMode(mode);
                else
                    args.CanExecute = args.Parameter == null;
            }
            else if (args.Command == ApplicationCommands.Find)
            {
                args.CanExecute = viewer.CanShowFindToolBar;
            }
            else if (args.Command == ApplicationCommands.Print)
            {
                args.CanExecute = viewer.Document != null && viewer.IsPrintEnabled;
            }
            else if (args.Command == ApplicationCommands.CancelPrint)
            {
                args.CanExecute = false;
            }
            else
            {
                args.CanExecute = true;
            }
        }
        else
        {
            args.CanExecute = args.Command == ApplicationCommands.CancelPrint;
        }
    }

    private static void ExecutedRoutedEventHandler(object target, ExecutedRoutedEventArgs args)
    {
        var viewer = target as FlowDocumentReader;
        Invariant.Assert(viewer != null, "Target of ExecutedRoutedEventHandler must be FlowDocumentReader.");
        Invariant.Assert(args != null, "args cannot be null.");

        if (args.Command == SwitchViewingModeCommand)
            viewer.TrySwitchViewingMode(args.Parameter);
        else if (args.Command == ApplicationCommands.Find)
            viewer.OnFindCommand();
        else if (args.Command == ApplicationCommands.Print)
            viewer.OnPrintCommand();
        else if (args.Command == ApplicationCommands.CancelPrint)
            viewer.OnCancelPrintCommand();
        else if (args.Command == NavigationCommands.IncreaseZoom)
            viewer.OnIncreaseZoomCommand();
        else if (args.Command == NavigationCommands.DecreaseZoom)
            viewer.OnDecreaseZoomCommand();
        else if (args.Command == NavigationCommands.PreviousPage)
            viewer.OnPreviousPageCommand();
        else if (args.Command == NavigationCommands.NextPage)
            viewer.OnNextPageCommand();
        else if (args.Command == NavigationCommands.FirstPage)
            viewer.OnFirstPageCommand();
        else if (args.Command == NavigationCommands.LastPage)
            viewer.OnLastPageCommand();
        else
            Invariant.Assert(false, "Command not handled in ExecutedRoutedEventHandler.");
    }

    private void TrySwitchViewingMode(object parameter)
    {
        // Convert command parameter to viewing mode value.
        // If parameter is not provided, the viewing mode is the next one available.
        // If parameter cannot be converted, the command is ignored.
        if (!ConvertToViewingMode(parameter, out var mode))
        {
            if (parameter == null)
                mode = (FlowDocumentReaderViewingMode)(((int)ViewingMode + 1) % 3);
            else
                return;
        }

        // If the current ViewingMode is disabled, go to next one.
        while (!CanSwitchToViewingMode(mode)) mode = (FlowDocumentReaderViewingMode)(((int)mode + 1) % 3);
        // Set new ViewingMode value.
        SetCurrentValueInternal(ViewingModeProperty, mode);
    }

    private void OnPreviousPageCommand()
    {
        CurrentViewer?.PreviousPage();
    }

    private void OnNextPageCommand()
    {
        CurrentViewer?.NextPage();
    }

    private void OnFirstPageCommand()
    {
        CurrentViewer?.FirstPage();
    }

    private void OnLastPageCommand()
    {
        CurrentViewer?.LastPage();
    }

    private void OnFindInvoked(object sender, EventArgs e)
    {
        ITextRange findResult;
        var textEditor = TextEditor;
        var findToolBar = FindToolBar;

        if (findToolBar != null && textEditor != null)
        {
            // In order to show current text selection TextEditor requires Focus to be set on the UIScope.
            // If there embedded controls, it may happen that embedded control currently has focus and find
            // was invoked through hotkeys. To support this case we manually move focus to the appropriate element.
            if (CurrentViewer is not null and UIElement) ((UIElement)CurrentViewer).Focus();

            findResult = DocumentViewerHelper.Find(findToolBar, textEditor, textEditor.TextView, textEditor.TextView);

            // If we found something, bring it into the view. Otherwise alert the user.
            if (findResult != null && !findResult.IsEmpty)
                // Bring find result into view.
                CurrentViewer?.ShowFindResult(findResult);
            else
                DocumentViewerHelper.ShowFindUnsuccessfulMessage(findToolBar);
        }
    }

    private void PreviewCanExecuteRoutedEventHandler(object target, CanExecuteRoutedEventArgs args)
    {
        if (args.Command == ApplicationCommands.Find)
        {
            // Find is handled by FlowDocumentReader.
            args.CanExecute = false;
            args.Handled = true;
        }
        else if (args.Command == ApplicationCommands.Print)
        {
            args.CanExecute = IsPrintEnabled;
            args.Handled = !IsPrintEnabled;
        }
    }

    private static void KeyDownHandler(object sender, KeyEventArgs e)
    {
        DocumentViewerHelper.KeyDownHelper(e, ((FlowDocumentReader)sender)._findToolBarHost);
    }


    private static void ViewingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;
        if (viewer.CanSwitchToViewingMode((FlowDocumentReaderViewingMode)e.NewValue))
            viewer.SwitchViewingModeCore((FlowDocumentReaderViewingMode)e.NewValue);
        else if (viewer.IsInitialized) throw new ArgumentException(SR.FlowDocumentReaderViewingModeEnabledConflict);

        // Fire automation events if automation is active.
        var peer = UIElementAutomationPeer.FromElement(viewer) as FlowDocumentReaderAutomationPeer;
        peer?.RaiseCurrentViewChangedEvent((FlowDocumentReaderViewingMode)e.NewValue,
            (FlowDocumentReaderViewingMode)e.OldValue);
    }

    private static bool IsValidViewingMode(object o)
    {
        var value = (FlowDocumentReaderViewingMode)o;
        return value is FlowDocumentReaderViewingMode.Page or
            FlowDocumentReaderViewingMode.TwoPage or
            FlowDocumentReaderViewingMode.Scroll;
    }

    private static void ViewingModeEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        // Cannot disable all viewing modes.
        if (!viewer.IsPageViewEnabled &&
            !viewer.IsTwoPageViewEnabled &&
            !viewer.IsScrollViewEnabled)
            throw new ArgumentException(SR.FlowDocumentReaderCannotDisableAllViewingModes);

        // Cannot disable the current viewing mode.
        if (viewer.IsInitialized && !viewer.CanSwitchToViewingMode(viewer.ViewingMode))
            throw new ArgumentException(SR.FlowDocumentReaderViewingModeEnabledConflict);

        // Fire automation events if automation is active.
        var peer = UIElementAutomationPeer.FromElement(viewer) as FlowDocumentReaderAutomationPeer;
        peer?.RaiseSupportedViewsChangedEvent(e);
    }

    private static void IsFindEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        // Update the toolbar with our current state.
        if (!viewer.CanShowFindToolBar)
            if (viewer.FindToolBar != null)
                viewer.ToggleFindToolBar(false);

        // Since IsFindEnabled state is used to determine CanExecute state, we must invalidate that state.
        CommandManager.InvalidateRequerySuggested();
    }

    private static void IsPrintEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        // Since IsPrintEnabled state is used to determine CanExecute state, we must invalidate that state.
        CommandManager.InvalidateRequerySuggested();
    }

    private static void DocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;
        viewer.DocumentChanged((FlowDocument)e.OldValue, (FlowDocument)e.NewValue);

        // Since Document state is used to determine CanExecute state, we must invalidate that state.
        CommandManager.InvalidateRequerySuggested();
    }

    private static void ZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;
        if (!DoubleUtil.AreClose((double)e.OldValue, (double)e.NewValue))
        {
            // If zoom has been changed, CanIncrease/DecreaseZoom property need to be updated.
            viewer.SetValue(CanIncreaseZoomPropertyKey,
                BooleanBoxes.Box(DoubleUtil.GreaterThan(viewer.MaxZoom, viewer.Zoom)));
            viewer.SetValue(CanDecreaseZoomPropertyKey,
                BooleanBoxes.Box(DoubleUtil.LessThan(viewer.MinZoom, viewer.Zoom)));
        }
    }

    private static object CoerceZoom(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        var zoom = (double)value;

        var maxZoom = viewer.MaxZoom;
        if (DoubleUtil.LessThan(maxZoom, zoom)) return maxZoom;

        var minZoom = viewer.MinZoom;
        if (DoubleUtil.GreaterThan(minZoom, zoom)) return minZoom;

        return value;
    }

    private static void MaxZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        viewer.CoerceValue(ZoomProperty);
        viewer.SetValue(CanIncreaseZoomPropertyKey,
            BooleanBoxes.Box(DoubleUtil.GreaterThan(viewer.MaxZoom, viewer.Zoom)));
    }

    private static object CoerceMaxZoom(DependencyObject d, object value)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        var min = viewer.MinZoom;
        return (double)value < min ? min : value;
    }

    private static void MinZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Invariant.Assert(d is not null and FlowDocumentReader);
        var viewer = (FlowDocumentReader)d;

        viewer.CoerceValue(MaxZoomProperty);
        viewer.CoerceValue(ZoomProperty);
        viewer.SetValue(CanDecreaseZoomPropertyKey, BooleanBoxes.Box(DoubleUtil.LessThan(viewer.MinZoom, viewer.Zoom)));
    }

    private static bool ZoomValidateValue(object o)
    {
        var value = (double)o;
        return !double.IsNaN(value) && !double.IsInfinity(value) && DoubleUtil.GreaterThanZero(value);
    }

    private static void UpdateCaretElement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var reader = (FlowDocumentReader)d;

        if (reader.Selection != null)
        {
            var caretElement = reader.Selection.CaretElement;
            caretElement?.InvalidateVisual();
        }
    }


    [Serializable]
    private class JournalState : CustomJournalStateInternal
    {
        public int ContentPosition;
        public LogicalDirection ContentPositionDirection;
        public FlowDocumentReaderViewingMode ViewingMode;
        public double Zoom;

        public JournalState(int contentPosition, LogicalDirection contentPositionDirection, double zoom,
            FlowDocumentReaderViewingMode viewingMode)
        {
            ContentPosition = contentPosition;
            ContentPositionDirection = contentPositionDirection;
            Zoom = zoom;
            ViewingMode = viewingMode;
        }
    }
}

public enum FlowDocumentReaderViewingMode
{
    Page,

    TwoPage,

    Scroll
}