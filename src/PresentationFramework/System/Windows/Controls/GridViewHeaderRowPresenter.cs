// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
// NotifyCollectionChangedAction
// DesignerSerializationVisibility
// AutomationPeer
// GridViewRowPresenterBase
// MouseEventArgs
// SolidColorBrush

// Helper


namespace System.Windows.Controls;

[StyleTypedProperty(Property = "ColumnHeaderContainerStyle", StyleTargetType = typeof(GridViewColumnHeader))]
public class GridViewHeaderRowPresenter : GridViewRowPresenterBase
{
    // the threshold for horizontal move when header dragging
    private const double c_thresholdX = 4.0;


    public static readonly DependencyProperty ColumnHeaderContainerStyleProperty =
        GridView.ColumnHeaderContainerStyleProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter),
            new FrameworkPropertyMetadata(
                PropertyChanged)
        );


    public static readonly DependencyProperty ColumnHeaderTemplateProperty =
        GridView.ColumnHeaderTemplateProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter),
            new FrameworkPropertyMetadata(
                PropertyChanged)
        );


    public static readonly DependencyProperty ColumnHeaderTemplateSelectorProperty =
        GridView.ColumnHeaderTemplateSelectorProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter),
            new FrameworkPropertyMetadata(
                PropertyChanged)
        );


    public static readonly DependencyProperty ColumnHeaderStringFormatProperty =
        GridView.ColumnHeaderStringFormatProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter),
            new FrameworkPropertyMetadata(
                PropertyChanged)
        );


    public static readonly DependencyProperty AllowsColumnReorderProperty =
        GridView.AllowsColumnReorderProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter)
        );


    public static readonly DependencyProperty ColumnHeaderContextMenuProperty =
        GridView.ColumnHeaderContextMenuProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter),
            new FrameworkPropertyMetadata(
                PropertyChanged)
        );


    public static readonly DependencyProperty ColumnHeaderToolTipProperty =
        GridView.ColumnHeaderToolTipProperty.AddOwner(
            typeof(GridViewHeaderRowPresenter),
            new FrameworkPropertyMetadata(
                PropertyChanged)
        );

    private static readonly DependencyProperty[][] s_DPList =
    [
        // DPs on GridViewHeaderRowPresenter
        [
            ColumnHeaderContainerStyleProperty,
            ColumnHeaderTemplateProperty,
            ColumnHeaderTemplateSelectorProperty,
            ColumnHeaderStringFormatProperty,
            ColumnHeaderContextMenuProperty,
            ColumnHeaderToolTipProperty
        ],

        // DPs on GridViewColumn
        [
            GridViewColumn.HeaderContainerStyleProperty,
            GridViewColumn.HeaderTemplateProperty,
            GridViewColumn.HeaderTemplateSelectorProperty,
            GridViewColumn.HeaderStringFormatProperty,
            null,
            null
        ],

        // DPs on GridViewColumnHeader
        [
            StyleProperty,
            GridViewColumnHeader.ContentTemplateProperty,
            GridViewColumnHeader.ContentTemplateSelectorProperty,
            GridViewColumnHeader.ContentStringFormatProperty,
            ContextMenuProperty,
            ToolTipProperty
        ]
    ];

    // current mouse position (position relative to GridViewHeaderRowPresenter)
    private Point _currentPos;

    // destination column index when finish dragging
    private int _desColumnIndex;

    // source header when header dragging
    private GridViewColumnHeader _draggingSrcHeader;
    private GridViewColumnHeader _floatingHeader;
    private List<GridViewColumnHeader> _gvHeaders;

    private bool _gvHeadersValid;
    private ScrollViewer _headerSV;

    private List<Rect> _headersPositionList;
    private Separator _indicator;

    // indicating column is changed or created for the first
    private bool _isColumnChangedOrCreated;

    // indicating if header is dragging
    private bool _isHeaderDragging;

    // parent ItemsControl
    private ItemsControl _itemsControl;

    private ScrollViewer _mainSV;
    private GridViewColumnHeader _paddingHeader;

    // indicating a mouse down, ready to drag the header
    private bool _prepareDragging;

    // relative start position when dragging (position relative to Header)
    private Point _relativeStartPos;

    // start column index when begin dragging
    private int _startColumnIndex;

    // start position when dragging (position relative to GridViewHeaderRowPresenter)
    private Point _startPos;

    public Style ColumnHeaderContainerStyle
    {
        get => (Style)GetValue(ColumnHeaderContainerStyleProperty);
        set => SetValue(ColumnHeaderContainerStyleProperty, value);
    }

    public DataTemplate ColumnHeaderTemplate
    {
        get => (DataTemplate)GetValue(ColumnHeaderTemplateProperty);
        set => SetValue(ColumnHeaderTemplateProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector ColumnHeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(ColumnHeaderTemplateSelectorProperty);
        set => SetValue(ColumnHeaderTemplateSelectorProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ColumnHeaderStringFormat
    {
        get => (string)GetValue(ColumnHeaderStringFormatProperty);
        set => SetValue(ColumnHeaderStringFormatProperty, value);
    }

    public bool AllowsColumnReorder
    {
        get => (bool)GetValue(AllowsColumnReorderProperty);
        set => SetValue(AllowsColumnReorderProperty, value);
    }

    public ContextMenu ColumnHeaderContextMenu
    {
        get => (ContextMenu)GetValue(ColumnHeaderContextMenuProperty);
        set => SetValue(ColumnHeaderContextMenuProperty, value);
    }

    public object ColumnHeaderToolTip
    {
        get => GetValue(ColumnHeaderToolTipProperty);
        set => SetValue(ColumnHeaderToolTipProperty, value);
    }


    //Return the actual column headers array
    internal List<GridViewColumnHeader> ActualColumnHeaders
    {
        get
        {
            if (_gvHeaders == null || !_gvHeadersValid)
            {
                _gvHeadersValid = true;
                _gvHeaders = new List<GridViewColumnHeader>();
                if (Columns != null)
                {
                    var children = InternalChildren;

                    for (int i = 0, count = Columns.Count; i < count; ++i)
                        if (children[GetVisualIndex(i)] is GridViewColumnHeader header)
                            _gvHeaders.Add(header);
                }
            }

            return _gvHeaders;
        }
    }

    // Store the column header's position in visual tree
    // including the padding header
    private List<Rect> HeadersPositionList
    {
        get
        {
            _headersPositionList ??= new List<Rect>();

            return _headersPositionList;
        }
    }

    private static void PropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var presenter = (GridViewHeaderRowPresenter)d;

        if (e.Property == ColumnHeaderTemplateProperty || e.Property == ColumnHeaderTemplateSelectorProperty)
            // Check to prevent Template and TemplateSelector at the same time
            Helper.CheckTemplateAndTemplateSelector("GridViewHeaderRowPresenter", ColumnHeaderTemplateProperty,
                ColumnHeaderTemplateSelectorProperty, presenter);

        presenter.UpdateAllHeaders(e.Property);
    }


    protected override Size MeasureOverride(Size constraint)
    {
        var columns = Columns;

        var children = InternalChildren;

        var maxHeight = 0.0; // Max height of children.
        var accumulatedWidth = 0.0; // Total width consumed by children.
        var constraintHeight = constraint.Height;
        var desiredWidthListEnsured = false;

        if (columns != null)
            // Measure working headers
            for (var i = 0; i < columns.Count; ++i)
            {
                var child = children[GetVisualIndex(i)];
                if (child == null) continue;

                var childConstraintWidth = Math.Max(0.0, constraint.Width - accumulatedWidth);

                var column = columns[i];

                if (column.State == ColumnMeasureState.Init)
                {
                    if (!desiredWidthListEnsured)
                    {
                        EnsureDesiredWidthList();
                        LayoutUpdated += OnLayoutUpdated;
                        desiredWidthListEnsured = true;
                    }

                    child.Measure(new Size(childConstraintWidth, constraintHeight));

                    DesiredWidthList[column.ActualIndex] = column.EnsureWidth(child.DesiredSize.Width);

                    accumulatedWidth += column.DesiredWidth;
                }
                else if (column.State is ColumnMeasureState.Headered
                         or ColumnMeasureState.Data)
                {
                    childConstraintWidth = Math.Min(childConstraintWidth, column.DesiredWidth);

                    child.Measure(new Size(childConstraintWidth, constraintHeight));

                    accumulatedWidth += column.DesiredWidth;
                }
                else // ColumnMeasureState.SpecificWidth
                {
                    childConstraintWidth = Math.Min(childConstraintWidth, column.Width);

                    child.Measure(new Size(childConstraintWidth, constraintHeight));

                    accumulatedWidth += column.Width;
                }

                maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
            }

        // Measure padding header
        Debug.Assert(_paddingHeader != null, "padding header is null");
        _paddingHeader.Measure(new Size(0.0, constraintHeight));
        maxHeight = Math.Max(maxHeight, _paddingHeader.DesiredSize.Height);

        // reserve space for padding header next to the last column
        accumulatedWidth += c_PaddingHeaderMinWidth;

        // Measure indicator & floating header in re-ordering
        if (_isHeaderDragging)
        {
            Debug.Assert(_indicator != null, "_indicator is null");
            Debug.Assert(_floatingHeader != null, "_floatingHeader is null");

            // Measure indicator
            _indicator.Measure(constraint);

            // Measure floating header
            _floatingHeader.Measure(constraint);
        }

        return new Size(accumulatedWidth, maxHeight);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var columns = Columns;

        var children = InternalChildren;

        var accumulatedWidth = 0.0;
        var remainingWidth = arrangeSize.Width;
        Rect rect;

        HeadersPositionList.Clear();

        if (columns != null)
        {
            // Arrange working headers
            for (var i = 0; i < columns.Count; ++i)
            {
                var child = children[GetVisualIndex(i)];
                if (child == null) continue;

                var column = columns[i];

                // has a given value or 'auto'
                var childArrangeWidth = Math.Min(remainingWidth,
                    column.State == ColumnMeasureState.SpecificWidth ? column.Width : column.DesiredWidth);

                // calculate the header rect
                rect = new Rect(accumulatedWidth, 0.0, childArrangeWidth, arrangeSize.Height);

                // arrange header
                child.Arrange(rect);

                //Store rect in HeadersPositionList as i-th column position
                HeadersPositionList.Add(rect);

                remainingWidth -= childArrangeWidth;
                accumulatedWidth += childArrangeWidth;
            }

            // check width to hide previous header's right half gripper, from the first working header to padding header
            // only happens after column delete, insert, move
            if (_isColumnChangedOrCreated)
            {
                for (var i = 0; i < columns.Count; ++i)
                {
                    var header = children[GetVisualIndex(i)] as GridViewColumnHeader;

                    header.CheckWidthForPreviousHeaderGripper();
                }

                _paddingHeader.CheckWidthForPreviousHeaderGripper();

                _isColumnChangedOrCreated = false;
            }
        }

        // Arrange padding header
        Debug.Assert(_paddingHeader != null, "padding header is null");
        rect = new Rect(accumulatedWidth, 0.0, Math.Max(remainingWidth, 0.0), arrangeSize.Height);
        _paddingHeader.Arrange(rect);
        HeadersPositionList.Add(rect);

        // if re-order started, arrange floating header & indicator
        if (_isHeaderDragging)
        {
            _floatingHeader.Arrange(new Rect(new Point(_currentPos.X - _relativeStartPos.X, 0),
                HeadersPositionList[_startColumnIndex].Size));

            var pos = FindPositionByIndex(_desColumnIndex);
            _indicator.Arrange(new Rect(pos, new Size(_indicator.DesiredSize.Width, arrangeSize.Height)));
        }

        return arrangeSize;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (e.Source is GridViewColumnHeader header && AllowsColumnReorder)
        {
            PrepareHeaderDrag(header, e.GetPosition(this), e.GetPosition(header), false);

            MakeParentItemsControlGotFocus();
        }

        e.Handled = true;

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        // Important to clean the prepare dragging state
        _prepareDragging = false;

        if (_isHeaderDragging) FinishHeaderDrag(false);

        e.Handled = true;

        base.OnMouseLeftButtonUp(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (e.LeftButton == MouseButtonState.Pressed)
            // if prepare re-order or already re-order
            if (_prepareDragging)
            {
                Debug.Assert(_draggingSrcHeader != null, "_draggingSrcHeader is null");

                _currentPos = e.GetPosition(this);
                _desColumnIndex = FindIndexByPosition(_currentPos, true);

                if (!_isHeaderDragging)
                {
                    // Re-order begins only if horizontal move exceeds threshold
                    if (CheckStartHeaderDrag(_currentPos, _startPos))
                    {
                        // header dragging start
                        StartHeaderDrag();

                        // need to measure indicator because floating header is updated
                        InvalidateMeasure();
                    }
                }
                else // NOTE: Not-Dragging/Dragging should be divided into two stages in MouseMove
                {
                    // Check floating & indicator visibility
                    // Display floating header if vertical move not exceeds header.Height * 2
                    var isDisplayingFloatingHeader = IsMousePositionValid(_floatingHeader, _currentPos, 2.0);

                    // floating header and indicator are visibile/invisible at the same time
                    _indicator.Visibility = _floatingHeader.Visibility =
                        isDisplayingFloatingHeader ? Visibility.Visible : Visibility.Hidden;

                    InvalidateArrange();
                }
            }

        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        // OnLostMouseCapture is invoked before OnMouseLeftButtonUp, so we need to distinguish
        // the cause of capture lose
        //      if LeftButton is pressed when lost mouse capture, we treat it as cancel
        //      Because GridViewHeaderRowPresenter never capture Mouse (GridViewColumnHeader did this),
        //      the Mouse.Captured is always null
        if (e.LeftButton == MouseButtonState.Pressed && _isHeaderDragging) FinishHeaderDrag(true);

        // Important to clean the prepare dragging state
        _prepareDragging = false;
    }


    internal override void OnPreApplyTemplate()
    {
        //  +-- GridViewHeaderRowPresenter ----------------------------+
        //  |                                                          |
        //  |  +- Header1 ---+ +- Header2 ---+ +- PaddingHeader -+     |
        //  |  |         +--------+      +--------+            |       |
        //  |  |         +Gripper +      +Gripper +            |  ...  |
        //  |  |         +--------+      +--------+            |       |
        //  |  +-------------+ +-------------+ +---------------+       |
        //  +----------------------------------------------------------+

        //
        //  Given a column collection with 3 columns
        //
        //      { A, B, C },
        //
        //  Visually, GridViewHeaderRowPresenter will them present as:
        //
        //      { A, B, C, Padding }
        //
        //  If in Reorder-Mode, there will be 2 more be visible:
        //
        //      { A, [Indctr],     B,      C,    Padding    }
        //      {           [-- Float --]                 }
        //
        //  And internally the visual child collection is in order of:
        //
        //      { Padding, C, B, A, Indicator, Float}
        //
        //  Method GetVisualIndex() is for coverting a Columns based
        //  index to visual child collection based index.
        //
        //  E.g., Columns based index of column A is 0, while
        //  and it lives 3rd in the visual collection, so
        //
        //      GetVisualIndex(0) = 3.
        //

        base.OnPreApplyTemplate();

        if (NeedUpdateVisualTree)
        {
            // build the whole collection from draft.

            // IMPORTANT!
            // The correct sequence to build the VisualTree in Z-order:
            // 1. Padding header
            // 2. The working Column header (if any)
            // 3. Indicator
            // 4. Floating header
            //

            var children = InternalChildren;
            var columns = Columns;

            // renew ScrollViewer, ScrollChanged event, ItemsControl and KeyDown event
            RenewEvents();

            if (children.Count == 0)
            {
                // Build and add the padding header, even if no GridViewColumn is defined
                AddPaddingColumnHeader();

                // Create and add indicator
                AddIndicator();

                // Create and add floating header
                AddFloatingHeader(null);
            }
            else if (children.Count > 3)
            {
                // clear column headers left from last view.
                var count = children.Count - 3;
                for (var i = 0; i < count; i++) RemoveHeader(null, 1);
            }

            UpdatePaddingHeader(_paddingHeader);

            //
            // Build the column header.
            // The interesting thing is headers must be built from right to left,
            // in order to make the left header's gripper overlay the right header
            //
            if (columns != null)
            {
                var visualIndex = 1;

                for (var columnIndex = columns.Count - 1; columnIndex >= 0; columnIndex--)
                {
                    var column = columns[columnIndex];

                    var header = CreateAndInsertHeader(column, visualIndex++);
                }
            }

            // Link headers
            BuildHeaderLinks();

            NeedUpdateVisualTree = false;

            _isColumnChangedOrCreated = true;
        }
    }

    internal override void OnColumnPropertyChanged(GridViewColumn column, string propertyName)
    {
        Debug.Assert(column != null);
        if (column.ActualIndex >= 0)
        {
            var header = FindHeaderByColumn(column);
            if (header != null)
            {
                if (GridViewColumn.WidthProperty.Name.Equals(propertyName)
                    || GridViewColumn.c_ActualWidthName.Equals(propertyName))
                {
                    InvalidateMeasure();
                }
                else if (GridViewColumn.HeaderProperty.Name.Equals(propertyName))
                {
                    if (!header.IsInternalGenerated /* the old header is its own container */
                        || column.Header is GridViewColumnHeader /* the new header is its own container */)
                    {
                        // keep the header index in Children collection
                        var i = InternalChildren.IndexOf(header);

                        // Remove the old header
                        RemoveHeader(header, -1);

                        // Insert a (the) new header
                        var newHeader = CreateAndInsertHeader(column, i);

                        // Link headers
                        BuildHeaderLinks();
                    }
                    else
                    {
                        UpdateHeaderContent(header);
                    }
                }
                else
                {
                    var columnDP = GetColumnDPFromName(propertyName);

                    if (columnDP != null) UpdateHeaderProperty(header, columnDP);
                }
            }
        }
    }

    internal override void OnColumnCollectionChanged(GridViewColumnCollectionChangedEventArgs e)
    {
        base.OnColumnCollectionChanged(e);

        int index;
        GridViewColumnHeader header;
        var children = InternalChildren;
        GridViewColumn column;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Move:
                var start = GetVisualIndex(e.OldStartingIndex);
                var end = GetVisualIndex(e.NewStartingIndex);

                header = (GridViewColumnHeader)children[start];
                children.RemoveAt(start);
                children.InsertInternal(end, header);

                break;

            case NotifyCollectionChangedAction.Add:
                index = GetVisualIndex(e.NewStartingIndex);
                column = (GridViewColumn)e.NewItems[0];

                CreateAndInsertHeader(column,
                    index + 1); // index + 1 because visual index is reversed from column index

                break;

            case NotifyCollectionChangedAction.Remove:
                RemoveHeader(null, GetVisualIndex(e.OldStartingIndex));

                break;

            case NotifyCollectionChangedAction.Replace:
                index = GetVisualIndex(e.OldStartingIndex);
                RemoveHeader(null, index);

                column = (GridViewColumn)e.NewItems[0];
                CreateAndInsertHeader(column, index);

                break;

            case NotifyCollectionChangedAction.Reset:
                var count = e.ClearedColumns.Count;
                for (var i = 0; i < count; i++) RemoveHeader(null, 1);

                break;
        }

        // Link headers
        BuildHeaderLinks();
        _isColumnChangedOrCreated = true;
    }

    // Make the parent got focus if it's ItemsControl
    // make this method internal, so GVCH can call it when header is invoked through access key
    internal void MakeParentItemsControlGotFocus()
    {
        if (_itemsControl != null && !_itemsControl.IsKeyboardFocusWithin)
        {
            // send focus to item.
            if (_itemsControl is ListBox parent && parent.LastActionItem != null)
                parent.LastActionItem.Focus();
            else
                _itemsControl.Focus();
        }
    }

    internal void UpdateHeaderProperty(GridViewColumnHeader header, DependencyProperty property)
    {
        GetMatchingDPs(property, out var gvDP, out var columnDP, out var headerDP);

        UpdateHeaderProperty(header, headerDP, columnDP, gvDP);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new GridViewHeaderRowPresenterAutomationPeer(this);
    }


    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        var desiredWidthChanged = false; // whether the shared minimum width has been changed since last layout

        var columns = Columns;
        if (columns != null)
            foreach (var column in columns)
                if (column.State != ColumnMeasureState.SpecificWidth)
                {
                    if (column.State == ColumnMeasureState.Init) column.State = ColumnMeasureState.Headered;

                    if (DesiredWidthList == null || column.ActualIndex >= DesiredWidthList.Count)
                    {
                        // How can this happen?
                        // Between the last measure was called and this update is called, there can be a
                        // change done to the ColumnCollection and result in DesiredWidthList out of sync
                        // with the columnn collection. What can we do is end this call asap and the next
                        // measure will fix it.
                        desiredWidthChanged = true;
                        break;
                    }

                    if (!DoubleUtil.AreClose(column.DesiredWidth, DesiredWidthList[column.ActualIndex]))
                    {
                        // Update the record because collection operation latter on might
                        // need to verified this list again, e.g. insert an 'auto'
                        // column, so that we won't trigger unnecessary update due to
                        // inconsistency of this column.
                        DesiredWidthList[column.ActualIndex] = column.DesiredWidth;

                        desiredWidthChanged = true;
                    }
                }

        if (desiredWidthChanged) InvalidateMeasure();

        LayoutUpdated -= OnLayoutUpdated;
    }

    // Map column collection index to header collection index in visual tree
    private int GetVisualIndex(int columnIndex)
    {
        // Elements in visual tree: working headers, padding header, indicator, and floating header
        var index = InternalChildren.Count - 3 - columnIndex;
        Debug.Assert(index >= 0 && index < InternalChildren.Count, "Error index when GetVisualIndex");

        return index;
    }

    // Link headers from right to left
    private void BuildHeaderLinks()
    {
        GridViewColumnHeader lastHeader = null;

        if (Columns != null)
            // link working headers.
            for (var i = 0; i < Columns.Count; i++)
            {
                var header = (GridViewColumnHeader)InternalChildren[GetVisualIndex(i)];
                header.PreviousVisualHeader = lastHeader;
                lastHeader = header;
            }

        // link padding header to last header
        _paddingHeader?.PreviousVisualHeader = lastHeader;
    }

    //
    // This method will do following tasks:
    //  1. Disconnect header from visual parent and logical parent, if any.
    //  2. Create a new header or use the header directly if the GridViewColumn.Header property
    //      is qualify for its own container;
    //  3. Insert the header in the InternalChildren collection
    //  4. Perform routine update and hookup jobs
    //
    private GridViewColumnHeader CreateAndInsertHeader(GridViewColumn column, int index)
    {
        var header = column.Header;
        var headerContainer = header as GridViewColumnHeader;

        //
        // NOTE: when theme chagned, all properties, templates and styles will be reevaluated.
        // But there are 2 cases we need to handle:
        //
        //  1: header property is a qualified container for itself
        //    <GridViewColumn>
        //        <GridViewColumnHeader />
        //    </GridViewColumn>
        //
        //  2: header property is a Visual element
        //    <GridViewColumn>
        //        <Button />
        //    </GridViewColumn>
        //
        // In both cases, we need to diconnect them from the visual and logical tree before
        // they got inserted into the new tree.
        //
        if (header != null)
            if (header is DependencyObject d)
            {
                // disconnect from visual tree
                if (d is Visual headerAsVisual)
                    if (VisualTreeHelper.GetParent(headerAsVisual) is Visual parent)
                    {
                        if (headerContainer != null)
                        {
                            // case 1
                            if (parent is GridViewHeaderRowPresenter parentAsGVHRP)
                                parentAsGVHRP.InternalChildren.RemoveNoVerify(headerContainer);
                            else
                                Debug.Fail(
                                    "Head is container for itself, but parent is neither GridViewHeaderRowPresenter nor null.");
                        }
                        else
                        {
                            // case 2
                            var parentAsGVCH = parent as GridViewColumnHeader;
                            parentAsGVCH?.ClearValue(ContentControl.ContentProperty);
                        }
                    }

                // disconnect from logical tree
                var logicalParent = LogicalTreeHelper.GetParent(d);

                if (logicalParent != null) LogicalTreeHelper.RemoveLogicalChild(logicalParent, header);
            }

        headerContainer ??= new GridViewColumnHeader
        {
            IsInternalGenerated = true
        };

        // Pass column reference to GridViewColumnHeader
        headerContainer.SetValue(GridViewColumnHeader.ColumnPropertyKey, column);

        // Hookup _itemsControl.KeyDown event for canceling resizing if user press 'Esc'.
        HookupItemsControlKeyboardEvent(headerContainer);

        InternalChildren.InsertInternal(index, headerContainer);

        // NOTE: the order here is important!
        // Need to add headerContainer into visual tree first, then apply Style, Template etc.
        UpdateHeader(headerContainer);

        _gvHeadersValid = false;

        return headerContainer;
    }

    private void RemoveHeader(GridViewColumnHeader header, int index)
    {
        Debug.Assert(header != null || index != -1);

        _gvHeadersValid = false;

        if (header != null)
        {
            InternalChildren.Remove(header);
        }
        else
        {
            header = (GridViewColumnHeader)InternalChildren[index];
            InternalChildren.RemoveAt(index);
        }

        UnhookItemsControlKeyboardEvent(header);
    }

    // find needed elements and hook up events
    private void RenewEvents()
    {
        var oldHeaderSV = _headerSV;
        _headerSV = Parent as ScrollViewer;
        if (oldHeaderSV != _headerSV)
        {
            oldHeaderSV?.ScrollChanged -= OnHeaderScrollChanged;
            _headerSV?.ScrollChanged += OnHeaderScrollChanged;
        }

        var oldSV = _mainSV; // backup the old value
        _mainSV = TemplatedParent as ScrollViewer;

        if (oldSV != _mainSV)
        {
            oldSV?.ScrollChanged -= OnMasterScrollChanged;
            _mainSV?.ScrollChanged += OnMasterScrollChanged;
        }

        // hook up key down event from ItemsControl,
        // because GridViewColumnHeader and GridViewHeaderRowPresenter can not get focus
        var oldIC = _itemsControl; // backup the old value
        _itemsControl = FindItemsControlThroughTemplatedParent(this);

        if (oldIC != _itemsControl)
        {
            // NOTE: headers have unhooked the KeyDown event in RemoveHeader.
            oldIC?.KeyDown -= OnColumnHeadersPresenterKeyDown;

            // register to HeadersPresenter to cancel dragging
            _itemsControl?.KeyDown += OnColumnHeadersPresenterKeyDown;
        }

        //Set GridViewHeaderRowPresenter to ListView
        if (_itemsControl is ListView lv && lv.View != null && lv.View is GridView)
            ((GridView)lv.View).HeaderRowPresenter = this;
    }

    private void UnhookItemsControlKeyboardEvent(GridViewColumnHeader header)
    {
        Debug.Assert(header != null);
        _itemsControl?.KeyDown -= header.OnColumnHeaderKeyDown;
    }

    private void HookupItemsControlKeyboardEvent(GridViewColumnHeader header)
    {
        Debug.Assert(header != null);
        _itemsControl?.KeyDown += header.OnColumnHeaderKeyDown;
    }

    // The following two scroll changed methods will not be called recursively and lead to dead loop.
    // When scrolling _masterSV, OnMasterScrollChanged will be called, so _headerSV also scrolled
    // to the same offset. Then, OnHeaderScrollChanged be called, and try to scroll _masterSV, but
    // it's already scrolled to that offset, so OnMasterScrollChanged will not be called.

    // When master scroll viewer changed its offset, change header scroll viewer accordingly
    private void OnMasterScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_headerSV != null && _mainSV == e.OriginalSource) _headerSV.ScrollToHorizontalOffset(e.HorizontalOffset);
    }

    // When header scroll viewer changed its offset, change master scroll viewer accordingly
    private void OnHeaderScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_mainSV != null && _headerSV == e.OriginalSource) _mainSV.ScrollToHorizontalOffset(e.HorizontalOffset);
    }

    // Create the last padding column header in GridViewHeaderRowPresenter
    private void AddPaddingColumnHeader()
    {
        GridViewColumnHeader paddingHeader = new()
        {
            IsInternalGenerated = true
        };
        paddingHeader.SetValue(GridViewColumnHeader.RolePropertyKey, GridViewColumnHeaderRole.Padding);

        paddingHeader.Content = null;
        paddingHeader.ContentTemplate = null;
        paddingHeader.ContentTemplateSelector = null;
        paddingHeader.MinWidth = 0;
        paddingHeader.Padding = new Thickness(0.0);
        paddingHeader.Width = double.NaN;
        paddingHeader.HorizontalAlignment = HorizontalAlignment.Stretch;

        if (!AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures)
            // There is no point in this padding column header being focusable.
            paddingHeader.Focusable = false;

        InternalChildren.AddInternal(paddingHeader);
        _paddingHeader = paddingHeader;
    }

    // Create the indicator for column re-ordering
    private void AddIndicator()
    {
        Separator indicator = new()
        {
            Visibility = Visibility.Hidden,

            // Indicator style:
            //
            // <Setter Property="Margin" Value="0" />
            // <Setter Property="Width" Value="2" />
            // <Setter Property="Template">
            //   <Setter.Value>
            //     <ControlTemplate TargetType="{x:Type Separator}">
            //        <Border Background="#FF000080"/>
            //     </ControlTemplate>
            //   </Setter.Value>
            // </Setter>

            Margin = new Thickness(0),
            Width = 2.0
        };

        FrameworkElementFactory border = new(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromUInt32(0xFF000080)));

        ControlTemplate template = new(typeof(Separator))
        {
            VisualTree = border
        };
        template.Seal();

        indicator.Template = template;

        InternalChildren.AddInternal(indicator);
        _indicator = indicator;
    }

    // Create the floating header
    private void AddFloatingHeader(GridViewColumnHeader srcHeader)
    {
        GridViewColumnHeader header;

        // #1426973: Because users may put subclassed header as the column header,
        //           we need to create the same type per source header as the floating one
        // Get source header's type
        var headerType = srcHeader != null ? srcHeader.GetType() : typeof(GridViewColumnHeader);

        try
        {
            // Instantiate the same type for floating header
            header = Activator.CreateInstance(headerType) as GridViewColumnHeader;
        }
        catch (MissingMethodException e)
        {
            throw new ArgumentException(SR.Format(SR.ListView_MissingParameterlessConstructor, headerType), e);
        }

        Debug.Assert(header != null, "Cannot instantiate GridViewColumnHeader in AddFloatingHeader");

        header.IsInternalGenerated = true;
        header.SetValue(GridViewColumnHeader.RolePropertyKey, GridViewColumnHeaderRole.Floating);
        header.Visibility = Visibility.Hidden;

        InternalChildren.AddInternal(header);
        _floatingHeader = header;
    }

    // Fill necessary properties in floating header
    private void UpdateFloatingHeader(GridViewColumnHeader srcHeader)
    {
        Debug.Assert(srcHeader != null, "srcHeader is null");
        Debug.Assert(_floatingHeader != null, "floating header is null");

        _floatingHeader.Style = srcHeader.Style;

        _floatingHeader.FloatSourceHeader = srcHeader;
        _floatingHeader.Width = srcHeader.ActualWidth;
        _floatingHeader.Height = srcHeader.ActualHeight;
        _floatingHeader.SetValue(GridViewColumnHeader.ColumnPropertyKey, srcHeader.Column);
        _floatingHeader.Visibility = Visibility.Hidden;

        // override floating header's MinWidth/MinHeight to disable users to change floating header's Width/Height
        _floatingHeader.MinWidth = srcHeader.MinWidth;
        _floatingHeader.MinHeight = srcHeader.MinHeight;

        var template = srcHeader.ReadLocalValue(GridViewColumnHeader.ContentTemplateProperty);
        if (template != DependencyProperty.UnsetValue && template != null)
            _floatingHeader.ContentTemplate = srcHeader.ContentTemplate;

        var selector = srcHeader.ReadLocalValue(GridViewColumnHeader.ContentTemplateSelectorProperty);
        if (selector != DependencyProperty.UnsetValue && selector != null)
            _floatingHeader.ContentTemplateSelector = srcHeader.ContentTemplateSelector;

        if (srcHeader.Content is not Visual) _floatingHeader.Content = srcHeader.Content;
    }

    private bool CheckStartHeaderDrag(Point currentPos, Point originalPos)
    {
        return DoubleUtil.GreaterThan(Math.Abs(currentPos.X - originalPos.X), c_thresholdX);
    }

    // Find ItemsControl through TemplatedParent
    private static ItemsControl FindItemsControlThroughTemplatedParent(GridViewHeaderRowPresenter presenter)
    {
        var fe = presenter.TemplatedParent as FrameworkElement;
        ItemsControl itemsControl = null;

        while (fe != null)
        {
            itemsControl = fe as ItemsControl;
            if (itemsControl != null) break;
            fe = fe.TemplatedParent as FrameworkElement;
        }

        return itemsControl;
    }

    private void OnColumnHeadersPresenterKeyDown(object sender, KeyEventArgs e)
    {
        // if press Escape when re-ordering, cancel re-order
        if (e.Key == Key.Escape && _isHeaderDragging)
        {
            // save the source header b/c FinishHeaderDrag will clear it
            var srcHeader = _draggingSrcHeader;

            FinishHeaderDrag(true);
            PrepareHeaderDrag(srcHeader, _currentPos, _relativeStartPos, true);
            InvalidateArrange();
        }
    }

    // Find the column header from the visual tree by column
    private GridViewColumnHeader FindHeaderByColumn(GridViewColumn column)
    {
        var columns = Columns;
        var children = InternalChildren;

        if (columns != null && children.Count > columns.Count)
        {
            var index = columns.IndexOf(column);

            if (index != -1)
            {
                // Becuase column headers is generated from right to left
                var visualIndex = GetVisualIndex(index);

                var header = children[visualIndex] as GridViewColumnHeader;

                if (header.Column != column)
                    // NOTE: if user change the GridViewColumn.Header/HeaderStyle
                    // in the event handler of column move. And in such case, the header
                    // we found by the algorithm above will be fail. So we turn to below
                    // a more reliable one.
                    for (var i = 1; i < children.Count; i++)
                    {
                        header = children[i] as GridViewColumnHeader;

                        if (header != null && header.Column == column) return header;
                    }
                else
                    return header;
            }
        }

        return null;
    }

    // Find logic column index by position
    // If parameter 'findNearestColumn' is true, find the nearest column relative to mouse position
    private int FindIndexByPosition(Point startPos, bool findNearestColumn)
    {
        var index = -1;

        if (startPos.X < 0.0) return 0;

        for (var i = 0; i < HeadersPositionList.Count; i++)
        {
            index++;

            var rect = HeadersPositionList[i];
            var startX = rect.X;
            var endX = startX + rect.Width;

            if (DoubleUtil.GreaterThanOrClose(startPos.X, startX) &&
                DoubleUtil.LessThanOrClose(startPos.X, endX))
            {
                if (findNearestColumn)
                {
                    var midX = (startX + endX) * 0.5;
                    if (DoubleUtil.GreaterThanOrClose(startPos.X, midX))
                        // if not the padding header
                        if (i != HeadersPositionList.Count - 1)
                            index++;
                }

                break;
            }
        }

        return index;
    }

    // Find position by logic column index
    private Point FindPositionByIndex(int index)
    {
        Debug.Assert(index >= 0 && index < HeadersPositionList.Count, "wrong index");
        return new Point(HeadersPositionList[index].X, 0);
    }

    // Update header Content, Style, ContentTemplate, ContentTemplateSelector, ContentStringFormat, ContextMenu and ToolTip
    private void UpdateHeader(GridViewColumnHeader header)
    {
        UpdateHeaderContent(header);

        for (int i = 0, n = s_DPList[0].Length; i < n; i++)
            UpdateHeaderProperty(header, s_DPList[2][i] /* header */,
                s_DPList[1][i] /* column */, s_DPList[0][i] /* GV */);
    }

    // Update Content of GridViewColumnHeader
    private void UpdateHeaderContent(GridViewColumnHeader header)
    {
        if (header != null && header.IsInternalGenerated)
        {
            var column = header.Column;
            if (column != null)
            {
                if (column.Header == null)
                    header.ClearValue(ContentControl.ContentProperty);
                else
                    header.Content = column.Header;
            }
        }
    }

    // Update Style, ContextMenu and ToolTip properties for padding header.
    // GridView.ColumnHeaderTemplate(Selector) and GridView.ColumnHeaderStringFormat
    // don't work on padding header.
    private void UpdatePaddingHeader(GridViewColumnHeader header)
    {
        UpdateHeaderProperty(header, ColumnHeaderContainerStyleProperty);

        UpdateHeaderProperty(header, ColumnHeaderContextMenuProperty);

        UpdateHeaderProperty(header, ColumnHeaderToolTipProperty);
    }

    private void UpdateAllHeaders(DependencyProperty dp)
    {
        GetMatchingDPs(dp, out var gvDP, out var columnDP, out var headerDP);

        GetIndexRange(dp, out var iStart, out var iEnd);

        var children = InternalChildren;
        for (var i = iStart; i <= iEnd; i++)
            if (children[i] is GridViewColumnHeader header)
                UpdateHeaderProperty(header, headerDP, columnDP, gvDP);
    }

    private void GetIndexRange(DependencyProperty dp, out int iStart, out int iEnd)
    {
        // whether or not include the padding header
        iStart = dp == ColumnHeaderTemplateProperty ||
                 dp == ColumnHeaderTemplateSelectorProperty ||
                 dp == ColumnHeaderStringFormatProperty
            ? 1
            : 0;

        iEnd = InternalChildren.Count - 3; // skip the floating header and the indicator.
    }

    private void UpdateHeaderProperty(
        GridViewColumnHeader header, // the header need to update
        DependencyProperty targetDP, // the target DP on header
        DependencyProperty columnDP, // the DP on Column as 1st source, can be Null
        DependencyProperty gvDP // the DP on GridView as 2nd source
    )
    {
        if (gvDP == ColumnHeaderContainerStyleProperty
            && header.Role == GridViewColumnHeaderRole.Padding)
        {
            // Because padding header has no chance to be instantiated by a sub-classed GridViewColumnHeader,
            // we ignore GridView.ColumnHeaderContainerStyle silently if its TargetType is not GridViewColumnHeader (or parent)
            // I.e. for padding header, only accept the GridViewColumnHeader as TargetType
            var style = ColumnHeaderContainerStyle;
            if (style != null && !style.TargetType.IsAssignableFrom(typeof(GridViewColumnHeader)))
            {
                // use default style for padding header in this case
                header.Style = null;
                return;
            }
        }

        var column = header.Column;

        object value = null;

        if (column != null /* not the padding one */
            && columnDP != null /* Column doesn't has ContextMenu property*/)
            value = column.GetValue(columnDP);

        value ??= GetValue(gvDP);

        header.UpdateProperty(targetDP, value);
    }

    // Prepare column header re-ordering
    private void PrepareHeaderDrag(GridViewColumnHeader header, Point pos, Point relativePos, bool cancelInvoke)
    {
        if (header.Role == GridViewColumnHeaderRole.Normal)
        {
            _prepareDragging = true;
            _isHeaderDragging = false;
            _draggingSrcHeader = header;

            _startPos = pos;
            _relativeStartPos = relativePos;

            if (!cancelInvoke) _startColumnIndex = FindIndexByPosition(_startPos, false);
        }
    }

    // Start header drag
    private void StartHeaderDrag()
    {
        _startPos = _currentPos;
        _isHeaderDragging = true;

        // suppress src header's click event
        _draggingSrcHeader.SuppressClickEvent = true;

        // lock Columns during header dragging
        Columns?.BlockWrite();

        // Remove the old floating header,
        // then create & add the new one per the source header's type
        InternalChildren.Remove(_floatingHeader);
        AddFloatingHeader(_draggingSrcHeader);

        UpdateFloatingHeader(_draggingSrcHeader);
    }

    // Finish header drag
    private void FinishHeaderDrag(bool isCancel)
    {
        // clear related fields
        _prepareDragging = false;
        _isHeaderDragging = false;

        // restore src header's click event
        _draggingSrcHeader.SuppressClickEvent = false;

        _floatingHeader.Visibility = Visibility.Hidden;
        _floatingHeader.ResetFloatingHeaderCanvasBackground();

        _indicator.Visibility = Visibility.Hidden;

        // unlock Columns during header dragging
        Columns?.UnblockWrite();

        // if cancelled, do nothing
        if (!isCancel)
        {
            // Display floating header if vertical move not exceeds header.Height * 2
            var isMoveHeader = IsMousePositionValid(_floatingHeader, _currentPos, 2.0);

            Debug.Assert(Columns != null, "Columns is null in OnHeaderDragCompleted");

            // Revise the destinate column index
            var newColumnIndex = _startColumnIndex >= _desColumnIndex ? _desColumnIndex : _desColumnIndex - 1;

            if (isMoveHeader) Columns.Move(_startColumnIndex, newColumnIndex);
        }
    }

    // check if the Mouse position is in the given valid area
    private static bool IsMousePositionValid(FrameworkElement floatingHeader, Point currentPos, double arrange)
    {
        // valid area: - height * arrange <= currentPos.Y <= height * ( arrange + 1)
        return DoubleUtil.LessThanOrClose(-floatingHeader.Height * arrange, currentPos.Y) &&
               DoubleUtil.LessThanOrClose(currentPos.Y, floatingHeader.Height * (arrange + 1));
    }


    // resolve dp from name
    private static DependencyProperty GetColumnDPFromName(string dpName)
    {
        foreach (var dp in s_DPList[1])
            if (dp != null && dpName.Equals(dp.Name))
                return dp;

        return null;
    }

    // resolve matching DPs from one
    private static void GetMatchingDPs(DependencyProperty indexDP,
        out DependencyProperty gvDP, out DependencyProperty columnDP, out DependencyProperty headerDP)
    {
        for (var i = 0; i < s_DPList.Length; i++)
        for (var j = 0; j < s_DPList[i].Length; j++)
            if (indexDP == s_DPList[i][j])
            {
                gvDP = s_DPList[0][j];
                columnDP = s_DPList[1][j];
                headerDP = s_DPList[2][j];

                goto found;
            }

        gvDP = columnDP = headerDP = null;

        found: ;
    }
}