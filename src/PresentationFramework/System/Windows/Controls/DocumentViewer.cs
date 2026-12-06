// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Control for displaying paginated content.
//

using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Commands;
using MS.Internal.Documents;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Utility;
// For Invariant.Assert


namespace System.Windows.Controls;

[TemplatePart(Name = "PART_FindToolBarHost", Type = typeof(ContentControl))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(ScrollViewer))]
public class DocumentViewer : DocumentViewerBase
{
    // Default values for DPs
    private const double _horizontalOffsetDefault = 0.0;
    private const double _verticalOffsetDefault = 0.0;
    private const double _extentWidthDefault = 0.0;
    private const double _extentHeightDefault = 0.0;
    private const double _viewportWidthDefault = 0.0;
    private const double _viewportHeightDefault = 0.0;
    private const bool _showPageBordersDefault = true;
    private const double _zoomPercentageDefault = 100.0;
    private const int _maxPagesAcrossDefault = 1;
    private const double _verticalPageSpacingDefault = 10.0;
    private const double _horizontalPageSpacingDefault = 10.0;
    private const bool _canMoveUpDefault = false;
    private const bool _canMoveDownDefault = false;
    private const bool _canMoveLeftDefault = false;
    private const bool _canMoveRightDefault = false;
    private const bool _canIncreaseZoomDefault = true;
    private const bool _canDecreaseZoomDefault = true;

    private const string _findToolBarHostName = "PART_FindToolBarHost";
    private const string _contentHostName = "PART_ContentHost";


