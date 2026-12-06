// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

[TemplatePart(Name = "PART_TopHeaderGripper", Type = typeof(Thumb))]
[TemplatePart(Name = "PART_BottomHeaderGripper", Type = typeof(Thumb))]
public class DataGridRowHeader : ButtonBase
{
    private const byte DATAGRIDROWHEADER_stateMouseOverCode = 0;
    private const byte DATAGRIDROWHEADER_stateMouseOverCurrentRowCode = 1;
    private const byte DATAGRIDROWHEADER_stateMouseOverEditingRowCode = 2;
    private const byte DATAGRIDROWHEADER_stateMouseOverEditingRowFocusedCode = 3;
    private const byte DATAGRIDROWHEADER_stateMouseOverSelectedCode = 4;
    private const byte DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRowCode = 5;
    private const byte DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRowFocusedCode = 6;
    private const byte DATAGRIDROWHEADER_stateMouseOverSelectedFocusedCode = 7;
    private const byte DATAGRIDROWHEADER_stateNormalCode = 8;
    private const byte DATAGRIDROWHEADER_stateNormalCurrentRowCode = 9;
    private const byte DATAGRIDROWHEADER_stateNormalEditingRowCode = 10;
    private const byte DATAGRIDROWHEADER_stateNormalEditingRowFocusedCode = 11;
    private const byte DATAGRIDROWHEADER_stateSelectedCode = 12;
    private const byte DATAGRIDROWHEADER_stateSelectedCurrentRowCode = 13;
    private const byte DATAGRIDROWHEADER_stateSelectedCurrentRowFocusedCode = 14;
    private const byte DATAGRIDROWHEADER_stateSelectedFocusedCode = 15;
    private const byte DATAGRIDROWHEADER_stateNullCode = 255;
    private const string TopHeaderGripperTemplateName = "PART_TopHeaderGripper";
    private const string BottomHeaderGripperTemplateName = "PART_BottomHeaderGripper";

    private static readonly string[] _stateNames =
    [
        VisualStates.DATAGRIDROWHEADER_stateMouseOver,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverCurrentRow,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverEditingRow,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverEditingRowFocused,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverSelected,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRow,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRowFocused,
        VisualStates.DATAGRIDROWHEADER_stateMouseOverSelectedFocused,
        VisualStates.DATAGRIDROWHEADER_stateNormal,
        VisualStates.DATAGRIDROWHEADER_stateNormalCurrentRow,
        VisualStates.DATAGRIDROWHEADER_stateNormalEditingRow,
        VisualStates.DATAGRIDROWHEADER_stateNormalEditingRowFocused,
        VisualStates.DATAGRIDROWHEADER_stateSelected,
        VisualStates.DATAGRIDROWHEADER_stateSelectedCurrentRow,
        VisualStates.DATAGRIDROWHEADER_stateSelectedCurrentRowFocused,
        VisualStates.DATAGRIDROWHEADER_stateSelectedFocused
    ];

    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register("SeparatorBrush", typeof(Brush), typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register("SeparatorVisibility", typeof(Visibility), typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(Visibility.Visible));

    private static readonly DependencyPropertyKey IsRowSelectedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsRowSelected",
            typeof(bool),
            typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(false, OnVisualStatePropertyChanged, OnCoerceIsRowSelected));

    public static readonly DependencyProperty IsRowSelectedProperty = IsRowSelectedPropertyKey.DependencyProperty;


    private Thumb _topGripper, _bottomGripper;


