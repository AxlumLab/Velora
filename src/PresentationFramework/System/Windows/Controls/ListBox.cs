// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Commands;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;
// CommandHelpers

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.ListBox)]
[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(ListBoxItem))]
public class ListBox : Selector
{
    internal const string ListBoxSelectAllKey = "Ctrl+A";

    private const double ColumnWidthStepSize = 10d;
    private static readonly bool OptOutOfGridColumnResizeUsingKeyboard;


    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(
            "SelectionMode",
            typeof(SelectionMode),
            typeof(ListBox),
            new FrameworkPropertyMetadata(
                SelectionMode.Single,
                OnSelectionModeChanged),
            IsValidSelectionMode);

    public static readonly DependencyProperty SelectedItemsProperty = SelectedItemsImplProperty;

    private static readonly RoutedUICommand SelectAllCommand =
        new(SR.ListBoxSelectAllText, "SelectAll", typeof(ListBox));

    private static readonly DependencyObjectType _dType;

    private ItemInfo _anchorItem;

    private DispatcherTimer _autoScrollTimer;

    private WeakReference _lastActionItem;

    static ListBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ListBox), new FrameworkPropertyMetadata(typeof(ListBox)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ListBox));

        IsTabStopProperty.OverrideMetadata(typeof(ListBox), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ListBox),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(ListBox),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));

        IsTextSearchEnabledProperty.OverrideMetadata(typeof(ListBox),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

        ItemsPanelTemplate template = new(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(typeof(ListBox), new FrameworkPropertyMetadata(template));

        // Need handled events too here because any mouse up should release our mouse capture
        EventManager.RegisterClassHandler(typeof(ListBox), Mouse.MouseUpEvent,
            new MouseButtonEventHandler(OnMouseButtonUp), true);
        EventManager.RegisterClassHandler(typeof(ListBox), Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnGotKeyboardFocus));

        CommandHelpers.RegisterCommandHandler(typeof(ListBox), SelectAllCommand, OnSelectAll, OnQueryStatusSelectAll,
            KeyGesture.CreateFromResourceStrings(ListBoxSelectAllKey, SR.ListBoxSelectAllKeyDisplayString));

        ControlsTraceLogger.AddControl(TelemetryControls.ListBox);
        AppContext.TryGetSwitch("System.Windows.Controls.OptOutOfGridColumnResizeUsingKeyboard",
            out OptOutOfGridColumnResizeUsingKeyboard);
    }


    public ListBox()
    {
        Initialize();
    }

    public SelectionMode SelectionMode
    {
        get => (SelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList SelectedItems => SelectedItemsImpl;

    protected internal override bool HandlesScrolling => true;


    protected object AnchorItem
    {
        get => AnchorItemInternal;

        set
        {
            if (value != null && value != DependencyProperty.UnsetValue)
            {
                var info = NewItemInfo(value);
                if (info.Container is not ListBoxItem listBoxItem)
                    throw new InvalidOperationException(SR.Format(SR.ListBoxInvalidAnchorItem, value));

                AnchorItemInternal = info;
                LastActionItem = listBoxItem;
            }
            else
            {
                AnchorItemInternal = null;
                LastActionItem = null;
            }
        }
    }

    internal ItemInfo AnchorItemInternal
    {
        get => _anchorItem;
        set => _anchorItem = value?.Clone(); // clone, so that adjustments to selection and anchor don't double-adjust
    }

    internal ListBoxItem LastActionItem
    {
        get => GetWeakReferenceTarget(ref _lastActionItem) as ListBoxItem;
        set => _lastActionItem = new WeakReference(value);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    // common code for all constructors
    private void Initialize()
    {
        var mode = (SelectionMode)SelectionModeProperty.GetDefaultValue(DependencyObjectType);
        ValidateSelectionMode(mode);
    }


    public void SelectAll()
    {
        if (CanSelectMultiple)
            SelectAllImpl();
        else
            throw new NotSupportedException(SR.ListBoxSelectAllSelectionMode);
    }

    public void UnselectAll()
    {
        UnselectAllImpl();
    }

    public void ScrollIntoView(object item)
    {
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
            OnBringItemIntoView(item);
        else
            // The items aren't generated, try at a later time
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new DispatcherOperationCallback(OnBringItemIntoView),
                item);
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var listBox = (ListBox)d;
        listBox.ValidateSelectionMode(listBox.SelectionMode);
    }

    private static object OnGetSelectionMode(DependencyObject d)
    {
        return ((ListBox)d).SelectionMode;
    }


    private static bool IsValidSelectionMode(object o)
    {
        var value = (SelectionMode)o;
        return value is SelectionMode.Single
            or SelectionMode.Multiple
            or SelectionMode.Extended;
    }

    private void ValidateSelectionMode(SelectionMode mode)
    {
        CanSelectMultiple = mode != SelectionMode.Single;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ListBoxAutomationPeer(this);
    }

    protected bool SetSelectedItems(IEnumerable selectedItems)
    {
        return SetSelectedItemsImpl(selectedItems);
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        if (item is Separator)
            Separator.PrepareContainer(element as Control);
    }

    internal override void AdjustItemInfoOverride(NotifyCollectionChangedEventArgs e)
    {
        AdjustItemInfo(e, _anchorItem);

        // If the anchor item is removed, drop our reference to it.
        if (_anchorItem != null && _anchorItem.Index < 0) _anchorItem = null;

        base.AdjustItemInfoOverride(e);
    }

    internal override void AdjustItemInfosAfterGeneratorChangeOverride()
    {
        AdjustItemInfoAfterGeneratorChange(_anchorItem);
        base.AdjustItemInfosAfterGeneratorChangeOverride();
    }


    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);

        // In a single selection mode we want to move anchor to the selected element
        if (SelectionMode == SelectionMode.Single)
        {
            var info = InternalSelectedInfo;
            var listItem = info != null ? info.Container as ListBoxItem : null;

            if (listItem != null)
                UpdateAnchorAndActionItem(info);
        }

        if (AutomationPeer.ListenerExists(AutomationEvents.SelectionPatternOnInvalidated)
            || AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected)
            || AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection)
            || AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(this) as ListBoxAutomationPeer;
            peer?.RaiseSelectionEvents(e);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var handled = true;
        var key = e.Key;
        switch (key)
        {
            case Key.Divide:
            case Key.Oem2:
                // Ctrl-Fowardslash = Select All
                if (Keyboard.Modifiers == ModifierKeys.Control && SelectionMode == SelectionMode.Extended)
                    SelectAll();
                else
                    handled = false;

                break;

            case Key.Oem5:
                // Ctrl-Backslash = Select the item with focus.
                if (Keyboard.Modifiers == ModifierKeys.Control && SelectionMode == SelectionMode.Extended)
                {
                    var focusedItemUI = FocusedInfo != null ? FocusedInfo.Container as ListBoxItem : null;
                    if (focusedItemUI != null) MakeSingleSelection(focusedItemUI);
                }
                else
                {
                    handled = false;
                }

                break;

            case Key.Up:
            case Key.Left:
            case Key.Down:
            case Key.Right:
            {
                KeyboardNavigation.ShowFocusVisual();

                // Depend on logical orientation we decide to move focus or just scroll
                // shouldScroll also detects if we can scroll more in this direction
                var shouldScroll = ScrollHost != null;
                if (shouldScroll)
                    shouldScroll =
                        key == Key.Down && IsLogicalHorizontal &&
                        DoubleUtil.GreaterThan(ScrollHost.ScrollableHeight, ScrollHost.VerticalOffset) ||
                        key == Key.Up && IsLogicalHorizontal && DoubleUtil.GreaterThanZero(ScrollHost.VerticalOffset) ||
                        key == Key.Right && IsLogicalVertical &&
                        DoubleUtil.GreaterThan(ScrollHost.ScrollableWidth, ScrollHost.HorizontalOffset) ||
                        key == Key.Left && IsLogicalVertical && DoubleUtil.GreaterThanZero(ScrollHost.HorizontalOffset);

                if (shouldScroll)
                {
                    ScrollHost.ScrollInDirection(e);
                }
                else
                {
                    if ((ItemsHost != null && ItemsHost.IsKeyboardFocusWithin) || IsKeyboardFocused)
                    {
                        if (!NavigateByLine(KeyboardNavigation.KeyToTraversalDirection(key),
                                new ItemNavigateArgs(e.Device, Keyboard.Modifiers)))
                            handled = false;
                    }
                    else
                    {
                        handled = false;
                    }
                }
            }
                break;

            case Key.Home:
                NavigateToStart(new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                break;

            case Key.End:
                NavigateToEnd(new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                break;

            case Key.Space:
            case Key.Enter:
            {
                if (e.Key == Key.Enter && !(bool)GetValue(KeyboardNavigation.AcceptsReturnProperty))
                {
                    handled = false;
                    break;
                }

                // If the event came from a ListBoxItem that's a child of ours, then look at it.

                // If ALT is down & Ctrl is up, then we shouldn't handle this. (system menu)
                if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) == ModifierKeys.Alt)
                {
                    handled = false;
                    break;
                }

                // If the user hits just "space" while text searching, do not handle the event
                // Note: Space cannot be the first character in a string sent to ITS.
                if (IsTextSearchEnabled && Keyboard.Modifiers == ModifierKeys.None)
                {
                    var instance = TextSearch.EnsureInstance(this);
                    // If TextSearch enabled and Prefix is not empty
                    // then let this SPACE go so ITS can process it.
                    if (instance != null && instance.GetCurrentPrefix() != string.Empty)
                    {
                        handled = false;
                        break;
                    }
                }

                if (e.OriginalSource is ListBoxItem source && ItemsControlFromItemContainer(source) == this)
                    switch (SelectionMode)
                    {
                        case SelectionMode.Single:
                            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                                MakeToggleSelection(source);
                            else
                                MakeSingleSelection(source);

                            break;

                        case SelectionMode.Multiple:
                            MakeToggleSelection(source);
                            break;

                        case SelectionMode.Extended:
                            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) ==
                                ModifierKeys.Control)
                                // Only CONTROL
                                MakeToggleSelection(source);
                            else if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) ==
                                     ModifierKeys.Shift)
                                // Only SHIFT
                                MakeAnchorSelection(source, true /* clearCurrent */);
                            else if ((Keyboard.Modifiers & ModifierKeys.Shift) == 0)
                                MakeSingleSelection(source);
                            else
                                handled = false;

                            break;
                    }
                else
                    handled = false;
            }
                break;

            case Key.PageUp:
                NavigateByPage(FocusNavigationDirection.Up, new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                break;

            case Key.PageDown:
                NavigateByPage(FocusNavigationDirection.Down, new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                break;

            case Key.System:
                if (OptOutOfGridColumnResizeUsingKeyboard)
                {
                    handled = false;
                    break;
                }

                var skey = e.SystemKey;
                switch (skey)
                {
                    case Key.Right:
                    case Key.Left:
                        const ModifierKeys ModifierMask = ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Shift |
                                                          ModifierKeys.Windows;
                        var modifierKeys = Keyboard.Modifiers & ModifierMask;

                        if (modifierKeys == ModifierKeys.Alt)
                            if (e.OriginalSource is GridViewColumnHeader gridViewColumnHeader &&
                                gridViewColumnHeader.Column != null)
                            {
                                double width = 0;
                                if (e.SystemKey == Key.Left)
                                    width = gridViewColumnHeader.Column.ActualWidth - ColumnWidthStepSize;
                                else if (e.SystemKey == Key.Right)
                                    width = gridViewColumnHeader.Column.ActualWidth + ColumnWidthStepSize;

                                if (width > 0) gridViewColumnHeader.UpdateColumnHeaderWidth(width);
                            }

                        break;

                    default:
                        handled = false;
                        break;
                }

                break;

            default:
                handled = false;
                break;
        }

        if (handled)
            e.Handled = true;
        else
            base.OnKeyDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        // If we get a mouse move and we have capture, then the mouse was
        // outside the ListBox.  We should autoscroll.
        if (e.OriginalSource == this && Mouse.Captured == this)
        {
            if (Mouse.LeftButton == MouseButtonState.Pressed)
            {
                DoAutoScroll();
            }
            else
            {
                // We missed the mouse up, release capture
                ReleaseMouseCapture();
                ResetLastMousePosition();
            }
        }

        base.OnMouseMove(e);
    }

    private static void OnMouseButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            var listBox = (ListBox)sender;

            listBox.ReleaseMouseCapture();
            listBox.ResetLastMousePosition();
        }
    }

    private static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var listbox = (ListBox)sender;

        // Focus drives the selection when keyboardnavigation is used
        if (!KeyboardNavigation.IsKeyboardMostRecentInputDevice())
            return;

        // Only in case focus moves from one ListBoxItem to another we want the selection to follow focus
        if (e.NewFocus is ListBoxItem newListBoxItem && ItemsControlFromItemContainer(newListBoxItem) == listbox)
        {
            var oldFocus = e.OldFocus as DependencyObject;
            var visualOldFocus = oldFocus as Visual;
            if (visualOldFocus == null)
                if (oldFocus is ContentElement ce)
                    visualOldFocus = KeyboardNavigation.GetParentUIElementFromContentElement(ce);

            if ((visualOldFocus != null && listbox.IsAncestorOf(visualOldFocus))
                || oldFocus == listbox)
            {
                listbox.LastActionItem = newListBoxItem;
                listbox.MakeKeyboardSelection(newListBoxItem);
            }
        }
    }

    protected override void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
        // When we take capture, we should start a timer to call
        // us back and do auto scrolling behavior.
        if (IsMouseCaptured)
        {
            Debug.Assert(_autoScrollTimer == null, "IsMouseCaptured went from true to true");
            if (_autoScrollTimer == null)
            {
                _autoScrollTimer = new DispatcherTimer(DispatcherPriority.SystemIdle)
                {
                    Interval = AutoScrollTimeout
                };
                _autoScrollTimer.Tick += OnAutoScrollTimeout;
                _autoScrollTimer.Start();
            }
        }
        else
        {
            _autoScrollTimer?.Stop();
            _autoScrollTimer = null;
        }

        base.OnIsMouseCapturedChanged(e);
    }


    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ListBoxItem;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ListBoxItem();
    }


    private static void OnQueryStatusSelectAll(object target, CanExecuteRoutedEventArgs args)
    {
        var listBox = target as ListBox;
        if (listBox.SelectionMode == SelectionMode.Extended) args.CanExecute = true;
    }

    private static void OnSelectAll(object target, ExecutedRoutedEventArgs args)
    {
        var listBox = target as ListBox;
        if (listBox.SelectionMode == SelectionMode.Extended) listBox.SelectAll();
    }

    internal void NotifyListItemClicked(ListBoxItem item, MouseButton mouseButton)
    {
        // When a ListBoxItem is left clicked, we should take capture
        // so we can auto scroll through the list.
        if (mouseButton == MouseButton.Left && Mouse.Captured != this)
        {
            Mouse.Capture(this, CaptureMode.SubTree);
            SetInitialMousePosition(); // Start tracking mouse movement
        }

        switch (SelectionMode)
        {
            case SelectionMode.Single:
            {
                if (!item.IsSelected)
                    item.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);
                else if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                    item.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.FalseBox);

                UpdateAnchorAndActionItem(ItemInfoFromContainer(item));
            }
                break;

            case SelectionMode.Multiple:
                MakeToggleSelection(item);
                break;

            case SelectionMode.Extended:
                // Extended selection works only with Left mouse button
                if (mouseButton == MouseButton.Left)
                {
                    if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) ==
                        (ModifierKeys.Control | ModifierKeys.Shift))
                        MakeAnchorSelection(item, false);
                    else if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                        MakeToggleSelection(item);
                    else if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                        MakeAnchorSelection(item, true);
                    else
                        MakeSingleSelection(item);
                }
                else if (mouseButton == MouseButton.Right) // Right mouse button
                {
                    // Shift or Control combination should not trigger any action
                    // If only Right mouse button is pressed we should move the anchor
                    // and select the item only if element under the mouse is not selected
                    if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == 0)
                    {
                        if (item.IsSelected)
                            UpdateAnchorAndActionItem(ItemInfoFromContainer(item));
                        else
                            MakeSingleSelection(item);
                    }
                }

                break;
        }
    }

    internal void NotifyListItemMouseDragged(ListBoxItem listItem)
    {
        if (Mouse.Captured == this && DidMouseMove())
            NavigateToItem(ItemInfoFromContainer(listItem),
                new ItemNavigateArgs(Mouse.PrimaryDevice, Keyboard.Modifiers));
    }

    private void UpdateAnchorAndActionItem(ItemInfo info)
    {
        var item = info.Item;
        var listItem = info.Container as ListBoxItem;

        if (item == DependencyProperty.UnsetValue)
        {
            AnchorItemInternal = null;
            LastActionItem = null;
        }
        else
        {
            AnchorItemInternal = info;
            LastActionItem = listItem;
        }

        KeyboardNavigation.SetTabOnceActiveElement(this, listItem);
    }

    private void MakeSingleSelection(ListBoxItem listItem)
    {
        if (ItemsControlFromItemContainer(listItem) == this)
        {
            var info = ItemInfoFromContainer(listItem);

            SelectionChange.SelectJustThisItem(info, true /* assumeInItemsCollection */);

            listItem.Focus();

            UpdateAnchorAndActionItem(info);
        }
    }

    private void MakeToggleSelection(ListBoxItem item)
    {
        var select = !item.IsSelected;

        item.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.Box(select));

        UpdateAnchorAndActionItem(ItemInfoFromContainer(item));
    }

    private void MakeAnchorSelection(ListBoxItem actionItem, bool clearCurrent)
    {
        var anchorInfo = AnchorItemInternal;

        if (anchorInfo == null)
        {
            if (_selectedItems.Count > 0)
                // If we haven't set the anchor, then just use the last selected item
                AnchorItemInternal = _selectedItems[^1];
            else
                // There was nothing selected, so take the first child element
                AnchorItemInternal = NewItemInfo(Items[0], null, 0);

            if ((anchorInfo = AnchorItemInternal) == null)
                // Can't do anything
                return;
        }

        // Find the indexes of the elements
        int start, end;

        start = ElementIndex(actionItem);
        end = AnchorItemInternal.Index;

        // Ensure start is before end
        if (start > end)
        {
            var index = start;

            start = end;
            end = index;
        }

        var beganSelectionChange = false;
        if (!SelectionChange.IsActive)
        {
            beganSelectionChange = true;
            SelectionChange.Begin();
        }

        try
        {
            if (clearCurrent)
                // Unselect items not within the selection range
                for (var index = 0; index < _selectedItems.Count; index++)
                {
                    var info = _selectedItems[index];
                    var itemIndex = info.Index;

                    if (itemIndex < start || end < itemIndex) SelectionChange.Unselect(info);
                }

            // Select the children in the selection range
            var enumerator = ((IEnumerable)Items).GetEnumerator();
            for (var index = 0; index <= end; index++)
            {
                enumerator.MoveNext();
                if (index >= start)
                    SelectionChange.Select(NewItemInfo(enumerator.Current, null, index),
                        true /* assumeInItemsCollection */);
            }

            var d = enumerator as IDisposable;
            d?.Dispose();
        }
        finally
        {
            if (beganSelectionChange) SelectionChange.End();
        }

        LastActionItem = actionItem;
        GC.KeepAlive(anchorInfo);
    }

    private void MakeKeyboardSelection(ListBoxItem item)
    {
        if (item == null) return;

        switch (SelectionMode)
        {
            case SelectionMode.Single:
                // Navigating when control is down shouldn't select the item
                if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) MakeSingleSelection(item);
                break;

            case SelectionMode.Multiple:
                UpdateAnchorAndActionItem(ItemInfoFromContainer(item));
                break;

            case SelectionMode.Extended:
                if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                {
                    var clearCurrentSelection = (Keyboard.Modifiers & ModifierKeys.Control) == 0;
                    MakeAnchorSelection(item, clearCurrentSelection);
                }
                else if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
                {
                    MakeSingleSelection(item);
                }

                break;
        }
    }

    private int ElementIndex(ListBoxItem listItem)
    {
        return ItemContainerGenerator.IndexFromContainer(listItem);
    }

    private ListBoxItem ElementAt(int index)
    {
        return ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
    }

    private object GetWeakReferenceTarget(ref WeakReference weakReference)
    {
        if (weakReference != null) return weakReference.Target;

        return null;
    }

    private void OnAutoScrollTimeout(object sender, EventArgs e)
    {
        if (Mouse.LeftButton == MouseButtonState.Pressed) DoAutoScroll();
    }

    internal override bool FocusItem(ItemInfo info, ItemNavigateArgs itemNavigateArgs)
    {
        // Base will actually focus the item
        var returnValue = base.FocusItem(info, itemNavigateArgs);


        if (info.Container is ListBoxItem listItem)
        {
            LastActionItem = listItem;

            // pass in the modifier keys!!  Use items instead as well.
            MakeKeyboardSelection(listItem);
        }

        return returnValue;
    }
}

public enum SelectionMode
{
    Single,
    Multiple,
    Extended

    // NOTE: if you add or remove any values in this enum, be sure to update ListBox.IsValidSelectionMode()
}