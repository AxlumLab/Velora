// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(TabItem))]
[TemplatePart(Name = "PART_SelectedContentHost", Type = typeof(ContentPresenter))]
public class TabControl : Selector
{
    // Part name used in the style. The class TemplatePartAttribute should use the same name
    private const string SelectedContentHostTemplateName = "PART_SelectedContentHost";


    public static readonly DependencyProperty TabStripPlacementProperty =
        DependencyProperty.Register(
            "TabStripPlacement",
            typeof(Dock),
            typeof(TabControl),
            new FrameworkPropertyMetadata(
                Dock.Top,
                OnTabStripPlacementPropertyChanged),
            DockPanel.IsValidDock);

    private static readonly DependencyPropertyKey SelectedContentPropertyKey =
        DependencyProperty.RegisterReadOnly("SelectedContent", typeof(object), typeof(TabControl),
            new FrameworkPropertyMetadata((object)null));

    public static readonly DependencyProperty SelectedContentProperty = SelectedContentPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SelectedContentTemplatePropertyKey =
        DependencyProperty.RegisterReadOnly("SelectedContentTemplate", typeof(DataTemplate), typeof(TabControl),
            new FrameworkPropertyMetadata((DataTemplate)null));

    public static readonly DependencyProperty SelectedContentTemplateProperty =
        SelectedContentTemplatePropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SelectedContentTemplateSelectorPropertyKey =
        DependencyProperty.RegisterReadOnly("SelectedContentTemplateSelector", typeof(DataTemplateSelector),
            typeof(TabControl), new FrameworkPropertyMetadata((DataTemplateSelector)null));

    public static readonly DependencyProperty SelectedContentTemplateSelectorProperty =
        SelectedContentTemplateSelectorPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey SelectedContentStringFormatPropertyKey =
        DependencyProperty.RegisterReadOnly("SelectedContentStringFormat",
            typeof(string),
            typeof(TabControl),
            new FrameworkPropertyMetadata((string)null));

    public static readonly DependencyProperty SelectedContentStringFormatProperty =
        SelectedContentStringFormatPropertyKey.DependencyProperty;


    public static readonly DependencyProperty ContentTemplateProperty = DependencyProperty.Register("ContentTemplate",
        typeof(DataTemplate), typeof(TabControl), new FrameworkPropertyMetadata((DataTemplate)null));

    public static readonly DependencyProperty ContentTemplateSelectorProperty =
        DependencyProperty.Register("ContentTemplateSelector", typeof(DataTemplateSelector), typeof(TabControl),
            new FrameworkPropertyMetadata((DataTemplateSelector)null));

    public static readonly DependencyProperty ContentStringFormatProperty =
        DependencyProperty.Register(
            "ContentStringFormat",
            typeof(string),
            typeof(TabControl),
            new FrameworkPropertyMetadata((string)null));

    private static readonly DependencyObjectType _dType;