    public static readonly DependencyProperty HorizontalOffsetProperty =
        DependencyProperty.Register(
            "HorizontalOffset",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _horizontalOffsetDefault, //default value
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, //MetaData flags
                OnHorizontalOffsetChanged), //changed callback
            ValidateOffset); //validate callback

    public static readonly DependencyProperty VerticalOffsetProperty =
        DependencyProperty.Register(
            "VerticalOffset",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _verticalOffsetDefault, //default value
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, //MetaData flags
                OnVerticalOffsetChanged), //changed callback
            ValidateOffset); //validate callback

    private static readonly DependencyPropertyKey ExtentWidthPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "ExtentWidth",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _extentWidthDefault,
                OnExtentWidthChanged));

    public static readonly DependencyProperty ExtentWidthProperty =
        ExtentWidthPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ExtentHeightPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "ExtentHeight",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _extentHeightDefault,
                OnExtentHeightChanged));

    public static readonly DependencyProperty ExtentHeightProperty =
        ExtentHeightPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ViewportWidthPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "ViewportWidth",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _viewportWidthDefault,
                OnViewportWidthChanged));


    public static readonly DependencyProperty ViewportWidthProperty =
        ViewportWidthPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ViewportHeightPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "ViewportHeight",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _viewportHeightDefault,
                OnViewportHeightChanged));

    public static readonly DependencyProperty ViewportHeightProperty =
        ViewportHeightPropertyKey.DependencyProperty;

    public static readonly DependencyProperty ShowPageBordersProperty =
        DependencyProperty.Register(
            "ShowPageBorders",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _showPageBordersDefault, //default value
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, //MetaData flags
                OnShowPageBordersChanged)); //changed callback

    public static readonly DependencyProperty ZoomProperty =
        DependencyProperty.Register(
            "Zoom",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _zoomPercentageDefault, //default value
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, //MetaData flags
                OnZoomChanged, //changed callback
                CoerceZoom)); // coercion callback

    public static readonly DependencyProperty MaxPagesAcrossProperty =
        DependencyProperty.Register(
            "MaxPagesAcross",
            typeof(int),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _maxPagesAcrossDefault, //default value
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, //MetaData flags
                OnMaxPagesAcrossChanged), //changed callback
            ValidateMaxPagesAcross); //validation callback

    public static readonly DependencyProperty VerticalPageSpacingProperty =
        DependencyProperty.Register(
            "VerticalPageSpacing",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _verticalPageSpacingDefault, //default value
                OnVerticalPageSpacingChanged), //changed callback
            ValidatePageSpacing); //validation callback

    public static readonly DependencyProperty HorizontalPageSpacingProperty =
        DependencyProperty.Register(
            "HorizontalPageSpacing",
            typeof(double),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(
                _horizontalPageSpacingDefault, //default value
                OnHorizontalPageSpacingChanged), //changed callback
            ValidatePageSpacing); //validation callback

    private static readonly DependencyPropertyKey CanMoveUpPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanMoveUp",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(_canMoveUpDefault));

    public static readonly DependencyProperty CanMoveUpProperty =
        CanMoveUpPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanMoveDownPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanMoveDown",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(_canMoveDownDefault));

    public static readonly DependencyProperty CanMoveDownProperty =
        CanMoveDownPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanMoveLeftPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanMoveLeft",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(_canMoveLeftDefault));

    public static readonly DependencyProperty CanMoveLeftProperty =
        CanMoveLeftPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanMoveRightPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanMoveRight",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(_canMoveRightDefault));

    public static readonly DependencyProperty CanMoveRightProperty =
        CanMoveRightPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanIncreaseZoom",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(_canIncreaseZoomDefault));

    public static readonly DependencyProperty CanIncreaseZoomProperty =
        CanIncreaseZoomPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "CanDecreaseZoom",
            typeof(bool),
            typeof(DocumentViewer),
            new FrameworkPropertyMetadata(_canDecreaseZoomDefault));

    public static readonly DependencyProperty CanDecreaseZoomProperty =
        CanDecreaseZoomPropertyKey.DependencyProperty;
    //       private const bool                      _isToolbarMaximizedDefault = true;

    // Our Commands, instantiated on a pay-for-play basis

    private static DependencyObjectType _dType;


    // UI Elements

    //Find ToolBar
    private FindToolBar _findToolbar; // The FindToolbar UI
    private bool _firstDocumentAssignment = true;
    private bool _internalIDSIChange; // = false
    private bool _pageViewCollectionChanged; // = false
    private bool _updatingInternalZoomLevel; // = false
    private int _zoomLevelIndex; // = 0
    private bool _zoomLevelIndexValid; // = false
    private ZoomPercentageConverter _zoomPercentageConverter;

    static DocumentViewer()
    {
        // Create our CommandBindings
        CreateCommandBindings();

        // Register property metadata
        RegisterMetadata();

        ControlsTraceLogger.AddControl(TelemetryControls.DocumentViewer);
    }

    public DocumentViewer()
    {
        //Perf Tracing - DocumentViewer Construction
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXInstantiated);

        SetUp();
    }


    public static RoutedUICommand ViewThumbnailsCommand { get; private set; }

    public static RoutedUICommand FitToWidthCommand { get; private set; }

    public static RoutedUICommand FitToHeightCommand { get; private set; }

    public static RoutedUICommand FitToMaxPagesAcrossCommand { get; private set; }

    public double HorizontalOffset
    {
        get => (double)GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    public double VerticalOffset
    {
        get => (double)GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    public double ExtentWidth => (double)GetValue(ExtentWidthProperty);

    public double ExtentHeight => (double)GetValue(ExtentHeightProperty);

    public double ViewportWidth => (double)GetValue(ViewportWidthProperty);

    public double ViewportHeight => (double)GetValue(ViewportHeightProperty);

    public bool ShowPageBorders
    {
        get => (bool)GetValue(ShowPageBordersProperty);
        set => SetValue(ShowPageBordersProperty, value);
    }

    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public int MaxPagesAcross
    {
        get => (int)GetValue(MaxPagesAcrossProperty);
        set => SetValue(MaxPagesAcrossProperty, value);
    }

    public double VerticalPageSpacing
    {
        get => (double)GetValue(VerticalPageSpacingProperty);
        set => SetValue(VerticalPageSpacingProperty, value);
    }

    public double HorizontalPageSpacing
    {
        get => (double)GetValue(HorizontalPageSpacingProperty);
        set => SetValue(HorizontalPageSpacingProperty, value);
    }

    public bool CanMoveUp => (bool)GetValue(CanMoveUpProperty);

    public bool CanMoveDown => (bool)GetValue(CanMoveDownProperty);

    public bool CanMoveLeft => (bool)GetValue(CanMoveLeftProperty);

    public bool CanMoveRight => (bool)GetValue(CanMoveRightProperty);

    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty);

    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty);


    internal ITextSelection TextSelection
    {
        get
        {
            if (TextEditor != null) return TextEditor.Selection;

            return null;
        }
    }


    internal IDocumentScrollInfo DocumentScrollInfo { get; private set; }

    internal ScrollViewer ScrollViewer { get; private set; }

    // This list is assumed to be in decreasing order.
    private static ReadOnlySpan<double> ZoomLevelCollection =>
    [
        5000.0, 4000.0, 3200.0, 2400.0, 2000.0, 1600.0,
        1200.0, 800.0, 400.0, 300.0, 200.0, 175.0, 150.0,
        125.0, 100.0, 75.0, 66.0, 50.0, 33.0, 25.0, 10.0, 5.0
    ];


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    public void ViewThumbnails()
    {
        OnViewThumbnailsCommand();
    }

    public void FitToWidth()
    {
        OnFitToWidthCommand();
    }

    public void FitToHeight()
    {
        OnFitToHeightCommand();
    }

    public void FitToMaxPagesAcross()
    {
        OnFitToMaxPagesAcrossCommand();
    }

    public void FitToMaxPagesAcross(int pagesAcross)
    {
        if (ValidateMaxPagesAcross(pagesAcross))
            DocumentScrollInfo?.FitColumns(pagesAcross);
        else
            throw new ArgumentOutOfRangeException(nameof(pagesAcross));
    }

    public void Find()
    {
        OnFindCommand();
    }

    public void ScrollPageUp()
    {
        OnScrollPageUpCommand();
    }

    public void ScrollPageDown()
    {
        OnScrollPageDownCommand();
    }

    public void ScrollPageLeft()
    {
        OnScrollPageLeftCommand();
    }

    public void ScrollPageRight()
    {
        OnScrollPageRightCommand();
    }

    public void MoveUp()
    {
        OnMoveUpCommand();
    }

    public void MoveDown()
    {
        OnMoveDownCommand();
    }

    public void MoveLeft()
    {
        OnMoveLeftCommand();
    }

    public void MoveRight()
    {
        OnMoveRightCommand();
    }

    public void IncreaseZoom()
    {
        OnIncreaseZoomCommand();
    }

    public void DecreaseZoom()
    {
        OnDecreaseZoomCommand();
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Walk the visual tree, locating those elements marked with the special
        // properties such as "I'm the Content area!"
        FindContentHost();

        // Create the Find toolbar and add it to our Visual Tree when appropriate.
        InstantiateFindToolBar();

        //Perf Tracing - DocumentViewer Visuals Created
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXStyleCreated);

        // If unset, we will set the ContextMenu property to null -- this will prevent the TextEditor
        // from overriding our ContextMenu with its own.  The TextEditor checks the UIScope (DocumentViewer)
        // not the RenderScope (DocumentGrid) for previously-set Context Menus, and if it finds one (or if
        // it finds that ContextMenu has explicitly been set to null, it will not override it.
        // Since DocumentViewer doesn't have a ContextMenu -- the ContextMenu is set on DocumentGrid which the
        // TextEditor won't find, we set ContextMenu to null here.
        // Yes, this seems, on the surface, to be a bit redundant -- but there is a difference between an
        // "unset null" and an "explicitly set" null to the Property engine that the TextEditor looks for.
        // We check that the ContextMenu is null because we don't want to override any user-specified ContextMenus.
        ContextMenu ??= null;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DocumentViewerAutomationPeer(this);
    }

    protected override void OnDocumentChanged()
    {
        // Validate the new document type
        if (Document is not FixedDocument and not FixedDocumentSequence
            and not null)
            throw new NotSupportedException(SR.DocumentViewerOnlySupportsFixedDocumentSequence);

        //Call the base so that TextEditors are attached.
        base.OnDocumentChanged();

        //Assign the content to DocumentGrid.
        AttachContent();

        // Update the toolbar with our current document state.
        _findToolbar?.DocumentLoaded = Document != null ? true : false;

        // We do not automatically go to the first page on the _first_ content
        // assignment, for two reasons:
        //  1) If this is the first assignment, then we're already there by default.
        //  2) The user may have specified vertical or horizontal offsets in markup or
        //     otherwise (<DocumentViewer VerticalOffset="1000">) and we need to honor
        //     those settings.
        if (!_firstDocumentAssignment)
            // Go to the first page of new content.
            OnGoToPageCommand(1);
        _firstDocumentAssignment = false;
    }

    protected override void OnBringIntoView(DependencyObject element, Rect rect, int pageNumber)
    {
        // DVBase will give us a 1-indexed page number, we convert to 0-indexed.
        var zeroIndexed = pageNumber - 1;
        if (zeroIndexed >= 0 && zeroIndexed < PageCount) DocumentScrollInfo.MakeVisible(element, rect, zeroIndexed);
    }

    protected override void OnPreviousPageCommand()
    {
        //Scroll to the previous row.
        DocumentScrollInfo?.ScrollToPreviousRow();
    }

    protected override void OnNextPageCommand()
    {
        //Scroll to the previous row.
        DocumentScrollInfo?.ScrollToNextRow();
    }

    protected override void OnFirstPageCommand()
    {
        //Scroll to the top of the document.
        DocumentScrollInfo?.MakePageVisible(0);
    }

    protected override void OnLastPageCommand()
    {
        //Scroll to the bottom of the document.
        DocumentScrollInfo?.MakePageVisible(PageCount - 1);
    }

    protected override void OnGoToPageCommand(int pageNumber)
    {
        // Check if we can go to the specified page.
        // and navigate there.
        if (CanGoToPage(pageNumber))
            //Scroll to the specified page in the document.
            if (DocumentScrollInfo != null)
            {
                // CanGoToPage should have guaranteed that this assert is always true.
                Invariant.Assert(pageNumber > 0, "PageNumber must be positive.");
                DocumentScrollInfo.MakePageVisible(pageNumber - 1);
            }
    }

    protected virtual void OnViewThumbnailsCommand()
    {
        DocumentScrollInfo?.ViewThumbnails();
    }

    protected virtual void OnFitToWidthCommand()
    {
        DocumentScrollInfo?.FitToPageWidth();
    }

    protected virtual void OnFitToHeightCommand()
    {
        DocumentScrollInfo?.FitToPageHeight();
    }

    protected virtual void OnFitToMaxPagesAcrossCommand()
    {
        DocumentScrollInfo?.FitColumns(MaxPagesAcross);
    }

    protected virtual void OnFitToMaxPagesAcrossCommand(int pagesAcross)
    {
        if (ValidateMaxPagesAcross(pagesAcross))
            DocumentScrollInfo?.FitColumns(pagesAcross);
        else
            throw new ArgumentOutOfRangeException(nameof(pagesAcross));
    }

    protected virtual void OnFindCommand()
    {
        GoToFind();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Look for Find specific key inputs and process them.
        // If the key is processed, this event will be marked handled.
        e = ProcessFindKeys(e);

        base.OnKeyDown(e);
    }

    protected virtual void OnScrollPageUpCommand()
    {
        DocumentScrollInfo?.PageUp();
    }

    protected virtual void OnScrollPageDownCommand()
    {
        DocumentScrollInfo?.PageDown();
    }

    protected virtual void OnScrollPageLeftCommand()
    {
        DocumentScrollInfo?.PageLeft();
    }

    protected virtual void OnScrollPageRightCommand()
    {
        DocumentScrollInfo?.PageRight();
    }

    protected virtual void OnMoveUpCommand()
    {
        DocumentScrollInfo?.LineUp();
    }

    protected virtual void OnMoveDownCommand()
    {
        DocumentScrollInfo?.LineDown();
    }

    protected virtual void OnMoveLeftCommand()
    {
        DocumentScrollInfo?.LineLeft();
    }

    protected virtual void OnMoveRightCommand()
    {
        DocumentScrollInfo?.LineRight();
    }

    protected virtual void OnIncreaseZoomCommand()
    {
        // Check if possible to zoom in
        if (CanIncreaseZoom)
        {
            // Update the zoom level index to the appropriate place.
            var oldZoom = Zoom;
            FindZoomLevelIndex();
            // As long as more zoomLevel's exist, increase zoom.
            if (_zoomLevelIndex > 0) _zoomLevelIndex--;

            // Set the zoom percentage, with _updatingInternalZoomLevel set to true to
            //   avoid resetting the zoom level index.
            _updatingInternalZoomLevel = true;
            Zoom = ZoomLevelCollection[_zoomLevelIndex];
            _updatingInternalZoomLevel = false;
        }
    }

    protected virtual void OnDecreaseZoomCommand()
    {
        // Check if possible to zoom out.
        if (CanDecreaseZoom)
        {
            // Update the zoom level index to the appropriate place.
            var oldZoom = Zoom;
            FindZoomLevelIndex();
            // If the current zoom value exists in the zoomLevelCollection, and can
            //   still be zoomed out, then zoom out another level.
            if (oldZoom == ZoomLevelCollection[_zoomLevelIndex] &&
                _zoomLevelIndex < ZoomLevelCollection.Length - 1)
                _zoomLevelIndex++;

            // Set the zoom percentage, with _updatingInternalZoomLevel set to true to
            //   avoid resetting the zoom level index.
            _updatingInternalZoomLevel = true;
            Zoom = ZoomLevelCollection[_zoomLevelIndex];
            _updatingInternalZoomLevel = false;
        }
    }

    protected override ReadOnlyCollection<DocumentPageView> GetPageViewsCollection(out bool changed)
    {
        ReadOnlyCollection<DocumentPageView> pageViews = null;

        //Save off the current value of our PageView changed flag so we can
        //return it to indicate if the collection has actually changed.
        changed = _pageViewCollectionChanged;

        //Reset the flag so that if this is called again before InvalidatePageViews is called
        //it'll reflect the unchanged-ness of the collection.
        _pageViewCollectionChanged = false;

        if (DocumentScrollInfo != null && DocumentScrollInfo.PageViews != null)
            //Return the current collection.
            pageViews = DocumentScrollInfo.PageViews;
        else
            //Return an empty collection (null is not valid).
            pageViews = [];

        return pageViews;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        // If no other controls in our Template have handled the event, we'll
        // take focus here.
        if (!e.Handled)
        {
            Focus();
            e.Handled = true;
        }
    }

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        if (e.Handled) return;

        //Get the state of the Ctrl key -- if it's pressed, we'll Zoom.
        //Otherwise we do nothing and let others handle this event.
        if (Keyboard.IsKeyDown(Key.LeftCtrl) ||
            Keyboard.IsKeyDown(Key.RightCtrl))
        {
            e.Handled = true;

            //Zoom based on the direction of the wheel.
            if (e.Delta < 0)
                DecreaseZoom();
            else
                IncreaseZoom();
        }
    }


    internal void InvalidateDocumentScrollInfo()
    {
        // We need to see if any IDocumentScrollInfo properties that DocumentViewer
        //   either exposes or makes use of have changed.  If so we invalidate properties
        //   or take actions here.

        // Any properties that are read only need to have the cache set and be invalidated
        // Settable DP's can be set directly (and should be, for validation)

        //Set our internal change flag.
        //DP Invalidation callbacks can check for this flag to see if a change originated
        //from our IDocumentScrollInfo object or not and take the appropriate action.
        //(Usually, if the IDSI caused the change to a DP, the invalidated callback won't need to
        //update the associated property on the IDSI.)
        _internalIDSIChange = true;

        SetValue(ExtentWidthPropertyKey, DocumentScrollInfo.ExtentWidth);
        SetValue(ExtentHeightPropertyKey, DocumentScrollInfo.ExtentHeight);
        SetValue(ViewportWidthPropertyKey, DocumentScrollInfo.ViewportWidth);
        SetValue(ViewportHeightPropertyKey, DocumentScrollInfo.ViewportHeight);

        if (HorizontalOffset != DocumentScrollInfo.HorizontalOffset)
            HorizontalOffset = DocumentScrollInfo.HorizontalOffset;

        if (VerticalOffset != DocumentScrollInfo.VerticalOffset) VerticalOffset = DocumentScrollInfo.VerticalOffset;

        // IDSI is 0-indexed
        SetValue(MasterPageNumberPropertyKey, DocumentScrollInfo.FirstVisiblePageNumber + 1);

        // Convert IDocumentScrollInfo.Scale into 100-based percentage value for comparison.
        var scrollZoom = ScaleToZoom(DocumentScrollInfo.Scale);
        if (Zoom != scrollZoom) Zoom = scrollZoom;

        if (MaxPagesAcross != DocumentScrollInfo.MaxPagesAcross) MaxPagesAcross = DocumentScrollInfo.MaxPagesAcross;

        //Reset our internal change flag.
        _internalIDSIChange = false;
    }

    internal void InvalidatePageViewsInternal()
    {
        //Our PageView collection has changed, set the flag.
        _pageViewCollectionChanged = true;
        InvalidatePageViews();
    }

    internal bool BringPointIntoView(Point point)
    {
        if (DocumentScrollInfo is FrameworkElement grid)
        {
            //Calculate the bounds of the DocumentGrid relative to the bounds of DocumentViewer
            var tr = TransformToDescendant(grid) as Transform;
            var gridRect = Rect.Transform(new Rect(grid.RenderSize),
                tr.Value);
            var verticalOffset = VerticalOffset;
            var horizontalOffset = HorizontalOffset;

            //Scroll the point into view Vertically.
            if (point.Y > gridRect.Y + gridRect.Height)
                verticalOffset += point.Y - (gridRect.Y + gridRect.Height);
            else if (point.Y < gridRect.Y) verticalOffset -= gridRect.Y - point.Y;

            //Scroll the point into view Horizontally.
            if (point.X < gridRect.X)
                horizontalOffset -= gridRect.X - point.X;
            else if (point.X > gridRect.X + gridRect.Width) horizontalOffset += point.X - (gridRect.X + gridRect.Width);

            VerticalOffset = Math.Max(verticalOffset, 0.0);
            HorizontalOffset = Math.Max(horizontalOffset, 0.0);
        }

        return false;
    }


    private static void CreateCommandBindings()
    {
        // Create our generic ExecutedRoutedEventHandler.
        ExecutedRoutedEventHandler executeHandler = ExecutedRoutedEventHandler;

        // Create our generic QueryEnabledStatusHandler
        CanExecuteRoutedEventHandler queryEnabledHandler = QueryEnabledHandler;

        //
        // Command: ViewThumbnails
        //          Tells DocumentViewer to display thumbnails.
        ViewThumbnailsCommand = new RoutedUICommand(SR.DocumentViewerViewThumbnailsCommandText,
            "ViewThumbnailsCommand",
            typeof(DocumentViewer),
            null);

        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ViewThumbnailsCommand,
            executeHandler,
            queryEnabledHandler);
        //no key gesture

        //
        // Command: FitToWidth
        //          Tells DocumentViewer to zoom to the document width.
        FitToWidthCommand = new RoutedUICommand(
            SR.DocumentViewerViewFitToWidthCommandText,
            "FitToWidthCommand",
            typeof(DocumentViewer),
            null);

        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            FitToWidthCommand,
            executeHandler,
            queryEnabledHandler,
            new KeyGesture(Key.D2, ModifierKeys.Control));

        //
        // Command: FitToHeight
        //          Tells DocumentViewer to zoom to the document height.
        FitToHeightCommand = new RoutedUICommand(
            SR.DocumentViewerViewFitToHeightCommandText,
            "FitToHeightCommand",
            typeof(DocumentViewer),
            null);

        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            FitToHeightCommand,
            executeHandler,
            queryEnabledHandler);
        //no key gesture

        //
        // Command: MaxPagesAcross
        //          Sets the MaxPagesAcross to the value provided.
        FitToMaxPagesAcrossCommand = new RoutedUICommand(
            SR.DocumentViewerViewFitToMaxPagesAcrossCommandText,
            "FitToMaxPagesAcrossCommand",
            typeof(DocumentViewer),
            null);

        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            FitToMaxPagesAcrossCommand,
            executeHandler,
            queryEnabledHandler);
        //no key gesture


        // Command: ApplicationCommands.Find - Ctrl+F
        //          Invokes DocumentViewer's Find dialog.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ApplicationCommands.Find,
            executeHandler,
            queryEnabledHandler);

        //
        // Command: ComponentCommands.ScrollPageUp - PageUp
        //          Causes DocumentViewer to scroll a Viewport up.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.ScrollPageUp,
            executeHandler,
            queryEnabledHandler,
            Key.PageUp);

        //
        // Command: ComponentCommands.ScrollPageDown - PageDown
        //          Causes DocumentViewer to scroll a Viewport down.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.ScrollPageDown,
            executeHandler,
            queryEnabledHandler,
            Key.PageDown);

        //
        // Command: ComponentCommands.ScrollPageLeft
        //          Causes DocumentViewer to scroll a Viewport to the left.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.ScrollPageLeft,
            executeHandler,
            queryEnabledHandler);
        //no key gesture

        //
        // Command: ComponentCommands.ScrollPageRight
        //          Causes DocumentViewer to scroll a Viewport to the right.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.ScrollPageRight,
            executeHandler,
            queryEnabledHandler);
        //no key gesture

        //
        // Command: ComponentCommands.MoveUp - Up
        //          Causes DocumentViewer to scroll the Viewport up by 16px.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.MoveUp,
            executeHandler,
            queryEnabledHandler,
            Key.Up);

        //
        // Command: ComponentCommands.MoveDown - Down
        //          Causes DocumentViewer to scroll the Viewport down by 16px.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.MoveDown,
            executeHandler,
            queryEnabledHandler,
            Key.Down);

        //
        // Command: ComponentCommands.MoveLeft - Left
        //          Causes DocumentViewer to scroll a Viewport left by 16px.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.MoveLeft,
            executeHandler,
            queryEnabledHandler,
            Key.Left);

        //
        // Command: ComponentCommands.MoveRight - Right
        //          Causes DocumentViewer to scroll a Viewport right by 16px.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            ComponentCommands.MoveRight,
            executeHandler,
            queryEnabledHandler,
            Key.Right);

        //
        // Command: NavigationCommands.Zoom
        //          Sets DocumentViewer's Zoom to the specified level.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.Zoom,
            executeHandler,
            queryEnabledHandler);
        //no key gesture

        //
        // Command: NavigationCommands.IncreaseZoom
        //          Causes DocumentViewer to zoom in on the content.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.IncreaseZoom,
            executeHandler,
            queryEnabledHandler,
            // Ctrl+Numpad '+'
            new KeyGesture(Key.Add, ModifierKeys.Control),
            // Ctrl+Numpad '+' (In case shift is held down)
            new KeyGesture(Key.Add, ModifierKeys.Shift | ModifierKeys.Control),
            // Ctrl+'+'
            new KeyGesture(Key.OemPlus, ModifierKeys.Control),
            // Ctrl+'+' (In case shift is held down)
            new KeyGesture(Key.OemPlus, ModifierKeys.Shift | ModifierKeys.Control));

        //
        // Command: NavigationCommands.DecreaseZoom
        //          Causes DocumentViewer to zoom out of the content.
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.DecreaseZoom,
            executeHandler,
            queryEnabledHandler,
            // Ctrl+Numpad '-'
            new KeyGesture(Key.Subtract, ModifierKeys.Control),
            // Ctrl+Numpad '-' (In case shift is held down)
            new KeyGesture(Key.Subtract, ModifierKeys.Shift | ModifierKeys.Control),
            // Ctrl+'-'
            new KeyGesture(Key.OemMinus, ModifierKeys.Control),
            // Ctrl+'-' (In case shift is held down)
            new KeyGesture(Key.OemMinus, ModifierKeys.Shift | ModifierKeys.Control));

        // Command: NavigationCommands.PreviousPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.PreviousPage,
            executeHandler,
            queryEnabledHandler,
            new KeyGesture(Key.PageUp, ModifierKeys.Control));

        // Command: NavigationCommands.NextPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.NextPage,
            executeHandler,
            queryEnabledHandler,
            new KeyGesture(Key.PageDown, ModifierKeys.Control));

        // Command: NavigationCommands.FirstPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.FirstPage,
            executeHandler,
            queryEnabledHandler,
            new KeyGesture(Key.Home, ModifierKeys.Control));

        // Command: NavigationCommands.FirstPage
        CommandHelpers.RegisterCommandHandler(typeof(DocumentViewer),
            NavigationCommands.LastPage,
            executeHandler,
            queryEnabledHandler,
            new KeyGesture(Key.End, ModifierKeys.Control));


        //Register input bindings for keyboard shortcuts that require
        //Command Parameters:

        //Zoom 100%: Requires a CommandParameter of 100.0 with the Zoom Command.
        //Bound to Ctrl+1.
        InputBinding zoom100InputBinding =
            new(NavigationCommands.Zoom,
                new KeyGesture(Key.D1, ModifierKeys.Control))
            {
                CommandParameter = 100.0
            };

        CommandManager.RegisterClassInputBinding(typeof(DocumentViewer),
            zoom100InputBinding);

        //Whole Page: Requires a CommandParameter of 1 with the FitToMaxPagesAcross Command.
        //Bound to Ctrl+3.
        InputBinding wholePageInputBinding =
            new(FitToMaxPagesAcrossCommand,
                new KeyGesture(Key.D3, ModifierKeys.Control))
            {
                CommandParameter = 1
            };

        CommandManager.RegisterClassInputBinding(typeof(DocumentViewer),
            wholePageInputBinding);

        //Two Pages: Requires a CommandParameter of 2 with the FitToMaxPagesAcross Command.
        //Bound to Ctrl+4.
        InputBinding twoPagesInputBinding =
            new(FitToMaxPagesAcrossCommand,
                new KeyGesture(Key.D4, ModifierKeys.Control))
            {
                CommandParameter = 2
            };

        CommandManager.RegisterClassInputBinding(typeof(DocumentViewer),
            twoPagesInputBinding);
    }

    private static void QueryEnabledHandler(object target, CanExecuteRoutedEventArgs args)
    {
        var dv = target as DocumentViewer;
        Invariant.Assert(dv != null, "Target of QueryEnabledEvent must be DocumentViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // If the target is not a DocumentViewer we silently return (but note that
        // we have Asserted this above.)
        if (dv == null) return;

        // Mark this event as handled so that the CanExecute handler on the base
        // doesn't override our settings.
        args.Handled = true;

        // Now we set the IsEnabled flag based on the Command that fired this event
        // and the current state of DocumentViewer.
        if (args.Command == ViewThumbnailsCommand ||
            args.Command == FitToWidthCommand ||
            args.Command == FitToHeightCommand ||
            args.Command == FitToMaxPagesAcrossCommand ||
            args.Command == NavigationCommands.Zoom)
        {
            // Fit and Zoom operations are always enabled.
            args.CanExecute = true;
        }
        else if (args.Command == ApplicationCommands.Find)
        {
            //Find can only operate if we have a TextEditor.
            args.CanExecute = dv.TextEditor != null;
        }
        else if (args.Command == ComponentCommands.ScrollPageUp ||
                 args.Command == ComponentCommands.MoveUp)
        {
            // Enabling the Move/Scroll Up Commands is tied to the
            // state of the CanMoveUp property.
            args.CanExecute = dv.CanMoveUp;
        }
        else if (args.Command == ComponentCommands.ScrollPageDown ||
                 args.Command == ComponentCommands.MoveDown)
        {
            // Enabling the Move/Scroll Down Commands is tied to the
            // state of the CanMoveDown property.
            args.CanExecute = dv.CanMoveDown;
        }
        else if (args.Command == ComponentCommands.ScrollPageLeft ||
                 args.Command == ComponentCommands.MoveLeft)
        {
            // Enabling the Move/Scroll Left Commands is tied to the
            // state of the CanMoveLeft property.
            args.CanExecute = dv.CanMoveLeft;
        }
        else if (args.Command == ComponentCommands.ScrollPageRight ||
                 args.Command == ComponentCommands.MoveRight)
        {
            // Enabling the Move/Scroll Right Commands is tied to the
            // state of the CanMoveRight property.
            args.CanExecute = dv.CanMoveRight;
        }
        else if (args.Command == NavigationCommands.IncreaseZoom)
        {
            // Zooming in is only allowed if DocumentViewer has a valid Document assigned
            // and can increase zoom.
            args.CanExecute = dv.CanIncreaseZoom;
        }
        else if (args.Command == NavigationCommands.DecreaseZoom)
        {
            // Zooming out is only allowed if DocumentViewer has a valid Document assigned
            // and can decrease zoom.
            args.CanExecute = dv.CanDecreaseZoom;
        }
        else if (args.Command == NavigationCommands.PreviousPage
                 || args.Command == NavigationCommands.FirstPage)
        {
            // Enabling the PreviousPage and FirstPage Commands is tied
            // to the state of the CanGoToPreviousPage property.
            args.CanExecute = dv.CanGoToPreviousPage;
        }
        else if (args.Command == NavigationCommands.NextPage
                 || args.Command == NavigationCommands.LastPage)
        {
            // Enabling the NextPage and LastPage Commands is tied
            // to the state of the CanGoToNextPage property.
            args.CanExecute = dv.CanGoToNextPage;
        }
        else if (args.Command == NavigationCommands.GoToPage)
        {
            // This command is always enabled as long as there is a document loaded.
            args.CanExecute = dv.Document != null;
        }
        else
        {
            args.Handled = false;
            // If we get here then we missed a Command above.
            // We assert to indicate the failure.
            Invariant.Assert(false, "Command not handled in QueryEnabledHandler.");
        }
    }

    private static void ExecutedRoutedEventHandler(object target, ExecutedRoutedEventArgs args)
    {
        var dv = target as DocumentViewer;
        Invariant.Assert(dv != null, "Target of ExecuteEvent must be DocumentViewer.");
        Invariant.Assert(args != null, "args cannot be null.");

        // If the target is not a DocumentViewer we silently return (but note that
        // we have Asserted this above.)
        if (dv == null) return;

        // Now we execute the method corresponding to the Command that fired this event;
        // each Command has its own protected virtual method that performs the operation
        // corresponding to the Command.
        if (args.Command == ViewThumbnailsCommand)
            dv.OnViewThumbnailsCommand();
        else if (args.Command == FitToWidthCommand)
            dv.OnFitToWidthCommand();
        else if (args.Command == FitToHeightCommand)
            dv.OnFitToHeightCommand();
        else if (args.Command == FitToMaxPagesAcrossCommand)
            DoFitToMaxPagesAcross(dv, args.Parameter);
        else if (args.Command == ApplicationCommands.Find)
            dv.OnFindCommand();
        else if (args.Command == ComponentCommands.ScrollPageUp)
            dv.OnScrollPageUpCommand();
        else if (args.Command == ComponentCommands.ScrollPageDown)
            dv.OnScrollPageDownCommand();
        else if (args.Command == ComponentCommands.ScrollPageLeft)
            dv.OnScrollPageLeftCommand();
        else if (args.Command == ComponentCommands.ScrollPageRight)
            dv.OnScrollPageRightCommand();
        else if (args.Command == ComponentCommands.MoveUp)
            dv.OnMoveUpCommand();
        else if (args.Command == ComponentCommands.MoveDown)
            dv.OnMoveDownCommand();
        else if (args.Command == ComponentCommands.MoveLeft)
            dv.OnMoveLeftCommand();
        else if (args.Command == ComponentCommands.MoveRight)
            dv.OnMoveRightCommand();
        else if (args.Command == NavigationCommands.Zoom)
            DoZoom(dv, args.Parameter);
        else if (args.Command == NavigationCommands.DecreaseZoom)
            dv.DecreaseZoom();
        else if (args.Command == NavigationCommands.IncreaseZoom)
            dv.IncreaseZoom();
        else if (args.Command == NavigationCommands.PreviousPage)
            dv.PreviousPage();
        else if (args.Command == NavigationCommands.NextPage)
            dv.NextPage();
        else if (args.Command == NavigationCommands.FirstPage)
            dv.FirstPage();
        else if (args.Command == NavigationCommands.LastPage)
            dv.LastPage();
        else
            Invariant.Assert(false, "Command not handled in ExecutedRoutedEventHandler.");
    }

    private static void DoFitToMaxPagesAcross(DocumentViewer dv, object data)
    {
        // Check that args is valid
        ArgumentNullException.ThrowIfNull(data);

        var columnValue = 0;
        var isValidArg = true;

        // If data is an int, then cast
        if (data is int)
            columnValue = (int)data;
        // If args.Data is a string, then parse
        else if (data is string)
            try
            {
                columnValue = Convert.ToInt32((string)data, CultureInfo.CurrentCulture);
            }
            // Catch only the expected parse exceptions
            catch (ArgumentNullException)
            {
                isValidArg = false;
            }
            catch (FormatException)
            {
                isValidArg = false;
            }
            catch (OverflowException)
            {
                isValidArg = false;
            }

        // Argument wasn't a valid int, throw an exception.
        if (!isValidArg) throw new ArgumentException(SR.DocumentViewerArgumentMustBeInteger, nameof(data));

        dv.OnFitToMaxPagesAcrossCommand(columnValue);
    }

    private static void DoZoom(DocumentViewer dv, object data)
    {
        // Check that args is valid
        ArgumentNullException.ThrowIfNull(data);

        // If a ZoomConverter doesn't exist, create one.
        dv._zoomPercentageConverter ??= new ZoomPercentageConverter();

        // Use ZoomConverter to convert argument to zoom value.
        // We use InvariantCulture because the Command arguments are typically
        // defined in XAML or code, which is culture invariant.
        var zoomValue = dv._zoomPercentageConverter.ConvertBack(data, typeof(double),
            null, CultureInfo.InvariantCulture);

        // Argument wasn't a valid percent, throw an exception.
        if (zoomValue == DependencyProperty.UnsetValue)
            throw new ArgumentException(SR.DocumentViewerArgumentMustBePercentage, nameof(data));
        dv.Zoom = (double)zoomValue;
    }


    private static void RegisterMetadata()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DocumentViewer),
            new FrameworkPropertyMetadata(typeof(DocumentViewer)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(DocumentViewer));
    }

    private void SetUp()
    {
        // Enable selection.
        IsSelectionEnabled = true;

        // Set the TextBox.AcceptsReturn flag -- this will disable the "select everything on focus"
        // behavior of the TextEditor.
        // We reset the TextBox.AcceptsTab property to keep the TextEditor from eating Tab.
        SetValue(TextBox.AcceptsTabProperty, false);

        // Construct the DocumentGrid.
        CreateIDocumentScrollInfo();
    }

    private void CreateIDocumentScrollInfo()
    {
        if (DocumentScrollInfo == null)
        {
            // Construct IDocumentScrollInfo (DocumentGrid).
            DocumentScrollInfo = new DocumentGrid
            {
                DocumentViewerOwner = this
            };

            //If IDocumentScrollInfo is a FrameworkElement we can give it a
            //Name for automation.
            if (DocumentScrollInfo is FrameworkElement fe)
            {
                fe.Name = "DocumentGrid";
                fe.Focusable = false;

                //We don't allow Tabbing to the IDocumentScrollInfo --
                //The ScrollViewer parent is what is tabbed to.
                fe.SetValue(KeyboardNavigation.IsTabStopProperty, false);

                TextEditorRenderScope = fe;
            }
        }

        //Assign our content to the IDSI.
        AttachContent();

        //Give the IDocumentScrollInfo object default values for important properties.
        DocumentScrollInfo.VerticalPageSpacing = VerticalPageSpacing;
        DocumentScrollInfo.HorizontalPageSpacing = HorizontalPageSpacing;
    }

    private void AttachContent()
    {
        DocumentScrollInfo.Content = Document != null ? Document.DocumentPaginator as DynamicDocumentPaginator : null;
        IsSelectionEnabled = true;
    }

    private void FindContentHost()
    {
        // Find the "special" element in the tree marked as the
        //   ContentHost.  This element must exist or we throw.

        // Make sure contentHost exists.  This wouldn't be much of a DocumentViewer if it didn't,
        //   since we need someplace to throw our IDocumentScrollInfo so we can display documents.
        // Throw an exception if it doesn't exist.
        if (Template.FindName(_contentHostName, this) is not ScrollViewer contentHost)
            throw new NotSupportedException(SR.DocumentViewerStyleMustIncludeContentHost);

        ScrollViewer = contentHost;
        ScrollViewer.Focusable = false;

        Invariant.Assert(DocumentScrollInfo != null, "IDocumentScrollInfo cannot be null.");
        //Make the IDSI the child of the ScrollViewer.
        ScrollViewer.Content = DocumentScrollInfo;
        ScrollViewer.ScrollInfo = DocumentScrollInfo;

        // Set IDocumentScrollInfo's content if its content is invalid.
        if (DocumentScrollInfo.Content != Document) AttachContent();
    }


    private void InstantiateFindToolBar()
    {
        //First, find the correct place to insert toolbar.

        // Location is defined by named element, FindToolbarHost.

        // Only create and hook up the toolbar, if we found a place to put it.
        if (Template.FindName(_findToolBarHostName, this) is ContentControl findHost)
        {
            if (_findToolbar == null)
            {
                // create the new object
                _findToolbar = new FindToolBar();

                // add the event handlers
                _findToolbar.FindClicked += OnFindInvoked;

                //set initial DocumentLoaded state.
                _findToolbar.DocumentLoaded = Document != null ? true : false;
            }

            // Now insert the toolbar, if it isn't already parented elsewhere.
            // (It will have been disconnected from DocumentViewer on a Theme or
            // Template change.)
            if (!_findToolbar.IsAncestorOf(this)) ((IAddChild)findHost).AddChild(_findToolbar);
        }
    }

    private void OnFindInvoked(object sender, EventArgs e)
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXFindBegin);
        try
        {
            if (_findToolbar != null && TextEditor != null)
            {
                var findResult = Find(_findToolbar);

                // If we found something, select it.
                if (findResult != null && !findResult.IsEmpty)
                {
                    //Give ourselves focus, this ensures that the selection
                    //will be made visible after it's made.
                    Focus();

                    DocumentScrollInfo?.MakeSelectionVisible();

                    //Put the focus back on the Find Toolbar's TextBox to search again.
                    _findToolbar.GoToTextBox();
                }
                else
                {
                    // No, we did not find anything.  Alert the user.

                    // build our message string.
                    var messageString = _findToolbar.SearchUp
                        ? SR.DocumentViewerSearchUpCompleteLabel
                        : SR.DocumentViewerSearchDownCompleteLabel;

                    messageString = string.Format(
                        CultureInfo.CurrentCulture,
                        messageString,
                        _findToolbar.SearchText);

                    Window wnd = null;
                    if (Application.Current != null && Application.Current.CheckAccess())
                        wnd = Application.Current.MainWindow;

                    MS.Internal.PresentationFramework.SecurityHelper.ShowMessageBoxHelper(
                        wnd,
                        messageString,
                        SR.DocumentViewerSearchCompleteTitle,
                        MessageBoxButton.OK,
                        MessageBoxImage.Asterisk);
                }
            }
        }
        finally
        {
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXFindEnd);
        }
    }

    private void GoToFind()
    {
        _findToolbar?.GoToTextBox();
    }


    private KeyEventArgs ProcessFindKeys(KeyEventArgs e)
    {
        if (_findToolbar == null || Document == null)
            // Short-circuit. Find isn't enabled,
            // just exit.
            return e;

        // F3 -- Invoke Find
        if (e.Key == Key.F3)
        {
            e.Handled = true;

            //If the Shift key is also pressed, then search up.
            _findToolbar.SearchUp = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            OnFindInvoked(this, EventArgs.Empty);
        }

        return e;
    }


    private void FindZoomLevelIndex()
    {
        // If the index is not in a valid location, update it to the list start.
        if (_zoomLevelIndex < 0 || _zoomLevelIndex >= ZoomLevelCollection.Length)
        {
            _zoomLevelIndex = 0;
            _zoomLevelIndexValid = false;
        }

        // Check if the current index is in the correct location in the list.
        if (!_zoomLevelIndexValid)
        {
            // Since the index is not in the correct location in the list
            //  (ie the Zoom was set by another means), then
            //   search the list of possible zooms for the correct location.
            var currentZoom = Zoom;

            // Currently this search is done using a linear method which is
            // fine given the small size of the list.  If we increase the list
            // size, then a simple binary search could increaes performance.

            // Search the list of zoom's from highest to lowest until the
            //   appropriate "floor" level (level equal to, or
            //   lower than the current zoom) is found.
            int loopIndex;
            for (loopIndex = 0; loopIndex < ZoomLevelCollection.Length - 1; loopIndex++)
                if (currentZoom >= ZoomLevelCollection[loopIndex])
                    // Closest equal or lower match found
                    break;

            // Assign the current zoom level, and mark that our index is valid
            //   (for future Increase / Decrease zoom calls).
            _zoomLevelIndex = loopIndex;
            _zoomLevelIndexValid = true;
        }
    }

    private static bool DoubleValue_Validate(object value)
    {
        // Place this helper method
        // in a location with standard utilities.

        bool ok;

        // Ensure value is double
        if (value is double checkValue)
        {
            // Check if double is within an assumed range
            if (double.IsNaN(checkValue) ||
                double.IsInfinity(checkValue))
                ok = false;
            else
                ok = true;
        }
        else
        {
            ok = false;
        }

        return ok;
    }

    private static double ScaleToZoom(double scale)
    {
        return scale * 100.0;
    }

    private static double ZoomToScale(double zoom)
    {
        return zoom / 100.0;
    }


    private static bool ValidateOffset(object value)
    {
        return DoubleValue_Validate(value) && (double)value >= 0.0;
    }

    private static void OnHorizontalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;
        var newOffset = (double)e.NewValue;

        // If the HorizontalOffset has changed and it isn't due to a change that originated
        // from our IDocumentScrollInfo object, then set the new offset value on the IDocumentScrollInfo.
        if (!dv._internalIDSIChange && dv.DocumentScrollInfo != null)
            dv.DocumentScrollInfo.SetHorizontalOffset(newOffset);
        dv.SetValue(CanMoveLeftPropertyKey, newOffset > 0.0);
        dv.SetValue(CanMoveRightPropertyKey, newOffset < dv.ExtentWidth - dv.ViewportWidth);
    }

    private static void OnVerticalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;
        var newOffset = (double)e.NewValue;

        // If the VerticalOffset has changed and it isn't due to a change that originated
        // from our IDocumentScrollInfo object, then set the new offset value on the IDocumentScrollInfo.
        if (!dv._internalIDSIChange && dv.DocumentScrollInfo != null)
            dv.DocumentScrollInfo.SetVerticalOffset(newOffset);
        dv.SetValue(CanMoveUpPropertyKey, newOffset > 0.0);
        dv.SetValue(CanMoveDownPropertyKey, newOffset < dv.ExtentHeight - dv.ViewportHeight);
    }

    private static void OnExtentWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;
        dv.SetValue(CanMoveRightPropertyKey, dv.HorizontalOffset < (double)e.NewValue - dv.ViewportWidth);
    }

    private static void OnExtentHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;
        dv.SetValue(CanMoveDownPropertyKey, dv.VerticalOffset < (double)e.NewValue - dv.ViewportHeight);
    }

    private static void OnViewportWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;
        var newWidth = (double)e.NewValue;
        dv.SetValue(CanMoveRightPropertyKey, dv.HorizontalOffset < dv.ExtentWidth - (double)e.NewValue);
    }

    private static void OnViewportHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;
        var newHeight = (double)e.NewValue;
        dv.SetValue(CanMoveDownPropertyKey, dv.VerticalOffset < dv.ExtentHeight - newHeight);
    }

    private static void OnShowPageBordersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;

        // If the ShowPageBorders has changed, then set the new value on the IDocumentScrollInfo.
        dv.DocumentScrollInfo?.ShowPageBorders = (bool)e.NewValue;
    }

    private static object CoerceZoom(DependencyObject d, object value)
    {
        var checkValue = (double)value;
        if (checkValue < DocumentViewerConstants.MinimumZoom) return DocumentViewerConstants.MinimumZoom;

        if (checkValue > DocumentViewerConstants.MaximumZoom) return DocumentViewerConstants.MaximumZoom;

        return value;
    }

    private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;

        // If the ZoomPercentage has changed, then update the IDocumentScrollInfo.
        if (dv.DocumentScrollInfo != null)
        {
            var newZoom = (double)e.NewValue;
            if (!dv._internalIDSIChange)
            {
                //Perf Tracing - Mark Zoom Change Start
                EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXPS, EventTrace.Event.WClientDRXZoom, (int)newZoom);

                // Set the new zoom scale on IDocumentScrollInfo
                dv.DocumentScrollInfo.SetScale(ZoomToScale(newZoom));
            }

            dv.SetValue(CanIncreaseZoomPropertyKey, newZoom < DocumentViewerConstants.MaximumZoom);
            dv.SetValue(CanDecreaseZoomPropertyKey, newZoom > DocumentViewerConstants.MinimumZoom);

            // If the zoom was not set by Increase / DecreaseZoom commands,
            //    then invalidate the zoom level index.
            if (!dv._updatingInternalZoomLevel) dv._zoomLevelIndexValid = false;
        }
    }


    private static bool ValidateMaxPagesAcross(object value)
    {
        var checkValue = (int)value;

        return checkValue > 0 && checkValue <= DocumentViewerConstants.MaximumMaxPagesAcross;
    }

    private static void OnMaxPagesAcrossChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;

        //regardless of whether the value of MaxPagesAcross has actually changed.
        //Setting this property will cause content to reflow or rescale to fit and we
        //want this to happen even if the same number of columns will be visible.
        //As an example, if we're at 500% showing 1 page, setting MaxPagesAcross to 1 will
        //cause the Zoom to change to show precisely one column.
        if (!dv._internalIDSIChange) dv.DocumentScrollInfo.SetColumns((int)e.NewValue);
    }

    private static bool ValidatePageSpacing(object value)
    {
        return DoubleValue_Validate(value) && (double)value >= 0.0;
    }

    private static void OnVerticalPageSpacingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;

        // If the VerticalPageSpacing has changed, then set the new value on IDocumentScrollInfo.
        dv.DocumentScrollInfo?.VerticalPageSpacing = (double)e.NewValue;
    }

    private static void OnHorizontalPageSpacingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (DocumentViewer)d;

        // If the HorizontalPageSpacing has changed, then set the new value on IDocumentScrollInfo.
        dv.DocumentScrollInfo?.HorizontalPageSpacing = (double)e.NewValue;
    }
}