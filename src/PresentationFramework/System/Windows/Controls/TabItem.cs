// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using MS.Internal;
using MS.Internal.KnownBoxes;

// Disable CS3001: Warning as Error: not CLS-compliant
#pragma warning disable CS3001

namespace System.Windows.Controls;

[DefaultEvent("IsSelectedChanged")]
public class TabItem : HeaderedContentControl
{
    static TabItem()
    {
        EventManager.RegisterClassHandler(typeof(TabItem), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));

        DefaultStyleKeyProperty.OverrideMetadata(typeof(TabItem), new FrameworkPropertyMetadata(typeof(TabItem)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(TabItem));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(TabItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(TabItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));

        IsEnabledProperty.OverrideMetadata(typeof(TabItem), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        IsMouseOverPropertyKey.OverrideMetadata(typeof(TabItem), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(TabItem),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }


    public static readonly DependencyProperty IsSelectedProperty =
        Selector.IsSelectedProperty.AddOwner(typeof(TabItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault |
                FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.Journal,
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
        var tabItem = d as TabItem;

        var isSelected = (bool)e.NewValue;

        var parentTabControl = tabItem.TabControlParent;
        parentTabControl?.RaiseIsSelectedChangedAutomationEvent(tabItem, isSelected);

        if (isSelected)
            tabItem.OnSelected(new RoutedEventArgs(Selector.SelectedEvent, tabItem));
        else
            tabItem.OnUnselected(new RoutedEventArgs(Selector.UnselectedEvent, tabItem));


        // KeyboardNavigation use bounding box reduced with DirectionalNavigationMargin when calculating the next element in directional navigation
        // Because TabItem use negative margins some TabItems overlap which would changes the directional navigation if we don't reduce the bounding box
        if (isSelected)
        {
            Binding binding = new("Margin")
            {
                Source = tabItem
            };
            BindingOperations.SetBinding(tabItem, KeyboardNavigation.DirectionalNavigationMarginProperty, binding);
        }
        else
        {
            BindingOperations.ClearBinding(tabItem, KeyboardNavigation.DirectionalNavigationMarginProperty);
        }

        tabItem.UpdateVisualState();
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
#if OLD_AUTOMATION
        if (AutomationProvider.IsActive)
        {
            RaiseAutomationIsSelectedChanged(!newValue, newValue);
        }
#endif

        RaiseEvent(e);
    }

#if OLD_AUTOMATION
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private void RaiseAutomationIsSelectedChanged(bool oldValue, bool newValue)
    {
        AutomationProvider.RaiseAutomationPropertyChangedEvent(this, SelectionItemPatternIdentifiers.IsSelectedProperty, oldValue, newValue);
    }
#endif

    private static readonly DependencyPropertyKey TabStripPlacementPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "TabStripPlacement",
            typeof(Dock),
            typeof(TabItem),
            new FrameworkPropertyMetadata(
                Dock.Top,
                null,
                CoerceTabStripPlacement));

    public static readonly DependencyProperty TabStripPlacementProperty =
        TabStripPlacementPropertyKey.DependencyProperty;

    private static object CoerceTabStripPlacement(DependencyObject d, object value)
    {
        var tabControl = ((TabItem)d).TabControlParent;
        return tabControl != null ? tabControl.TabStripPlacement : value;
    }

    public Dock TabStripPlacement => (Dock)GetValue(TabStripPlacementProperty);

    internal override void OnAncestorChanged()
    {
        // TabStripPlacement depends on the logical parent -- so invalidate it when that changes
        CoerceValue(TabStripPlacementProperty);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStateManager.GoToState(this, VisualStates.StateDisabled, useTransitions);
        else if (IsMouseOver)
            VisualStateManager.GoToState(this, VisualStates.StateMouseOver, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        // Update the SelectionStates group
        if (IsSelected)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateSelected, VisualStates.StateUnselected);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnselected, useTransitions);

        if (IsKeyboardFocused)
            VisualStateManager.GoToState(this, VisualStates.StateFocused, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateUnfocused, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TabItemWrapperAutomationPeer(this);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // We should process only the direct events in case TabItem is the selected one
        // otherwise we are getting this event when we click on TabItem content because it is in the logical subtree
        if (e.Source == this || !IsSelected)
            if (SetFocus())
                e.Handled = true;
        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnPreviewGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnPreviewGotKeyboardFocus(e);
        if (!e.Handled && e.NewFocus == this)
        {
            if (FrameworkAppContextSwitches.SelectionPropertiesCanLagBehindSelectionChangedEvent)
            {
                // old ("useless") behavior - retained for app-compat
                if (!IsSelected && TabControlParent != null)
                {
                    SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);
                    // If focus moved in result of selection - handle the event to prevent setting focus back on the new item
                    if (e.OldFocus != Keyboard.FocusedElement)
                    {
                        e.Handled = true;
                    }
                    else if (GetBoolField(BoolField.SetFocusOnContent))
                    {
                        var parentTabControl = TabControlParent;
                        if (parentTabControl != null)
                        {
                            // Save the parent and check for null to make sure that SetCurrentValue didn't have a change handler
                            // that removed the TabItem from the tree.
                            var selectedContentPresenter = parentTabControl.SelectedContentPresenter;
                            if (selectedContentPresenter != null)
                            {
                                parentTabControl.UpdateLayout(); // Wait for layout
                                var success =
                                    selectedContentPresenter.MoveFocus(
                                        new TraversalRequest(FocusNavigationDirection.First));

                                // If we successfully move focus inside the content then don't set focus to the header
                                if (success)
                                    e.Handled = true;
                            }
                        }
                    }
                }
            }
            else
            {
                // new behavior.  Fixes the case when selection
                // changes while focus is in the old SelectedContent
                if (!IsSelected && TabControlParent != null)
                {
                    SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);
                    // If focus moved in result of selection - handle the event to prevent setting focus back on the new item
                    if (e.OldFocus != Keyboard.FocusedElement) e.Handled = true;
                }

                if (!e.Handled && GetBoolField(BoolField.SetFocusOnContent))
                {
                    var parentTabControl = TabControlParent;
                    if (parentTabControl != null)
                    {
                        // Save the parent and check for null to make sure that SetCurrentValue didn't have a change handler
                        // that removed the TabItem from the tree.
                        var selectedContentPresenter = parentTabControl.SelectedContentPresenter;
                        if (selectedContentPresenter != null)
                        {
                            parentTabControl.UpdateLayout(); // Wait for layout
                            var success =
                                selectedContentPresenter.MoveFocus(
                                    new TraversalRequest(FocusNavigationDirection.First));

                            // If we successfully move focus inside the content then don't set focus to the header
                            if (success)
                            {
                                e.Handled = true;

                                // However, if the focus got switched to a different focus scope,
                                // mark the header as the one last focused in its focus scope. #8293
                                if (Keyboard.FocusedElement is DependencyObject focusedElement)
                                {
                                    var thisFocusScope = FocusManager.GetFocusScope(this);
                                    if (thisFocusScope != null &&
                                        Keyboard.FocusedElement is DependencyObject currentFocus)
                                    {
                                        var currentFocusScope = FocusManager.GetFocusScope(currentFocus);
                                        if (currentFocusScope != thisFocusScope && thisFocusScope != null)
                                            FocusManager.SetFocusedElement(thisFocusScope, this);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        SetFocus();
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        // If this is the selected TabItem then we should update TabControl.SelectedContent
        if (IsSelected)
        {
            var tabControl = TabControlParent;
            if (tabControl != null)
            {
                if (newContent == BindingExpressionBase.DisconnectedItem)
                    // don't let {DisconnectedItem} bleed into the UI
                    newContent = null;

                tabControl.SelectedContent = newContent;
            }
        }
    }

    protected override void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);

        // If this is the selected TabItem then we should update TabControl.SelectedContentTemplate
        if (IsSelected)
        {
            var tabControl = TabControlParent;
            tabControl?.SelectedContentTemplate = newContentTemplate;
        }
    }

    protected override void OnContentTemplateSelectorChanged(DataTemplateSelector oldContentTemplateSelector,
        DataTemplateSelector newContentTemplateSelector)
    {
        base.OnContentTemplateSelectorChanged(oldContentTemplateSelector, newContentTemplateSelector);

        // If this is the selected TabItem then we should update TabControl.SelectedContentTemplateSelector
        if (IsSelected)
        {
            var tabControl = TabControlParent;
            tabControl?.SelectedContentTemplateSelector = newContentTemplateSelector;
        }
    }


    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (!e.Handled && e.Scope == null)
        {
            var tabItem = sender as TabItem;

            if (e.Target == null)
            {
                e.Target = tabItem;
            }
            else if (!tabItem.IsSelected) // If TabItem is not active it is a scope for its content elements
            {
                e.Scope = tabItem;
                e.Handled = true;
            }
        }
    }

    internal bool SetFocus()
    {
        var returnValue = false;

        if (!GetBoolField(BoolField.SettingFocus))
        {
            var currentFocus = Keyboard.FocusedElement as TabItem;

            // If current focus was another TabItem in the same TabControl - dont set focus on content
            var setFocusOnContent = (FrameworkAppContextSwitches.SelectionPropertiesCanLagBehindSelectionChangedEvent ||
                                     !IsKeyboardFocusWithin)
                                    && (currentFocus == this || currentFocus == null ||
                                        currentFocus.TabControlParent != TabControlParent);
            SetBoolField(BoolField.SettingFocus, true);
            SetBoolField(BoolField.SetFocusOnContent, setFocusOnContent);
            try
            {
                returnValue = Focus() || setFocusOnContent;
            }
            finally
            {
                SetBoolField(BoolField.SettingFocus, false);
                SetBoolField(BoolField.SetFocusOnContent, false);
            }
        }

        return returnValue;
    }

    private TabControl TabControlParent => ItemsControl.ItemsControlFromItemContainer(this) as TabControl;


    private bool GetBoolField(BoolField field)
    {
        return (_tabItemBoolFieldStore & field) != 0;
    }

    private void SetBoolField(BoolField field, bool value)
    {
        if (value)
            _tabItemBoolFieldStore |= field;
        else
            _tabItemBoolFieldStore &= ~field;
    }

    [Flags]
    private enum BoolField
    {
        SetFocusOnContent = 0x10, // This flag determine if we want to set focus on active TabItem content
        SettingFocus = 0x20, // This flag indicates that the TabItem is in the process of setting focus

        // By default ListBoxItem is selectable
        DefaultValue = 0
    }

    private BoolField _tabItemBoolFieldStore = BoolField.DefaultValue;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static readonly DependencyObjectType _dType;
}