// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;

namespace System.Windows.Automation.Peers;

public sealed class DataGridCellItemAutomationPeer : AutomationPeer,
    IGridItemProvider, ITableItemProvider, IInvokeProvider, IScrollItemProvider, ISelectionItemProvider, IValueProvider,
    IVirtualizedItemProvider
{
    private readonly WeakReference _item;

    public DataGridCellItemAutomationPeer(object item, DataGridColumn dataGridColumn)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(dataGridColumn);

        _item = new WeakReference(item);
        Column = dataGridColumn;
    }


    private bool IsCellSelectionUnit =>
        OwningDataGrid != null && (OwningDataGrid.SelectionUnit == DataGridSelectionUnit.Cell ||
                                   OwningDataGrid.SelectionUnit == DataGridSelectionUnit.CellOrRowHeader);

    private bool IsNewItemPlaceholder
    {
        get
        {
            var item = Item;
            return item == CollectionView.NewItemPlaceholder || item == DataGrid.NewItemPlaceholder;
        }
    }

    private DataGrid OwningDataGrid => Column.DataGridOwner;

    // This may be null if the cell is virtualized
    private DataGridCell OwningCell
    {
        get
        {
            var dataGrid = OwningDataGrid;
            return dataGrid?.TryFindCell(Item, Column);
        }
    }

    internal DataGridCellAutomationPeer OwningCellPeer
    {
        get
        {
            DataGridCellAutomationPeer cellPeer = null;
            var cell = OwningCell;
            if (cell != null)
            {
                cellPeer = FrameworkElementAutomationPeer.CreatePeerForElement(cell) as DataGridCellAutomationPeer;
                cellPeer.EventsSource = this;
            }

            return cellPeer;
        }
    }

    private IRawElementProviderSimple ContainingGrid
    {
        get
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(OwningDataGrid);
            if (peer != null) return ProviderFromPeer(peer);

            return null;
        }
    }

    internal DataGridColumn Column { get; }

    internal object Item => _item?.Target;

    private DataGridItemAutomationPeer OwningItemPeer
    {
        get
        {
            if (OwningDataGrid != null)
                if (FrameworkElementAutomationPeer.CreatePeerForElement(OwningDataGrid) is DataGridAutomationPeer
                    dataGridPeer)
                    return dataGridPeer.GetExistingPeerByItem(Item, /*checkInWeakRefStorage*/ true) as
                        DataGridItemAutomationPeer;

            return null;
        }
    }


    internal override bool AncestorsInvalid
    {
        get => base.AncestorsInvalid;
        set
        {
            base.AncestorsInvalid = value;
            if (value)
                return;
            AutomationPeer wrapperPeer = OwningCellPeer;
            wrapperPeer?.AncestorsInvalid = false;
        }
    }


    int IGridItemProvider.Column => OwningDataGrid.Columns.IndexOf(Column);

    int IGridItemProvider.ColumnSpan => 1;

    IRawElementProviderSimple IGridItemProvider.ContainingGrid => ContainingGrid;

    int IGridItemProvider.Row => OwningDataGrid.Items.IndexOf(Item);

    int IGridItemProvider.RowSpan => 1;


    void IInvokeProvider.Invoke()
    {
        if (OwningDataGrid.IsReadOnly || Column.IsReadOnly) return;

        EnsureEnabled();

        var success = false;

        // If the current cell is virtualized - scroll into view
        if (OwningCell == null) OwningDataGrid.ScrollIntoView(Item, Column);

        // Put current cell into edit mode
        var cell = OwningCell;
        if (cell != null)
        {
            if (!cell.IsEditing)
            {
                // the automation core usually gives the cell focus before calling
                // Invoke, but this may not happen if the cell is virtualized
                if (!cell.IsKeyboardFocusWithin) cell.Focus();

                // other cells may need to be de-selected, let the DataGrid handle that.
                OwningDataGrid.HandleSelectionForCellInput(cell, /* startDragging = */ false, /* allowsExtendSelect = */
                    false, /* allowsMinimalSelect = */ false);

                // the cell is now the datagrid's "current" cell, so BeginEdit will put
                // it into edit mode
                success = OwningDataGrid.BeginEdit();
            }
            else
            {
                success = true;
            }
        }

        // Invoke on a NewItemPlaceholder row creates a new item.
        // BeginEdit on a NewItemPlaceholder row returns false.
        if (!success && !IsNewItemPlaceholder) throw new InvalidOperationException(SR.DataGrid_AutomationInvokeFailed);
    }


    void IScrollItemProvider.ScrollIntoView()
    {
        OwningDataGrid.ScrollIntoView(Item, Column);
    }


    bool ISelectionItemProvider.IsSelected =>
        OwningDataGrid.SelectedCellsInternal.Contains(new DataGridCellInfo(Item, Column));

    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ContainingGrid;

    void ISelectionItemProvider.AddToSelection()
    {
        if (!IsCellSelectionUnit) throw new InvalidOperationException(SR.DataGrid_CannotSelectCell);

        // If item is already selected - do nothing
        DataGridCellInfo currentCellInfo = new(Item, Column);
        if (OwningDataGrid.SelectedCellsInternal.Contains(currentCellInfo)) return;

        EnsureEnabled();

        if (OwningDataGrid.SelectionMode == DataGridSelectionMode.Single &&
            OwningDataGrid.SelectedCells.Count > 0)
            throw new InvalidOperationException();

        OwningDataGrid.SelectedCellsInternal.Add(currentCellInfo);
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (!IsCellSelectionUnit) throw new InvalidOperationException(SR.DataGrid_CannotSelectCell);

        EnsureEnabled();

        DataGridCellInfo currentCellInfo = new(Item, Column);
        if (OwningDataGrid.SelectedCellsInternal.Contains(currentCellInfo))
            OwningDataGrid.SelectedCellsInternal.Remove(currentCellInfo);
    }

    void ISelectionItemProvider.Select()
    {
        if (!IsCellSelectionUnit) throw new InvalidOperationException(SR.DataGrid_CannotSelectCell);

        EnsureEnabled();

        DataGridCellInfo currentCellInfo = new(Item, Column);
        OwningDataGrid.SelectOnlyThisCell(currentCellInfo);
    }


    IRawElementProviderSimple[] ITableItemProvider.GetColumnHeaderItems()
    {
        if (OwningDataGrid != null &&
            (OwningDataGrid.HeadersVisibility & DataGridHeadersVisibility.Column) == DataGridHeadersVisibility.Column &&
            OwningDataGrid.ColumnHeadersPresenter != null)
            if (UIElementAutomationPeer.CreatePeerForElement(OwningDataGrid.ColumnHeadersPresenter) is
                DataGridColumnHeadersPresenterAutomationPeer columnHeadersPresenterPeer)
            {
                AutomationPeer dataGridColumnHeaderPeer =
                    columnHeadersPresenterPeer.FindOrCreateItemAutomationPeer(Column);
                if (dataGridColumnHeaderPeer != null)
                {
                    List<IRawElementProviderSimple> providers = new(1);
                    providers.Add(ProviderFromPeer(dataGridColumnHeaderPeer));
                    return [.. providers];
                }
            }

        return null;
    }

    IRawElementProviderSimple[] ITableItemProvider.GetRowHeaderItems()
    {
        if (OwningDataGrid != null &&
            (OwningDataGrid.HeadersVisibility & DataGridHeadersVisibility.Row) == DataGridHeadersVisibility.Row)
        {
            var dataGridAutomationPeer =
                UIElementAutomationPeer.CreatePeerForElement(OwningDataGrid) as DataGridAutomationPeer;
            if (dataGridAutomationPeer.FindOrCreateItemAutomationPeer(Item) is DataGridItemAutomationPeer
                dataGridItemAutomationPeer)
            {
                var rowHeaderAutomationPeer = dataGridItemAutomationPeer.RowHeaderAutomationPeer;
                if (rowHeaderAutomationPeer != null)
                {
                    List<IRawElementProviderSimple> providers = new(1);
                    providers.Add(ProviderFromPeer(rowHeaderAutomationPeer));
                    return [.. providers];
                }
            }
        }

        return null;
    }


    bool IValueProvider.IsReadOnly => Column.IsReadOnly;

    void IValueProvider.SetValue(string value)
    {
        if (Column.IsReadOnly) throw new InvalidOperationException(SR.DataGrid_ColumnIsReadOnly);
        if (OwningDataGrid != null) OwningDataGrid.SetCellAutomationValue(Item, Column, value);
    }

    string IValueProvider.Value
    {
        get
        {
            if (OwningDataGrid != null) return OwningDataGrid.GetCellAutomationValue(Item, Column);

            return null;
        }
    }


    void IVirtualizedItemProvider.Realize()
    {
        OwningDataGrid.ScrollIntoView(Item, Column);
    }


    protected override string GetAcceleratorKeyCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetAcceleratorKey();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetAccessKeyCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetAccessKey();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetAutomationIdCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetAutomationId();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override Rect GetBoundingRectangleCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null) return wrapperPeer.GetBoundingRectangle();

        ThrowElementNotAvailableException();

        return new Rect();
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
        {
            // We need to manually update children here since the wrapperPeer is not in the automation tree.
            // When containers are recycled the visual (DataGridCell) will point to a new item. ForceEnsureChildren will just refresh children of this peer,
            // unlike UpdateSubtree which would raise property change events and recursively updates entire subtree.
            // WrapperPeer's children need to be updated when switching from Editing mode to Non-editing mode and back.
            wrapperPeer.ForceEnsureChildren();
            var children = wrapperPeer.GetChildren();
            return children;
        }

        return null;
    }

    protected override string GetClassNameCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null) return wrapperPeer.GetClassName();

        ThrowElementNotAvailableException();
        return string.Empty;
    }

    protected override Point GetClickablePointCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetClickablePoint();
        ThrowElementNotAvailableException();

        return new Point(double.NaN, double.NaN);
    }

    protected override string GetHelpTextCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetHelpText();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetItemStatusCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetItemStatus();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override string GetItemTypeCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetItemType();
        ThrowElementNotAvailableException();

        return string.Empty;
    }

    protected override AutomationPeer GetLabeledByCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetLabeledBy();
        ThrowElementNotAvailableException();

        return null;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        if (!AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures)
            return SR.DataGridCellItemAutomationPeer_LocalizedControlType;

        return base.GetLocalizedControlTypeCore();
    }

    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        var liveSetting = AutomationLiveSetting.Off;

        if (wrapperPeer != null)
            liveSetting = wrapperPeer.GetLiveSetting();
        else
            ThrowElementNotAvailableException();

        return liveSetting;
    }

    protected override string GetNameCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        string name = null;

        if (wrapperPeer != null)
            name = wrapperPeer.GetName();

        if (string.IsNullOrEmpty(name))
            name = SR.Format(SR.DataGridCellItemAutomationPeer_NameCoreFormat, Item, Column.DisplayIndex);

        return name;
    }

    protected override AutomationOrientation GetOrientationCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.GetOrientation();
        ThrowElementNotAvailableException();

        return AutomationOrientation.None;
    }


    public override object GetPattern(PatternInterface patternInterface)
    {
        switch (patternInterface)
        {
            case PatternInterface.Invoke:
                if (OwningDataGrid != null && !OwningDataGrid.IsReadOnly && !Column.IsReadOnly) return this;
                break;
            case PatternInterface.Value:
                // Value Pattern is not supported for NewItemPlaceholder row.
                if (!IsNewItemPlaceholder) return this;

                break;
            case PatternInterface.SelectionItem:
                if (IsCellSelectionUnit) return this;

                break;
            case PatternInterface.ScrollItem:
            case PatternInterface.GridItem:
            case PatternInterface.TableItem:
                return this;
            case PatternInterface.VirtualizedItem:
                if (VirtualizedItemPatternIdentifiers.Pattern != null)
                {
                    if (OwningCellPeer == null)
                        return this;
                    // If the Item is in Automation Tree we consider it Realized and need not return VirtualizedItem pattern.
                    if (OwningItemPeer != null && !IsItemInAutomationTree()) return this;

                    // DataGridItemPeer could be virtualized
                    if (OwningItemPeer == null)
                        return this;
                }

                break;
        }


        return null;
    }

    protected override int GetPositionInSetCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        var position = AutomationProperties.AutomationPositionInSetDefault;

        if (wrapperPeer != null)
            position = wrapperPeer.GetPositionInSet();
        else
            ThrowElementNotAvailableException();

        return position;
    }

    protected override int GetSizeOfSetCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        var size = AutomationProperties.AutomationSizeOfSetDefault;

        if (wrapperPeer != null)
            size = wrapperPeer.GetSizeOfSet();
        else
            ThrowElementNotAvailableException();

        return size;
    }

    protected override AutomationHeadingLevel GetHeadingLevelCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        var headingLevel = AutomationHeadingLevel.None;

        if (wrapperPeer != null)
            headingLevel = wrapperPeer.GetHeadingLevel();
        else
            ThrowElementNotAvailableException();

        return headingLevel;
    }

    internal override Rect GetVisibleBoundingRectCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null) return wrapperPeer.GetVisibleBoundingRectCore();
        return GetBoundingRectangle();
    }

    protected override bool HasKeyboardFocusCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.HasKeyboardFocus();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsContentElementCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsContentElement();

        return true;
    }

    protected override bool IsControlElementCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsControlElement();

        return true;
    }

    protected override bool IsDialogCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsDialog();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsEnabledCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsEnabled();
        ThrowElementNotAvailableException();

        return true;
    }

    protected override bool IsKeyboardFocusableCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsKeyboardFocusable();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsOffscreenCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsOffscreen();
        ThrowElementNotAvailableException();

        return true;
    }


    protected override bool IsPasswordCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsPassword();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override bool IsRequiredForFormCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            return wrapperPeer.IsRequiredForForm();
        ThrowElementNotAvailableException();

        return false;
    }

    protected override void SetFocusCore()
    {
        AutomationPeer wrapperPeer = OwningCellPeer;
        if (wrapperPeer != null)
            wrapperPeer.SetFocus();
        else
            ThrowElementNotAvailableException();
    }

    internal override bool IsDataItemAutomationPeer()
    {
        return true;
    }

    internal override void AddToParentProxyWeakRefCache()
    {
        var owningItemPeer = OwningItemPeer;
        owningItemPeer?.AddProxyToWeakRefStorage(ElementProxyWeakReference, this);
    }


    private void EnsureEnabled()
    {
        if (!OwningDataGrid.IsEnabled) throw new ElementNotEnabledException();
    }

    private void ThrowElementNotAvailableException()
    {
        // To avoid the situation on legacy systems which may not have new unmanaged core. this check with old unmanaged core
        // avoids throwing exception and provide older behavior returning default values for items which are virtualized rather than throwing exception.
        if (VirtualizedItemPatternIdentifiers.Pattern != null && !IsItemInAutomationTree())
            throw new ElementNotAvailableException(SR.VirtualizedElement);
    }

    private bool IsItemInAutomationTree()
    {
        var parent = GetParent();
        if (Index != -1 && parent != null && parent.Children != null && Index < parent.Children.Count &&
            parent.Children[Index] == this)
            return true;
        return false;
    }
}