// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

[TemplatePart(Name = HeaderPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ItemsHostPartName, Type = typeof(ItemsPresenter))]
[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(TreeViewItem))]
public class TreeViewItem : HeaderedItemsControl, IHierarchicalVirtualizationAndScrollInfo
{
    private const string HeaderPartName = "PART_Header";
    private const string ItemsHostPartName = "ItemsHost";


    public static readonly DependencyProperty IsExpandedProperty =
        DependencyProperty.Register(
            "IsExpanded",
            typeof(bool),
            typeof(TreeViewItem),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                OnIsExpandedChanged));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(
            "IsSelected",
            typeof(bool),
            typeof(TreeViewItem),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsSelectedChanged));

    public static readonly DependencyProperty IsSelectionActiveProperty =
        Selector.IsSelectionActiveProperty.AddOwner(typeof(TreeViewItem));


    public static readonly RoutedEvent ExpandedEvent = EventManager.RegisterRoutedEvent("Expanded",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    public static readonly RoutedEvent CollapsedEvent = EventManager.RegisterRoutedEvent("Collapsed",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    public static readonly RoutedEvent SelectedEvent = EventManager.RegisterRoutedEvent("Selected",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    public static readonly RoutedEvent UnselectedEvent = EventManager.RegisterRoutedEvent("Unselected",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(TreeViewItem));

    private static readonly DependencyObjectType _dType;

    static TreeViewItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeViewItem),
            new FrameworkPropertyMetadata(typeof(TreeViewItem)));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(TreeViewItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(TreeViewItem));

        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(TreeViewItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(TreeViewItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.None));
        IsTabStopProperty.OverrideMetadata(typeof(TreeViewItem), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        IsMouseOverPropertyKey.OverrideMetadata(typeof(TreeViewItem),
            new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsEnabledProperty.OverrideMetadata(typeof(TreeViewItem), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        Selector.IsSelectionActivePropertyKey.OverrideMetadata(typeof(TreeViewItem),
            new FrameworkPropertyMetadata(OnVisualStatePropertyChanged));

        EventManager.RegisterClassHandler(typeof(TreeViewItem), RequestBringIntoViewEvent,
            new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
        EventManager.RegisterClassHandler(typeof(TreeViewItem), Mouse.MouseDownEvent,
            new MouseButtonEventHandler(OnMouseButtonDown), true);
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(TreeViewItem),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    private bool CanExpand => HasItems;

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    [Browsable(false)]
    [Category("Appearance")]
    [ReadOnly(true)]
    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty);


    internal TreeView ParentTreeView
    {
        get
        {
            var parent = ParentItemsControl;
            while (parent != null)
            {
                if (parent is TreeView tv) return tv;

                parent = ItemsControlFromItemContainer(parent);
            }

            return null;
        }
    }

    internal TreeViewItem ParentTreeViewItem => ParentItemsControl as TreeViewItem;

    internal ItemsControl ParentItemsControl => ItemsControlFromItemContainer(this);

    private bool ContainsSelection
    {
        get => ReadControlFlag(ControlBoolFlags.ContainsSelection);
        set => WriteControlFlag(ControlBoolFlags.ContainsSelection, value);
    }

    private static bool IsControlKeyDown => (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

    private bool CanExpandOnInput => CanExpand && IsEnabled;

    internal FrameworkElement HeaderElement => GetTemplateChild(HeaderPartName) as FrameworkElement;

    private ItemsPresenter ItemsHostPresenter => GetTemplateChild(ItemsHostPartName) as ItemsPresenter;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    HierarchicalVirtualizationConstraints IHierarchicalVirtualizationAndScrollInfo.Constraints
    {
        get => GroupItem.HierarchicalVirtualizationConstraintsField.GetValue(this);
        set
        {
            if (value.CacheLengthUnit == VirtualizationCacheLengthUnit.Page)
                throw new InvalidOperationException(SR.PageCacheSizeNotAllowed);
            GroupItem.HierarchicalVirtualizationConstraintsField.SetValue(this, value);
        }
    }

    HierarchicalVirtualizationHeaderDesiredSizes IHierarchicalVirtualizationAndScrollInfo.HeaderDesiredSizes
    {
        get
        {
            var headerElement = HeaderElement;
            var pixelHeaderSize = IsVisible && headerElement != null ? headerElement.DesiredSize : new Size();

            Helper.ApplyCorrectionFactorToPixelHeaderSize(ParentTreeView, this, ItemsHost, ref pixelHeaderSize);

            Size logicalHeaderSize = new(DoubleUtil.GreaterThanZero(pixelHeaderSize.Width) ? 1 : 0,
                DoubleUtil.GreaterThanZero(pixelHeaderSize.Height) ? 1 : 0);

            return new HierarchicalVirtualizationHeaderDesiredSizes(logicalHeaderSize, pixelHeaderSize);
        }
    }

    HierarchicalVirtualizationItemDesiredSizes IHierarchicalVirtualizationAndScrollInfo.ItemDesiredSizes
    {
        get => Helper.ApplyCorrectionFactorToItemDesiredSizes(this, ItemsHost);
        set => GroupItem.HierarchicalVirtualizationItemDesiredSizesField.SetValue(this, value);
    }

    Panel IHierarchicalVirtualizationAndScrollInfo.ItemsHost => ItemsHost;

    bool IHierarchicalVirtualizationAndScrollInfo.MustDisableVirtualization
    {
        get => GroupItem.MustDisableVirtualizationField.GetValue(this);
        set => GroupItem.MustDisableVirtualizationField.SetValue(this, value);
    }

    bool IHierarchicalVirtualizationAndScrollInfo.InBackgroundLayout
    {
        get => GroupItem.InBackgroundLayoutField.GetValue(this);
        set => GroupItem.InBackgroundLayoutField.SetValue(this, value);
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (TreeViewItem)d;
        var isExpanded = (bool)e.NewValue;

        var tv = item.ParentTreeView;
        if (tv != null)
            if (!isExpanded)
                tv.HandleSelectionAndCollapsed(item);

        var itemsHostPresenter = item.ItemsHostPresenter;
        if (itemsHostPresenter != null)
        {
            // In case a TreeViewItem that wasn't previously expanded is now
            // recycled to represent an entity that is expanded or viceversa, we
            // face a situation where we need to synchronously remeasure the
            // sub tree through the ItemsPresenter leading up to the ItemsHost
            // panel. If we didnt do this the offsets could get skewed.
            item.InvalidateMeasure();
            Helper.InvalidateMeasureOnPath(itemsHostPresenter, item, false /*duringMeasure*/);
        }

        var peer = UIElementAutomationPeer.FromElement(item) as TreeViewItemAutomationPeer;
        peer?.RaiseExpandCollapseAutomationEvent((bool)e.OldValue, isExpanded);

        if (isExpanded)
            item.OnExpanded(new RoutedEventArgs(ExpandedEvent, item));
        else
            item.OnCollapsed(new RoutedEventArgs(CollapsedEvent, item));

        item.UpdateVisualState();
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (TreeViewItem)d;
        var isSelected = (bool)e.NewValue;

        item.Select(isSelected);

        var peer = UIElementAutomationPeer.FromElement(item) as TreeViewItemAutomationPeer;
        peer?.RaiseAutomationIsSelectedChanged(isSelected);

        if (isSelected)
            item.OnSelected(new RoutedEventArgs(SelectedEvent, item));
        else
            item.OnUnselected(new RoutedEventArgs(UnselectedEvent, item));

        item.UpdateVisualState();
    }

    [Category("Behavior")]
    public event RoutedEventHandler Expanded
    {
        add => AddHandler(ExpandedEvent, value);

        remove => RemoveHandler(ExpandedEvent, value);
    }

    protected virtual void OnExpanded(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Collapsed
    {
        add => AddHandler(CollapsedEvent, value);

        remove => RemoveHandler(CollapsedEvent, value);
    }

    protected virtual void OnCollapsed(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Selected
    {
        add => AddHandler(SelectedEvent, value);

        remove => RemoveHandler(SelectedEvent, value);
    }

    protected virtual void OnSelected(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Unselected
    {
        add => AddHandler(UnselectedEvent, value);

        remove => RemoveHandler(UnselectedEvent, value);
    }

    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }


    public void ExpandSubtree()
    {
        ExpandRecursive(this);
    }


    protected override Size ArrangeOverride(Size arrangeSize)
    {
        arrangeSize = base.ArrangeOverride(arrangeSize);

        Helper.ComputeCorrectionFactor(ParentTreeView, this, ItemsHost, HeaderElement);

        return arrangeSize;
    }


    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        // When TreeViewItem is added to the visual tree we check if IsSelected is set to true
        // In this case we need to update the tree selection
        if (VisualTreeHelper.GetParent(this) != null)
            if (IsSelected)
                Select(true);

        base.OnVisualParentChanged(oldParent);
    }

    private void Select(bool selected)
    {
        var tree = ParentTreeView;
        var parent = ParentItemsControl;
        if (tree != null && parent != null && !tree.IsSelectionChangeActive)
        {
            // Give the TreeView a reference to this container and its data
            var data = parent.GetItemOrContainerFromContainer(this);
            tree.ChangeSelection(data, this, selected);

            // Making focus of TreeViewItem synchronize with selection if needed.
            if (selected && tree.IsKeyboardFocusWithin && !IsKeyboardFocusWithin) Focus();
        }
    }

    internal void UpdateContainsSelection(bool selected)
    {
        var parent = ParentTreeViewItem;
        while (parent != null)
        {
            parent.ContainsSelection = selected;
            parent = parent.ParentTreeViewItem;
        }
    }


    protected override void OnGotFocus(RoutedEventArgs e)
    {
        Select(true);
        base.OnGotFocus(e);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!e.Handled && IsEnabled)
        {
            var wasFocused = IsFocused;
            if (Focus())
            {
                if (wasFocused && !IsSelected) Select(true);
                e.Handled = true;
            }

            if (e.ClickCount % 2 == 0)
            {
                SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.Box(!IsExpanded));
                e.Handled = true;
            }
        }

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled)
            switch (e.Key)
            {
                case Key.Add:
                    if (CanExpandOnInput && !IsExpanded)
                    {
                        SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.TrueBox);
                        e.Handled = true;
                    }

                    break;

                case Key.Subtract:
                    if (CanExpandOnInput && IsExpanded)
                    {
                        SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.FalseBox);
                        e.Handled = true;
                    }

                    break;

                case Key.Left:
                case Key.Right:
                    if (LogicalLeft(e.Key))
                    {
                        if (!IsControlKeyDown && CanExpandOnInput && IsExpanded)
                        {
                            if (IsFocused)
                                SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.FalseBox);
                            else
                                Focus();
                            e.Handled = true;
                        }
                    }
                    else
                    {
                        if (!IsControlKeyDown && CanExpandOnInput)
                        {
                            if (!IsExpanded)
                            {
                                SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.TrueBox);
                                e.Handled = true;
                            }
                            else if (HandleDownKey(e))
                            {
                                e.Handled = true;
                            }
                        }
                    }

                    break;

                case Key.Down:
                    if (!IsControlKeyDown && HandleDownKey(e)) e.Handled = true;
                    break;

                case Key.Up:
                    if (!IsControlKeyDown && HandleUpKey(e)) e.Handled = true;
                    break;
            }
    }

    private bool LogicalLeft(Key key)
    {
        var invert = FlowDirection == FlowDirection.RightToLeft;
        return (!invert && key == Key.Left) || (invert && key == Key.Right);
    }

    internal bool HandleUpKey(KeyEventArgs e)
    {
        return HandleUpDownKey(true, e);
    }

    internal bool HandleDownKey(KeyEventArgs e)
    {
        return HandleUpDownKey(false, e);
    }

    private bool HandleUpDownKey(bool up, KeyEventArgs e)
    {
        var direction = up ? FocusNavigationDirection.Up : FocusNavigationDirection.Down;
        if (AllowHandleKeyEvent(direction))
        {
            var treeView = ParentTreeView;
            var originalFocus = Keyboard.FocusedElement;
            if (treeView != null)
            {
                var startingContainer = HeaderElement;
                startingContainer ??= this;
                var parentItemsControl = ItemsControlFromItemContainer(this);
                var startingInfo = parentItemsControl?.ItemInfoFromContainer(this);

                return treeView.NavigateByLine(
                    startingInfo,
                    startingContainer,
                    direction,
                    new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
            }
        }

        return false; // Not handled
    }

    private bool AllowHandleKeyEvent(FocusNavigationDirection direction)
    {
        if (!IsSelected) return false;

        if (Keyboard.FocusedElement is DependencyObject currentFocus)
        {
            var predict = UIElementHelper.PredictFocus(currentFocus, direction);
            if (predict != currentFocus)
                while (predict != null)
                {
                    var item = predict as TreeViewItem;
                    if (item == this) return false; // There is a focusable item in the header

                    if (item != null || predict is TreeView) return true;

                    predict = KeyboardNavigation.GetParent(predict);
                }
        }

        return true;
    }

    private static void OnMouseButtonDown(object sender, MouseButtonEventArgs e)
    {
        var tvi = (TreeViewItem)sender;
        var tv = tvi.ParentTreeView;
        tv?.HandleMouseButtonDown();
    }

    private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        if (e.TargetObject == sender) ((TreeViewItem)sender).HandleBringIntoView(e);
    }

    private void HandleBringIntoView(RequestBringIntoViewEventArgs e)
    {
        var parent = ParentTreeViewItem;
        while (parent != null)
        {
            if (!parent.IsExpanded) parent.SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.TrueBox);

            parent = parent.ParentTreeViewItem;
        }

        // See FrameworkElement.BringIntoView() comments
        //dmitryt, bug 1126518. On new/updated elements RenderSize isn't yet computed
        //so we need to postpone the rect computation until layout is done.
        //this is accomplished by passing Empty rect here and then asking for RenderSize
        //in IScrollInfo when it actually executes an async MakeVisible command.
        if (e.TargetRect.IsEmpty)
        {
            var header = HeaderElement;
            if (header != null)
            {
                e.Handled = true;
                header.BringIntoView();
            }
            else
            {
                // Header is not generated yet. Could happen if BringIntoView is called on container before layout. Try later.
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new DispatcherOperationCallback(BringItemIntoView),
                    null);
            }
        }
    }

    private object BringItemIntoView(object args)
    {
        var header = HeaderElement;
        header?.BringIntoView();
        return null;
    }

    // returns the HeaderElement, or an approximation.   If no acceptable
    // candidate is found, return the TreeViewItem itself.
    internal FrameworkElement TryGetHeaderElement()
    {
        // return HeaderElement, if available
        var header = HeaderElement;
        if (header != null)
            return header;

        // if there's no template yet, return the fallback
        var template = TemplateInternal;
        if (template == null)
            return this;

        // if the template doesn't define the header part, we do something
        // special for compat with 4.0 
        // Using the keyboard to move up a tree causes it to jump to
        // the parent folder instead of the next file above it on .net 4.5 machines
        var index = StyleHelper.QueryChildIndexFromChildName(HeaderPartName, template.ChildIndexFromChildName);
        if (index < 0)
        {
            // In 4.0 keyboard navigation worked even when a custom
            // template failed to define the header part.  We make this work
            // by returning an element from the template that looks like it
            // was intended to be the header.  The heuristic we use is:
            // pick the element following the ToggleButton
            var toggleButton = Helper.FindTemplatedDescendant<ToggleButton>(this, this);
            if (toggleButton != null)
                if (VisualTreeHelper.GetParent(toggleButton) is FrameworkElement parent)
                {
                    var count = VisualTreeHelper.GetChildrenCount(parent);
                    for (index = 0; index < count - 1; ++index)
                        if (VisualTreeHelper.GetChild(parent, index) == toggleButton)
                        {
                            header = VisualTreeHelper.GetChild(parent, index + 1) as FrameworkElement;
                            if (header != null)
                                return header;
                            break;
                        }
                }
        }

        // in all other cases, return the fallback
        return this;
    }


    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is TreeViewItem;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new TreeViewItem();
    }

    internal void PrepareItemContainer(object item, ItemsControl parentItemsControl)
    {
        //
        // Clear previously cached items sizes
        //
        Helper.ClearVirtualizingElement(this);

        IsVirtualizingPropagationHelper(parentItemsControl, this);

        //
        // ItemValueStorage:  restore saved values for this item onto the new container
        //
        if (VirtualizingPanel.GetIsVirtualizing(parentItemsControl))
            Helper.SetItemValuesOnContainer(parentItemsControl, this, item);
    }

    internal void ClearItemContainer(object item, ItemsControl parentItemsControl)
    {
        if (VirtualizingPanel.GetIsVirtualizing(parentItemsControl))
        {
            //
            // ItemValueStorage:  save off values for this container if we're a virtualizing TreeView.
            //

            //
            // Right now we have a hard-coded list of DPs we want to save off.  In the future we could provide a 'register' API
            // so that each ItemsControl could decide what DPs to save on its containers. Maybe we define a virtual method to
            // retrieve a list of DPs the type is interested in.  Alternatively we could have the contract
            // be that ItemsControls use the ItemStorageService inside their ClearContainerForItemOverride by calling into StoreItemValues.
            //
            Helper.StoreItemValues(parentItemsControl, this, item);

            // Tell the panel to clear off all its containers.  This will cause this method to be called
            // recursively down the tree, allowing all descendent data to be stored before we save off
            // the ItemValueStorage DP for this container.

            var vp = ItemsHost as VirtualizingPanel;
            vp?.OnClearChildrenInternal();

            ItemContainerGenerator.RemoveAllInternal(true /*saveRecycleQueue*/);
        }

        // this container is going away - forget about its selection
        ContainsSelection = false;
    }

    // Synchronizes the value of the child's IsVirtualizing property with that of the parent's
    internal static void IsVirtualizingPropagationHelper(DependencyObject parent, DependencyObject element)
    {
        SynchronizeValue(VirtualizingPanel.IsVirtualizingProperty, parent, element);
        SynchronizeValue(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, parent, element);
        SynchronizeValue(VirtualizingPanel.VirtualizationModeProperty, parent, element);
        SynchronizeValue(VirtualizingPanel.ScrollUnitProperty, parent, element);
    }

    internal static void SynchronizeValue(DependencyProperty dp, DependencyObject parent, DependencyObject child)
    {
        var value = parent.GetValue(dp);
        child.SetValue(dp, value);
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Remove:
            case NotifyCollectionChangedAction.Reset:
                if (ContainsSelection)
                {
                    var tree = ParentTreeView;
                    if (tree != null && !tree.IsSelectedContainerHookedUp)
                    {
                        ContainsSelection = false;
                        Select(true);
                    }
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                if (ContainsSelection)
                {
                    var tree = ParentTreeView;
                    if (tree != null)
                    {
                        // When Selected item is replaced - remove the selection
                        // Revisit the condition when we support duplicate items in Items collection: if e.OldItems[0] is the same as selected items we will unselect the selected item
                        var selectedItem = tree.SelectedItem;
                        if (selectedItem != null && selectedItem.Equals(e.OldItems[0]))
                            tree.ChangeSelection(selectedItem, tree.SelectedContainer, false);
                    }
                }

                break;

            case NotifyCollectionChangedAction.Add:
            case NotifyCollectionChangedAction.Move:
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }
    }

    private static void ExpandRecursive(TreeViewItem item)
    {
        if (item == null) return;

        // Expand the current item
        if (!item.IsExpanded) item.SetCurrentValueInternal(IsExpandedProperty, BooleanBoxes.TrueBox);

        // ApplyTemplate in order to generate the ItemsPresenter and the ItemsPanel. Note that in the
        // virtualizing case even if the item is marked expanded we still need to do this step in order to
        // regenerate the visuals because they may have been virtualized away.

        item.ApplyTemplate();
        var itemsPresenter = (ItemsPresenter)item.Template.FindName(ItemsHostPartName, item);
        if (itemsPresenter != null)
            itemsPresenter.ApplyTemplate();
        else
            item.UpdateLayout();

        item.ItemsHost.EnsureGenerator();

        for (int i = 0, count = item.Items.Count; i < count; i++)
        {
            TreeViewItem subitem;
            if (item.ItemsHost is VirtualizingPanel virtualizingPanel)
            {
                // We need to bring the item into view so that the container will be generated.
                virtualizingPanel.BringIndexIntoView(i);

                subitem = (TreeViewItem)item.ItemContainerGenerator.ContainerFromIndex(i);
            }
            else
            {
                subitem = (TreeViewItem)item.ItemContainerGenerator.ContainerFromIndex(i);

                // We dont actually need to bring this into view, but we'll do it
                // anyways to maintain the same behavior as with a virtualizing panel.
                subitem.BringIntoView();
            }

            if (subitem != null) ExpandRecursive(subitem);
        }
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TreeViewItemAutomationPeer(this);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // Handle the Common states
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else if (IsMouseOver)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateMouseOver, VisualStates.StateNormal);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateNormal);

        // Handle the Focused states
        if (IsKeyboardFocused)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateFocused, VisualStates.StateUnfocused);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateUnfocused);

        // Handle the Expansion states
        if (IsExpanded)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateExpanded);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateCollapsed);

        // Handle the HasItems states
        if (HasItems)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateHasItems);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateNoItems);

        // Handle the Selected states
        if (IsSelected)
        {
            if (IsSelectionActive)
                VisualStates.GoToState(this, useTransitions, VisualStates.StateSelected);
            else
                VisualStates.GoToState(this, useTransitions, VisualStates.StateSelectedInactive,
                    VisualStates.StateSelected);
        }
        else
        {
            VisualStates.GoToState(this, useTransitions, VisualStates.StateUnselected);
        }

        base.ChangeVisualState(useTransitions);
    }
}