    static TabControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TabControl), new FrameworkPropertyMetadata(typeof(TabControl)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(TabControl));
        IsTabStopProperty.OverrideMetadata(typeof(TabControl), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(TabControl),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Contained));

        IsEnabledProperty.OverrideMetadata(typeof(TabControl), new UIPropertyMetadata(OnVisualStatePropertyChanged));

        ControlsTraceLogger.AddControl(TelemetryControls.TabControl);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public Dock TabStripPlacement
    {
        get => (Dock)GetValue(TabStripPlacementProperty);
        set => SetValue(TabStripPlacementProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object SelectedContent
    {
        get => GetValue(SelectedContentProperty);
        internal set => SetValue(SelectedContentPropertyKey, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplate SelectedContentTemplate
    {
        get => (DataTemplate)GetValue(SelectedContentTemplateProperty);
        internal set => SetValue(SelectedContentTemplatePropertyKey, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector SelectedContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(SelectedContentTemplateSelectorProperty);
        internal set => SetValue(SelectedContentTemplateSelectorPropertyKey, value);
    }


    public string SelectedContentStringFormat
    {
        get => (string)GetValue(SelectedContentStringFormatProperty);
        internal set => SetValue(SelectedContentStringFormatPropertyKey, value);
    }

    public DataTemplate ContentTemplate
    {
        get => (DataTemplate)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    public DataTemplateSelector ContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(ContentTemplateSelectorProperty);
        set => SetValue(ContentTemplateSelectorProperty, value);
    }


    public string ContentStringFormat
    {
        get => (string)GetValue(ContentStringFormatProperty);
        set => SetValue(ContentStringFormatProperty, value);
    }


    internal ContentPresenter SelectedContentPresenter =>
        GetTemplateChild(SelectedContentHostTemplateName) as ContentPresenter;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    // When TabControl TabStripPlacement is changing we need to invalidate its TabItem TabStripPlacement
    private static void OnTabStripPlacementPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tc = (TabControl)d;
        var tabItemCollection = tc.Items;
        for (var i = 0; i < tabItemCollection.Count; i++)
        {
            var ti = tc.ItemContainerGenerator.ContainerFromIndex(i) as TabItem;
            ti?.CoerceValue(TabItem.TabStripPlacementProperty);
        }
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (!IsEnabled)
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        else
            VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);

        base.ChangeVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TabControlAutomationPeer(this);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        CanSelectMultiple = false;
        ItemContainerGenerator.StatusChanged += OnGeneratorStatusChanged;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateSelectedContent();
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        if (FrameworkAppContextSwitches.SelectionPropertiesCanLagBehindSelectionChangedEvent)
        {
            // old ("useless") behavior, retained for app-compat
            base.OnSelectionChanged(e);
            if (IsKeyboardFocusWithin)
            {
                // If keyboard focus is within the control, make sure it is going to the correct place
                var item = GetSelectedTabItem();
                item?.SetFocus();
            }

            UpdateSelectedContent();
        }
        else
        {
            // new behavior - change SelectedContent and focus
            // before raising SelectionChanged.
            var isKeyboardFocusWithin = IsKeyboardFocusWithin;

            UpdateSelectedContent();
            if (isKeyboardFocusWithin)
            {
                // If keyboard focus is within the control, make sure it is going to the correct place
                var item = GetSelectedTabItem();
                item?.SetFocus();
            }

            base.OnSelectionChanged(e);
        }

        if (AutomationPeer.ListenerExists(AutomationEvents.SelectionPatternOnInvalidated)
            || AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected)
            || AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementAddedToSelection)
            || AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection))
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(this) as TabControlAutomationPeer;
            peer?.RaiseSelectionEvents(e);
        }
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (e.Action == NotifyCollectionChangedAction.Remove && SelectedIndex == -1)
        {
            // If we remove the selected item we should select the previous item
            var startIndex = e.OldStartingIndex + 1;
            if (startIndex > Items.Count)
                startIndex = 0;
            var nextTabItem = FindNextTabItem(startIndex, -1);
            nextTabItem?.SetCurrentValueInternal(TabItem.IsSelectedProperty, BooleanBoxes.TrueBox);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        TabItem nextTabItem = null;

        // Handle [Ctrl][Shift]Tab, Home and End cases
        // We have special handling here because if focus is inside the TabItem content we cannot
        // cycle through TabItem because the content is not part of the TabItem visual tree

        var direction = 0;
        var startIndex = -1;
        switch (e.Key)
        {
            case Key.Tab:
                if ((e.KeyboardDevice.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    startIndex =
                        ItemContainerGenerator.IndexFromContainer(
                            ItemContainerGenerator.ContainerFromItem(SelectedItem));
                    if ((e.KeyboardDevice.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                        direction = -1;
                    else
                        direction = 1;
                }

                break;
            case Key.Home:
                direction = 1;
                startIndex = -1;
                break;
            case Key.End:
                direction = -1;
                startIndex = Items.Count;
                break;
        }

        nextTabItem = FindNextTabItem(startIndex, direction);

        if (nextTabItem != null && nextTabItem != SelectedItem) e.Handled = nextTabItem.SetFocus();

        if (!e.Handled)
            base.OnKeyDown(e);
    }

    private TabItem FindNextTabItem(int startIndex, int direction)
    {
        TabItem nextTabItem = null;
        if (direction != 0)
        {
            var index = startIndex;
            for (var i = 0; i < Items.Count; i++)
            {
                index += direction;
                if (index >= Items.Count)
                    index = 0;
                else if (index < 0)
                    index = Items.Count - 1;

                if (ItemContainerGenerator.ContainerFromIndex(index) is TabItem tabItem && tabItem.IsEnabled &&
                    tabItem.Visibility == Visibility.Visible)
                {
                    nextTabItem = tabItem;
                    break;
                }
            }
        }

        return nextTabItem;
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is TabItem;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new TabItem();
    }

    private void OnGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            if (HasItems && _selectedItems.Count == 0) SetCurrentValueInternal(SelectedIndexProperty, 0);

            UpdateSelectedContent();
        }
    }

    private TabItem GetSelectedTabItem()
    {
        var selectedItem = SelectedItem;
        if (selectedItem != null)
        {
            // Check if the selected item is a TabItem
            if (selectedItem is not TabItem tabItem)
            {
                // It is a data item, get its TabItem container
                tabItem = ItemContainerGenerator.ContainerFromIndex(SelectedIndex) as TabItem;

                // Due to event leapfrogging, we may have the wrong container.
                // If so, re-fetch the right container using a more expensive method.
                // (BTW, the previous line will cause a debug assert in this case) 
                if (tabItem == null ||
                    !EqualsEx(selectedItem, ItemContainerGenerator.ItemFromContainer(tabItem)))
                    tabItem = ItemContainerGenerator.ContainerFromItem(selectedItem) as TabItem;
            }

            return tabItem;
        }

        return null;
    }

    // When selection is changed we need to copy the active TabItem content in SelectedContent property
    // SelectedContent is aliased in the TabControl style
    private void UpdateSelectedContent()
    {
        if (SelectedIndex < 0)
        {
            SelectedContent = null;
            SelectedContentTemplate = null;
            SelectedContentTemplateSelector = null;
            SelectedContentStringFormat = null;
            return;
        }

        var tabItem = GetSelectedTabItem();
        if (tabItem != null)
        {
            if (VisualTreeHelper.GetParent(tabItem) is FrameworkElement visualParent)
            {
                KeyboardNavigation.SetTabOnceActiveElement(visualParent, tabItem);
                KeyboardNavigation.SetTabOnceActiveElement(this, visualParent);
            }

            SelectedContent = tabItem.Content;
            var scp = SelectedContentPresenter;
            if (scp != null)
            {
                scp.HorizontalAlignment = tabItem.HorizontalContentAlignment;
                scp.VerticalAlignment = tabItem.VerticalContentAlignment;
            }

            // Use tabItem's template or selector if specified, otherwise use TabControl's
            if (tabItem.ContentTemplate != null || tabItem.ContentTemplateSelector != null ||
                tabItem.ContentStringFormat != null)
            {
                SelectedContentTemplate = tabItem.ContentTemplate;
                SelectedContentTemplateSelector = tabItem.ContentTemplateSelector;
                SelectedContentStringFormat = tabItem.ContentStringFormat;
            }
            else
            {
                SelectedContentTemplate = ContentTemplate;
                SelectedContentTemplateSelector = ContentTemplateSelector;
                SelectedContentStringFormat = ContentStringFormat;
            }
        }
    }
}