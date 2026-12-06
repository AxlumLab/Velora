// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Data;
using MS.Internal.KnownBoxes;
using MS.Win32;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

// Needs DefaultEvent("ItemsChanged") ?
[DefaultEvent("OnItemsChanged")]
[DefaultProperty("Items")]
[ContentProperty("Items")]
[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(FrameworkElement))]
[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string
public class ItemsControl : Control, IAddChild, IGeneratorHost, IContainItemStorage
{
    [CommonDependencyProperty] public static readonly DependencyProperty ItemsSourceProperty
        = DependencyProperty.Register("ItemsSource", typeof(IEnumerable), typeof(ItemsControl),
            new FrameworkPropertyMetadata(null,
                OnItemsSourceChanged));

    internal static readonly DependencyPropertyKey HasItemsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "HasItems",
            typeof(bool),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, OnVisualStatePropertyChanged));

    public static readonly DependencyProperty HasItemsProperty =
        HasItemsPropertyKey.DependencyProperty;

    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            "DisplayMemberPath",
            typeof(string),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                string.Empty,
                OnDisplayMemberPathChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(
            "ItemTemplate",
            typeof(DataTemplate),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnItemTemplateChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty ItemTemplateSelectorProperty =
        DependencyProperty.Register(
            "ItemTemplateSelector",
            typeof(DataTemplateSelector),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnItemTemplateSelectorChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ItemStringFormatProperty =
        DependencyProperty.Register(
            "ItemStringFormat",
            typeof(string),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnItemStringFormatChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty ItemBindingGroupProperty =
        DependencyProperty.Register(
            "ItemBindingGroup",
            typeof(BindingGroup),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnItemBindingGroupChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ItemContainerStyleProperty =
        DependencyProperty.Register(
            "ItemContainerStyle",
            typeof(Style),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnItemContainerStyleChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty ItemContainerStyleSelectorProperty =
        DependencyProperty.Register(
            "ItemContainerStyleSelector",
            typeof(StyleSelector),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnItemContainerStyleSelectorChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ItemsPanelProperty
        = DependencyProperty.Register("ItemsPanel", typeof(ItemsPanelTemplate), typeof(ItemsControl),
            new FrameworkPropertyMetadata(GetDefaultItemsPanelTemplate(),
                OnItemsPanelChanged));


    private static readonly DependencyPropertyKey IsGroupingPropertyKey =
        DependencyProperty.RegisterReadOnly("IsGrouping", typeof(bool), typeof(ItemsControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, OnIsGroupingChanged));

    public static readonly DependencyProperty IsGroupingProperty = IsGroupingPropertyKey.DependencyProperty;


    public static readonly DependencyProperty GroupStyleSelectorProperty
        = DependencyProperty.Register("GroupStyleSelector", typeof(GroupStyleSelector), typeof(ItemsControl),
            new FrameworkPropertyMetadata(null,
                OnGroupStyleSelectorChanged));

    public static readonly DependencyProperty AlternationCountProperty =
        DependencyProperty.Register(
            "AlternationCount",
            typeof(int),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(
                0,
                OnAlternationCountChanged));

    private static readonly DependencyPropertyKey AlternationIndexPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "AlternationIndex",
            typeof(int),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(0));

    public static readonly DependencyProperty AlternationIndexProperty =
        AlternationIndexPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsTextSearchEnabledProperty =
        DependencyProperty.Register(
            "IsTextSearchEnabled",
            typeof(bool),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsTextSearchCaseSensitiveProperty =
        DependencyProperty.Register(
            "IsTextSearchCaseSensitive",
            typeof(bool),
            typeof(ItemsControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    private static readonly UncommonField<bool> ShouldCoerceScrollUnitField = new();
    private static readonly UncommonField<bool> ShouldCoerceCacheSizeField = new();

    private static readonly DependencyObjectType _dType;

    private ItemContainerGenerator _itemContainerGenerator;


    private ItemCollection _items; // Cache for Items property
    private ScrollViewer _scrollHost;

    static ItemsControl()
    {
        // Define default style in code instead of in theme files.
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ItemsControl),
            new FrameworkPropertyMetadata(typeof(ItemsControl)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ItemsControl));
        EventManager.RegisterClassHandler(typeof(ItemsControl), Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnGotFocus));
        VirtualizingStackPanel.ScrollUnitProperty.OverrideMetadata(typeof(ItemsControl),
            new FrameworkPropertyMetadata(OnScrollingModeChanged, CoerceScrollingMode));
        VirtualizingPanel.CacheLengthProperty.OverrideMetadata(typeof(ItemsControl),
            new FrameworkPropertyMetadata(OnCacheSizeChanged));
        VirtualizingPanel.CacheLengthUnitProperty.OverrideMetadata(typeof(ItemsControl),
            new FrameworkPropertyMetadata(OnCacheSizeChanged, CoerceVirtualizationCacheLengthUnit));
    }

    public ItemsControl()
    {
        ShouldCoerceCacheSizeField.SetValue(this, true);
        CoerceValue(VirtualizingPanel.CacheLengthUnitProperty);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Bindable(true)]
    [CustomCategory("Content")]
    public ItemCollection Items
    {
        get
        {
            if (_items == null) CreateItemCollectionAndGenerator();

            return _items;
        }
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable ItemsSource
    {
        get => Items.ItemsSource;
        set
        {
            if (value == null)
                ClearValue(ItemsSourceProperty);
            else
                SetValue(ItemsSourceProperty, value);
        }
    }

    [Bindable(false)]
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public ItemContainerGenerator ItemContainerGenerator
    {
        get
        {
            if (_itemContainerGenerator == null) CreateItemCollectionAndGenerator();

            return _itemContainerGenerator;
        }
    }

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (!HasItems) return EmptyEnumerator.Instance;

            // Items in direct-mode of ItemCollection are the only model children.
            // note: the enumerator walks the ItemCollection.InnerList as-is,
            // no flattening of any content on model children level!
            return Items.LogicalChildren;
        }
    }

    [Bindable(false)] [Browsable(false)] public bool HasItems => (bool)GetValue(HasItemsProperty);

    [Bindable(true)]
    [CustomCategory("Content")]
    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    public DataTemplate ItemTemplate
    {
        get => (DataTemplate)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector ItemTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }


    [Bindable(true)]
    [CustomCategory("Content")]
    public string ItemStringFormat
    {
        get => (string)GetValue(ItemStringFormatProperty);
        set => SetValue(ItemStringFormatProperty, value);
    }


    [Bindable(true)]
    [CustomCategory("Content")]
    public BindingGroup ItemBindingGroup
    {
        get => (BindingGroup)GetValue(ItemBindingGroupProperty);
        set => SetValue(ItemBindingGroupProperty, value);
    }

    [Bindable(true)]
    [Category("Content")]
    public Style ItemContainerStyle
    {
        get => (Style)GetValue(ItemContainerStyleProperty);
        set => SetValue(ItemContainerStyleProperty, value);
    }

    [Bindable(true)]
    [Category("Content")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StyleSelector ItemContainerStyleSelector
    {
        get => (StyleSelector)GetValue(ItemContainerStyleSelectorProperty);
        set => SetValue(ItemContainerStyleSelectorProperty, value);
    }

    [Bindable(false)]
    public ItemsPanelTemplate ItemsPanel
    {
        get => (ItemsPanelTemplate)GetValue(ItemsPanelProperty);
        set => SetValue(ItemsPanelProperty, value);
    }

    [Bindable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsGrouping => (bool)GetValue(IsGroupingProperty);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ObservableCollection<GroupStyle> GroupStyle { get; } = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Bindable(true)]
    [CustomCategory("Content")]
    public GroupStyleSelector GroupStyleSelector
    {
        get => (GroupStyleSelector)GetValue(GroupStyleSelectorProperty);
        set => SetValue(GroupStyleSelectorProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    public int AlternationCount
    {
        get => (int)GetValue(AlternationCountProperty);
        set => SetValue(AlternationCountProperty, value);
    }

    public bool IsTextSearchEnabled
    {
        get => (bool)GetValue(IsTextSearchEnabledProperty);
        set => SetValue(IsTextSearchEnabledProperty, BooleanBoxes.Box(value));
    }

    public bool IsTextSearchCaseSensitive
    {
        get => (bool)GetValue(IsTextSearchCaseSensitiveProperty);
        set => SetValue(IsTextSearchCaseSensitiveProperty, BooleanBoxes.Box(value));
    }

    private bool IsInitPending => ReadInternalFlag(InternalFlags.InitPending);


    internal Panel ItemsHost { get; set; }


    internal ItemInfo FocusedInfo { get; private set; }

    // ISSUE: IsLogicalVertical and IsLogicalHorizontal are rough guesses as to whether
    //        the ItemsHost is virtualizing in a particular direction.  Ideally this
    //        would be exposed through the IScrollInfo.


    internal bool IsLogicalVertical =>
        ItemsHost != null && ItemsHost.HasLogicalOrientation && ItemsHost.LogicalOrientation == Orientation.Vertical &&
        ScrollHost != null && ScrollHost.CanContentScroll &&
        VirtualizingStackPanel.GetScrollUnit(this) == ScrollUnit.Item;

    internal bool IsLogicalHorizontal =>
        ItemsHost != null && ItemsHost.HasLogicalOrientation &&
        ItemsHost.LogicalOrientation == Orientation.Horizontal &&
        ScrollHost != null && ScrollHost.CanContentScroll &&
        VirtualizingStackPanel.GetScrollUnit(this) == ScrollUnit.Item;

    internal ScrollViewer ScrollHost
    {
        get
        {
            if (!ReadControlFlag(ControlBoolFlags.ScrollHostValid))
            {
                if (ItemsHost == null) return null;

                // We have an itemshost, so walk up the tree looking for the ScrollViewer
                for (DependencyObject current = ItemsHost;
                     current != this && current != null;
                     current = VisualTreeHelper.GetParent(current))
                    if (current is ScrollViewer scrollViewer)
                    {
                        _scrollHost = scrollViewer;
                        break;
                    }

                WriteControlFlag(ControlBoolFlags.ScrollHostValid, true);
            }

            return _scrollHost;
        }
    }

    internal static TimeSpan AutoScrollTimeout =>
        // NOTE: NtUser does the following (file: windows/ntuser/kernel/sysmet.c)
        //     gpsi->dtLBSearch = dtTime * 4;            // dtLBSearch   =  4  * gdtDblClk
        //     gpsi->dtScroll = gpsi->dtLBSearch / 5;  // dtScroll     = 4/5 * gdtDblClk
        TimeSpan.FromMilliseconds(SafeNativeMethods.GetDoubleClickTime() * 0.8);


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    void IAddChild.AddChild(object value)
    {
        AddChild(value);
    }

    void IAddChild.AddText(string text)
    {
        AddText(text);
    }


    object IContainItemStorage.ReadItemValue(object item, DependencyProperty dp)
    {
        return Helper.ReadItemValue(this, item, dp.GlobalIndex);
    }


    void IContainItemStorage.StoreItemValue(object item, DependencyProperty dp, object value)
    {
        Helper.StoreItemValue(this, item, dp.GlobalIndex, value);
    }

    void IContainItemStorage.ClearItemValue(object item, DependencyProperty dp)
    {
        Helper.ClearItemValue(this, item, dp.GlobalIndex);
    }

    void IContainItemStorage.ClearValue(DependencyProperty dp)
    {
        Helper.ClearItemValueStorage(this, [dp.GlobalIndex]);
    }

    void IContainItemStorage.Clear()
    {
        Helper.ClearItemValueStorage(this);
    }


    ItemCollection IGeneratorHost.View => Items;

    bool IGeneratorHost.IsItemItsOwnContainer(object item)
    {
        return IsItemItsOwnContainer(item);
    }

    DependencyObject IGeneratorHost.GetContainerForItem(object item)
    {
        DependencyObject container;

        // use the item directly, if possible (bug 870672)
        if (IsItemItsOwnContainerOverride(item))
            container = item as DependencyObject;
        else
            container = GetContainerForItemOverride();

        // the container might have a parent from a previous
        // generation (bug 873118).  If so, clean it up before using it again.
        //
        // Note: This assumes the container is about to be added to a new parent,
        // according to the ItemsControl/Generator/Container pattern.
        // If someone calls the generator and doesn't add the container to
        // a visual parent, unexpected things might happen.
        if (container is Visual visual)
            if (VisualTreeHelper.GetParent(visual) is Visual parent)
            {
                Invariant.Assert(parent is FrameworkElement, SR.ItemsControl_ParentNotFrameworkElement);
                if (parent is Panel p && visual is UIElement)
                    p.Children.RemoveNoVerify((UIElement)visual);
                else
                    ((FrameworkElement)parent).TemplateChild = null;
            }

        return container;
    }

    void IGeneratorHost.PrepareItemContainer(DependencyObject container, object item)
    {
        // GroupItems are special - their information comes from a different place
        if (container is GroupItem groupItem)
        {
            groupItem.PrepareItemContainer(item, this);
            return;
        }

        if (ShouldApplyItemContainerStyle(container, item))
            // apply the ItemContainer style (if any)
            ApplyItemContainerStyle(container, item);

        // forward ItemTemplate, et al.
        PrepareContainerForItemOverride(container, item);

        // set up the binding group
        if (!Helper.HasUnmodifiedDefaultValue(this, ItemBindingGroupProperty) &&
            Helper.HasUnmodifiedDefaultOrInheritedValue(container, BindingGroupProperty))
        {
            var itemBindingGroup = ItemBindingGroup;
            var containerBindingGroup =
                itemBindingGroup != null
                    ? new BindingGroup(itemBindingGroup)
                    : null;
            container.SetValue(BindingGroupProperty, containerBindingGroup);
        }

        if (container == item && TraceData.IsEnabled)
            // issue a message if there's an ItemTemplate(Selector) for "direct" items
            // The ItemTemplate isn't used, which may confuse the user (bug 991101).
            if (ItemTemplate != null || ItemTemplateSelector != null)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.ItemTemplateForDirectItem, null,
                    [AvTrace.TypeName(item)]);

        var treeViewItem = container as TreeViewItem;
        treeViewItem?.PrepareItemContainer(item, this);
    }

    void IGeneratorHost.ClearContainerForItem(DependencyObject container, object item)
    {
        // This method no longer does most of the work it used to (bug 1445288).
        // It is called when a container is removed from the tree;  such a
        // container will be GC'd soon, so there's no point in changing
        // its properties.
        //
        // We still call the override method, to give subclasses a chance
        // to clean up anything they may have done during Prepare (bug 1561206).

        if (container is not GroupItem groupItem)
        {
            ClearContainerForItemOverride(container, item);

            var treeViewItem = container as TreeViewItem;
            treeViewItem?.ClearItemContainer(item, this);
        }
        else
        {
            // GroupItems are special - their information comes from a different place
            // Recursively clear the sub-generators, so that ClearContainerForItemOverride
            // is called on the bottom-level containers.
            groupItem.ClearItemContainer(item, this);
        }
    }


    bool IGeneratorHost.IsHostForItemContainer(DependencyObject container)
    {
        // If ItemsControlFromItemContainer can determine who owns the element,
        // use its decision.
        var ic = ItemsControlFromItemContainer(container);
        if (ic != null)
            return ic == this;

        // If the element is in my items view, and if it can be its own ItemContainer,
        // it's mine.  Contains may be expensive, so we avoid calling it in cases
        // where we already know the answer - namely when the element has a
        // logical parent (ItemsControlFromItemContainer handles this case).  This
        // leaves only those cases where the element belongs to my items
        // without having a logical parent (e.g. via ItemsSource) and without
        // having been generated yet. HasItem indicates if anything has been generated.
        var parent = LogicalTreeHelper.GetParent(container);
        if (parent == null)
            return IsItemItsOwnContainerOverride(container) &&
                   HasItems && Items.Contains(container);

        // Otherwise it's not mine
        return false;
    }

    GroupStyle IGeneratorHost.GetGroupStyle(CollectionViewGroup group, int level)
    {
        GroupStyle result = null;

        // a. Use global selector
        if (GroupStyleSelector != null) result = GroupStyleSelector(group, level);

        // b. lookup in GroupStyle list
        if (result == null)
        {
            // use last entry for all higher levels
            if (level >= GroupStyle.Count) level = GroupStyle.Count - 1;

            if (level >= 0) result = GroupStyle[level];
        }

        return result;
    }

    void IGeneratorHost.SetIsGrouping(bool isGrouping)
    {
        SetValue(IsGroupingPropertyKey, BooleanBoxes.Box(isGrouping));
    }

    int IGeneratorHost.AlternationCount => AlternationCount;

    private static void OnScrollingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ShouldCoerceScrollUnitField.SetValue(d, true);
        d.CoerceValue(VirtualizingStackPanel.ScrollUnitProperty);
    }

    private static object CoerceScrollingMode(DependencyObject d, object baseValue)
    {
        if (ShouldCoerceScrollUnitField.GetValue(d))
        {
            ShouldCoerceScrollUnitField.SetValue(d, false);
            var baseValueSource = DependencyPropertyHelper.GetValueSource(d, VirtualizingStackPanel.ScrollUnitProperty)
                .BaseValueSource;
            if (((ItemsControl)d).IsGrouping && baseValueSource == BaseValueSource.Default) return ScrollUnit.Pixel;
        }

        return baseValue;
    }

    private static void OnCacheSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ShouldCoerceCacheSizeField.SetValue(d, true);
        d.CoerceValue(e.Property);
    }

    //default VCLU will be Item for the flat non-grouping case
    private static object CoerceVirtualizationCacheLengthUnit(DependencyObject d, object baseValue)
    {
        if (ShouldCoerceCacheSizeField.GetValue(d))
        {
            ShouldCoerceCacheSizeField.SetValue(d, false);
            var baseValueSource = DependencyPropertyHelper
                .GetValueSource(d, VirtualizingStackPanel.CacheLengthUnitProperty).BaseValueSource;
            if (!((ItemsControl)d).IsGrouping && d is not TreeView && baseValueSource == BaseValueSource.Default)
                return VirtualizationCacheLengthUnit.Item;
        }

        return baseValue;
    }

    private void CreateItemCollectionAndGenerator()
    {
        _items = new ItemCollection(this);

        // ItemInfos must get adjusted before the generator's change handler is called,
        // so that any new ItemInfos arising from the generator don't get adjusted by mistake
        // (see Win8 690623).
        ((INotifyCollectionChanged)_items).CollectionChanged += OnItemCollectionChanged1;

        // the generator must attach its collection change handler before
        // the control itself, so that the generator is up-to-date by the
        // time the control tries to use it (bug 892806 et al.)
        _itemContainerGenerator = new ItemContainerGenerator(this);

        _itemContainerGenerator.ChangeAlternationCount();

        ((INotifyCollectionChanged)_items).CollectionChanged += OnItemCollectionChanged2;

        if (IsInitPending)
        {
            _items.BeginInit();
        }
        else if (IsInitialized)
        {
            _items.BeginInit();
            _items.EndInit();
        }

        ((INotifyCollectionChanged)GroupStyle).CollectionChanged += OnGroupStyleChanged;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeItems()
    {
        return HasItems;
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ic = (ItemsControl)d;
        var oldValue = (IEnumerable)e.OldValue;
        var newValue = (IEnumerable)e.NewValue;

        ((IContainItemStorage)ic).Clear();

        var beb = BindingOperations.GetBindingExpressionBase(d, ItemsSourceProperty);
        if (beb != null)
            // ItemsSource is data-bound.   Always go to ItemsSource mode.
            // Also, extract the source item, to supply as context to the
            // CollectionRegistering event
            ic.Items.SetItemsSource(newValue, x => beb.GetSourceItem(x));
        else if (e.NewValue != null)
            // ItemsSource is non-null, but not data-bound.  Go to ItemsSource mode
            ic.Items.SetItemsSource(newValue);
        else
            // ItemsSource is explicitly null.  Return to normal mode.
            ic.Items.ClearItemsSource();

        ic.OnItemsSourceChanged(oldValue, newValue);
    }

    protected virtual void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
    }

    // this is called before the generator's change handler
    private void OnItemCollectionChanged1(object sender, NotifyCollectionChangedEventArgs e)
    {
        AdjustItemInfoOverride(e);
    }

    // this is called after the generator's change handler
    private void OnItemCollectionChanged2(object sender, NotifyCollectionChangedEventArgs e)
    {
        SetValue(HasItemsPropertyKey, _items != null && !_items.IsEmpty);

        // If the focused item is removed, drop our reference to it.
        if (FocusedInfo != null && FocusedInfo.Index < 0) FocusedInfo = null;

        // on Reset, discard item storage
        if (e.Action == NotifyCollectionChangedAction.Reset) ((IContainItemStorage)this).Clear();

        OnItemsChanged(e);
    }

    protected virtual void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
    }

    internal virtual void AdjustItemInfoOverride(NotifyCollectionChangedEventArgs e)
    {
        AdjustItemInfo(e, FocusedInfo);
    }

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ItemsControl)d;

        ctrl.OnDisplayMemberPathChanged((string)e.OldValue, (string)e.NewValue);
        ctrl.UpdateDisplayMemberTemplateSelector();
    }

    // DisplayMemberPath and ItemStringFormat use the ItemTemplateSelector property
    // to achieve the desired result.  When either of these properties change,
    // update the ItemTemplateSelector property here.
    private void UpdateDisplayMemberTemplateSelector()
    {
        var displayMemberPath = DisplayMemberPath;
        var itemStringFormat = ItemStringFormat;

        if (!string.IsNullOrEmpty(displayMemberPath) || !string.IsNullOrEmpty(itemStringFormat))
        {
            // One or both of DisplayMemberPath and ItemStringFormat are desired.
            // Set ItemTemplateSelector to an appropriate object, provided that
            // this doesn't conflict with the user's own setting.
            var itemTemplateSelector = ItemTemplateSelector;
            if (itemTemplateSelector is not null and not DisplayMemberTemplateSelector)
                // if ITS was actually set to something besides a DisplayMember selector,
                // it's an error to overwrite it with a DisplayMember selector
                // unless ITS came from a style and DMP is local
                if (ReadLocalValue(ItemTemplateSelectorProperty) != DependencyProperty.UnsetValue ||
                    ReadLocalValue(DisplayMemberPathProperty) == DependencyProperty.UnsetValue)
                    throw new InvalidOperationException(SR.DisplayMemberPathAndItemTemplateSelectorDefined);

            // now set the ItemTemplateSelector to use the new DisplayMemberPath and ItemStringFormat
            ItemTemplateSelector = new DisplayMemberTemplateSelector(DisplayMemberPath, ItemStringFormat);
        }
        else
        {
            // Neither property is desired.  Clear the ItemTemplateSelector if
            // we had set it earlier.
            if (ItemTemplateSelector is DisplayMemberTemplateSelector) ClearValue(ItemTemplateSelectorProperty);
        }
    }

    protected virtual void OnDisplayMemberPathChanged(string oldDisplayMemberPath, string newDisplayMemberPath)
    {
    }

    private static void OnItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnItemTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
    }

    protected virtual void OnItemTemplateChanged(DataTemplate oldItemTemplate, DataTemplate newItemTemplate)
    {
        CheckTemplateSource();

        _itemContainerGenerator?.Refresh();
    }

    private static void OnItemTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnItemTemplateSelectorChanged((DataTemplateSelector)e.OldValue,
            (DataTemplateSelector)e.NewValue);
    }

    protected virtual void OnItemTemplateSelectorChanged(DataTemplateSelector oldItemTemplateSelector,
        DataTemplateSelector newItemTemplateSelector)
    {
        CheckTemplateSource();

        if (_itemContainerGenerator != null && ItemTemplate == null) _itemContainerGenerator.Refresh();
    }

    private static void OnItemStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ItemsControl)d;

        ctrl.OnItemStringFormatChanged((string)e.OldValue, (string)e.NewValue);
        ctrl.UpdateDisplayMemberTemplateSelector();
    }

    protected virtual void OnItemStringFormatChanged(string oldItemStringFormat, string newItemStringFormat)
    {
    }

    private static void OnItemBindingGroupChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ItemsControl)d;

        ctrl.OnItemBindingGroupChanged((BindingGroup)e.OldValue, (BindingGroup)e.NewValue);
    }

    protected virtual void OnItemBindingGroupChanged(BindingGroup oldItemBindingGroup, BindingGroup newItemBindingGroup)
    {
    }


    private void CheckTemplateSource()
    {
        if (string.IsNullOrEmpty(DisplayMemberPath))
        {
            Helper.CheckTemplateAndTemplateSelector("Item", ItemTemplateProperty, ItemTemplateSelectorProperty, this);
        }
        else
        {
            if (ItemTemplateSelector is not DisplayMemberTemplateSelector)
                throw new InvalidOperationException(SR.ItemTemplateSelectorBreaksDisplayMemberPath);
            if (Helper.IsTemplateDefined(ItemTemplateProperty, this))
                throw new InvalidOperationException(SR.DisplayMemberPathAndItemTemplateDefined);
        }
    }

    private static void OnItemContainerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnItemContainerStyleChanged((Style)e.OldValue, (Style)e.NewValue);
    }

    protected virtual void OnItemContainerStyleChanged(Style oldItemContainerStyle, Style newItemContainerStyle)
    {
        Helper.CheckStyleAndStyleSelector("ItemContainer", ItemContainerStyleProperty,
            ItemContainerStyleSelectorProperty, this);

        _itemContainerGenerator?.Refresh();
    }

    private static void OnItemContainerStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnItemContainerStyleSelectorChanged((StyleSelector)e.OldValue, (StyleSelector)e.NewValue);
    }

    protected virtual void OnItemContainerStyleSelectorChanged(StyleSelector oldItemContainerStyleSelector,
        StyleSelector newItemContainerStyleSelector)
    {
        Helper.CheckStyleAndStyleSelector("ItemContainer", ItemContainerStyleProperty,
            ItemContainerStyleSelectorProperty, this);

        if (_itemContainerGenerator != null && ItemContainerStyle == null) _itemContainerGenerator.Refresh();
    }

    public static ItemsControl GetItemsOwner(DependencyObject element)
    {
        ItemsControl container = null;

        if (element is Panel panel && panel.IsItemsHost)
        {
            // see if element was generated for an ItemsPresenter
            var ip = ItemsPresenter.FromPanel(panel);

            if (ip != null)
                // if so use the element whose style begat the ItemsPresenter
                container = ip.Owner;
            else
                // otherwise use element's templated parent
                container = panel.TemplatedParent as ItemsControl;
        }

        return container;
    }

    internal static DependencyObject GetItemsOwnerInternal(DependencyObject element)
    {
        return GetItemsOwnerInternal(element, out var temp);
    }

    internal static DependencyObject GetItemsOwnerInternal(DependencyObject element, out ItemsControl itemsControl)
    {
        DependencyObject container = null;
        itemsControl = null;

        if (element is Panel panel && panel.IsItemsHost)
        {
            // see if element was generated for an ItemsPresenter
            var ip = ItemsPresenter.FromPanel(panel);

            if (ip != null)
            {
                // if so use the element whose style begat the ItemsPresenter
                container = ip.TemplatedParent;
                itemsControl = ip.Owner;
            }
            else
            {
                // otherwise use element's templated parent
                container = panel.TemplatedParent;
                itemsControl = container as ItemsControl;
            }
        }

        return container;
    }

    private static ItemsPanelTemplate GetDefaultItemsPanelTemplate()
    {
        ItemsPanelTemplate template = new(new FrameworkElementFactory(typeof(StackPanel)));
        template.Seal();
        return template;
    }

    private static void OnItemsPanelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnItemsPanelChanged((ItemsPanelTemplate)e.OldValue, (ItemsPanelTemplate)e.NewValue);
    }

    protected virtual void OnItemsPanelChanged(ItemsPanelTemplate oldItemsPanel, ItemsPanelTemplate newItemsPanel)
    {
        ItemContainerGenerator.OnPanelChanged();
    }

    private static void OnIsGroupingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnIsGroupingChanged(e);
    }

    internal virtual void OnIsGroupingChanged(DependencyPropertyChangedEventArgs e)
    {
        ShouldCoerceScrollUnitField.SetValue(this, true);
        CoerceValue(VirtualizingStackPanel.ScrollUnitProperty);

        ShouldCoerceCacheSizeField.SetValue(this, true);
        CoerceValue(VirtualizingPanel.CacheLengthUnitProperty);

        ((IContainItemStorage)this).Clear();
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeGroupStyle()
    {
        return GroupStyle.Count > 0;
    }

    private void OnGroupStyleChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        _itemContainerGenerator?.Refresh();
    }

    private static void OnGroupStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d).OnGroupStyleSelectorChanged((GroupStyleSelector)e.OldValue, (GroupStyleSelector)e.NewValue);
    }

    protected virtual void OnGroupStyleSelectorChanged(GroupStyleSelector oldGroupStyleSelector,
        GroupStyleSelector newGroupStyleSelector)
    {
        _itemContainerGenerator?.Refresh();
    }

    private static void OnAlternationCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ItemsControl)d;

        var oldAlternationCount = (int)e.OldValue;
        var newAlternationCount = (int)e.NewValue;

        ctrl.OnAlternationCountChanged(oldAlternationCount, newAlternationCount);
    }

    protected virtual void OnAlternationCountChanged(int oldAlternationCount, int newAlternationCount)
    {
        ItemContainerGenerator.ChangeAlternationCount();
    }

    public static int GetAlternationIndex(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(AlternationIndexProperty);
    }

    // internal setter for AlternationIndex.  This property is not settable by
    // an app, only by internal code
    internal static void SetAlternationIndex(DependencyObject d, int value)
    {
        d.SetValue(AlternationIndexPropertyKey, value);
    }

    // internal clearer for AlternationIndex.  This property is not settable by
    // an app, only by internal code
    internal static void ClearAlternationIndex(DependencyObject d)
    {
        d.ClearValue(AlternationIndexPropertyKey);
    }


    public static ItemsControl ItemsControlFromItemContainer(DependencyObject container)
    {
        if (container is not UIElement ui)
            return null;

        // ui appeared in items collection
        if (LogicalTreeHelper.GetParent(ui) is ItemsControl ic)
        {
            // this is the right ItemsControl as long as the item
            // is (or is eligible to be) its own container
            var host = ic as IGeneratorHost;
            if (host.IsItemItsOwnContainer(ui))
                return ic;
            return null;
        }

        ui = VisualTreeHelper.GetParent(ui) as UIElement;

        return GetItemsOwner(ui);
    }

    public static DependencyObject ContainerFromElement(ItemsControl itemsControl, DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        // if the element is itself the desired container, return it
        if (IsContainerForItemsControl(element, itemsControl)) return element;

        // start the tree walk at the element's parent
        FrameworkObject fo = new(element);
        fo.Reset(fo.GetPreferVisualParent(true).DO);

        // walk up, stopping when we reach the desired container
        while (fo.DO != null)
        {
            if (IsContainerForItemsControl(fo.DO, itemsControl)) break;

            fo.Reset(fo.PreferVisualParent.DO);
        }

        return fo.DO;
    }

    public DependencyObject ContainerFromElement(DependencyObject element)
    {
        return ContainerFromElement(this, element);
    }

    // helper method used by ContainerFromElement
    private static bool IsContainerForItemsControl(DependencyObject element, ItemsControl itemsControl)
    {
        // is the element a container?
        if (element.ContainsValue(ItemContainerGenerator.ItemForItemContainerProperty))
            // does the element belong to the itemsControl?
            if (itemsControl == null || itemsControl == ItemsControlFromItemContainer(element))
                return true;

        return false;
    }

    protected virtual void AddChild(object value)
    {
        Items.Add(value);
    }

    protected virtual void AddText(string text)
    {
        Items.Add(text);
    }


    public override void BeginInit()
    {
        base.BeginInit();

        _items?.BeginInit();
    }

    public override void EndInit()
    {
        if (IsInitPending)
        {
            _items?.EndInit();

            base.EndInit();
        }
    }


    public bool IsItemItsOwnContainer(object item)
    {
        return IsItemItsOwnContainerOverride(item);
    }

    protected virtual bool IsItemItsOwnContainerOverride(object item)
    {
        return item is UIElement;
    }

    protected virtual DependencyObject GetContainerForItemOverride()
    {
        return new ContentPresenter();
    }

    protected virtual void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is HeaderedContentControl hcc)
            hcc.PrepareHeaderedContentControl(item, ItemTemplate, ItemTemplateSelector, ItemStringFormat);
        else if (element is ContentControl cc)
            cc.PrepareContentControl(item, ItemTemplate, ItemTemplateSelector, ItemStringFormat);
        else if (element is ContentPresenter cp)
            cp.PrepareContentPresenter(item, ItemTemplate, ItemTemplateSelector, ItemStringFormat);
        else if (element is HeaderedItemsControl hic)
            hic.PrepareHeaderedItemsControl(item, this);
        else if (element is ItemsControl ic)
            if (ic != this)
                ic.PrepareItemsControl(item, this);
    }

    protected virtual void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is HeaderedContentControl hcc)
            hcc.ClearHeaderedContentControl(item);
        else if (element is ContentControl cc)
            cc.ClearContentControl(item);
        else if (element is ContentPresenter cp)
            cp.ClearContentPresenter(item);
        else if (element is HeaderedItemsControl hic)
            hic.ClearHeaderedItemsControl(item);
        else if (element is ItemsControl ic)
            if (ic != this)
                ic.ClearItemsControl(item);
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);

        // Only handle text from ourselves or an item container
        if (!string.IsNullOrEmpty(e.Text) && IsTextSearchEnabled &&
            (e.OriginalSource == this || ItemsControlFromItemContainer(e.OriginalSource as DependencyObject) == this))
        {
            var instance = TextSearch.EnsureInstance(this);

            if (instance != null)
            {
                instance.DoSearch(e.Text);
                // Note: we always want to handle the event to denote that we
                // actually did something.  We wouldn't want an AccessKey
                // to get invoked just because there wasn't a match here.
                e.Handled = true;
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsTextSearchEnabled)
            // If the pressed the backspace key, delete the last character
            // in the TextSearch current prefix.
            if (e.Key == Key.Back)
            {
                var instance = TextSearch.EnsureInstance(this);

                instance?.DeleteLastCharacter();
            }
    }

    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        // Forget about the old ItemsHost we had when the style changes
        ItemsHost = null;
        _scrollHost = null;
        WriteControlFlag(ControlBoolFlags.ScrollHostValid, false);

        base.OnTemplateChangedInternal(oldTemplate, newTemplate);
    }

    protected virtual bool ShouldApplyItemContainerStyle(DependencyObject container, object item)
    {
        return true;
    }


    internal void PrepareItemsControl(object item, ItemsControl parentItemsControl)
    {
        if (item != this)
        {
            // copy templates and styles from parent ItemsControl
            var itemTemplate = parentItemsControl.ItemTemplate;
            var itemTemplateSelector = parentItemsControl.ItemTemplateSelector;
            var itemStringFormat = parentItemsControl.ItemStringFormat;
            var itemContainerStyle = parentItemsControl.ItemContainerStyle;
            var itemContainerStyleSelector = parentItemsControl.ItemContainerStyleSelector;
            var alternationCount = parentItemsControl.AlternationCount;
            var itemBindingGroup = parentItemsControl.ItemBindingGroup;

            if (itemTemplate != null) SetValue(ItemTemplateProperty, itemTemplate);
            if (itemTemplateSelector != null) SetValue(ItemTemplateSelectorProperty, itemTemplateSelector);
            if (itemStringFormat != null &&
                Helper.HasDefaultValue(this, ItemStringFormatProperty))
                SetValue(ItemStringFormatProperty, itemStringFormat);
            if (itemContainerStyle != null &&
                Helper.HasDefaultValue(this, ItemContainerStyleProperty))
                SetValue(ItemContainerStyleProperty, itemContainerStyle);
            if (itemContainerStyleSelector != null &&
                Helper.HasDefaultValue(this, ItemContainerStyleSelectorProperty))
                SetValue(ItemContainerStyleSelectorProperty, itemContainerStyleSelector);
            if (alternationCount != 0 &&
                Helper.HasDefaultValue(this, AlternationCountProperty))
                SetValue(AlternationCountProperty, alternationCount);
            if (itemBindingGroup != null &&
                Helper.HasDefaultValue(this, ItemBindingGroupProperty))
                SetValue(ItemBindingGroupProperty, itemBindingGroup);
        }
    }

    internal void ClearItemsControl(object item)
    {
        if (item != this)
        {
            // nothing to do
        }
    }

    internal object OnBringItemIntoView(object arg)
    {
        var info = arg as ItemInfo;
        if (info == null) info = NewItemInfo(arg);

        return OnBringItemIntoView(info);
    }

    internal object OnBringItemIntoView(ItemInfo info)
    {
        if (info.Container is FrameworkElement element)
        {
            element.BringIntoView();
        }
        else if ((info = LeaseItemInfo(info, true)).Index >= 0)
        {
            // We might be virtualized, try to de-virtualize the item.
            // Note: There is opportunity here to make a public OM.
            //
            // Call UpdateLayout first, in case there is a pending Measure
            // that replaces the ItemsHost with a different panel.   We should
            // forward the request to the correct panel, of course.
            if (!FrameworkCompatibilityPreferences.GetVSP45Compat()) UpdateLayout();

            var itemsHost = ItemsHost as VirtualizingPanel;
            itemsHost?.BringIndexIntoView(info.Index);
        }

        return null;
    }


    internal bool NavigateByLine(FocusNavigationDirection direction, ItemNavigateArgs itemNavigateArgs)
    {
        var startingElement = Keyboard.FocusedElement as DependencyObject;
        if (!FrameworkAppContextSwitches.KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElement)
            while (startingElement is not null and not FrameworkElement)
                // if focus is on a non-FE (e.g. Hyperlink), start the navigation
                // from its nearest FE ancestor
                startingElement = KeyboardNavigation.GetParent(startingElement);

        return NavigateByLine(FocusedInfo, startingElement as FrameworkElement, direction, itemNavigateArgs);
    }

    internal void PrepareNavigateByLine(ItemInfo startingInfo,
        FrameworkElement startingElement,
        FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs,
        out FrameworkElement container)
    {
        container = null;
        if (ItemsHost == null) return;

        // If the focused container/item has been scrolled out of view and they want to
        // start navigating again, scroll it back into view.
        if (startingElement != null)
            MakeVisible(startingElement, direction, false);
        else
            MakeVisible(startingInfo, direction, out startingElement);

        var startingItem = startingInfo?.Item;

        // When we get here if startingItem is non-null, it must be on the visible page.
        NavigateByLineInternal(startingItem,
            direction,
            startingElement,
            itemNavigateArgs,
            false /*shouldFocus*/,
            out container);
    }

    internal bool NavigateByLine(ItemInfo startingInfo,
        FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs)
    {
        return NavigateByLine(startingInfo, null, direction, itemNavigateArgs);
    }

    internal bool NavigateByLine(ItemInfo startingInfo,
        FrameworkElement startingElement,
        FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs)
    {
        if (ItemsHost == null) return false;

        // If the focused container/item has been scrolled out of view and they want to
        // start navigating again, scroll it back into view.
        if (startingElement != null)
            MakeVisible(startingElement, direction, false);
        else
            MakeVisible(startingInfo, direction, out startingElement);

        var startingItem = startingInfo?.Item;

        // When we get here if startingItem is non-null, it must be on the visible page.
        return NavigateByLineInternal(startingItem,
            direction,
            startingElement,
            itemNavigateArgs,
            true /*shouldFocus*/,
            out var container);
    }

    private bool NavigateByLineInternal(object startingItem,
        FocusNavigationDirection direction,
        FrameworkElement startingElement,
        ItemNavigateArgs itemNavigateArgs,
        bool shouldFocus,
        out FrameworkElement container)
    {
        container = null;

        //
        // If there is no starting item, just navigate to the first item.
        //
        if (startingItem == null &&
            (startingElement == null || startingElement == this))
            return NavigateToStartInternal(itemNavigateArgs, shouldFocus, out container);

        FrameworkElement nextElement = null;

        //
        // If the container isn't there, it might have been degenerated or
        // it might have been scrolled out of view.  Either way, we
        // should start navigation from the ItemsHost b/c we know it
        // is visible.
        // The generator could have given us an element which isn't
        // actually visually connected.  In this case we should use
        // the ItemsHost as well.
        //
        if (startingElement == null || !ItemsHost.IsAncestorOf(startingElement))
        {
            //
            // Bug 991220 makes it so that we have to start from the ScrollHost.
            // If we try to start from the ItemsHost it will always skip the first item.
            //
            startingElement = ScrollHost;
        }
        else
        {
            // if the starting element is with in an element with contained or cycle scope
            // then let the default keyboard navigation logic kick in.
            var startingParent = VisualTreeHelper.GetParent(startingElement);
            while (startingParent != null &&
                   startingParent != ItemsHost)
            {
                var mode = KeyboardNavigation.GetDirectionalNavigation(startingParent);
                if (mode is KeyboardNavigationMode.Contained or
                    KeyboardNavigationMode.Cycle)
                    return false;
                startingParent = VisualTreeHelper.GetParent(startingParent);
            }
        }

        var isHorizontal = ItemsHost != null && ItemsHost.HasLogicalOrientation &&
                           ItemsHost.LogicalOrientation == Orientation.Horizontal;
        var treeViewNavigation = this is TreeView;
        nextElement = KeyboardNavigation.Current.PredictFocusedElement(startingElement,
            direction,
            treeViewNavigation) as FrameworkElement;

        if (ScrollHost != null)
        {
            var didScroll = false;
            var viewport = GetViewportElement();
            var isCycle = KeyboardNavigation.GetDirectionalNavigation(this) == KeyboardNavigationMode.Cycle;

            while (true)
            {
                if (nextElement != null)
                {
                    if (ItemsHost is VirtualizingPanel virtualizingPanel &&
                        ScrollHost.CanContentScroll &&
                        VirtualizingPanel.GetIsVirtualizing(this))
                    {
                        var elementPosition = GetElementViewportPosition(viewport,
                            TryGetTreeViewItemHeader(nextElement) as FrameworkElement,
                            direction,
                            false /*fullyVisible*/,
                            out var currentRect);
                        if (elementPosition is ElementViewportPosition.CompletelyInViewport or
                            ElementViewportPosition.PartiallyInViewport)
                        {
                            if (!isCycle) break;

                            GetElementViewportPosition(viewport,
                                startingElement,
                                direction,
                                false /*fullyVisible*/,
                                out var startingRect);
                            var isInDirection =
                                IsInDirectionForLineNavigation(startingRect, currentRect, direction, isHorizontal);
                            if (isInDirection)
                                // If the next element in cycle mode is in direction
                                // then this is a valid candidate, If not then try
                                // scrolling.
                                break;
                        }
                    }
                    else
                    {
                        break;
                    }

                    //
                    // We are disregarding the previously predicted element because
                    // it is outside the viewport extents of a VirtualizingPanel
                    //
                    nextElement = null;
                }

                var oldHorizontalOffset = ScrollHost.HorizontalOffset;
                var oldVerticalOffset = ScrollHost.VerticalOffset;

                switch (direction)
                {
                    case FocusNavigationDirection.Down:
                    {
                        didScroll = true;
                        if (isHorizontal)
                            ScrollHost.LineRight();
                        else
                            ScrollHost.LineDown();
                    }
                        break;
                    case FocusNavigationDirection.Up:
                    {
                        didScroll = true;
                        if (isHorizontal)
                            ScrollHost.LineLeft();
                        else
                            ScrollHost.LineUp();
                    }
                        break;
                }

                ScrollHost.UpdateLayout();

                // If offset does not change, or if offset goes out of range - exit the loop.
                // The out-of-range check is to defend against buggy implementations of
                // IScrollInfo;  WPF's implementations always leave the
                // offset within range.
                if ((DoubleUtil.AreClose(oldHorizontalOffset, ScrollHost.HorizontalOffset) &&
                     DoubleUtil.AreClose(oldVerticalOffset, ScrollHost.VerticalOffset))
                    || (direction == FocusNavigationDirection.Down &&
                        (ScrollHost.VerticalOffset > ScrollHost.ExtentHeight ||
                         ScrollHost.HorizontalOffset > ScrollHost.ExtentWidth))
                    || (direction == FocusNavigationDirection.Up &&
                        (ScrollHost.VerticalOffset < 0.0 ||
                         ScrollHost.HorizontalOffset < 0.0)))
                {
                    if (isCycle)
                    {
                        if (direction == FocusNavigationDirection.Up)
                            // If scrollviewer cannot be scrolled any further,
                            // then cycle and navigate to end.
                            return NavigateToEndInternal(itemNavigateArgs, true, out container);

                        if (direction == FocusNavigationDirection.Down)
                            // If scrollviewer cannot be scrolled any further,
                            // then cycle and navigate to start.
                            return NavigateToStartInternal(itemNavigateArgs, true, out container);
                    }

                    break;
                }

                nextElement = KeyboardNavigation.Current.PredictFocusedElement(startingElement,
                    direction,
                    treeViewNavigation) as FrameworkElement;
            }

            if (didScroll && nextElement != null && ItemsHost.IsAncestorOf(nextElement))
                // Adjust offset so that the nextElement is aligned to the edge
                AdjustOffsetToAlignWithEdge(nextElement, direction);
        }

        // We can only navigate there if the target element is in the items host.
        if (nextElement != null && ItemsHost.IsAncestorOf(nextElement))
        {
            var nextItem = GetEncapsulatingItem(nextElement, out container, out var itemsControl);
            container = nextElement;

            if (shouldFocus)
            {
                if (nextItem == DependencyProperty.UnsetValue || nextItem is CollectionViewGroupInternal)
                    return nextElement.Focus();

                if (itemsControl != null)
                    return itemsControl.FocusItem(NewItemInfo(nextItem, container), itemNavigateArgs);
            }
            else
            {
                return false;
            }
        }

        return false;
    }

    internal void PrepareToNavigateByPage(ItemInfo startingInfo,
        FrameworkElement startingElement,
        FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs,
        out FrameworkElement container)
    {
        container = null;

        if (ItemsHost == null) return;

        // If the focused container/item has been scrolled out of view and they want to
        // start navigating again, scroll it back into view.
        if (startingElement != null)
            MakeVisible(startingElement, direction, /*alwaysAtTopOfViewport*/ false);
        else
            MakeVisible(startingInfo, direction, out startingElement);

        var startingItem = startingInfo?.Item;

        // When we get here if startingItem is non-null, it must be on the visible page.
        NavigateByPageInternal(startingItem,
            direction,
            startingElement,
            itemNavigateArgs,
            false /*shouldFocus*/,
            out container);
    }

    internal bool NavigateByPage(FocusNavigationDirection direction, ItemNavigateArgs itemNavigateArgs)
    {
        return NavigateByPage(FocusedInfo, Keyboard.FocusedElement as FrameworkElement, direction, itemNavigateArgs);
    }

    internal bool NavigateByPage(
        ItemInfo startingInfo,
        FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs)
    {
        return NavigateByPage(startingInfo, null, direction, itemNavigateArgs);
    }

    internal bool NavigateByPage(
        ItemInfo startingInfo,
        FrameworkElement startingElement,
        FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs)
    {
        if (ItemsHost == null) return false;

        // If the focused container/item has been scrolled out of view and they want to
        // start navigating again, scroll it back into view.
        if (startingElement != null)
            MakeVisible(startingElement, direction, /*alwaysAtTopOfViewport*/ false);
        else
            MakeVisible(startingInfo, direction, out startingElement);

        var startingItem = startingInfo?.Item;

        // When we get here if startingItem is non-null, it must be on the visible page.
        return NavigateByPageInternal(startingItem,
            direction,
            startingElement,
            itemNavigateArgs,
            true /*shouldFocus*/,
            out var container);
    }

    private bool NavigateByPageInternal(object startingItem,
        FocusNavigationDirection direction,
        FrameworkElement startingElement,
        ItemNavigateArgs itemNavigateArgs,
        bool shouldFocus,
        out FrameworkElement container)
    {
        container = null;

        //
        // Move to the last guy on the page if we're not already there.
        //
        if (startingItem == null &&
            (startingElement == null || startingElement == this))
            return NavigateToFirstItemOnCurrentPage(startingItem, direction, itemNavigateArgs, shouldFocus,
                out container);

        //
        // See if the currently focused guy is the first or last one one the page
        //
        var firstItem = GetFirstItemOnCurrentPage(startingElement, direction, out var firstElement);

        if ((Equals(startingItem, firstItem) ||
             Equals(startingElement, firstElement)) &&
            ScrollHost != null)
        {
            var isHorizontal = ItemsHost.HasLogicalOrientation &&
                               ItemsHost.LogicalOrientation == Orientation.Horizontal;

            do
            {
                var oldHorizontalOffset = ScrollHost.HorizontalOffset;
                var oldVerticalOffset = ScrollHost.VerticalOffset;

                switch (direction)
                {
                    case FocusNavigationDirection.Up:
                    {
                        if (isHorizontal)
                            ScrollHost.PageLeft();
                        else
                            ScrollHost.PageUp();
                    }
                        break;

                    case FocusNavigationDirection.Down:
                    {
                        if (isHorizontal)
                            ScrollHost.PageRight();
                        else
                            ScrollHost.PageDown();
                    }
                        break;
                }

                ScrollHost.UpdateLayout();

                // If offset does not change - exit the loop
                if (DoubleUtil.AreClose(oldHorizontalOffset, ScrollHost.HorizontalOffset) &&
                    DoubleUtil.AreClose(oldVerticalOffset, ScrollHost.VerticalOffset))
                    break;

                firstItem = GetFirstItemOnCurrentPage(startingElement, direction, out firstElement);
            } while (firstItem == DependencyProperty.UnsetValue);
        }

        container = firstElement;
        if (shouldFocus)
        {
            if (firstElement != null &&
                (firstItem == DependencyProperty.UnsetValue || firstItem is CollectionViewGroupInternal))
                return firstElement.Focus();

            var itemsControl = GetEncapsulatingItemsControl(firstElement);
            if (itemsControl != null)
                return itemsControl.FocusItem(NewItemInfo(firstItem, firstElement), itemNavigateArgs);
        }

        return false;
    }

    internal void NavigateToStart(ItemNavigateArgs itemNavigateArgs)
    {
        NavigateToStartInternal(itemNavigateArgs, true /*shouldFocus*/, out var container);
    }

    internal bool NavigateToStartInternal(ItemNavigateArgs itemNavigateArgs, bool shouldFocus,
        out FrameworkElement container)
    {
        container = null;

        if (ItemsHost != null)
        {
            if (ScrollHost != null)
            {
                var oldHorizontalOffset = 0.0;
                var oldVerticalOffset = 0.0;
                var isHorizontal = ItemsHost.HasLogicalOrientation &&
                                   ItemsHost.LogicalOrientation == Orientation.Horizontal;

                do
                {
                    oldHorizontalOffset = ScrollHost.HorizontalOffset;
                    oldVerticalOffset = ScrollHost.VerticalOffset;

                    if (isHorizontal)
                        ScrollHost.ScrollToLeftEnd();
                    else
                        ScrollHost.ScrollToTop();

                    // Wait for layout
                    ItemsHost.UpdateLayout();
                }
                // If offset does not change - exit the loop
                while (!DoubleUtil.AreClose(oldHorizontalOffset, ScrollHost.HorizontalOffset) ||
                       !DoubleUtil.AreClose(oldVerticalOffset, ScrollHost.VerticalOffset));
            }

            var hopefulFirstElement = FindEndFocusableLeafContainer(ItemsHost, false /*last*/);
            var firstItem = GetFirstItemOnCurrentPage(hopefulFirstElement,
                FocusNavigationDirection.Up,
                out var firstElement);
            container = firstElement;
            if (shouldFocus)
            {
                if (firstElement != null &&
                    (firstItem == DependencyProperty.UnsetValue || firstItem is CollectionViewGroupInternal))
                    return firstElement.Focus();

                var itemsControl = GetEncapsulatingItemsControl(firstElement);
                if (itemsControl != null)
                    return itemsControl.FocusItem(NewItemInfo(firstItem, firstElement), itemNavigateArgs);
            }
        }

        return false;
    }

    internal void NavigateToEnd(ItemNavigateArgs itemNavigateArgs)
    {
        NavigateToEndInternal(itemNavigateArgs, true /*shouldFocus*/, out var container);
    }

    internal bool NavigateToEndInternal(ItemNavigateArgs itemNavigateArgs, bool shouldFocus,
        out FrameworkElement container)
    {
        container = null;

        if (ItemsHost != null)
        {
            if (ScrollHost != null)
            {
                var oldHorizontalOffset = 0.0;
                var oldVerticalOffset = 0.0;
                var isHorizontal = ItemsHost.HasLogicalOrientation &&
                                   ItemsHost.LogicalOrientation == Orientation.Horizontal;

                do
                {
                    oldHorizontalOffset = ScrollHost.HorizontalOffset;
                    oldVerticalOffset = ScrollHost.VerticalOffset;

                    if (isHorizontal)
                        ScrollHost.ScrollToRightEnd();
                    else
                        ScrollHost.ScrollToBottom();

                    // Wait for layout
                    ItemsHost.UpdateLayout();
                }
                // If offset does not change - exit the loop
                while (!DoubleUtil.AreClose(oldHorizontalOffset, ScrollHost.HorizontalOffset) ||
                       !DoubleUtil.AreClose(oldVerticalOffset, ScrollHost.VerticalOffset));
            }

            var hopefulLastElement = FindEndFocusableLeafContainer(ItemsHost, true /*last*/);
            var lastItem = GetFirstItemOnCurrentPage(hopefulLastElement,
                FocusNavigationDirection.Down,
                out var lastElement);
            container = lastElement;
            if (shouldFocus)
            {
                if (lastElement != null &&
                    (lastItem == DependencyProperty.UnsetValue || lastItem is CollectionViewGroupInternal))
                    return lastElement.Focus();

                var itemsControl = GetEncapsulatingItemsControl(lastElement);
                if (itemsControl != null)
                    return itemsControl.FocusItem(NewItemInfo(lastItem, lastElement), itemNavigateArgs);
            }
        }

        return false;
    }

    private FrameworkElement FindEndFocusableLeafContainer(Panel itemsHost, bool last)
    {
        if (itemsHost == null) return null;
        var children = itemsHost.Children;
        if (children != null)
        {
            var count = children.Count;
            var i = last ? count - 1 : 0;
            var incr = last ? -1 : 1;
            while (i >= 0 && i < count)
            {
                if (children[i] is FrameworkElement fe)
                {
                    FrameworkElement result = null;
                    if (fe is ItemsControl itemsControl)
                    {
                        if (itemsControl.ItemsHost != null)
                            result = FindEndFocusableLeafContainer(itemsControl.ItemsHost, last);
                    }
                    else
                    {
                        if (fe is GroupItem groupItem && groupItem.ItemsHost != null)
                            result = FindEndFocusableLeafContainer(groupItem.ItemsHost, last);
                    }

                    if (result != null) return result;

                    if (KeyboardNavigation.IsFocusableInternal(fe)) return fe;
                }

                i += incr;
            }
        }

        return null;
    }

    internal void NavigateToItem(ItemInfo info, ItemNavigateArgs itemNavigateArgs, bool alwaysAtTopOfViewport = false)
    {
        if (info != null) NavigateToItem(info.Item, info.Index, itemNavigateArgs, alwaysAtTopOfViewport);
    }

    internal void NavigateToItem(object item, ItemNavigateArgs itemNavigateArgs)
    {
        NavigateToItem(item, -1, itemNavigateArgs, false /* alwaysAtTopOfViewport */);
    }

    internal void NavigateToItem(object item, int itemIndex, ItemNavigateArgs itemNavigateArgs)
    {
        NavigateToItem(item, itemIndex, itemNavigateArgs, false /* alwaysAtTopOfViewport */);
    }

    internal void NavigateToItem(object item, ItemNavigateArgs itemNavigateArgs, bool alwaysAtTopOfViewport)
    {
        NavigateToItem(item, -1, itemNavigateArgs, alwaysAtTopOfViewport);
    }

    private void NavigateToItem(object item, int elementIndex, ItemNavigateArgs itemNavigateArgs,
        bool alwaysAtTopOfViewport)
    {
        // need to deal with more than 1-D no-wrapping virtualization

        // Perhaps the container isn't generated yet.  In this case we try to shift the view,
        // wait for measure, and then call it again.
        if (item == DependencyProperty.UnsetValue) return;

        if (elementIndex == -1)
        {
            elementIndex = Items.IndexOf(item);
            if (elementIndex == -1)
                return;
        }

        var isHorizontal = false;
        if (ItemsHost != null)
            isHorizontal = ItemsHost.HasLogicalOrientation && ItemsHost.LogicalOrientation == Orientation.Horizontal;

        var direction = isHorizontal ? FocusNavigationDirection.Right : FocusNavigationDirection.Down;
        MakeVisible(elementIndex, direction, alwaysAtTopOfViewport, out var container);

        FocusItem(NewItemInfo(item, container), itemNavigateArgs);
    }

    private object FindFocusable(int startIndex, int direction, out int foundIndex, out FrameworkElement foundContainer)
    {
        // HasItems may be wrong when underlying collection does not notify, but this function
        // only cares about what's been generated and is consistent with ItemsControl state.
        if (HasItems)
        {
            var count = Items.Count;
            for (; startIndex >= 0 && startIndex < count; startIndex += direction)
            {
                var container = ItemContainerGenerator.ContainerFromIndex(startIndex) as FrameworkElement;

                // If the UI is non-null it must meet some minimum requirements to consider it for
                // navigation (focusable, enabled).  If it has no UI we can make no judgements about it
                // at this time, so it is navigable.
                if (container == null || Keyboard.IsFocusable(container))
                {
                    foundIndex = startIndex;
                    foundContainer = container;
                    return Items[startIndex];
                }
            }
        }

        foundIndex = -1;
        foundContainer = null;
        return null;
    }

    private void AdjustOffsetToAlignWithEdge(FrameworkElement element, FocusNavigationDirection direction)
    {
        Debug.Assert(ScrollHost != null,
            "This operation to adjust the offset along an edge is only possible when there is a ScrollHost available");

        if (VirtualizingPanel.GetScrollUnit(this) != ScrollUnit.Item)
        {
            var scrollHost = ScrollHost;
            var viewportElement = GetViewportElement();
            element = TryGetTreeViewItemHeader(element) as FrameworkElement;
            Rect elementBounds = new(new Point(), element.RenderSize);
            elementBounds = element.TransformToAncestor(viewportElement).TransformBounds(elementBounds);
            var isHorizontal = ItemsHost.HasLogicalOrientation &&
                               ItemsHost.LogicalOrientation == Orientation.Horizontal;

            if (direction == FocusNavigationDirection.Down)
            {
                // Align with the bottom edge of viewport
                if (isHorizontal)
                    scrollHost.ScrollToHorizontalOffset(scrollHost.HorizontalOffset - scrollHost.ViewportWidth +
                                                        elementBounds.Right);
                else
                    scrollHost.ScrollToVerticalOffset(scrollHost.VerticalOffset - scrollHost.ViewportHeight +
                                                      elementBounds.Bottom);
            }
            else if (direction == FocusNavigationDirection.Up)
            {
                // Align with the top edge of viewport
                if (isHorizontal)
                    scrollHost.ScrollToHorizontalOffset(scrollHost.HorizontalOffset + elementBounds.Left);
                else
                    scrollHost.ScrollToVerticalOffset(scrollHost.VerticalOffset + elementBounds.Top);
            }
        }
    }

    //
    // Shifts the viewport to make the given index visible.
    //
    private void MakeVisible(int index, FocusNavigationDirection direction, bool alwaysAtTopOfViewport,
        out FrameworkElement container)
    {
        container = null;

        if (index >= 0)
        {
            container = ItemContainerGenerator.ContainerFromIndex(index) as FrameworkElement;
            if (container == null)
                // In case of VirtualizingPanel, the container might not have been
                // generated yet. Hence try generating it.
                if (ItemsHost is VirtualizingPanel virtualizingPanel)
                {
                    virtualizingPanel.BringIndexIntoView(index);
                    UpdateLayout();
                    container = ItemContainerGenerator.ContainerFromIndex(index) as FrameworkElement;
                }

            MakeVisible(container, direction, alwaysAtTopOfViewport);
        }
    }

    //
    // Shifts the viewport to make the given item visible.
    //
    private void MakeVisible(ItemInfo info, FocusNavigationDirection direction, out FrameworkElement container)
    {
        if (info != null)
        {
            MakeVisible(info.Index, direction, false /*alwaysAtTopOfViewport*/, out container);
            info.Container = container;
        }
        else
        {
            MakeVisible(-1, direction, false /*alwaysAtTopOfViewport*/, out container);
        }
    }

    //
    // Shifts the viewport to make the given index visible.
    //
    internal void MakeVisible(FrameworkElement container, FocusNavigationDirection direction,
        bool alwaysAtTopOfViewport)
    {
        if (ScrollHost != null && ItemsHost != null)
        {
            double oldHorizontalOffset;
            double oldVerticalOffset;

            var viewportElement = GetViewportElement();

            while (container != null && !IsOnCurrentPage(viewportElement, container, direction, false /*fullyVisible*/))
            {
                oldHorizontalOffset = ScrollHost.HorizontalOffset;
                oldVerticalOffset = ScrollHost.VerticalOffset;

                container.BringIntoView();

                // Wait for layout
                ItemsHost.UpdateLayout();

                // If offset does not change - exit the loop
                if (DoubleUtil.AreClose(oldHorizontalOffset, ScrollHost.HorizontalOffset) &&
                    DoubleUtil.AreClose(oldVerticalOffset, ScrollHost.VerticalOffset))
                    break;
            }

            if (container != null && alwaysAtTopOfViewport)
            {
                var isHorizontal = ItemsHost.HasLogicalOrientation &&
                                   ItemsHost.LogicalOrientation == Orientation.Horizontal;

                GetFirstItemOnCurrentPage(container, FocusNavigationDirection.Up, out var firstElement);
                while (firstElement != container)
                {
                    oldHorizontalOffset = ScrollHost.HorizontalOffset;
                    oldVerticalOffset = ScrollHost.VerticalOffset;

                    if (isHorizontal)
                        ScrollHost.LineRight();
                    else
                        ScrollHost.LineDown();

                    ScrollHost.UpdateLayout();

                    // If offset does not change - exit the loop
                    if (DoubleUtil.AreClose(oldHorizontalOffset, ScrollHost.HorizontalOffset) &&
                        DoubleUtil.AreClose(oldVerticalOffset, ScrollHost.VerticalOffset))
                        break;

                    GetFirstItemOnCurrentPage(container, FocusNavigationDirection.Up, out firstElement);
                }
            }
        }
    }

    private bool NavigateToFirstItemOnCurrentPage(object startingItem, FocusNavigationDirection direction,
        ItemNavigateArgs itemNavigateArgs, bool shouldFocus, out FrameworkElement container)
    {
        var firstItem = GetFirstItemOnCurrentPage(
            ItemContainerGenerator.ContainerFromItem(startingItem) as FrameworkElement,
            direction,
            out container);

        if (firstItem != DependencyProperty.UnsetValue)
            if (shouldFocus)
                return FocusItem(NewItemInfo(firstItem, container), itemNavigateArgs);

        return false;
    }

    private object GetFirstItemOnCurrentPage(FrameworkElement startingElement,
        FocusNavigationDirection direction,
        out FrameworkElement firstElement)
    {
        Debug.Assert(direction is FocusNavigationDirection.Up or FocusNavigationDirection.Down,
            "Can only get the first item on a page using North or South");

        var isHorizontal = ItemsHost.HasLogicalOrientation && ItemsHost.LogicalOrientation == Orientation.Horizontal;
        var isVertical = ItemsHost.HasLogicalOrientation && ItemsHost.LogicalOrientation == Orientation.Vertical;

        if (ScrollHost != null &&
            ScrollHost.CanContentScroll &&
            VirtualizingPanel.GetScrollUnit(this) == ScrollUnit.Item &&
            this is not TreeView &&
            !IsGrouping)
        {
            var foundIndex = -1;
            if (isVertical)
            {
                if (direction == FocusNavigationDirection.Up)
                    return FindFocusable((int)ScrollHost.VerticalOffset, 1, out foundIndex, out firstElement);

                return FindFocusable((int)(ScrollHost.VerticalOffset + Math.Max(ScrollHost.ViewportHeight - 1, 0)),
                    -1,
                    out foundIndex,
                    out firstElement);
            }

            if (isHorizontal)
            {
                if (direction == FocusNavigationDirection.Up)
                    return FindFocusable((int)ScrollHost.HorizontalOffset, 1, out foundIndex, out firstElement);

                return FindFocusable((int)(ScrollHost.HorizontalOffset + Math.Max(ScrollHost.ViewportWidth - 1, 0)),
                    -1,
                    out foundIndex,
                    out firstElement);
            }
        }

        //
        // We assume we're physically scrolling in both directions now.
        //
        if (startingElement != null)
        {
            var currentElement = startingElement;
            if (isHorizontal)
            {
                // In horizontal orientation left/right directions must used to
                // predict the focus.
                if (direction == FocusNavigationDirection.Up)
                    direction = FocusNavigationDirection.Left;
                else if (direction == FocusNavigationDirection.Down) direction = FocusNavigationDirection.Right;
            }

            var viewportElement = GetViewportElement();
            var treeViewNavigation = this is TreeView;
            currentElement = KeyboardNavigation.Current.PredictFocusedElementAtViewportEdge(startingElement,
                direction,
                treeViewNavigation,
                viewportElement,
                viewportElement) as FrameworkElement;

            object returnItem = null;
            firstElement = null;

            if (currentElement != null) returnItem = GetEncapsulatingItem(currentElement, out firstElement);

            if (currentElement == null || returnItem == DependencyProperty.UnsetValue)
            {
                // Try the startingElement as a candidate.
                var elementPosition = GetElementViewportPosition(viewportElement,
                    startingElement,
                    direction,
                    false /*fullyVisible*/);
                if (elementPosition is ElementViewportPosition.CompletelyInViewport or
                    ElementViewportPosition.PartiallyInViewport)
                {
                    currentElement = startingElement;
                    returnItem = GetEncapsulatingItem(currentElement, out firstElement);
                }
            }

            if (returnItem is not null and CollectionViewGroupInternal) firstElement = currentElement;
            return returnItem;
        }

        firstElement = null;
        return null;
    }

    internal FrameworkElement GetViewportElement()
    {
        // NOTE: When ScrollHost is non-null, we use ScrollHost instead of
        //       ItemsHost because ItemsHost in the physically scrolling
        //       case will just have its layout offset shifted, and all
        //       items will always be within the bounding box of the ItemsHost,
        //       and we want to know if you can actually see the element.
        FrameworkElement viewPort = ScrollHost;
        if (viewPort == null)
        {
            viewPort = ItemsHost;
        }
        else
        {
            // Try use the ScrollContentPresenter as the viewport it is it available
            // because that is more representative of the viewport in case of
            // DataGrid when the ColumnHeaders need to be excluded from the
            // dimensions of the viewport.
            if (viewPort.GetTemplateChild(ScrollViewer
                    .ScrollContentPresenterTemplateName) is ScrollContentPresenter scp) viewPort = scp;
        }

        return viewPort;
    }

    private bool IsOnCurrentPage(object item, FocusNavigationDirection axis)
    {
        if (ItemContainerGenerator.ContainerFromItem(item) is not FrameworkElement container) return false;

        return GetElementViewportPosition(GetViewportElement(), container, axis, false) ==
               ElementViewportPosition.CompletelyInViewport;
    }

    private bool IsOnCurrentPage(FrameworkElement element, FocusNavigationDirection axis)
    {
        return GetElementViewportPosition(GetViewportElement(), element, axis, false) ==
               ElementViewportPosition.CompletelyInViewport;
    }

    private bool IsOnCurrentPage(FrameworkElement viewPort, FrameworkElement element, FocusNavigationDirection axis,
        bool fullyVisible)
    {
        return GetElementViewportPosition(viewPort, element, axis, fullyVisible) ==
               ElementViewportPosition.CompletelyInViewport;
    }

    internal static ElementViewportPosition GetElementViewportPosition(FrameworkElement viewPort,
        UIElement element,
        FocusNavigationDirection axis,
        bool fullyVisible)
    {
        return GetElementViewportPosition(viewPort, element, axis, fullyVisible, out var elementRect);
    }

    internal static ElementViewportPosition GetElementViewportPosition(FrameworkElement viewPort,
        UIElement element,
        FocusNavigationDirection axis,
        bool fullyVisible,
        out Rect elementRect)
    {
        return GetElementViewportPosition(
            viewPort,
            element,
            axis,
            fullyVisible,
            false,
            out elementRect);
    }

    internal static ElementViewportPosition GetElementViewportPosition(FrameworkElement viewPort,
        UIElement element,
        FocusNavigationDirection axis,
        bool fullyVisible,
        bool ignorePerpendicularAxis,
        out Rect elementRect)
    {
        elementRect = Rect.Empty;

        // If there's no ScrollHost or ItemsHost, the element is not on the page
        if (viewPort == null) return ElementViewportPosition.None;

        if (element == null || !viewPort.IsAncestorOf(element)) return ElementViewportPosition.None;

        Rect viewPortBounds = new(new Point(), viewPort.RenderSize);
        Rect elementBounds = new(new Point(), element.RenderSize);
        elementBounds = CorrectCatastrophicCancellation(element.TransformToAncestor(viewPort))
            .TransformBounds(elementBounds);
        var northSouth = axis is FocusNavigationDirection.Up or FocusNavigationDirection.Down;
        var eastWest = axis is FocusNavigationDirection.Left or FocusNavigationDirection.Right;

        elementRect = elementBounds;

        if (ignorePerpendicularAxis)
        {
            // expand the viewport bounds to infinity along the secondary axis
            if (northSouth)
                viewPortBounds = new Rect(double.NegativeInfinity, viewPortBounds.Top,
                    double.PositiveInfinity, viewPortBounds.Height);
            else if (eastWest)
                viewPortBounds = new Rect(viewPortBounds.Left, double.NegativeInfinity,
                    viewPortBounds.Width, double.PositiveInfinity);
        }

        // Return true if the element is completely contained within the page along the given axis.

        if (fullyVisible)
        {
            if (viewPortBounds.Contains(elementBounds)) return ElementViewportPosition.CompletelyInViewport;
        }
        else
        {
            if (northSouth)
            {
                if (DoubleUtil.LessThanOrClose(viewPortBounds.Top, elementBounds.Top)
                    && DoubleUtil.LessThanOrClose(elementBounds.Bottom, viewPortBounds.Bottom))
                    return ElementViewportPosition.CompletelyInViewport;
            }
            else if (eastWest)
            {
                if (DoubleUtil.LessThanOrClose(viewPortBounds.Left, elementBounds.Left)
                    && DoubleUtil.LessThanOrClose(elementBounds.Right, viewPortBounds.Right))
                    return ElementViewportPosition.CompletelyInViewport;
            }
        }

        if (ElementIntersectsViewport(viewPortBounds, elementBounds))
            return ElementViewportPosition.PartiallyInViewport;

        if ((northSouth && DoubleUtil.LessThanOrClose(elementBounds.Bottom, viewPortBounds.Top)) ||
            (eastWest && DoubleUtil.LessThanOrClose(elementBounds.Right, viewPortBounds.Left)))
            return ElementViewportPosition.BeforeViewport;

        if ((northSouth && DoubleUtil.LessThanOrClose(viewPortBounds.Bottom, elementBounds.Top)) ||
            (eastWest && DoubleUtil.LessThanOrClose(viewPortBounds.Right, elementBounds.Left)))
            return ElementViewportPosition.AfterViewport;
        return ElementViewportPosition.None;
    }

    // this version also returns the element's layout rectangle (in viewport's coordinates).
    // VirtualizingStackPanel needs this, to determine the element's scroll offset.
    internal static ElementViewportPosition GetElementViewportPosition(FrameworkElement viewPort,
        UIElement element,
        FocusNavigationDirection axis,
        bool fullyVisible,
        bool ignorePerpendicularAxis,
        out Rect elementRect,
        out Rect layoutRect)
    {
        var position = GetElementViewportPosition(
            viewPort,
            element,
            axis,
            fullyVisible,
            false,
            out elementRect);

        if (position == ElementViewportPosition.None)
        {
            layoutRect = Rect.Empty;
        }
        else
        {
            var parent = VisualTreeHelper.GetParent(element) as Visual;
            Debug.Assert(element != viewPort && element.IsArrangeValid && parent != null,
                "GetElementViewportPosition called in unsupported situation");
            layoutRect = CorrectCatastrophicCancellation(parent.TransformToAncestor(viewPort))
                .TransformBounds(element.PreviousArrangeRect);
        }

        return position;
    }

    // in large virtualized hierarchical lists (TreeView or grouping), the transform
    // returned by element.TransformToAncestor(viewport) is vulnerable to catastrophic
    // cancellation.  If element is at the top of the viewport, but embedded in
    // layers of the hierarchy, the contributions of the intermediate elements add
    // up to a large positive number which should exactly cancel out the large
    // negative offset of the viewport's direct child to produce net offset of 0.0.
    // But floating-point drift while accumulating the intermediate offsets and
    // catastrophic cancellation in the last step may produce a very small
    // non-zero number instead (e.g. -0.0000000000006548). This can lead to
    // infinite loops and incorrect decisions in layout.
    // To mitigate this problem, replace near-zero offsets with zero.
    private static GeneralTransform CorrectCatastrophicCancellation(GeneralTransform transform)
    {
        if (transform is MatrixTransform matrixTransform)
        {
            var needNewTransform = false;
            var matrix = matrixTransform.Matrix;

            if (matrix.OffsetX != 0.0 && LayoutDoubleUtil.AreClose(matrix.OffsetX, 0.0))
            {
                matrix.OffsetX = 0.0;
                needNewTransform = true;
            }

            if (matrix.OffsetY != 0.0 && LayoutDoubleUtil.AreClose(matrix.OffsetY, 0.0))
            {
                matrix.OffsetY = 0.0;
                needNewTransform = true;
            }

            if (needNewTransform) transform = new MatrixTransform(matrix);
        }

        return transform;
    }

    private static bool ElementIntersectsViewport(Rect viewportRect, Rect elementRect)
    {
        if (viewportRect.IsEmpty || elementRect.IsEmpty) return false;

        if (DoubleUtil.LessThan(elementRect.Right, viewportRect.Left) ||
            LayoutDoubleUtil.AreClose(elementRect.Right, viewportRect.Left) ||
            DoubleUtil.GreaterThan(elementRect.Left, viewportRect.Right) ||
            LayoutDoubleUtil.AreClose(elementRect.Left, viewportRect.Right) ||
            DoubleUtil.LessThan(elementRect.Bottom, viewportRect.Top) ||
            LayoutDoubleUtil.AreClose(elementRect.Bottom, viewportRect.Top) ||
            DoubleUtil.GreaterThan(elementRect.Top, viewportRect.Bottom) ||
            LayoutDoubleUtil.AreClose(elementRect.Top, viewportRect.Bottom))
            return false;
        return true;
    }

    private bool IsInDirectionForLineNavigation(Rect fromRect, Rect toRect, FocusNavigationDirection direction,
        bool isHorizontal)
    {
        Debug.Assert(direction is FocusNavigationDirection.Up or
            FocusNavigationDirection.Down);

        if (direction == FocusNavigationDirection.Down)
        {
            if (isHorizontal)
                // Right
                return DoubleUtil.GreaterThanOrClose(toRect.Left, fromRect.Left);

            // Down
            return DoubleUtil.GreaterThanOrClose(toRect.Top, fromRect.Top);
        }

        if (direction == FocusNavigationDirection.Up)
        {
            if (isHorizontal)
                // Left
                return DoubleUtil.LessThanOrClose(toRect.Right, fromRect.Right);

            // UP
            return DoubleUtil.LessThanOrClose(toRect.Bottom, fromRect.Bottom);
        }

        return false;
    }

    private static void OnGotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        var itemsControl = (ItemsControl)sender;
        if (e.OriginalSource is UIElement focusedElement && focusedElement != itemsControl)
        {
            var item = itemsControl.ItemContainerGenerator.ItemFromContainer(focusedElement);
            if (item != DependencyProperty.UnsetValue)
                itemsControl.FocusedInfo = itemsControl.NewItemInfo(item, focusedElement);
            else if (itemsControl.FocusedInfo != null)
                if (itemsControl.FocusedInfo.Container is not UIElement itemContainer ||
                    !Helper.IsAnyAncestorOf(itemContainer, focusedElement))
                    itemsControl.FocusedInfo = null;
        }
    }

    // make this protected
    internal virtual bool FocusItem(ItemInfo info, ItemNavigateArgs itemNavigateArgs)
    {
        var item = info.Item;
        var returnValue = false;

        if (item != null)
            if (info.Container is UIElement container)
                returnValue = container.Focus();

        if (itemNavigateArgs.DeviceUsed is KeyboardDevice) KeyboardNavigation.ShowFocusVisual();
        return returnValue;
    }

    internal void DoAutoScroll()
    {
        DoAutoScroll(FocusedInfo);
    }

    internal void DoAutoScroll(ItemInfo startingInfo)
    {
        // Attempt to compute positions based on the ScrollHost.
        // If that doesn't exist, use the ItemsHost.
        var relativeTo = ScrollHost != null ? (FrameworkElement)ScrollHost : ItemsHost;
        if (relativeTo != null)
        {
            // Figure out where the mouse is w.r.t. the ItemsControl.

            var mousePosition = Mouse.GetPosition(relativeTo);

            // Take the bounding box of the ListBox and scroll against that
            Rect bounds = new(new Point(), relativeTo.RenderSize);
            var focusChanged = false;

            if (mousePosition.Y < bounds.Top)
            {
                NavigateByLine(startingInfo, FocusNavigationDirection.Up,
                    new ItemNavigateArgs(Mouse.PrimaryDevice, Keyboard.Modifiers));
                focusChanged = startingInfo != FocusedInfo;
            }
            else if (mousePosition.Y >= bounds.Bottom)
            {
                NavigateByLine(startingInfo, FocusNavigationDirection.Down,
                    new ItemNavigateArgs(Mouse.PrimaryDevice, Keyboard.Modifiers));
                focusChanged = startingInfo != FocusedInfo;
            }

            // Try horizontal scroll if vertical scroll did not happen
            if (!focusChanged)
            {
                if (mousePosition.X < bounds.Left)
                {
                    var direction = FocusNavigationDirection.Left;
                    if (IsRTL(relativeTo)) direction = FocusNavigationDirection.Right;

                    NavigateByLine(startingInfo, direction,
                        new ItemNavigateArgs(Mouse.PrimaryDevice, Keyboard.Modifiers));
                }
                else if (mousePosition.X >= bounds.Right)
                {
                    var direction = FocusNavigationDirection.Right;
                    if (IsRTL(relativeTo)) direction = FocusNavigationDirection.Left;

                    NavigateByLine(startingInfo, direction,
                        new ItemNavigateArgs(Mouse.PrimaryDevice, Keyboard.Modifiers));
                }
            }
        }
    }

    private bool IsRTL(FrameworkElement element)
    {
        var flowDirection = element.FlowDirection;
        return flowDirection == FlowDirection.RightToLeft;
    }

    private static ItemsControl GetEncapsulatingItemsControl(FrameworkElement element)
    {
        while (element != null)
        {
            var itemsControl = ItemsControlFromItemContainer(element);
            if (itemsControl != null) return itemsControl;
            element = VisualTreeHelper.GetParent(element) as FrameworkElement;
        }

        return null;
    }

    private static object GetEncapsulatingItem(FrameworkElement element, out FrameworkElement container)
    {
        return GetEncapsulatingItem(element, out container, out var itemsControl);
    }

    private static object GetEncapsulatingItem(FrameworkElement element, out FrameworkElement container,
        out ItemsControl itemsControl)
    {
        var item = DependencyProperty.UnsetValue;
        itemsControl = null;

        while (element != null)
        {
            itemsControl = ItemsControlFromItemContainer(element);
            if (itemsControl != null)
            {
                item = itemsControl.ItemContainerGenerator.ItemFromContainer(element);

                if (item != DependencyProperty.UnsetValue) break;
            }

            element = VisualTreeHelper.GetParent(element) as FrameworkElement;
        }

        container = element;
        return item;
    }

    internal static DependencyObject TryGetTreeViewItemHeader(DependencyObject element)
    {
        if (element is TreeViewItem treeViewItem) return treeViewItem.TryGetHeaderElement();
        return element;
    }


    private void ApplyItemContainerStyle(DependencyObject container, object item)
    {
        FrameworkObject foContainer = new(container);

        // don't overwrite a locally-defined style (bug 1018408)
        if (!foContainer.IsStyleSetFromGenerator &&
            container.ReadLocalValue(StyleProperty) != DependencyProperty.UnsetValue)
            return;

        // Control's ItemContainerStyle has first stab
        var style = ItemContainerStyle;

        // no ItemContainerStyle set, try ItemContainerStyleSelector
        if (style == null)
            if (ItemContainerStyleSelector != null)
                style = ItemContainerStyleSelector.SelectStyle(item, container);

        // apply the style, if found
        if (style != null)
        {
            // verify style is appropriate before applying it
            if (!style.TargetType.IsInstanceOfType(container))
                throw new InvalidOperationException(SR.Format(SR.StyleForWrongType, style.TargetType.Name,
                    container.GetType().Name));

            foContainer.Style = style;
            foContainer.IsStyleSetFromGenerator = true;
        }
        else if (foContainer.IsStyleSetFromGenerator)
        {
            // if Style was formerly set from ItemContainerStyle, clear it
            foContainer.IsStyleSetFromGenerator = false;
            container.ClearValue(StyleProperty);
        }
    }

    private void RemoveItemContainerStyle(DependencyObject container)
    {
        FrameworkObject foContainer = new(container);

        if (foContainer.IsStyleSetFromGenerator) container.ClearValue(StyleProperty);
    }


    internal object GetItemOrContainerFromContainer(DependencyObject container)
    {
        var item = ItemContainerGenerator.ItemFromContainer(container);

        if (item == DependencyProperty.UnsetValue
            && ItemsControlFromItemContainer(container) == this
            && ((IGeneratorHost)this).IsItemItsOwnContainer(container))
            item = container;

        return item;
    }

    // A version of Object.Equals with paranoia for mismatched types, to avoid problems
    // with classes that implement Object.Equals poorly
    internal static bool EqualsEx(object o1, object o2)
    {
        try
        {
            return Equals(o1, o2);
        }
        catch (InvalidCastException)
        {
            // A common programming error: the type of o1 overrides Equals(object o2)
            // but mistakenly assumes that o2 has the same type as o1:
            //     MyType x = (MyType)o2;
            // This throws InvalidCastException when o2 is a sentinel object,
            // e.g. UnsetValue, DisconnectedItem, NewItemPlaceholder, etc.
            // Rather than crash, just return false - the objects are clearly unequal.
            return false;
        }
    }


    // create an ItemInfo with as much information as can be deduced
    internal ItemInfo NewItemInfo(object item, DependencyObject container = null, int index = -1)
    {
        return new ItemInfo(item, container, index).Refresh(ItemContainerGenerator);
    }

    // create an ItemInfo for the given container
    internal ItemInfo ItemInfoFromContainer(DependencyObject container)
    {
        return NewItemInfo(ItemContainerGenerator.ItemFromContainer(container), container,
            ItemContainerGenerator.IndexFromContainer(container));
    }

    // create an ItemInfo for the given index
    internal ItemInfo ItemInfoFromIndex(int index)
    {
        return index >= 0
            ? NewItemInfo(Items[index], ItemContainerGenerator.ContainerFromIndex(index), index)
            : null;
    }

    // create an unresolved ItemInfo
    internal ItemInfo NewUnresolvedItemInfo(object item)
    {
        return new ItemInfo(item, ItemInfo.UnresolvedContainer);
    }

    // return the container corresponding to an ItemInfo
    internal DependencyObject ContainerFromItemInfo(ItemInfo info)
    {
        var container = info.Container;
        if (container == null)
        {
            if (info.Index >= 0)
            {
                container = ItemContainerGenerator.ContainerFromIndex(info.Index);
                info.Container = container;
            }
            else
            {
                container = ItemContainerGenerator.ContainerFromItem(info.Item);
                // don't change info.Container - info is potentially shared by different ItemsControls
            }
        }

        return container;
    }

    // adjust ItemInfos after a generator status change
    internal void AdjustItemInfoAfterGeneratorChange(ItemInfo info)
    {
        if (info != null)
        {
            ItemInfo[] a = [info];
            AdjustItemInfosAfterGeneratorChange(a, false);
        }
    }

    // adjust ItemInfos after a generator status change
    internal void AdjustItemInfosAfterGeneratorChange(IEnumerable<ItemInfo> list, bool claimUniqueContainer)
    {
        // detect discarded containers and mark the ItemInfo accordingly
        // (also see if there are infos awaiting containers)
        var resolvePendingContainers = false;
        foreach (var info in list)
        {
            var container = info.Container;
            if (container == null)
            {
                resolvePendingContainers = true;
            }
            else if (info.IsRemoved || !EqualsEx(info.Item,
                         container.ReadLocalValue(ItemContainerGenerator.ItemForItemContainerProperty)))
            {
                info.Container = null;
                resolvePendingContainers = true;
            }
        }

        // if any of the ItemInfos correspond to containers
        // that are now realized, record the container in the ItemInfo
        if (resolvePendingContainers)
        {
            // first find containers that are already claimed by the list
            List<DependencyObject> claimedContainers = new();
            if (claimUniqueContainer)
                foreach (var info in list)
                {
                    var container = info.Container;
                    if (container != null) claimedContainers.Add(container);
                }

            // now try to match the pending items with an unclaimed container
            foreach (var info in list)
            {
                var container = info.Container;
                if (container == null)
                {
                    var index = info.Index;
                    if (index >= 0)
                    {
                        // if we know the index, see if the container exists
                        container = ItemContainerGenerator.ContainerFromIndex(index);
                    }
                    else
                    {
                        // otherwise see if an unclaimed container matches the item
                        var item = info.Item;
                        ItemContainerGenerator.FindItem(
                            static (state, o, d) => EqualsEx(o, state.item) && !state.claimedContainers.Contains(d),
                            (item, claimedContainers),
                            out container, out index);
                    }

                    if (container != null)
                    {
                        // update ItemInfo and claim the container
                        info.Container = container;
                        info.Index = index;
                        if (claimUniqueContainer) claimedContainers.Add(container);
                    }
                }
            }
        }
    }

    // correct the indices in the given ItemInfo, in response to a collection change event
    internal void AdjustItemInfo(NotifyCollectionChangedEventArgs e, ItemInfo info)
    {
        if (info != null)
        {
            ItemInfo[] a = [info];
            AdjustItemInfos(e, a);
        }
    }

    // correct the indices in the given ItemInfos, in response to a collection change event
    internal void AdjustItemInfos(NotifyCollectionChangedEventArgs e, IEnumerable<ItemInfo> list)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                // items at NewStartingIndex and above have moved up 1
                foreach (var info in list)
                {
                    var index = info.Index;
                    if (index >= e.NewStartingIndex) info.Index = index + 1;
                }

                break;

            case NotifyCollectionChangedAction.Remove:
                // items at OldStartingIndex and above have moved down 1
                foreach (var info in list)
                {
                    var index = info.Index;
                    if (index > e.OldStartingIndex)
                        info.Index = index - 1;
                    else if (index == e.OldStartingIndex) info.Index = -1;
                }

                break;

            case NotifyCollectionChangedAction.Move:
                // items between New and Old have moved.  The direction and
                // exact endpoints depends on whether New comes before Old.
                int left, right, delta;
                if (e.OldStartingIndex < e.NewStartingIndex)
                {
                    left = e.OldStartingIndex + 1;
                    right = e.NewStartingIndex;
                    delta = -1;
                }
                else
                {
                    left = e.NewStartingIndex;
                    right = e.OldStartingIndex - 1;
                    delta = 1;
                }

                foreach (var info in list)
                {
                    var index = info.Index;
                    if (index == e.OldStartingIndex)
                        info.Index = e.NewStartingIndex;
                    else if (left <= index && index <= right) info.Index = index + delta;
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                // nothing to do
                break;

            case NotifyCollectionChangedAction.Reset:
                // the indices and containers are no longer valid
                foreach (var info in list)
                {
                    info.Index = -1;
                    info.Container = null;
                }

                break;
        }
    }

    // return an ItemInfo like the input one, but owned by this ItemsControl
    internal ItemInfo LeaseItemInfo(ItemInfo info, bool ensureIndex = false)
    {
        // if the original has index data, it's already good enough
        if (info.Index < 0)
        {
            // otherwise create a new info from the original's item
            info = NewItemInfo(info.Item);
            if (ensureIndex && info.Index < 0) info.Index = Items.IndexOf(info.Item);
        }

        return info;
    }

    // refresh an ItemInfo
    internal void RefreshItemInfo(ItemInfo info)
    {
        info?.Refresh(ItemContainerGenerator);
    }


    public override string ToString()
    {
        // HasItems may be wrong when underlying collection does not notify,
        // but this function should try to return what's consistent with ItemsControl state.
        var itemsCount = HasItems ? Items.Count : 0;
        return SR.Format(SR.ToStringFormatString_ItemsControl, GetType(), itemsCount);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        if (!AccessibilitySwitches.ItemsControlDoesNotSupportAutomation)
            return new ItemsControlWrapperAutomationPeer(this);
        return null;
    }

    // This should really override OnCreateAutomationPeer, but that API addition
    // isn't an option.   When it becomes an option:
    //  a. rename this method to OnCreateAutomationPeer
    //  b. change its visibilty from internal to protected
    //  c. remove UIElement.OnCreateAutomationPeerInternal, and its use in
    //      UIElement.CreateAutomationPeer
    //  d. change visibility of ItemsControlWrapperAutomationPeer and
    //      ItemsControlItemAutomationPeer from internal to public
    internal override AutomationPeer OnCreateAutomationPeerInternal()
    {
        return new ItemsControlWrapperAutomationPeer(this);
    }

    internal class ItemNavigateArgs
    {
        private static ItemNavigateArgs _empty;

        private ModifierKeys _modifierKeys;

        public ItemNavigateArgs(InputDevice deviceUsed, ModifierKeys modifierKeys)
        {
            DeviceUsed = deviceUsed;
            _modifierKeys = modifierKeys;
        }

        public InputDevice DeviceUsed { get; }

        public static ItemNavigateArgs Empty
        {
            get
            {
                if (_empty == null)
                {
                    _empty = new ItemNavigateArgs(null, ModifierKeys.None);
                    ;
                }

                return _empty;
            }
        }
    }

    [DebuggerDisplay("Index: {Index}  Item: {Item}")]
    internal class ItemInfo
    {
        internal static readonly DependencyObject SentinelContainer = new();
        internal static readonly DependencyObject UnresolvedContainer = new();
        internal static readonly DependencyObject KeyContainer = new();
        internal static readonly DependencyObject RemovedContainer = new();

        static ItemInfo()
        {
            // mark the special DOs as sentinels.  This helps catch bugs involving
            // using them accidentally for anything besides equality comparison.
            SentinelContainer.MakeSentinel();
            UnresolvedContainer.MakeSentinel();
            KeyContainer.MakeSentinel();
            RemovedContainer.MakeSentinel();
        }

        public ItemInfo(object item, DependencyObject container = null, int index = -1)
        {
            Item = item;
            Container = container;
            Index = index;
        }

        internal object Item { get; private set; }
        internal DependencyObject Container { get; set; }
        internal int Index { get; set; }

        internal bool IsResolved => Container != UnresolvedContainer;
        internal bool IsKey => Container == KeyContainer;
        internal bool IsRemoved => Container == RemovedContainer;

        internal ItemInfo Clone()
        {
            return new ItemInfo(Item, Container, Index);
        }

        internal static ItemInfo Key(ItemInfo info)
        {
            return info.Container == UnresolvedContainer
                ? new ItemInfo(info.Item, KeyContainer)
                : info;
        }

        public override int GetHashCode()
        {
            return Item != null ? Item.GetHashCode() : 314159;
        }

        public override bool Equals(object o)
        {
            if (o == this)
                return true;

            var that = o as ItemInfo;
            if (that == null)
                return false;

            return Equals(that, false);
        }

        internal bool Equals(ItemInfo that, bool matchUnresolved)
        {
            // Removed matches nothing
            if (IsRemoved || that.IsRemoved)
                return false;

            // items must match
            if (!EqualsEx(Item, that.Item))
                return false;

            // Key matches anything, except Unresolved when matchUnresovled is false
            if (Container == KeyContainer)
                return matchUnresolved || that.Container != UnresolvedContainer;
            if (that.Container == KeyContainer)
                return matchUnresolved || Container != UnresolvedContainer;

            // Unresolved matches nothing
            if (Container == UnresolvedContainer || that.Container == UnresolvedContainer)
                return false;

            return
                Container == that.Container
                    ? Container == SentinelContainer
                        ? Index == that.Index // Sentinel => negative indices are significant
                        : Index < 0 || that.Index < 0 ||
                          Index == that.Index // ~Sentinel => ignore negative indices
                    : Container == SentinelContainer || // sentinel matches non-sentinel
                      that.Container == SentinelContainer ||
                      ((Container == null || that.Container == null) && // null matches non-null
                       (Index < 0 || that.Index < 0 || // provided that indices match
                        Index == that.Index));
        }

        public static bool operator ==(ItemInfo info1, ItemInfo info2)
        {
            return Equals(info1, info2);
        }

        public static bool operator !=(ItemInfo info1, ItemInfo info2)
        {
            return !Equals(info1, info2);
        }

        // update container and index with current values
        internal ItemInfo Refresh(ItemContainerGenerator generator)
        {
            if (Container == null && Index < 0) Container = generator.ContainerFromItem(Item);

            if (Index < 0 && Container != null) Index = generator.IndexFromContainer(Container);

            if (Container == null && Index >= 0) Container = generator.ContainerFromIndex(Index);

            if (Container == SentinelContainer &&
                Index >= 0) Container = null; // caller explicitly wants null container

            return this;
        }

        // Don't call this on entries used in hashtables - it changes the hashcode
        internal void Reset(object item)
        {
            Item = item;
        }
    }
}

internal enum ElementViewportPosition
{
    None,
    BeforeViewport,
    PartiallyInViewport,
    CompletelyInViewport,
    AfterViewport
}