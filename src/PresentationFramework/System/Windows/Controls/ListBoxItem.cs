// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;

// Disable CS3001: Warning as Error: not CLS-compliant
#pragma warning disable CS3001

namespace System.Windows.Controls;

[DefaultEvent("Selected")]
public class ListBoxItem : ContentControl
{
    static ListBoxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ListBoxItem),
            new FrameworkPropertyMetadata(typeof(ListBoxItem)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ListBoxItem));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ListBoxItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(ListBoxItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));

        IsEnabledProperty.OverrideMetadata(typeof(ListBoxItem), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsMouseOverPropertyKey.OverrideMetadata(typeof(ListBoxItem),
            new UIPropertyMetadata(OnVisualStatePropertyChanged));
        Selector.IsSelectionActivePropertyKey.OverrideMetadata(typeof(ListBoxItem),
            new FrameworkPropertyMetadata(OnVisualStatePropertyChanged));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(ListBoxItem),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }


    public static readonly DependencyProperty IsSelectedProperty =
        Selector.IsSelectedProperty.AddOwner(typeof(ListBoxItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnIsSelectedChanged));

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, BooleanBoxes.Box(value));
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var listItem = d as ListBoxItem;
        var isSelected = (bool)e.NewValue;

        var parentSelector = listItem.ParentSelector;
        parentSelector?.RaiseIsSelectedChangedAutomationEvent(listItem, isSelected);

        if (isSelected)
            listItem.OnSelected(new RoutedEventArgs(Selector.SelectedEvent, listItem));
        else
            listItem.OnUnselected(new RoutedEventArgs(Selector.UnselectedEvent, listItem));

        listItem.UpdateVisualState();
    }

    protected virtual void OnSelected(RoutedEventArgs e)
    {
        HandleIsSelectedChanged(true, e);
    }

    protected virtual void OnUnselected(RoutedEventArgs e)
    {
        HandleIsSelectedChanged(false, e);
    }

    private void HandleIsSelectedChanged(bool newValue, RoutedEventArgs e)
    {
        RaiseEvent(e);
    }


    public static readonly RoutedEvent SelectedEvent = Selector.SelectedEvent.AddOwner(typeof(ListBoxItem));

    public event RoutedEventHandler Selected
    {
        add => AddHandler(SelectedEvent, value);
        remove => RemoveHandler(SelectedEvent, value);
    }

    public static readonly RoutedEvent UnselectedEvent = Selector.UnselectedEvent.AddOwner(typeof(ListBoxItem));

    public event RoutedEventHandler Unselected
    {
        add => AddHandler(UnselectedEvent, value);
        remove => RemoveHandler(UnselectedEvent, value);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // Change to the correct state in the Interaction group
        if (!IsEnabled)
            // [copied from SL code]
            // If our child is a control then we depend on it displaying a proper "disabled" state.  If it is not a control
            // (ie TextBlock, Border, etc) then we will use our visuals to show a disabled state.
            VisualStateManager.GoToState(this,
                Content is Control ? VisualStates.StateNormal : VisualStates.StateDisabled, useTransitions);
        else if (IsMouseOver)
            VisualStateManager.GoToState(this, VisualStates.StateMouseOver, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        // Change to the correct state in the Selection group
        if (IsSelected)
        {
            if (Selector.GetIsSelectionActive(this))
                VisualStateManager.GoToState(this, VisualStates.StateSelected, useTransitions);
            else
                VisualStates.GoToState(this, useTransitions, VisualStates.StateSelectedUnfocused,
                    VisualStates.StateSelected);
        }
        else
        {
            VisualStateManager.GoToState(this, VisualStates.StateUnselected, useTransitions);
        }

        if (IsKeyboardFocused)
            VisualStateManager.GoToState(this, VisualStates.StateFocused, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ListBoxItemWrapperAutomationPeer(this);
    }


    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            // turn this into a Selector.ItemClicked thing?
            e.Handled = true;
            HandleMouseButtonDown(MouseButton.Left);
        }

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            // turn this into a Selector.ItemClicked thing?
            e.Handled = true;
            HandleMouseButtonDown(MouseButton.Right);
        }

        base.OnMouseRightButtonDown(e);
    }

    private void HandleMouseButtonDown(MouseButton mouseButton)
    {
        if (Selector.UiGetIsSelectable(this) && Focus())
        {
            var parent = ParentListBox;
            parent?.NotifyListItemClicked(this, mouseButton);
        }
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        // abort any drag operation we have queued.
        parentNotifyDraggedOperation?.Abort();
        parentNotifyDraggedOperation = null;

        if (IsMouseOver)
        {
            var parent = ParentListBox;

            if (parent != null && Mouse.LeftButton == MouseButtonState.Pressed) parent.NotifyListItemMouseDragged(this);
        }

        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        // abort any drag operation we have queued.
        parentNotifyDraggedOperation?.Abort();
        parentNotifyDraggedOperation = null;

        base.OnMouseLeave(e);
    }

    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        ItemsControl oldItemsControl = null;

        if (VisualTreeHelper.GetParent(this) == null)
            if (IsKeyboardFocusWithin)
                // This ListBoxItem had focus but was removed from the tree.
                // The normal behavior is for focus to become null, but we would rather that
                // focus go to the parent ListBox.
                // Use the oldParent to get a reference to the ListBox that this ListBoxItem used to be in.
                // The oldParent's ItemsOwner should be the ListBox.
                oldItemsControl = ItemsControl.GetItemsOwner(oldParent);

        base.OnVisualParentChanged(oldParent);

        // If earlier, we decided to set focus to the old parent ListBox, do it here
        // after calling base so that the state for IsKeyboardFocusWithin is updated correctly.
        oldItemsControl?.Focus();
    }


    private ListBox ParentListBox => ParentSelector as ListBox;

    internal Selector ParentSelector => ItemsControl.ItemsControlFromItemContainer(this) as Selector;


#if OLD_AUTOMATION
// left here for reference only as it is still used by MonthCalendar
    internal static readonly DependencyProperty SelectionContainerProperty
        = DependencyProperty.RegisterAttached("SelectionContainer", typeof(UIElement), typeof(ListBoxItem),
        new FrameworkPropertyMetadata((UIElement)null));
#endif


    private DispatcherOperation parentNotifyDraggedOperation;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static readonly DependencyObjectType _dType;
}