    static DataGridRowHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(typeof(DataGridRowHeader)));

        ContentProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceContent));
        ContentTemplateProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceContentTemplate));
        ContentTemplateSelectorProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceContentTemplateSelector));
        StyleProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceStyle));
        WidthProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(OnNotifyPropertyChanged, OnCoerceWidth));

        ClickModeProperty.OverrideMetadata(typeof(DataGridRowHeader), new FrameworkPropertyMetadata(ClickMode.Press));
        FocusableProperty.OverrideMetadata(typeof(DataGridRowHeader), new FrameworkPropertyMetadata(false));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(DataGridRowHeader),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }

    private static ReadOnlySpan<byte> FallbackStateMapping =>
    [
        DATAGRIDROWHEADER_stateNormalCode,
        DATAGRIDROWHEADER_stateNormalCurrentRowCode,
        DATAGRIDROWHEADER_stateMouseOverEditingRowFocusedCode,
        DATAGRIDROWHEADER_stateNormalEditingRowFocusedCode,
        DATAGRIDROWHEADER_stateMouseOverSelectedFocusedCode,
        DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRowFocusedCode,
        DATAGRIDROWHEADER_stateSelectedFocusedCode,
        DATAGRIDROWHEADER_stateSelectedFocusedCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNormalCode,
        DATAGRIDROWHEADER_stateNormalEditingRowFocusedCode,
        DATAGRIDROWHEADER_stateSelectedCurrentRowFocusedCode,
        DATAGRIDROWHEADER_stateSelectedFocusedCode,
        DATAGRIDROWHEADER_stateSelectedCurrentRowFocusedCode,
        DATAGRIDROWHEADER_stateNormalCurrentRowCode,
        DATAGRIDROWHEADER_stateNormalCode
    ];

    private static ReadOnlySpan<byte> IdealStateMapping =>
    [
        DATAGRIDROWHEADER_stateNormalCode,
        DATAGRIDROWHEADER_stateNormalCode,
        DATAGRIDROWHEADER_stateMouseOverCode,
        DATAGRIDROWHEADER_stateMouseOverCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateSelectedCode,
        DATAGRIDROWHEADER_stateSelectedFocusedCode,
        DATAGRIDROWHEADER_stateMouseOverSelectedCode,
        DATAGRIDROWHEADER_stateMouseOverSelectedFocusedCode,
        DATAGRIDROWHEADER_stateNormalEditingRowCode,
        DATAGRIDROWHEADER_stateNormalEditingRowFocusedCode,
        DATAGRIDROWHEADER_stateMouseOverEditingRowCode,
        DATAGRIDROWHEADER_stateMouseOverEditingRowFocusedCode,
        DATAGRIDROWHEADER_stateNormalCurrentRowCode,
        DATAGRIDROWHEADER_stateNormalCurrentRowCode,
        DATAGRIDROWHEADER_stateMouseOverCurrentRowCode,
        DATAGRIDROWHEADER_stateMouseOverCurrentRowCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateNullCode,
        DATAGRIDROWHEADER_stateSelectedCurrentRowCode,
        DATAGRIDROWHEADER_stateSelectedCurrentRowFocusedCode,
        DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRowCode,
        DATAGRIDROWHEADER_stateMouseOverSelectedCurrentRowFocusedCode,
        DATAGRIDROWHEADER_stateNormalEditingRowCode,
        DATAGRIDROWHEADER_stateNormalEditingRowFocusedCode,
        DATAGRIDROWHEADER_stateMouseOverEditingRowCode,
        DATAGRIDROWHEADER_stateMouseOverEditingRowFocusedCode
    ];


    public Brush SeparatorBrush
    {
        get => (Brush)GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    public Visibility SeparatorVisibility
    {
        get => (Visibility)GetValue(SeparatorVisibilityProperty);
        set => SetValue(SeparatorVisibilityProperty, value);
    }


    private bool IsRowCurrent
    {
        get
        {
            var row = ParentRow;
            if (row != null)
            {
                var dataGrid = row.DataGridOwner;
                if (dataGrid != null) return dataGrid.IsCurrent(row);
            }

            return false;
        }
    }

    private bool IsRowEditing
    {
        get
        {
            var row = ParentRow;
            if (row != null) return row.IsEditing;

            return false;
        }
    }

    private bool IsRowMouseOver
    {
        get
        {
            var row = ParentRow;
            if (row != null) return row.IsMouseOver;

            return false;
        }
    }

    private bool IsDataGridKeyboardFocusWithin
    {
        get
        {
            var row = ParentRow;
            if (row != null)
            {
                var dataGrid = row.DataGridOwner;
                if (dataGrid != null) return dataGrid.IsKeyboardFocusWithin;
            }

            return false;
        }
    }


    [Bindable(true)]
    [Category("Appearance")]
    public bool IsRowSelected => (bool)GetValue(IsRowSelectedProperty);

    private DataGridRow PreviousRow
    {
        get
        {
            var row = ParentRow;
            if (row != null)
            {
                var dataGrid = row.DataGridOwner;
                if (dataGrid != null)
                {
                    var index = dataGrid.ItemContainerGenerator.IndexFromContainer(row);
                    if (index > 0) return (DataGridRow)dataGrid.ItemContainerGenerator.ContainerFromIndex(index - 1);
                }
            }

            return null;
        }
    }


    internal DataGridRow ParentRow => DataGridHelper.FindParent<DataGridRow>(this);

    private DataGrid DataGridOwner
    {
        get
        {
            var parent = ParentRow;
            if (parent != null) return parent.DataGridOwner;

            return null;
        }
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DataGridRowHeaderAutomationPeer(this);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var baseSize = base.MeasureOverride(availableSize);

        var dataGridOwner = DataGridOwner;
        if (dataGridOwner == null) return baseSize;

        if (double.IsNaN(dataGridOwner.RowHeaderWidth) &&
            baseSize.Width > dataGridOwner.RowHeaderActualWidth)
            dataGridOwner.RowHeaderActualWidth = baseSize.Width;

        // Regardless of how width the Header wants to be, we use
        // DataGridOwner.RowHeaderActualWidth to ensure they're all the same size.
        return new Size(dataGridOwner.RowHeaderActualWidth, baseSize.Height);
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Give the Row a pointer to the RowHeader so that it can propagate down change notifications
        var parent = ParentRow;

        if (parent != null)
        {
            parent.RowHeader = this;
            SyncProperties();
        }

        // Grippers will now be in the Visual tree.
        HookupGripperEvents();
    }

    internal void SyncProperties()
    {
        DataGridHelper.TransferProperty(this, ContentProperty);
        DataGridHelper.TransferProperty(this, StyleProperty);
        DataGridHelper.TransferProperty(this, ContentTemplateProperty);
        DataGridHelper.TransferProperty(this, ContentTemplateSelectorProperty);
        DataGridHelper.TransferProperty(this, WidthProperty);
        CoerceValue(IsRowSelectedProperty);

        // We could be the first row now, so reset the thumb visibility.
        OnCanUserResizeRowsChanged();
    }


    private static void OnNotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DataGridRowHeader)d).NotifyPropertyChanged(d, e);
    }

    internal void NotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == DataGridRow.HeaderProperty || e.Property == ContentProperty)
        {
            DataGridHelper.TransferProperty(this, ContentProperty);
        }
        else if (e.Property == DataGrid.RowHeaderStyleProperty || e.Property == DataGridRow.HeaderStyleProperty ||
                 e.Property == StyleProperty)
        {
            DataGridHelper.TransferProperty(this, StyleProperty);
        }
        else if (e.Property == DataGrid.RowHeaderTemplateProperty || e.Property == DataGridRow.HeaderTemplateProperty ||
                 e.Property == ContentTemplateProperty)
        {
            DataGridHelper.TransferProperty(this, ContentTemplateProperty);
        }
        else if (e.Property == DataGrid.RowHeaderTemplateSelectorProperty ||
                 e.Property == DataGridRow.HeaderTemplateSelectorProperty ||
                 e.Property == ContentTemplateSelectorProperty)
        {
            DataGridHelper.TransferProperty(this, ContentTemplateSelectorProperty);
        }
        else if (e.Property == DataGrid.RowHeaderWidthProperty || e.Property == WidthProperty)
        {
            DataGridHelper.TransferProperty(this, WidthProperty);
        }
        else if (e.Property == DataGridRow.IsSelectedProperty)
        {
            CoerceValue(IsRowSelectedProperty);
        }
        else if (e.Property == DataGrid.CanUserResizeRowsProperty)
        {
            OnCanUserResizeRowsChanged();
        }
        else if (e.Property == DataGrid.RowHeaderActualWidthProperty)
        {
            // When the RowHeaderActualWidth changes we need to re-measure to pick up the new value for DesiredSize
            InvalidateMeasure();
            InvalidateArrange();

            // If the DataGrid has not run layout the headers parent may not position the cells correctly when the header size changes.
            // This will cause the cells to be out of sync with the columns. To avoid this we will force a layout of the headers parent panel.
            if (Parent is UIElement parent)
            {
                parent.InvalidateMeasure();
                parent.InvalidateArrange();
            }
        }
        else if (e.Property == DataGrid.CurrentItemProperty ||
                 e.Property == DataGridRow.IsEditingProperty ||
                 e.Property == IsMouseOverProperty ||
                 e.Property == IsKeyboardFocusWithinProperty)
        {
            UpdateVisualState();
        }
    }


    private static object OnCoerceContent(DependencyObject d, object baseValue)
    {
        var header = d as DataGridRowHeader;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            header,
            baseValue,
            ContentProperty,
            header.ParentRow,
            DataGridRow.HeaderProperty);
    }

    private static object OnCoerceContentTemplate(DependencyObject d, object baseValue)
    {
        var header = d as DataGridRowHeader;
        var row = header.ParentRow;
        var dataGrid = row?.DataGridOwner;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            header,
            baseValue,
            ContentTemplateProperty,
            row,
            DataGridRow.HeaderTemplateProperty,
            dataGrid,
            DataGrid.RowHeaderTemplateProperty);
    }

    private static object OnCoerceContentTemplateSelector(DependencyObject d, object baseValue)
    {
        var header = d as DataGridRowHeader;
        var row = header.ParentRow;
        var dataGrid = row?.DataGridOwner;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            header,
            baseValue,
            ContentTemplateSelectorProperty,
            row,
            DataGridRow.HeaderTemplateSelectorProperty,
            dataGrid,
            DataGrid.RowHeaderTemplateSelectorProperty);
    }

    private static object OnCoerceStyle(DependencyObject d, object baseValue)
    {
        var header = d as DataGridRowHeader;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            header,
            baseValue,
            StyleProperty,
            header.ParentRow,
            DataGridRow.HeaderStyleProperty,
            header.DataGridOwner,
            DataGrid.RowHeaderStyleProperty);
    }

    private static object OnCoerceWidth(DependencyObject d, object baseValue)
    {
        var header = d as DataGridRowHeader;
        return DataGridHelper.GetCoercedTransferPropertyValue(
            header,
            baseValue,
            WidthProperty,
            header.DataGridOwner,
            DataGrid.RowHeaderWidthProperty);
    }

    internal override void ChangeVisualState(bool useTransitions)
    {
        byte idealStateMappingIndex = 0;

        if (IsRowCurrent) idealStateMappingIndex += 16;
        if (IsRowSelected || IsRowEditing) idealStateMappingIndex += 8;
        if (IsRowEditing) idealStateMappingIndex += 4;
        if (IsRowMouseOver) idealStateMappingIndex += 2;
        if (IsDataGridKeyboardFocusWithin) idealStateMappingIndex += 1;

        var stateCode = IdealStateMapping[idealStateMappingIndex];
        Debug.Assert(stateCode != DATAGRIDROWHEADER_stateNullCode);

        string storyboardName;
        while (stateCode != DATAGRIDROWHEADER_stateNullCode)
        {
            storyboardName = _stateNames[stateCode];
            if (VisualStateManager.GoToState(this, storyboardName, useTransitions)) break;

            // The state wasn't implemented so fall back to the next one
            stateCode = FallbackStateMapping[stateCode];
        }

        ChangeValidationVisualState(useTransitions);
    }

    private static object OnCoerceIsRowSelected(DependencyObject d, object baseValue)
    {
        var header = (DataGridRowHeader)d;
        var parent = header.ParentRow;
        if (parent != null) return parent.IsSelected;

        return baseValue;
    }

    protected override void OnClick()
    {
        base.OnClick();

        // The base implementation took capture. This prevents us from doing
        // drag selection, so release it.
        if (Mouse.Captured == this) ReleaseMouseCapture();

        var dataGridOwner = DataGridOwner;
        var parentRow = ParentRow;
        if (dataGridOwner != null && parentRow != null)
            dataGridOwner.HandleSelectionForRowHeaderAndDetailsInput(parentRow, /* startDragging = */ true);
    }


    private void HookupGripperEvents()
    {
        UnhookGripperEvents();

        _topGripper = GetTemplateChild(TopHeaderGripperTemplateName) as Thumb;
        _bottomGripper = GetTemplateChild(BottomHeaderGripperTemplateName) as Thumb;

        if (_topGripper != null)
        {
            _topGripper.DragStarted += OnRowHeaderGripperDragStarted;
            _topGripper.DragDelta += OnRowHeaderResize;
            _topGripper.DragCompleted += OnRowHeaderGripperDragCompleted;
            _topGripper.MouseDoubleClick += OnGripperDoubleClicked;
            SetTopGripperVisibility();
        }

        if (_bottomGripper != null)
        {
            _bottomGripper.DragStarted += OnRowHeaderGripperDragStarted;
            _bottomGripper.DragDelta += OnRowHeaderResize;
            _bottomGripper.DragCompleted += OnRowHeaderGripperDragCompleted;
            _bottomGripper.MouseDoubleClick += OnGripperDoubleClicked;
            SetBottomGripperVisibility();
        }
    }

    private void UnhookGripperEvents()
    {
        if (_topGripper != null)
        {
            _topGripper.DragStarted -= OnRowHeaderGripperDragStarted;
            _topGripper.DragDelta -= OnRowHeaderResize;
            _topGripper.DragCompleted -= OnRowHeaderGripperDragCompleted;
            _topGripper.MouseDoubleClick -= OnGripperDoubleClicked;
            _topGripper = null;
        }

        if (_bottomGripper != null)
        {
            _bottomGripper.DragStarted -= OnRowHeaderGripperDragStarted;
            _bottomGripper.DragDelta -= OnRowHeaderResize;
            _bottomGripper.DragCompleted -= OnRowHeaderGripperDragCompleted;
            _bottomGripper.MouseDoubleClick -= OnGripperDoubleClicked;
            _bottomGripper = null;
        }
    }

    private void SetTopGripperVisibility()
    {
        if (_topGripper != null)
        {
            var dataGrid = DataGridOwner;
            var parent = ParentRow;
            if (dataGrid != null && parent != null &&
                dataGrid.CanUserResizeRows && dataGrid.Items.Count > 1 &&
                !ReferenceEquals(parent.Item, dataGrid.Items[0]))
                _topGripper.Visibility = Visibility.Visible;
            else
                _topGripper.Visibility = Visibility.Collapsed;
        }
    }

    private void SetBottomGripperVisibility()
    {
        if (_bottomGripper != null)
        {
            var dataGrid = DataGridOwner;
            if (dataGrid != null && dataGrid.CanUserResizeRows)
                _bottomGripper.Visibility = Visibility.Visible;
            else
                _bottomGripper.Visibility = Visibility.Collapsed;
        }
    }

    private DataGridRow RowToResize(object gripper)
    {
        return gripper == _bottomGripper ? ParentRow : PreviousRow;
    }

    // Save the original height before resize
    private void OnRowHeaderGripperDragStarted(object sender, DragStartedEventArgs e)
    {
        var rowToResize = RowToResize(sender);
        if (rowToResize != null)
        {
            rowToResize.OnRowResizeStarted();
            e.Handled = true;
        }
    }

    private void OnRowHeaderResize(object sender, DragDeltaEventArgs e)
    {
        var rowToResize = RowToResize(sender);
        if (rowToResize != null)
        {
            rowToResize.OnRowResize(e.VerticalChange);
            e.Handled = true;
        }
    }

    // Restores original height if canceled.
    private void OnRowHeaderGripperDragCompleted(object sender, DragCompletedEventArgs e)
    {
        var rowToResize = RowToResize(sender);
        if (rowToResize != null)
        {
            rowToResize.OnRowResizeCompleted(e.Canceled);
            e.Handled = true;
        }
    }

    private void OnGripperDoubleClicked(object sender, MouseButtonEventArgs e)
    {
        var rowToResize = RowToResize(sender);
        if (rowToResize != null)
        {
            rowToResize.OnRowResizeReset();
            e.Handled = true;
        }
    }

    private void OnCanUserResizeRowsChanged()
    {
        SetTopGripperVisibility();
        SetBottomGripperVisibility();
    }
}