// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Data;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(TreeViewItem))]
public class TreeView : ItemsControl
{
    private static readonly DependencyPropertyKey SelectedItemPropertyKey =
        DependencyProperty.RegisterReadOnly("SelectedItem", typeof(object), typeof(TreeView),
            new FrameworkPropertyMetadata((object)null));

    public static readonly DependencyProperty SelectedItemProperty = SelectedItemPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SelectedValuePropertyKey =
        DependencyProperty.RegisterReadOnly("SelectedValue", typeof(object), typeof(TreeView),
            new FrameworkPropertyMetadata((object)null));

    public static readonly DependencyProperty SelectedValueProperty = SelectedValuePropertyKey.DependencyProperty;

    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(
            "SelectedValuePath",
            typeof(string),
            typeof(TreeView),
            new FrameworkPropertyMetadata(
                string.Empty,
                OnSelectedValuePathChanged));


    public static readonly RoutedEvent SelectedItemChangedEvent =
        EventManager.RegisterRoutedEvent("SelectedItemChanged", RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<object>), typeof(TreeView));

    private static readonly DependencyObjectType _dType;

    // Used to retrieve the value of an item, according to the SelectedValuePath
    private static readonly BindingExpressionUncommonField SelectedValuePathBindingExpression = new();
    private readonly EventHandler _focusEnterMainFocusScopeEventHandler;

    // Packed boolean information
    private BitVector32 _bits = new(0);

    static TreeView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeView), new FrameworkPropertyMetadata(typeof(TreeView)));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(TreeView),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(TreeView));

        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(TreeView),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(TreeView),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.None));
        VirtualizingStackPanel.ScrollUnitProperty.OverrideMetadata(typeof(TreeView),
            new FrameworkPropertyMetadata(ScrollUnit.Pixel));

        ControlsTraceLogger.AddControl(TelemetryControls.TreeView);
    }

    public TreeView()
    {
        _focusEnterMainFocusScopeEventHandler = OnFocusEnterMainFocusScope;
        KeyboardNavigation.Current.FocusEnterMainFocusScope += _focusEnterMainFocusScopeEventHandler;
    }

    [Bindable(true)]
    [Category("Appearance")]
    [ReadOnly(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object SelectedItem => GetValue(SelectedItemProperty);

    [Bindable(true)]
    [Category("Appearance")]
    [ReadOnly(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object SelectedValue => GetValue(SelectedValueProperty);

    [Bindable(true)]
    [Category("Appearance")]
    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    internal bool IsSelectionChangeActive
    {
        get => _bits[(int)Bits.IsSelectionChangeActive];
        set => _bits[(int)Bits.IsSelectionChangeActive] = value;
    }

    internal bool IsSelectedContainerHookedUp => SelectedContainer != null && SelectedContainer.ParentTreeView == this;

    internal TreeViewItem SelectedContainer { get; private set; }


    protected internal override bool HandlesScrolling => true;

    private static bool IsControlKeyDown => (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;

    private static bool IsShiftKeyDown => (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private void SetSelectedItem(object data)
    {
        if (SelectedItem != data) SetValue(SelectedItemPropertyKey, data);
    }

    private void SetSelectedValue(object data)
    {
        if (SelectedValue != data) SetValue(SelectedValuePropertyKey, data);
    }

    private static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tree = (TreeView)d;
        SelectedValuePathBindingExpression.ClearValue(tree);
        tree.UpdateSelectedValue(tree.SelectedItem);
    }

    [Category("Behavior")]
    public event RoutedPropertyChangedEventHandler<object> SelectedItemChanged
    {
        add => AddHandler(SelectedItemChangedEvent, value);

        remove => RemoveHandler(SelectedItemChangedEvent, value);
    }

    protected virtual void OnSelectedItemChanged(RoutedPropertyChangedEventArgs<object> e)
    {
        // Needs an Automation Event
        RaiseEvent(e);
    }


    internal void ChangeSelection(object data, TreeViewItem container, bool selected)
    {
        if (IsSelectionChangeActive) return;

        object oldValue = null;
        object newValue = null;
        var changed = false;
        var oldContainer = SelectedContainer; // Saved for the automation event

        IsSelectionChangeActive = true;

        try
        {
            if (selected)
            {
                if (container != SelectedContainer)
                {
                    oldValue = SelectedItem;
                    newValue = data;

                    if (SelectedContainer != null)
                    {
                        SelectedContainer.IsSelected = false;
                        SelectedContainer.UpdateContainsSelection(false);
                    }

                    SelectedContainer = container;
                    SelectedContainer.UpdateContainsSelection(true);
                    SetSelectedItem(data);
                    UpdateSelectedValue(data);
                    changed = true;
                }
            }
            else
            {
                if (container == SelectedContainer)
                {
                    SelectedContainer.UpdateContainsSelection(false);
                    SelectedContainer = null;
                    SetSelectedItem(null);
                    UpdateSelectedValue(null);

                    oldValue = data;
                    changed = true;
                }
            }

            if (container.IsSelected != selected) container.IsSelected = selected;
        }
        finally
        {
            IsSelectionChangeActive = false;
        }

        if (changed)
        {
            if (SelectedContainer != null
                && AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected))
            {
                var peer =
                    UIElementAutomationPeer.CreatePeerForElement(SelectedContainer) as TreeViewItemAutomationPeer;
                peer?.RaiseAutomationSelectionEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
            }

            if (oldContainer != null
                && AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
            {
                var peer = UIElementAutomationPeer.CreatePeerForElement(oldContainer) as TreeViewItemAutomationPeer;
                peer?.RaiseAutomationSelectionEvent(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
            }

            RoutedPropertyChangedEventArgs<object> e = new(oldValue, newValue, SelectedItemChangedEvent);
            OnSelectedItemChanged(e);
        }
    }

    private void UpdateSelectedValue(object selectedItem)
    {
        var expression = PrepareSelectedValuePathBindingExpression(selectedItem);

        if (expression != null)
        {
            expression.Activate(selectedItem);
            var selectedValue = expression.Value;
            expression.Deactivate();

            SetValue(SelectedValuePropertyKey, selectedValue);
        }
        else
        {
            ClearValue(SelectedValuePropertyKey);
        }
    }

    private BindingExpression PrepareSelectedValuePathBindingExpression(object item)
    {
        if (item == null) return null;

        Binding binding;
        var useXml = SystemXmlHelper.IsXmlNode(item);

        var bindingExpr = SelectedValuePathBindingExpression.GetValue(this);

        // replace existing binding if it's the wrong kind
        if (bindingExpr != null)
        {
            binding = bindingExpr.ParentBinding;
            var usesXml = binding.XPath != null;
            if (usesXml != useXml) bindingExpr = null;
        }

        if (bindingExpr == null)
        {
            // create the binding
            binding = new Binding
            {
                Source = null
            };

            if (useXml)
            {
                binding.XPath = SelectedValuePath;
                binding.Path = new PropertyPath("/InnerText");
            }
            else
            {
                binding.Path = new PropertyPath(SelectedValuePath);
            }

            bindingExpr = (BindingExpression)BindingExpression.CreateUntargetedBindingExpression(this, binding);
            SelectedValuePathBindingExpression.SetValue(this, bindingExpr);
        }

        return bindingExpr;
    }

    internal void HandleSelectionAndCollapsed(TreeViewItem collapsed)
    {
        if (SelectedContainer != null && SelectedContainer != collapsed)
        {
            // Check if current selection is under the collapsed element
            var current = SelectedContainer;
            do
            {
                current = current.ParentTreeViewItem;
                if (current == collapsed)
                {
                    var oldContainer = SelectedContainer;

                    ChangeSelection(collapsed.ParentItemsControl.ItemContainerGenerator.ItemFromContainer(collapsed),
                        collapsed, true);

                    if (oldContainer.IsKeyboardFocusWithin)
                        // If the oldContainer had focus then move focus to the newContainer instead
                        SelectedContainer.Focus();

                    break;
                }
            } while (current != null);
        }
    }

    // This method is called when MouseButonDown on TreeViewItem and also listen for handled events too
    // The purpose is to restore focus on TreeView when mouse is clicked and focus was outside the TreeView
    // Focus goes either to selected item (if any) or treeview itself
    internal void HandleMouseButtonDown()
    {
        if (!IsKeyboardFocusWithin)
        {
            if (SelectedContainer != null)
            {
                if (!SelectedContainer.IsKeyboardFocused)
                    SelectedContainer.Focus();
            }
            else
            {
                // If we don't have a selection - just focus the treeview
                Focus();
            }
        }
    }


    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is TreeViewItem;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new TreeViewItem();
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Remove:
            case NotifyCollectionChangedAction.Reset:
                if (SelectedItem != null && !IsSelectedContainerHookedUp) SelectFirstItem();
                break;

            case NotifyCollectionChangedAction.Replace:
            {
                // If old item is selected - remove the selection
                // Revisit the condition when we support duplicate items in Items collection: if e.OldItems[0] is the same as selected items we will unselect the selected item
                var selectedItem = SelectedItem;
                if (selectedItem != null && selectedItem.Equals(e.OldItems[0]))
                    ChangeSelection(selectedItem, SelectedContainer, false);
            }
                break;

            case NotifyCollectionChangedAction.Add:
            case NotifyCollectionChangedAction.Move:
                break;

            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }
    }

    private void SelectFirstItem()
    {
        var selected = GetFirstItem(out var item, out var container);
        if (!selected)
        {
            item = SelectedItem;
            container = SelectedContainer;
        }

        ChangeSelection(item, container, selected);
    }

    private bool GetFirstItem(out object item, out TreeViewItem container)
    {
        if (HasItems)
        {
            item = Items[0];
            container = ItemContainerGenerator.ContainerFromIndex(0) as TreeViewItem;
            return item != null && container != null;
        }

        item = null;
        container = null;
        return false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled)
        {
            if (IsControlKeyDown)
                switch (e.Key)
                {
                    case Key.Up:
                    case Key.Down:
                    case Key.Left:
                    case Key.Right:
                    case Key.Home:
                    case Key.End:
                    case Key.PageUp:
                    case Key.PageDown:
                        if (HandleScrollKeys(e.Key)) e.Handled = true;
                        break;
                }
            else
                switch (e.Key)
                {
                    case Key.Up:
                    case Key.Down:
                        if (SelectedContainer == null && FocusFirstItem()) e.Handled = true;
                        break;

                    case Key.Home:
                        if (FocusFirstItem()) e.Handled = true;
                        break;

                    case Key.End:
                        if (FocusLastItem()) e.Handled = true;
                        break;

                    case Key.PageUp:
                    case Key.PageDown:
                        if (SelectedContainer == null)
                        {
                            if (FocusFirstItem()) e.Handled = true;
                        }
                        else if (HandleScrollByPage(e))
                        {
                            e.Handled = true;
                        }

                        break;

                    case Key.Tab:
                        if (IsShiftKeyDown && IsKeyboardFocusWithin)
                            // SHIFT-TAB behavior for KeyboardNavigation needs to happen at the TreeView level
                            if (MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous)))
                                e.Handled = true;

                        break;

                    case Key.Multiply:
                        if (ExpandSubtree(SelectedContainer)) e.Handled = true;
                        break;
                }
        }
    }

    private bool FocusFirstItem()
    {
        return NavigateToStartInternal(new ItemNavigateArgs(Keyboard.PrimaryDevice, Keyboard.Modifiers),
            true /*shouldFocus*/, out var container);
    }


    private bool FocusLastItem()
    {
        return NavigateToEndInternal(new ItemNavigateArgs(Keyboard.PrimaryDevice, Keyboard.Modifiers),
            true /*shouldFocus*/, out var container);
    }

    private bool HandleScrollKeys(Key key)
    {
        var scroller = ScrollHost;
        if (scroller != null)
        {
            var invert = FlowDirection == FlowDirection.RightToLeft;
            switch (key)
            {
                case Key.Up:
                    scroller.LineUp();
                    return true;

                case Key.Down:
                    scroller.LineDown();
                    return true;

                case Key.Left:
                    if (invert)
                        scroller.LineRight();
                    else
                        scroller.LineLeft();
                    return true;

                case Key.Right:
                    if (invert)
                        scroller.LineLeft();
                    else
                        scroller.LineRight();
                    return true;

                case Key.Home:
                    scroller.ScrollToTop();
                    return true;

                case Key.End:
                    scroller.ScrollToBottom();
                    return true;

                case Key.PageUp:
                    //if vertically scrollable - go vertical, otherwise horizontal
                    if (DoubleUtil.GreaterThan(scroller.ExtentHeight, scroller.ViewportHeight))
                        scroller.PageUp();
                    else
                        scroller.PageLeft();
                    return true;

                case Key.PageDown:
                    //if vertically scrollable - go vertical, otherwise horizontal
                    if (DoubleUtil.GreaterThan(scroller.ExtentHeight, scroller.ViewportHeight))
                        scroller.PageDown();
                    else
                        scroller.PageRight();
                    return true;
            }
        }

        return false;
    }

    private bool HandleScrollByPage(KeyEventArgs e)
    {
        var originalFocusedElement = Keyboard.FocusedElement;
        var parentItemsControl = ItemsControlFromItemContainer(SelectedContainer);
        var startingInfo = parentItemsControl?.ItemInfoFromContainer(SelectedContainer);

        var startingContainer = SelectedContainer.HeaderElement;
        startingContainer ??= SelectedContainer;

        return NavigateByPage(startingInfo,
            startingContainer,
            e.Key == Key.PageUp ? FocusNavigationDirection.Up : FocusNavigationDirection.Down,
            new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
    }

    protected virtual bool ExpandSubtree(TreeViewItem container)
    {
        if (container != null)
        {
            container.ExpandSubtree();
            return true;
        }

        return false;
    }


    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        // When focus within changes we need to update the value of IsSelectionActive.
        var isSelectionActive = false;
        var isKeyboardFocusWithin = IsKeyboardFocusWithin;
        if (isKeyboardFocusWithin)
        {
            // Keyboard focus is within the control, selection should appear active.
            isSelectionActive = true;
        }
        else
        {
            if (Keyboard.FocusedElement is DependencyObject currentFocus)
                if (KeyboardNavigation.GetVisualRoot(this) is UIElement root && root.IsKeyboardFocusWithin)
                    if (FocusManager.GetFocusScope(currentFocus) != root)
                        isSelectionActive = true;
        }

        if ((bool)GetValue(Selector.IsSelectionActiveProperty) != isSelectionActive)
            // The value changed, set the new value.
            SetValue(Selector.IsSelectionActivePropertyKey, BooleanBoxes.Box(isSelectionActive));

        if (isKeyboardFocusWithin && IsKeyboardFocused && SelectedContainer != null &&
            !SelectedContainer.IsKeyboardFocusWithin) SelectedContainer.Focus();
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        // Pass on the focus to selecteContainer if TreeView recieves focus
        // but its IsKeyboardFocusWithin doesnt change.
        if (IsKeyboardFocusWithin && IsKeyboardFocused && SelectedContainer != null &&
            !SelectedContainer.IsKeyboardFocusWithin) SelectedContainer.Focus();
    }

    private void OnFocusEnterMainFocusScope(object sender, EventArgs e)
    {
        // When KeyboardFocus comes back to the main focus scope and the TreeView does not have focus within- clear IsSelectionActivePrivateProperty
        if (!IsKeyboardFocusWithin) ClearValue(Selector.IsSelectionActivePropertyKey);
    }

    private static DependencyObject FindParent(DependencyObject o)
    {
        var v = o as Visual;
        var ce = v == null ? o as ContentElement : null;

        if (ce != null)
        {
            o = ContentOperations.GetParent(ce);
            if (o != null) return o;

            if (ce is FrameworkContentElement fce) return fce.Parent;
        }
        else if (v != null)
        {
            return VisualTreeHelper.GetParent(v);
        }

        return null;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TreeViewAutomationPeer(this);
    }


    private enum Bits
    {
        IsSelectionChangeActive = 0x1
    }
}