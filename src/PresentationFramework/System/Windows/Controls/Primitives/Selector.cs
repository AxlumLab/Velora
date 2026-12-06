// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Input;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Data;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls.Primitives;

[DefaultEvent("SelectionChanged")]
[DefaultProperty("SelectedIndex")]
[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string
public abstract class Selector : ItemsControl
{
    public static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
        "SelectionChanged", RoutingStrategy.Bubble, typeof(SelectionChangedEventHandler), typeof(Selector));

    public static readonly RoutedEvent SelectedEvent = EventManager.RegisterRoutedEvent(
        "Selected", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Selector));

    public static readonly RoutedEvent UnselectedEvent = EventManager.RegisterRoutedEvent(
        "Unselected", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Selector));


    internal static readonly DependencyPropertyKey IsSelectionActivePropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "IsSelectionActive",
            typeof(bool),
            typeof(Selector),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty IsSelectionActiveProperty =
        IsSelectionActivePropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.RegisterAttached(
            "IsSelected",
            typeof(bool),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


    public static readonly DependencyProperty IsSynchronizedWithCurrentItemProperty =
        DependencyProperty.Register(
            "IsSynchronizedWithCurrentItem",
            typeof(bool?),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                null,
                OnIsSynchronizedWithCurrentItemChanged));

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(
            "SelectedIndex",
            typeof(int),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                -1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnSelectedIndexChanged,
                CoerceSelectedIndex),
            ValidateSelectedIndex);


    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(
            "SelectedItem",
            typeof(object),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedItemChanged,
                CoerceSelectedItem));


    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(
            "SelectedValue",
            typeof(object),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedValueChanged,
                CoerceSelectedValue));


    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(
            "SelectedValuePath",
            typeof(string),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                string.Empty,
                OnSelectedValuePathChanged));


    private static readonly DependencyPropertyKey SelectedItemsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "SelectedItems",
            typeof(IList),
            typeof(Selector),
            new FrameworkPropertyMetadata(
                (IList)null));


    internal static readonly DependencyProperty SelectedItemsImplProperty =
        SelectedItemsPropertyKey.DependencyProperty;


    // used to retrieve the value of an item, according to the SelectedValuePath
    private static readonly BindingExpressionUncommonField ItemValueBindingExpression = new();

    private static readonly UncommonField<ItemInfo> PendingSelectionByValueField = new();

    private static readonly ItemInfoEqualityComparer MatchExplicitEqualityComparer = new(false);
    private static readonly ItemInfoEqualityComparer MatchUnresolvedEqualityComparer = new(true);

    private static readonly UncommonField<ChangeInfo> ChangeInfoField = new();

    private readonly EventHandler _focusEnterMainFocusScopeEventHandler;

    // Condense boolean bits.  Constructor takes the default value, and will resize to access up to 32 bits.
    private BitVector32 _cacheValid = new((int)CacheBits.CanSelectMultiple);

    // the container that is being cleared.   It doesn't require much action.
    private DependencyObject _clearingContainer;

    // Used by ListBox and ComboBox to determine if the mouse actually entered the
    // List/ComboBoxItem before it focus which calls BringIntoView
    private Point _lastMousePosition;


    // need to restructure this code -- it was relying on ReadLocalValue/WriteLocalValue
    // which I am removing
    /*
            // Journaling the selection state is more complex than just a property.
            // For one thing, the selection properties may never be referenced, and
            // thus they might not have a value in the local store.  Second, one
            // property might not be sufficient (say, SelectedIndex) and another might
            // fail serialization (i.e. SelectedItems).  With a DP that has a
            // ReadLocalValueOverride, it will be enumerated by the LocalValueEnumerator
            // and the value can have custom serialization logic.

            private static readonly DependencyProperty PrivateJournaledSelectionProperty =
                DependencyProperty.Register("PrivateJournaledSelection", typeof(object), typeof(Selector),
                                            PrivateJournaledSelectionPropertyMetadata);

            private static FrameworkPropertyMetadata PrivateJournaledSelectionPropertyMetadata
            {
                get
                {
                    FrameworkPropertyMetadata fpm = new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Journal);

                    fpm.ReadLocalValueOverride = new ReadLocalValueOverride(ReadPrivateJournaledSelection);
                    fpm.WriteLocalValueOverride = new WriteLocalValueOverride(WritePrivateJournaledSelection);

                    return fpm;
                }
            }

            private static object ReadPrivateJournaledSelection(DependencyObject d)
            {
                // For now, just do what we were doing before -- journal SelectedIndex
                return ((Selector)d).InternalSelectedIndex;
            }

            private static void WritePrivateJournaledSelection(DependencyObject d, object value)
            {
                Selector s = (Selector)d;
                // Issue: This could throw an exception if things aren't set up in time.
                s.SelectedIndex = (int)value;
            }
    */


    // The selected items that we interact with.  Most of the time when SelectedItems
    // is in use, this is identical to the value of the SelectedItems property, but
    // differs in type, and will differ in content in the case where you set or modify
    // SelectedItems and we need to switch our selection to what was just provided.
    // This is our internal representation of the selection and generally should be modified
    // only by SelectionChanger.  Internal classes may read this for efficiency's sake
    // to avoid putting SelectedItems "in use" but we can't really expose this externally.
    internal InternalSelectedItemsStorage _selectedItems = new(1, MatchExplicitEqualityComparer);

    // see comment on SelectionChange property
    private SelectionChanger _selectionChangeInstance;

    static Selector()
    {
        EventManager.RegisterClassHandler(typeof(Selector), SelectedEvent, new RoutedEventHandler(OnSelected));
        EventManager.RegisterClassHandler(typeof(Selector), UnselectedEvent, new RoutedEventHandler(OnUnselected));
    }


    protected Selector()
    {
        Items.CurrentChanged += OnCurrentChanged;
        ItemContainerGenerator.StatusChanged += OnGeneratorStatusChanged;

        _focusEnterMainFocusScopeEventHandler = OnFocusEnterMainFocusScope;
        KeyboardNavigation.Current.FocusEnterMainFocusScope += _focusEnterMainFocusScopeEventHandler;

        ObservableCollection<object> selectedItems = new SelectedItemCollection(this);
        SetValue(SelectedItemsPropertyKey, selectedItems);
        selectedItems.CollectionChanged += OnSelectedItemsCollectionChanged;

        // to prevent this inherited property from bleeding into nested selectors, set this locally to
        // false at construction time
        SetValue(IsSelectionActivePropertyKey, BooleanBoxes.FalseBox);
    }

    [Bindable(true)]
    [Category("Behavior")]
    [TypeConverter(
        $"System.Windows.NullableBoolConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [Localizability(LocalizationCategory.NeverLocalize)] // not localizable
    public bool? IsSynchronizedWithCurrentItem
    {
        get => (bool?)GetValue(IsSynchronizedWithCurrentItemProperty);
        set => SetValue(IsSynchronizedWithCurrentItemProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Localizability(LocalizationCategory.NeverLocalize)] // not localizable
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Localizability(LocalizationCategory.NeverLocalize)] // not localizable
    public object SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [Localizability(LocalizationCategory.NeverLocalize)] // not localizable
    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }


    internal IList SelectedItemsImpl => (IList)GetValue(SelectedItemsImplProperty);


    internal bool CanSelectMultiple
    {
        get => _cacheValid[(int)CacheBits.CanSelectMultiple];
        set
        {
            if (_cacheValid[(int)CacheBits.CanSelectMultiple] != value)
            {
                _cacheValid[(int)CacheBits.CanSelectMultiple] = value;
                if (!value && _selectedItems.Count > 1) SelectionChange.Validate();
            }
        }
    }

    // True if we're really synchronizing selection and current item
    private bool IsSynchronizedWithCurrentItemPrivate
    {
        get => _cacheValid[(int)CacheBits.IsSynchronizedWithCurrentItem];
        set => _cacheValid[(int)CacheBits.IsSynchronizedWithCurrentItem] = value;
    }

    private bool SkipCoerceSelectedItemCheck
    {
        get => _cacheValid[(int)CacheBits.SkipCoerceSelectedItemCheck];
        set => _cacheValid[(int)CacheBits.SkipCoerceSelectedItemCheck] = value;
    }

    internal SelectionChanger SelectionChange
    {
        get
        {
            _selectionChangeInstance ??= new SelectionChanger(this);

            return _selectionChangeInstance;
        }
    }

    // Gets the selected item but doesn't use SelectedItem (avoids putting it "in use")
    internal object InternalSelectedItem => _selectedItems.Count == 0 ? null : _selectedItems[0].Item;

    internal ItemInfo InternalSelectedInfo => _selectedItems.Count == 0 ? null : _selectedItems[0];

    internal int InternalSelectedIndex
    {
        get
        {
            if (_selectedItems.Count == 0)
                return -1;

            var index = _selectedItems[0].Index;
            if (index < 0)
            {
                index = Items.IndexOf(_selectedItems[0].Item);
                _selectedItems[0].Index = index;
            }

            return index;
        }
    }

    private object InternalSelectedValue
    {
        get
        {
            var item = InternalSelectedItem;
            object selectedValue;

            if (item != null)
            {
                var bindingExpr = PrepareItemValueBinding(item);

                if (string.IsNullOrEmpty(SelectedValuePath))
                {
                    // when there's no SelectedValuePath, the binding's Path
                    // is either empty (CLR) or "/InnerText" (XML)
                    var path = bindingExpr.ParentBinding.Path.Path;
                    Debug.Assert(string.IsNullOrEmpty(path) || path == "/InnerText");

                    if (string.IsNullOrEmpty(path))
                        selectedValue = item; // CLR - the item is its own selected value
                    else
                        selectedValue =
                            SystemXmlHelper.GetInnerText(item); // XML - use the InnerText as the selected value
                }
                else
                {
                    // apply the SelectedValuePath to the item
                    bindingExpr.Activate(item);
                    selectedValue = bindingExpr.Value;
                    bindingExpr.Deactivate();
                }
            }
            else
            {
                // no selected item - use UnsetValue (to distinguish from null, a legitimate value for the SVP)
                selectedValue = DependencyProperty.UnsetValue;
            }

            return selectedValue;
        }
    }

    [Category("Behavior")]
    public event SelectionChangedEventHandler SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    public static void AddSelectedHandler(DependencyObject element, RoutedEventHandler handler)
    {
        AddHandler(element, SelectedEvent, handler);
    }

    public static void RemoveSelectedHandler(DependencyObject element, RoutedEventHandler handler)
    {
        RemoveHandler(element, SelectedEvent, handler);
    }

    public static void AddUnselectedHandler(DependencyObject element, RoutedEventHandler handler)
    {
        AddHandler(element, UnselectedEvent, handler);
    }

    public static void RemoveUnselectedHandler(DependencyObject element, RoutedEventHandler handler)
    {
        RemoveHandler(element, UnselectedEvent, handler);
    }

    public static bool GetIsSelectionActive(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsSelectionActiveProperty);
    }

    [AttachedPropertyBrowsableForChildren]
    public static bool GetIsSelected(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsSelectedProperty);
    }


    public static void SetIsSelected(DependencyObject element, bool isSelected)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsSelectedProperty, BooleanBoxes.Box(isSelected));
    }

    private static void OnIsSynchronizedWithCurrentItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var s = (Selector)d;
        s.SetSynchronizationWithCurrentItem();
    }

    private void SetSynchronizationWithCurrentItem()
    {
        var isSynchronizedWithCurrentItem = IsSynchronizedWithCurrentItem;
        var oldSync = IsSynchronizedWithCurrentItemPrivate;
        bool newSync;

        if (isSynchronizedWithCurrentItem.HasValue)
        {
            // if there's a value, use it
            newSync = isSynchronizedWithCurrentItem.Value;
        }
        else
        {
            // don't do the default logic until the end of initialization.
            // This reduces the dependence on the order of property-setting.
            if (!IsInitialized)
                return;

            // when the value is null, synchronize iff selection mode is Single
            // and there's a non-default view.
            var mode = (SelectionMode)GetValue(ListBox.SelectionModeProperty);
            newSync = mode == SelectionMode.Single &&
                      !CollectionViewSource.IsDefaultView(Items.CollectionView);
        }

        IsSynchronizedWithCurrentItemPrivate = newSync;

        if (!oldSync && newSync)
        {
            // if the selection has already been set, honor it and bring currency
            // into sync.  (Typical case:  <ListBox SelectedItem=x IsSync=true/>)
            // Otherwise, bring selection into sync with currency.
            if (SelectedItem != null)
                SetCurrentToSelected();
            else
                SetSelectedToCurrent();
        }
    }

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var s = (Selector)d;

        // If we're in the middle of a selection change, ignore all changes
        if (!s.SelectionChange.IsActive)
        {
            var newIndex = (int)e.NewValue;
            s.SelectionChange.SelectJustThisItem(s.ItemInfoFromIndex(newIndex), true /* assumeInItemsCollection */);
        }
    }

    private static bool ValidateSelectedIndex(object o)
    {
        return (int)o >= -1;
    }

    private static object CoerceSelectedIndex(DependencyObject d, object value)
    {
        var s = (Selector)d;
        if (value is int && (int)value >= s.Items.Count) return DependencyProperty.UnsetValue;

        return value;
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var s = (Selector)d;

        if (!s.SelectionChange.IsActive)
            s.SelectionChange.SelectJustThisItem(s.NewItemInfo(e.NewValue), false /* assumeInItemsCollection */);
    }

    private static object CoerceSelectedItem(DependencyObject d, object value)
    {
        var s = (Selector)d;
        if (value == null || s.SkipCoerceSelectedItemCheck)
            return value;

        var selectedIndex = s.SelectedIndex;

        if ((selectedIndex > -1 && selectedIndex < s.Items.Count && s.Items[selectedIndex] == value)
            || s.Items.Contains(value))
            return value;

        return DependencyProperty.UnsetValue;
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (!FrameworkAppContextSwitches.SelectionPropertiesCanLagBehindSelectionChangedEvent)
        {
            var s = (Selector)d;
            var info = PendingSelectionByValueField.GetValue(s);
            if (info != null)
                // There's a pending selection discovered during CoerceSelectedValue.
                // If no selection change is active, now's the time to actually select it.
                try
                {
                    if (!s.SelectionChange.IsActive)
                    {
                        s._cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = true;
                        s.SelectionChange.SelectJustThisItem(info, true);
                    }
                }
                finally
                {
                    s._cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = false;
                    PendingSelectionByValueField.ClearValue(s);
                }
        }
    }

    // Select an item whose value matches the given value
    private object SelectItemWithValue(object value, bool selectNow)
    {
        object item;

        if (FrameworkAppContextSwitches.SelectionPropertiesCanLagBehindSelectionChangedEvent)
        {
            // old ("useless") behavior - retained for app-compat
            _cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = true;

            // look through the items for one whose value matches the given value
            if (HasItems)
            {
                item = FindItemWithValue(value, out var index);

                // We can assume it's in the collection because we just searched
                // through the collection to find it.
                SelectionChange.SelectJustThisItem(NewItemInfo(item, null, index), true /* assumeInItemsCollection */);
            }
            else
            {
                // if there are no items, protect SelectedValue from being overwritten
                // until items show up.  This enables a SelectedValue set from markup
                // to set the initial selection when the items eventually appear.
                item = DependencyProperty.UnsetValue;
                _cacheValid[(int)CacheBits.SelectedValueWaitsForItems] = true;
            }

            _cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = false;
        }
        else
        {
            // new behavior. Update SelectedValue before raising SelectionChanged

            // look through the items for one whose value matches the given value
            if (HasItems)
            {
                item = FindItemWithValue(value, out var index);

                var info = NewItemInfo(item, null, index);

                if (selectNow)
                    try
                    {
                        _cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = true;
                        // We can assume it's in the collection because we just searched
                        // through the collection to find it.
                        SelectionChange.SelectJustThisItem(info, true);
                    }
                    finally
                    {
                        _cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = false;
                    }
                else
                    // when called during coercion, don't actually select until
                    // OnSelectedValueChanged, so that the new SelectedValue is
                    // fully set before raising the SelectedChanged event
                    PendingSelectionByValueField.SetValue(this, info);
            }
            else
            {
                // if there are no items, protect SelectedValue from being overwritten
                // until items show up.  This enables a SelectedValue set from markup
                // to set the initial selection when the items eventually appear.
                item = DependencyProperty.UnsetValue;
                _cacheValid[(int)CacheBits.SelectedValueWaitsForItems] = true;
            }
        }

        return item;
    }

    private object FindItemWithValue(object value, out int index)
    {
        index = -1;

        if (!HasItems)
            return DependencyProperty.UnsetValue;

        // use a representative item to determine which kind of binding to use (XML vs. CLR)
        var bindingExpr = PrepareItemValueBinding(Items.GetRepresentativeItem());

        if (bindingExpr == null)
            return DependencyProperty.UnsetValue; // no suitable item found

        // optimize for case where there is no SelectedValuePath (meaning
        // that the value of the item is the item itself, or the InnerText
        // of the item)
        if (string.IsNullOrEmpty(SelectedValuePath))
        {
            // when there's no SelectedValuePath, the binding's Path
            // is either empty (CLR) or "/InnerText" (XML)
            var path = bindingExpr.ParentBinding.Path.Path;
            Debug.Assert(string.IsNullOrEmpty(path) || path == "/InnerText");
            if (string.IsNullOrEmpty(path))
            {
                // CLR - item is its own selected value
                index = Items.IndexOf(value);
                if (index >= 0)
                    return value;
                return DependencyProperty.UnsetValue;
            }

            // XML - use the InnerText as the selected value
            return SystemXmlHelper.FindXmlNodeWithInnerText(Items, value, out index);
        }

        var selectedType = value?.GetType();
        var selectedValue = value;
        DynamicValueConverter converter = new(false);

        index = 0;
        foreach (var current in Items)
        {
            bindingExpr.Activate(current);
            var itemValue = bindingExpr.Value;
            if (VerifyEqual(value, selectedType, itemValue, converter))
            {
                bindingExpr.Deactivate();
                return current;
            }

            ++index;
        }

        bindingExpr.Deactivate();

        index = -1;
        return DependencyProperty.UnsetValue;
    }

    private bool VerifyEqual(object knownValue, Type knownType, object itemValue, DynamicValueConverter converter)
    {
        var tempValue = knownValue;

        if (knownType != null && itemValue != null)
        {
            var itemType = itemValue.GetType();

            // determine if selectedValue is comparable to itemValue, convert if necessary
            // using a DefaultValueConverter
            if (!knownType.IsAssignableFrom(itemType))
            {
                tempValue = converter.Convert(knownValue, itemType);
                if (tempValue == DependencyProperty.UnsetValue)
                    // can't convert, keep original value for the following object comparison
                    tempValue = knownValue;
            }
        }

        return Equals(tempValue, itemValue);
    }


    private static object CoerceSelectedValue(DependencyObject d, object value)
    {
        var s = (Selector)d;

        if (s.SelectionChange.IsActive)
        {
            // If we're in the middle of a selection change, accept the value
            s._cacheValid[(int)CacheBits.SelectedValueDrivesSelection] = false;
        }
        else
        {
            // Otherwise, this is a user-initiated change to SelectedValue.
            // Find the corresponding item.
            var item = s.SelectItemWithValue(value, false);

            // if the search fails, coerce the value to null.  Unless there
            // are no items at all, in which case wait for the items to appear
            // and search again.
            if (item == DependencyProperty.UnsetValue && s.HasItems) value = null;
        }

        return value;
    }

    private static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var s = (Selector)d;
        // discard the current ItemValue binding
        ItemValueBindingExpression.ClearValue(s);

        // select the corresponding item
        var entry = s.GetValueEntry(
            s.LookupEntry(SelectedValueProperty.GlobalIndex),
            SelectedValueProperty,
            null,
            RequestFlags.RawEntry);
        if (entry.IsCoerced || s.SelectedValue != null)
            // Coercing SelectedValue will retry a previously-set value that had
            // been coerced to null.
            s.CoerceValue(SelectedValueProperty);
    }

    private BindingExpression PrepareItemValueBinding(object item)
    {
        if (item == null)
            return null;

        Binding binding;
        var useXml = SystemXmlHelper.IsXmlNode(item);

        var bindingExpr = ItemValueBindingExpression.GetValue(this);

        // replace existing binding if it's the wrong kind
        if (bindingExpr != null)
        {
            binding = bindingExpr.ParentBinding;
            var usesXml = binding.XPath != null;
            if ((!usesXml && useXml) || (usesXml && !useXml))
            {
                ItemValueBindingExpression.ClearValue(this);
                bindingExpr = null;
            }
        }

        if (bindingExpr == null)
        {
            // create the binding
            binding = new Binding
            {
                // Set source to null so binding does not use ambient DataContext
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
            ItemValueBindingExpression.SetValue(this, bindingExpr);
        }

        return bindingExpr;
    }


    internal bool SetSelectedItemsImpl(IEnumerable selectedItems)
    {
        var succeeded = false;

        if (!SelectionChange.IsActive)
        {
            SelectionChange.Begin();
            SelectionChange.CleanupDeferSelection();
            var oldSelectedItems = (ObservableCollection<object>)GetValue(SelectedItemsImplProperty);

            try
            {
                // Unselect everything in oldSelectedItems.
                if (oldSelectedItems != null)
                    foreach (var currentlySelectedItem in oldSelectedItems)
                        SelectionChange.Unselect(NewUnresolvedItemInfo(currentlySelectedItem));

                if (selectedItems != null)
                    // Make sure that we can select every items.
                    foreach (var item in selectedItems)
                        if (!SelectionChange.Select(NewUnresolvedItemInfo(item), false /* assumeInItemsCollection */))
                        {
                            SelectionChange.Cancel();
                            return false;
                        }

                SelectionChange.End();
                succeeded = true;
            }
            finally
            {
                if (!succeeded) SelectionChange.Cancel();
            }
        }

        return succeeded;
    }

    private void OnSelectedItemsCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        // Ignore selection changes we're causing.
        if (SelectionChange.IsActive) return;

        if (!CanSelectMultiple) throw new InvalidOperationException(SR.ChangingCollectionNotSupported);

        SelectionChange.Begin();
        var succeeded = false;
        try
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (e.NewItems.Count != 1)
                        throw new NotSupportedException(SR.RangeActionsNotSupported);

                    SelectionChange.Select(NewUnresolvedItemInfo(e.NewItems[0]), false /* assumeInItemsCollection */);
                    break;

                case NotifyCollectionChangedAction.Remove:
                    if (e.OldItems.Count != 1)
                        throw new NotSupportedException(SR.RangeActionsNotSupported);

                    SelectionChange.Unselect(NewUnresolvedItemInfo(e.OldItems[0]));
                    break;

                case NotifyCollectionChangedAction.Reset:
                    SelectionChange.CleanupDeferSelection();
                    for (var i = 0; i < _selectedItems.Count; i++) SelectionChange.Unselect(_selectedItems[i]);

                    var userSelectedItems = (ObservableCollection<object>)sender;

                    for (var i = 0; i < userSelectedItems.Count; i++)
                        SelectionChange.Select(NewUnresolvedItemInfo(userSelectedItems[i]),
                            false /* assumeInItemsCollection */);
                    break;

                case NotifyCollectionChangedAction.Replace:
                    if (e.NewItems.Count != 1 || e.OldItems.Count != 1)
                        throw new NotSupportedException(SR.RangeActionsNotSupported);

                    SelectionChange.Unselect(NewUnresolvedItemInfo(e.OldItems[0]));
                    SelectionChange.Select(NewUnresolvedItemInfo(e.NewItems[0]), false /* assumeInItemsCollection */);
                    break;

                case NotifyCollectionChangedAction.Move:
                    break; // order within SelectedItems doesn't matter

                default:
                    throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
            }

            SelectionChange.End();
            succeeded = true;
        }
        finally
        {
            if (!succeeded) SelectionChange.Cancel();
        }
    }


    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);

        //This check ensures that selection is cleared only for generated containers.
        if (!((IGeneratorHost)this).IsItemItsOwnContainer(item))
            try
            {
                _clearingContainer = element;
                element.ClearValue(IsSelectedProperty);
            }
            finally
            {
                _clearingContainer = null;
            }
    }

    internal void RaiseIsSelectedChangedAutomationEvent(DependencyObject container, bool isSelected)
    {
        if (UIElementAutomationPeer.FromElement(this) is SelectorAutomationPeer selectorPeer &&
            selectorPeer.ItemPeers != null)
        {
            var item = GetItemOrContainerFromContainer(container);
            if (item != null)
            {
                var itemPeer = selectorPeer.ItemPeers[item] as SelectorItemAutomationPeer;
                itemPeer?.RaiseAutomationIsSelectedChanged(isSelected);
            }
        }
    }

    internal void SetInitialMousePosition()
    {
        _lastMousePosition = Mouse.GetPosition(this);
    }

    // Tracks mouse movement.
    // Returns true if the mouse moved from the last time this method was called.
    internal bool DidMouseMove()
    {
        var newPosition = Mouse.GetPosition(this);
        if (newPosition != _lastMousePosition)
        {
            _lastMousePosition = newPosition;
            return true;
        }

        return false;
    }

    internal void ResetLastMousePosition()
    {
        _lastMousePosition = new Point();
    }

    internal virtual void SelectAllImpl()
    {
        Debug.Assert(CanSelectMultiple, "CanSelectMultiple should be true when calling SelectAllImpl");

        SelectionChange.Begin();
        SelectionChange.CleanupDeferSelection();
        try
        {
            var index = 0;
            foreach (var current in Items)
            {
                var info = NewItemInfo(current, null, index++);
                SelectionChange.Select(info, true /* assumeInItemsCollection */);
            }
        }
        finally
        {
            SelectionChange.End();
        }
    }

    internal virtual void UnselectAllImpl()
    {
        SelectionChange.Begin();
        SelectionChange.CleanupDeferSelection();
        try
        {
            var selectedItem = InternalSelectedItem;

            foreach (var info in _selectedItems) SelectionChange.Unselect(info);
        }
        finally
        {
            SelectionChange.End();
        }
    }


    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);

        // if the selector is disconnected, don't do any more work - it
        // wouldn't help, and could actually hurt, e.g. by sending bad
        // values through bindings attached to the selection properties.
        if (DataContext == BindingExpressionBase.DisconnectedItem) return;

        // When items become available, reevaluate the choice of algorithm
        // used by _selectedItems.
        if (e.Action == NotifyCollectionChangedAction.Reset ||
            (e.Action == NotifyCollectionChangedAction.Add &&
             e.NewStartingIndex == 0))
            ResetSelectedItemsAlgorithm();

        // Do not coerce the SelectedIndexProperty if it holds a DeferredSelectedIndexReference
        // because this deferred reference object is guaranteed to produce a pre-coerced value.
        // Also if you did coerce it then you will lose the attempted performance optimization
        // because it will get dereferenced immediately in order to supply a baseValue for coersion.

        var entry = GetValueEntry(
            LookupEntry(SelectedIndexProperty.GlobalIndex),
            SelectedIndexProperty,
            null,
            RequestFlags.DeferredReferences);

        if (!entry.IsDeferredReference ||
            entry.Value is not DeferredSelectedIndexReference)
            CoerceValue(SelectedIndexProperty);

        CoerceValue(SelectedItemProperty);

        if (_cacheValid[(int)CacheBits.SelectedValueWaitsForItems] &&
            !Equals(SelectedValue, InternalSelectedValue))
            // This sets the selection from SelectedValue when SelectedValue
            // was set prior to the arrival of any items to select, provided
            // that SelectedIndex or SelectedItem didn't already do it.
            SelectItemWithValue(SelectedValue, true);

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
            {
                SelectionChange.Begin();
                try
                {
                    var info = NewItemInfo(e.NewItems[0], null, e.NewStartingIndex);
                    // If we added something, see if it was set be selected and sync.
                    if (InfoGetIsSelected(info)) SelectionChange.Select(info, true /* assumeInItemsCollection */);
                }
                finally
                {
                    SelectionChange.End();
                }

                break;
            }

            case NotifyCollectionChangedAction.Replace:
            {
                // RemoveFromSelection works, with one wrinkle.  If the
                // replaced item was selected, the old item is in _selectedItems,
                // but its container now holds the new item.  The Remove code will
                // update _selectedItems correctly, except for the step that
                // sets container.IsSelected=false.   We do that here as a special case.
                ItemSetIsSelected(ItemInfoFromIndex(e.NewStartingIndex), false);
                RemoveFromSelection(e);
                break;
            }

            case NotifyCollectionChangedAction.Remove:
            {
                RemoveFromSelection(e);
                break;
            }

            case NotifyCollectionChangedAction.Move:
            {
                // some panels (e.g. VSP) implement Move by removing containers
                // from the visual tree directly, bypassing the generator and
                // thus bypassing the notification Selector uses to adjust the
                // Container field of ItemInfos in the selected item list.
                // So do that adjustment now.  Otherwise we can end up with
                // multiple ItemInfos representing the same item.
                AdjustNewContainers();

                SelectionChange.Validate();
                break;
            }

            case NotifyCollectionChangedAction.Reset:
            {
                // catastrophic update -- need to resynchronize everything.

                // If we remove all the items we clear the deferred selection
                if (Items.IsEmpty)
                    SelectionChange.CleanupDeferSelection();

                // This is to support the MasterDetail scenario.
                // When the Items is refreshed, Items.Current could be the old selection for this view.
                if (Items.CurrentItem != null && IsSynchronizedWithCurrentItemPrivate)
                {
                    // This won't work if the items are the containers and they have IsSelected=true.

                    SetSelectedToCurrent();
                }
                else
                {
                    SelectionChange.Begin();
                    try
                    {
                        // Find where previously selected items have moved to
                        LocateSelectedItems(deselectMissingItems: true);

                        // Select everything in Items that is selected but isn't in the _selectedItems.
                        if (ItemsSource == null)
                            for (var i = 0; i < Items.Count; i++)
                            {
                                var info = ItemInfoFromIndex(i);

                                // This only works for items that know they're selected:
                                // items that are UI elements or items that have had their UI generated.
                                if (InfoGetIsSelected(info))
                                    if (!_selectedItems.Contains(info))
                                        SelectionChange.Select(info, true /* assumeInItemsCollection */);
                            }
                    }
                    finally
                    {
                        SelectionChange.End();
                    }
                }

                break;
            }
            default:
                throw new NotSupportedException(SR.Format(SR.UnexpectedCollectionChangeAction, e.Action));
        }
    }

    internal override void AdjustItemInfoOverride(NotifyCollectionChangedEventArgs e)
    {
        AdjustItemInfos(e, _selectedItems);
        base.AdjustItemInfoOverride(e);
    }

    private void RemoveFromSelection(NotifyCollectionChangedEventArgs e)
    {
        SelectionChange.Begin();
        try
        {
            // if they removed something in a selection, remove it.
            // When End() commits the changes it will update SelectedIndex.
            var info = NewItemInfo(e.OldItems[0], ItemInfo.SentinelContainer, e.OldStartingIndex);

            // normally info.Container is reset to null (see ItemInfo.Refresh), but
            // not if the collection didn't tell us the position of the removed
            // item.  Adjust for that now, so that we don't attempt to set
            // properties on the SentinelContainer
            info.Container = null;

            if (_selectedItems.Contains(info)) SelectionChange.Unselect(info);
        }
        finally
        {
            // Here SelectedIndex will be fixed to point to the first thing in _selectedItems, so
            // the case of removing something before SelectedIndex is taken care of.
            SelectionChange.End();
        }
    }

    protected virtual void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        // When focus within changes we need to update the value of IsSelectionActive property.
        // In case focus is within the selector then IsSelectionActive is true.
        // In case focus is within the current visual root but in a different FocusScope
        // (e.g. Menu, Toolbar, ContextMenu) then IsSelectionActive is true.
        // In all other cases IsSelectionActive is false.
        var isSelectionActive = false;
        if ((bool)e.NewValue)
        {
            isSelectionActive = true;
        }
        else
        {
            if (Keyboard.FocusedElement is DependencyObject currentFocus)
                if (KeyboardNavigation.GetVisualRoot(this) is UIElement root && root.IsKeyboardFocusWithin)
                    if (FocusManager.GetFocusScope(currentFocus) != FocusManager.GetFocusScope(this))
                        isSelectionActive = true;
        }

        if (isSelectionActive)
            SetValue(IsSelectionActivePropertyKey, BooleanBoxes.TrueBox);
        else
            SetValue(IsSelectionActivePropertyKey, BooleanBoxes.FalseBox);
    }

    private void OnFocusEnterMainFocusScope(object sender, EventArgs e)
    {
        // When KeyboardFocus comes back to the main focus scope and the Selector does not have focus within - clear IsSelectionActivePrivateProperty
        if (!IsKeyboardFocusWithin) ClearValue(IsSelectionActivePropertyKey);
    }

    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        SetSynchronizationWithCurrentItem();
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        // In some cases, the current TabOnceActiveElement will be pointing to an orphaned container.
        // This causes problems with restoring focus, so to work around this we'll reset it whenever
        // the selected item is prepared.
        if (item == SelectedItem) KeyboardNavigation.Current.UpdateActiveElement(this, element);

        // when grouping, all new containers go through this codepath, while only
        // the top-level containers are covered by the OnGeneratorStatusChanged
        // codepath.   In either case, we potentially need to adjust selection
        // properties and ItemInfos involving the new containers.
        OnNewContainer();
    }

    // when initialization is complete (so that all properties from markup have
    // been set), act on IsSynchronized
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        SetSynchronizationWithCurrentItem();
    }


    private void SetSelectedHelper(object item, FrameworkElement UI, bool selected)
    {
        Debug.Assert(!SelectionChange.IsActive,
            "SelectionChange is already active -- use SelectionChange.Select or Unselect");

        bool selectable;

        selectable = ItemGetIsSelectable(item);

        if (!selectable && selected) throw new InvalidOperationException(SR.CannotSelectNotSelectableItem);

        SelectionChange.Begin();
        try
        {
            var info = NewItemInfo(item, UI);

            if (selected)
                SelectionChange.Select(info, true /* assumeInItemsCollection */);
            else
                SelectionChange.Unselect(info);
        }
        finally
        {
            SelectionChange.End();
        }
    }

    private void OnCurrentChanged(object sender, EventArgs e)
    {
        if (IsSynchronizedWithCurrentItemPrivate)
            SetSelectedToCurrent();
    }

    // when new containers arrive, schedule work for LayoutUpdated time.
    // (we might actually do it sooner - see OnGeneratorStatusChanged).
    private void OnNewContainer()
    {
        if (_cacheValid[(int)CacheBits.NewContainersArePending])
            return;

        _cacheValid[(int)CacheBits.NewContainersArePending] = true;
        LayoutUpdated += OnLayoutUpdated;
    }

    private void OnLayoutUpdated(object sender, EventArgs e)
    {
        AdjustNewContainers();
    }

    private void OnGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated) AdjustNewContainers();
    }

    private void AdjustNewContainers()
    {
        // remove the LayoutUpdate handler, if we'd set one earlier
        if (_cacheValid[(int)CacheBits.NewContainersArePending])
        {
            LayoutUpdated -= OnLayoutUpdated;
            _cacheValid[(int)CacheBits.NewContainersArePending] = false;
        }

        AdjustItemInfosAfterGeneratorChangeOverride();

        if (HasItems)
        {
            Debug.Assert(!(SelectedIndex >= 0 && _selectedItems.Count == 0),
                "SelectedIndex >= 0 implies _selectedItems nonempty");

            SelectionChange.Begin();
            try
            {
                // Things could have been added to _selectedItems before the containers were generated, so now push
                // the IsSelected state down onto those items.
                for (var i = 0; i < _selectedItems.Count; i++)
                    // This could send messages back from the children, but we will ignore them b/c the selectionchange is active.
                    ItemSetIsSelected(_selectedItems[i], true);
            }
            finally
            {
                SelectionChange.Cancel();
            }
        }
    }

    internal virtual void AdjustItemInfosAfterGeneratorChangeOverride()
    {
        AdjustItemInfosAfterGeneratorChange(_selectedItems, true);
    }

    private void SetSelectedToCurrent()
    {
        Debug.Assert(IsSynchronizedWithCurrentItemPrivate);
        if (!_cacheValid[(int)CacheBits.SyncingSelectionAndCurrency])
        {
            _cacheValid[(int)CacheBits.SyncingSelectionAndCurrency] = true;

            try
            {
                var item = Items.CurrentItem;

                if (item != null && ItemGetIsSelectable(item))
                    SelectionChange.SelectJustThisItem(NewItemInfo(item, null, Items.CurrentPosition),
                        true /* assumeInItemsCollection */);
                else
                    // Select nothing if Currency is not set.
                    SelectionChange.SelectJustThisItem(null, false);
            }
            finally
            {
                _cacheValid[(int)CacheBits.SyncingSelectionAndCurrency] = false;
            }
        }
    }

    private void SetCurrentToSelected()
    {
        Debug.Assert(IsSynchronizedWithCurrentItemPrivate);
        if (!_cacheValid[(int)CacheBits.SyncingSelectionAndCurrency])
        {
            _cacheValid[(int)CacheBits.SyncingSelectionAndCurrency] = true;

            try
            {
                if (_selectedItems.Count == 0)
                {
                    // this avoid treating null as an item
                    Items.MoveCurrentToPosition(-1);
                }
                else
                {
                    var index = _selectedItems[0].Index;
                    if (index >= 0)
                        // use the index if we have it, to disambiguate duplicates
                        Items.MoveCurrentToPosition(index);
                    else
                        Items.MoveCurrentTo(InternalSelectedItem);
                }
            }
            finally
            {
                _cacheValid[(int)CacheBits.SyncingSelectionAndCurrency] = false;
            }
        }
    }


    private void UpdateSelectedItems()
    {
        // Update SelectedItems.  We don't want to invalidate the property
        // because that defeats the ability of bindings to be able to listen
        // for collection changes on that collection.  Instead we just want
        // to add all the items which are not already in the collection.

        // Note: This is currently only called from SelectionChanger where SC.IsActive will be true.
        // If this is ever called from another location, ensure that SC.IsActive is true.
        Debug.Assert(SelectionChange.IsActive, "SelectionChange.IsActive should be true");

        var userSelectedItems = (SelectedItemCollection)SelectedItemsImpl;
        if (userSelectedItems != null)
        {
            InternalSelectedItemsStorage toAdd = new(0, MatchExplicitEqualityComparer);
            InternalSelectedItemsStorage toRemove = new(userSelectedItems.Count, MatchExplicitEqualityComparer);
            toAdd.UsesItemHashCodes = _selectedItems.UsesItemHashCodes;
            toRemove.UsesItemHashCodes = _selectedItems.UsesItemHashCodes;

            // copy the current SelectedItems list into a fast table, attaching
            // the 1's-complement of the index to each item.  The sentinel
            // container ensures that these are treated as separate items
            for (var i = 0; i < userSelectedItems.Count; ++i)
                toRemove.Add(userSelectedItems[i], ItemInfo.SentinelContainer, ~i);

            // for each entry in _selectedItems, see if it's already in SelectedItems
            using (toRemove.DeferRemove())
            {
                ItemInfo itemInfo = new(null);
                foreach (var e in _selectedItems)
                {
                    itemInfo.Reset(e.Item);
                    if (toRemove.Contains(itemInfo))
                        // already present - don't remove it
                        toRemove.Remove(itemInfo);
                    else
                        // not present - mark it to be added
                        toAdd.Add(e);
                }
            }

            // Now make the changes, if any
            if (toAdd.Count > 0 || toRemove.Count > 0)
            {
                // if SelectedItems is in the midst of an app-initiated change,
                // wait for the outer change to finish, then make the inner change.
                // Otherwise, do it now.
                if (userSelectedItems.IsChanging)
                    ChangeInfoField.SetValue(this, new ChangeInfo(toAdd, toRemove));
                else
                    UpdateSelectedItems(toAdd, toRemove);
            }
        }
    }

    // called by SelectedItemsCollection after every change event
    internal void FinishSelectedItemsChange()
    {
        // if we've deferred an inner change, do it now
        var changeInfo = ChangeInfoField.GetValue(this);
        if (changeInfo != null)
        {
            // make sure the selection change is active
            var inSelectionChange = SelectionChange.IsActive;

            if (!inSelectionChange) SelectionChange.Begin();

            UpdateSelectedItems(changeInfo.ToAdd, changeInfo.ToRemove);

            if (!inSelectionChange) SelectionChange.End();
        }
    }

    private void UpdateSelectedItems(InternalSelectedItemsStorage toAdd, InternalSelectedItemsStorage toRemove)
    {
        Debug.Assert(SelectionChange.IsActive, "SelectionChange.IsActive should be true");
        var userSelectedItems = SelectedItemsImpl;

        ChangeInfoField.ClearValue(this);

        // Do the adds first, to avoid a transient empty state
        for (var i = 0; i < toAdd.Count; ++i) userSelectedItems.Add(toAdd[i].Item);

        // Now do the removals in reverse order, so that the indices we saved are valid
        for (var i = toRemove.Count - 1; i >= 0; --i) userSelectedItems.RemoveAt(~toRemove[i].Index);
    }

    // called by SelectionChanger
    internal void UpdatePublicSelectionProperties()
    {
        var entry = GetValueEntry(
            LookupEntry(SelectedIndexProperty.GlobalIndex),
            SelectedIndexProperty,
            null,
            RequestFlags.DeferredReferences);

        if (!entry.IsDeferredReference)
        {
            // these are important checks to make before calling SetValue -- they
            // ensure that we are not going to clobber a coerced value
            var selectedIndex = (int)entry.Value;
            if (selectedIndex > Items.Count - 1
                || (selectedIndex == -1 && _selectedItems.Count > 0)
                || (selectedIndex > -1
                    && (_selectedItems.Count == 0 || selectedIndex != _selectedItems[0].Index)))
                // Use a DeferredSelectedIndexReference instead of calculating the new
                // value now for better performance.  Most of the time no
                // one cares what the new is, and calculating InternalSelectedIndex
                // be expensive because of the Items.IndexOf call
                SetCurrentDeferredValue(SelectedIndexProperty, new DeferredSelectedIndexReference(this));
        }

        if (SelectedItem != InternalSelectedItem)
            try
            {
                // We know that InternalSelectedItem is a correct value for SelectedItemProperty and
                // should skip the coerce callback because it is expensive to call IndexOf and Contains
                SkipCoerceSelectedItemCheck = true;
                SetCurrentValueInternal(SelectedItemProperty, InternalSelectedItem);
            }
            finally
            {
                SkipCoerceSelectedItemCheck = false;
            }

        if (_selectedItems.Count > 0)
            // an item has been selected, so turn off the delayed
            // selection by SelectedValue (bug 452619)
            _cacheValid[(int)CacheBits.SelectedValueWaitsForItems] = false;

        if (!_cacheValid[(int)CacheBits.SelectedValueDrivesSelection] &&
            !_cacheValid[(int)CacheBits.SelectedValueWaitsForItems])
        {
            var desiredSelectedValue = InternalSelectedValue;
            if (desiredSelectedValue == DependencyProperty.UnsetValue) desiredSelectedValue = null;

            if (!Equals(SelectedValue, desiredSelectedValue))
                SetCurrentValueInternal(SelectedValueProperty, desiredSelectedValue);
        }

        UpdateSelectedItems();
    }

    private void InvokeSelectionChanged(List<ItemInfo> unselectedInfos, List<ItemInfo> selectedInfos)
    {
        SelectionChangedEventArgs selectionChanged = new(unselectedInfos, selectedInfos)
        {
            Source = this
        };

        OnSelectionChanged(selectionChanged);
    }

    private bool InfoGetIsSelected(ItemInfo info)
    {
        var container = info.Container;
        if (container != null) return (bool)container.GetValue(IsSelectedProperty);

        // In the case where the elements added *are* the containers, read it off the item could work too
        // once we are able to force generation, we shouldn't have to do this
        if (IsItemItsOwnContainerOverride(info.Item))
            if (info.Item is DependencyObject element)
                return (bool)element.GetValue(IsSelectedProperty);

        return false;
    }

    private void ItemSetIsSelected(ItemInfo info, bool value)
    {
        if (info == null) return;

        var container = info.Container;

        if (container != null && container != ItemInfo.RemovedContainer)
        {
            // First check that the value is different and then set it.
            if (GetIsSelected(container) != value)
                container.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.Box(value));
        }
        else
        {
            // In the case where the elements added *are* the containers, set it on the item instead of doing nothing
            // once we are able to force generation, we shouldn't have to do this
            var item = info.Item;
            if (IsItemItsOwnContainerOverride(item))
                if (item is DependencyObject element)
                    if (GetIsSelected(element) != value)
                        element.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.Box(value));
        }
    }

    internal static bool ItemGetIsSelectable(object item)
    {
        if (item != null) return item is not Separator;

        return false;
    }

    internal static bool UiGetIsSelectable(DependencyObject o)
    {
        if (o != null)
        {
            if (!ItemGetIsSelectable(o)) return false;

            // Check the data item
            var itemsControl = ItemsControlFromItemContainer(o);
            if (itemsControl != null)
            {
                var data = itemsControl.ItemContainerGenerator.ItemFromContainer(o);
                if (data != o) return ItemGetIsSelectable(data);

                return true;
            }
        }

        return false;
    }

    private static void OnSelected(object sender, RoutedEventArgs e)
    {
        ((Selector)sender).NotifyIsSelectedChanged(e.OriginalSource as FrameworkElement, true, e);
    }

    private static void OnUnselected(object sender, RoutedEventArgs e)
    {
        ((Selector)sender).NotifyIsSelectedChanged(e.OriginalSource as FrameworkElement, false, e);
    }

    internal void NotifyIsSelectedChanged(FrameworkElement container, bool selected, RoutedEventArgs e)
    {
        // The selectionchanged event will fire at the end of the selection change.
        // We are here because this change was requested within the SelectionChange.
        // If there isn't a selection change going on now, we should do a SelectionChange.
        if (SelectionChange.IsActive || container == _clearingContainer)
        {
            // We cause this property to change, so mark it as handled
            e.Handled = true;
        }
        else
        {
            if (container != null)
            {
                var item = GetItemOrContainerFromContainer(container);
                if (item != DependencyProperty.UnsetValue)
                {
                    SetSelectedHelper(item, container, selected);
                    e.Handled = true;
                }
            }
        }
    }

    // use the first item to decide whether items support hashing correctly.
    // Reset the algorithm used by _selectedItems accordingly.
    private void ResetSelectedItemsAlgorithm()
    {
        if (!Items.IsEmpty) _selectedItems.UsesItemHashCodes = Items.CollectionView.HasReliableHashCodes();
    }

    // Locate the selected items - i.e. assign an index to each ItemInfo in _selectedItems.
    // (This is called after a Reset event from the Items collection.)
    // If the caller provides a list, fill it with ranges describing the selection;
    // each range has the form <offset, length>.
    // Optionally remove from _selectedItems any entry for which no index can be found
    internal void LocateSelectedItems(List<Tuple<int, int>> ranges = null, bool deselectMissingItems = false)
    {
        List<int> knownIndices = new(_selectedItems.Count);
        var unknownCount = 0;
        int knownCount;

        // Step 1.  Find the known indices.
        foreach (var info in _selectedItems)
            if (info.Index < 0)
                ++unknownCount;
            else
                knownIndices.Add(info.Index);

        // sort the list, and remember its size.   We'll be adding more to the
        // list, but we only need to search up to its current size.
        knownCount = knownIndices.Count;
        knownIndices.Sort();

        // Step 2. Walk through the Items collection, to fill in the unknown indices.
        ItemInfo key = new(null, ItemInfo.KeyContainer);
        for (var i = 0; unknownCount > 0 && i < Items.Count; ++i)
        {
            // skip items whose index is already known
            if (knownIndices.BinarySearch(0, knownCount, i, null) >= 0) continue;

            // see if the current item appears in _selectedItems
            key.Reset(Items[i]);
            key.Index = i;
            var info = _selectedItems.FindMatch(key);

            if (info != null)
            {
                // record the match
                info.Index = i;
                knownIndices.Add(i);
                --unknownCount;
            }
        }

        // Step 3. Report the selection as a list of ranges
        if (ranges != null)
        {
            ranges.Clear();
            knownIndices.Sort();
            knownIndices.Add(-1); // sentinel, to emit the last range
            int startRange = -1, endRange = -2;

            foreach (var index in knownIndices)
                if (index == endRange + 1)
                {
                    // extend the current range
                    endRange = index;
                }
                else
                {
                    // emit the current range
                    if (startRange >= 0) ranges.Add(new Tuple<int, int>(startRange, endRange - startRange + 1));

                    // start a new range
                    startRange = endRange = index;
                }
        }

        // Step 4.  Remove missing items from _selectedItems
        if (deselectMissingItems)
        {
            // Note: This is currently only called from SelectionChanger where SC.IsActive will be true.
            // If this is ever called from another location, ensure that SC.IsActive is true.
            Debug.Assert(SelectionChange.IsActive, "SelectionChange.IsActive should be true");

            foreach (var info in _selectedItems)
                if (info.Index < 0)
                {
                    // we want to remove this ItemInfo from the selection,
                    // even if it refers to the same item as another selected ItemInfo
                    // (which can happen when SelectedItems contains duplicates).
                    // Thus we want it to compare as unequal to any ItemInfo
                    // except itself;  marking it Removed does exactly that.
                    info.Container = ItemInfo.RemovedContainer;
                    SelectionChange.Unselect(info);
                }
        }
    }

    [Flags]
    private enum CacheBits
    {
        // This flag is true while syncing the selection and the currency.  It
        // is used to avoid reentrancy:  e.g. when the currency changes we want
        // to change the selection accordingly, but that selection change should
        // not try to change currency.
        SyncingSelectionAndCurrency = 0x00000001,
        CanSelectMultiple = 0x00000002,
        IsSynchronizedWithCurrentItem = 0x00000004,
        SkipCoerceSelectedItemCheck = 0x00000008,
        SelectedValueDrivesSelection = 0x00000010,
        SelectedValueWaitsForItems = 0x00000020,
        NewContainersArePending = 0x00000040
    }


    internal class SelectionChanger
    {
        internal SelectionChanger(Selector s)
        {
            _owner = s;
            IsActive = false;
            _toSelect = new InternalSelectedItemsStorage(1, MatchUnresolvedEqualityComparer);
            _toUnselect = new InternalSelectedItemsStorage(1, MatchUnresolvedEqualityComparer);
            _toDeferSelect = new InternalSelectedItemsStorage(1, MatchUnresolvedEqualityComparer);
        }

        internal bool IsActive { get; private set; }

        internal void Begin()
        {
            Debug.Assert(_owner.CheckAccess());
            Debug.Assert(!IsActive, SR.SelectionChangeActive);

            IsActive = true;
            _toSelect.Clear();
            _toUnselect.Clear();
        }

        internal void End()
        {
            Debug.Assert(_owner.CheckAccess());
            Debug.Assert(IsActive, "There must be a selection change active when you call SelectionChange.End()");

            List<ItemInfo> unselected = new();
            List<ItemInfo> selected = new();

            // We might have been asked to make changes that will put us in an invalid state.  Correct for this.
            try
            {
                ApplyCanSelectMultiple();

                CreateDeltaSelectionChange(unselected, selected);

                _owner.UpdatePublicSelectionProperties();
            }
            finally
            {
                // End the selection change -- IsActive will be false after this
                Cleanup();
            }

            // only raise the event if there were actually any changes applied
            if (unselected.Count > 0 || selected.Count > 0)
            {
                // see bug 1459509: update Current AFTER selection change and before raising event
                if (_owner.IsSynchronizedWithCurrentItemPrivate)
                    _owner.SetCurrentToSelected();
                _owner.InvokeSelectionChanged(unselected, selected);
            }
        }

        private void ApplyCanSelectMultiple()
        {
            if (!_owner.CanSelectMultiple)
            {
                Debug.Assert(_toSelect.Count <= 1, "_toSelect.Count was > 1");

                if (_toSelect.Count == 1) // this is all that should be selected, unselect _selectedItems
                {
                    _toUnselect = new InternalSelectedItemsStorage(_owner._selectedItems);
                }
                else // _toSelect.Count == 0, and unselect all but one of _selectedItems
                {
                    // This is when CanSelectMultiple changes from true to false.
                    if (_owner._selectedItems.Count > 1 && _owner._selectedItems.Count != _toUnselect.Count + 1)
                    {
                        // they didn't deselect enough; force deselection
                        var selectedItem = _owner._selectedItems[0];

                        _toUnselect.Clear();
                        foreach (var info in _owner._selectedItems)
                            if (info != selectedItem)
                                _toUnselect.Add(info);
                    }
                }
            }
        }

        private void CreateDeltaSelectionChange(List<ItemInfo> unselectedItems, List<ItemInfo> selectedItems)
        {
            for (var i = 0; i < _toDeferSelect.Count; i++)
            {
                var info = _toDeferSelect[i];
                // If defered selected item exists in Items - move it to _toSelect
                if (_owner.Items.Contains(info.Item))
                {
                    _toSelect.Add(info);
                    _toDeferSelect.Remove(info);
                    i--;
                }
            }

            if (_toUnselect.Count > 0 || _toSelect.Count > 0)
            {
                // Step 1:  process the items to be unselected
                // 1a:  handle the resolved items first.
                using (_owner._selectedItems.DeferRemove())
                {
                    if (_toUnselect.ResolvedCount > 0)
                        foreach (var info in _toUnselect)
                            if (info.IsResolved)
                            {
                                _owner.ItemSetIsSelected(info, false);
                                if (_owner._selectedItems.Remove(info)) unselectedItems.Add(info);
                            }

                    // 1b: handle unresolved items second, so they don't steal items
                    // from _selectedItems that belong to resolved items
                    if (_toUnselect.UnresolvedCount > 0)
                        foreach (var info in _toUnselect)
                            if (!info.IsResolved)
                            {
                                var match = _owner._selectedItems.FindMatch(ItemInfo.Key(info));
                                if (match != null)
                                {
                                    _owner.ItemSetIsSelected(match, false);
                                    _owner._selectedItems.Remove(match);
                                    unselectedItems.Add(match);
                                }
                            }
                }

                // Step 2:  process items to be selected
                using (_toSelect.DeferRemove())
                {
                    // 2a: handle the resolved items first
                    if (_toSelect.ResolvedCount > 0)
                    {
                        var toRemove = _toSelect.UnresolvedCount > 0
                            ? new List<ItemInfo>()
                            : null;

                        foreach (var info in _toSelect)
                            if (info.IsResolved)
                            {
                                _owner.ItemSetIsSelected(info, true);
                                if (!_owner._selectedItems.Contains(info))
                                {
                                    _owner._selectedItems.Add(info);
                                    selectedItems.Add(info);
                                }

                                toRemove?.Add(info);
                            }

                        // remove the resolved items from _toSelect, so that
                        // it contains only unresolved items for step 2b
                        if (toRemove != null)
                            foreach (var info in toRemove)
                                _toSelect.Remove(info);
                    }

                    // 2b: handle unresolved items second, so they select different
                    // items than the ones belonging to resolved items
                    //
                    // At this point, _toSelect contains only unresolved items,
                    // each of which should be resolved to an item that is not
                    // already selected.  We do this by iterating through each
                    // item (from Items);  any item that matches something in
                    // _toSelect and is not already selected becomes selected.
                    for (var index = 0; _toSelect.UnresolvedCount > 0 && index < _owner.Items.Count; ++index)
                    {
                        var info = _owner.NewItemInfo(_owner.Items[index], null, index);
                        ItemInfo key = new(info.Item, ItemInfo.KeyContainer);
                        if (_toSelect.Contains(key) && !_owner._selectedItems.Contains(info))
                        {
                            _owner.ItemSetIsSelected(info, true);
                            _owner._selectedItems.Add(info);
                            selectedItems.Add(info);
                            _toSelect.Remove(key);
                        }
                    }

                    // after the loop, _toSelect may still contain leftover items.
                    // These are just abandoned;  they correspond to attempts to select
                    // (say) 5 instances of some item when Items only contains 3.
                }
            }
        }

#if never
        private void SynchronizeSelectedIndexToSelectedItem()
        {
            if (_owner._selectedItems.Count == 0)
            {
                _owner.SelectedIndex = -1;
            }
            else
            {
                object selectedItem = _owner.SelectedItem;
                object firstSelection = _owner._selectedItems[0];

                // This check is only just to slightly improve perf by checking if it's in selected items before doing a reverse lookup
                if (selectedItem == null || firstSelection != selectedItem)
                {
                    _owner.SelectedIndex = _owner.Items.IndexOf(firstSelection);
                }
            }
        }
#endif

        internal bool Select(ItemInfo info, bool assumeInItemsCollection)
        {
            Debug.Assert(_owner.CheckAccess());
            Debug.Assert(IsActive, SR.SelectionChangeNotActive);
            Debug.Assert(info != null, "parameter info should not be null");

            // Disallow selecting !IsSelectable things
            if (!ItemGetIsSelectable(info)) return false;

            // Disallow selecting things not in Items.FlatView
            if (!assumeInItemsCollection)
                if (!_owner.Items.Contains(info.Item))
                {
                    // If user selected item is not in the Items yet - defer the selection
                    if (!_toDeferSelect.Contains(info))
                        _toDeferSelect.Add(info);
                    return false;
                }

            var key = ItemInfo.Key(info);

            // To support Unselect(o) / Select(o) where o is already selected.
            if (_toUnselect.Remove(key)) return true;

            // Ignore if the item is already selected
            if (_owner._selectedItems.Contains(info)) return false;

            // Ignore if the item has already been requested to be selected.
            if (!key.IsKey && _toSelect.Contains(key)) return false;

            // enforce that we only select one thing in the CanSelectMultiple=false case.
            if (!_owner.CanSelectMultiple && _toSelect.Count > 0)
            {
                // If it was the item telling us this, turn around and set IsSelected = false
                // This will basically only happen in a Refresh situation where multiple items in the collection were selected but
                // CanSelectMultiple = false.
                foreach (var item in _toSelect) _owner.ItemSetIsSelected(item, false);
                _toSelect.Clear();
            }

            _toSelect.Add(info);
            return true;
        }

        internal bool Unselect(ItemInfo info)
        {
            Debug.Assert(_owner.CheckAccess());
            Debug.Assert(IsActive, SR.SelectionChangeNotActive);
            Debug.Assert(info != null, "info should not be null");

            var key = ItemInfo.Key(info);

            _toDeferSelect.Remove(info);

            // To support Select(o) / Unselect(o) where o is not already selected.
            if (_toSelect.Remove(key)) return true;

            // Ignore if the item is not already selected
            if (!_owner._selectedItems.Contains(key)) return false;

            // Ignore if the item has already been queued for unselection.
            if (_toUnselect.Contains(info)) return false;

            _toUnselect.Add(info);
            return true;
        }

        internal void Validate()
        {
            Begin();
            End();
        }

        internal void Cancel()
        {
            Debug.Assert(_owner.CheckAccess());

            Cleanup();
        }

        internal void CleanupDeferSelection()
        {
            if (_toDeferSelect.Count > 0) _toDeferSelect.Clear();
        }

        internal void Cleanup()
        {
            IsActive = false;
            if (_toSelect.Count > 0) _toSelect.Clear();
            if (_toUnselect.Count > 0) _toUnselect.Clear();
        }

        internal void SelectJustThisItem(ItemInfo info, bool assumeInItemsCollection)
        {
            Begin();
            CleanupDeferSelection();

            try
            {
                // was this item already in the selection?
                var isSelected = false;

                // go backwards in case a selection is rejected; then they'll still have the same SelectedItem
                for (var i = _owner._selectedItems.Count - 1; i >= 0; i--)
                    if (info != _owner._selectedItems[i])
                        Unselect(_owner._selectedItems[i]);
                    else
                        isSelected = true;

                if (!isSelected && info != null && info.Item != DependencyProperty.UnsetValue)
                    Select(info, assumeInItemsCollection);
            }
            finally
            {
                End();
            }
        }

        private readonly Selector _owner;
        private readonly InternalSelectedItemsStorage _toSelect;
        private InternalSelectedItemsStorage _toUnselect;

        private readonly InternalSelectedItemsStorage
            _toDeferSelect; // Keep the items that cannot be selected because they are not in _owner.Items
    }


    internal class InternalSelectedItemsStorage : IEnumerable<ItemInfo>
    {
        private readonly IEqualityComparer<ItemInfo> _equalityComparer;

        private readonly List<ItemInfo> _list;
        private BatchRemoveHelper _batchRemove;
        private Dictionary<ItemInfo, ItemInfo> _set;

        internal InternalSelectedItemsStorage(int capacity, IEqualityComparer<ItemInfo> equalityComparer)
        {
            _equalityComparer = equalityComparer;
            _list = new List<ItemInfo>(capacity);
            _set = new Dictionary<ItemInfo, ItemInfo>(capacity, equalityComparer);
        }

        internal InternalSelectedItemsStorage(InternalSelectedItemsStorage collection,
            IEqualityComparer<ItemInfo> equalityComparer = null)
        {
            _equalityComparer = equalityComparer ?? collection._equalityComparer;

            _list = new List<ItemInfo>(collection._list);

            if (collection.UsesItemHashCodes)
                _set = new Dictionary<ItemInfo, ItemInfo>(collection._set, _equalityComparer);

            ResolvedCount = collection.ResolvedCount;
            UnresolvedCount = collection.UnresolvedCount;
        }

        public ItemInfo this[int index] => _list[index];

        public int Count => _list.Count;

        public bool RemoveIsDeferred => _batchRemove != null && _batchRemove.IsActive;

        public int ResolvedCount { get; private set; }

        public int UnresolvedCount { get; private set; }

        // If the underlying items don't implement GetHashCode according to
        // guidelines (i.e. if an item's hashcode can change during the item's
        // lifetime) we can't use any hash-based data structures like Dictionary,
        // Hashtable, etc.  The principal offender is DataRowView.  (bug 1583080)
        public bool UsesItemHashCodes
        {
            get => _set != null;
            set
            {
                if (value && _set == null)
                {
                    _set = new Dictionary<ItemInfo, ItemInfo>(_list.Count);
                    for (var i = 0; i < _list.Count; ++i) _set.Add(_list[i], _list[i]);
                }
                else if (!value)
                {
                    _set = null;
                }
            }
        }

        IEnumerator<ItemInfo> IEnumerable<ItemInfo>.GetEnumerator()
        {
            return _list.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _list.GetEnumerator();
        }

        public void Add(object item, DependencyObject container, int index)
        {
            Add(new ItemInfo(item, container, index));
        }

        public void Add(ItemInfo info)
        {
            _set?.Add(info, info);
            _list.Add(info);

            if (info.IsResolved) ++ResolvedCount;
            else ++UnresolvedCount;
        }

        public bool Remove(ItemInfo e)
        {
            var removed = false;
            var isResolved = false;
            if (_set != null)
            {
                if (_set.TryGetValue(e, out var realInfo))
                {
                    removed = true;
                    isResolved = realInfo.IsResolved;
                    _set.Remove(e); // remove from hash table

                    if (RemoveIsDeferred)
                    {
                        // mark as removed - the real removal comes later
                        realInfo.Container = ItemInfo.RemovedContainer;
                        ++_batchRemove.RemovedCount;
                    }
                    else
                    {
                        RemoveFromList(e);
                    }
                }
            }
            else
            {
                removed = RemoveFromList(e);
            }

            if (removed)
            {
                if (isResolved) --ResolvedCount;
                else --UnresolvedCount;
            }

            return removed;
        }

        private bool RemoveFromList(ItemInfo e)
        {
            var removed = false;
            var index = LastIndexInList(e); // removals tend to happen from the end of the list
            if (index >= 0)
            {
                _list.RemoveAt(index);
                removed = true;
            }

            return removed;
        }

        public bool Contains(ItemInfo e)
        {
            if (_set != null) return _set.ContainsKey(e);

            return IndexInList(e) >= 0;
        }

        public void Clear()
        {
            _list.Clear();
            _set?.Clear();

            ResolvedCount = UnresolvedCount = 0;
        }

        // using (storage.DeferRemove()) {...} defers the actual removal
        // of entries from _list until leaving the scope.   At that point,
        // the removal can be done more efficiently.
        public IDisposable DeferRemove()
        {
            _batchRemove ??= new BatchRemoveHelper(this);

            _batchRemove.Enter();
            return _batchRemove;
        }

        // do the actual removal of entries marked as Removed
        private void DoBatchRemove()
        {
            int j = 0, n = _list.Count;

            // copy the surviving entries to the front of the list
            for (var i = 0; i < n; ++i)
            {
                var info = _list[i];
                if (!info.IsRemoved)
                {
                    if (j < i) _list[j] = _list[i];
                    ++j;
                }
            }

            // remove the remaining unneeded entries
            _list.RemoveRange(j, n - j);
        }

        public ItemInfo FindMatch(ItemInfo info)
        {
            ItemInfo result;

            if (_set != null)
            {
                if (!_set.TryGetValue(info, out result)) result = null;
            }
            else
            {
                var index = IndexInList(info);
                result = index < 0 ? null : _list[index];
            }

            return result;
        }

        // like IndexOf, but uses the equality comparer
        private int IndexInList(ItemInfo info)
        {
            return _list.FindIndex(x => { return _equalityComparer.Equals(info, x); });
        }

        // like LastIndexOf, but uses the equality comparer
        private int LastIndexInList(ItemInfo info)
        {
            return _list.FindLastIndex(x => { return _equalityComparer.Equals(info, x); });
        }

        private class BatchRemoveHelper : IDisposable
        {
            private readonly InternalSelectedItemsStorage _owner;
            private int _level;

            public BatchRemoveHelper(InternalSelectedItemsStorage owner)
            {
                _owner = owner;
            }

            public bool IsActive => _level > 0;
            public int RemovedCount { get; set; }

            public void Dispose()
            {
                Leave();
            }

            public void Enter()
            {
                ++_level;
            }

            public void Leave()
            {
                if (_level > 0)
                    if (--_level == 0 && RemovedCount > 0)
                    {
                        _owner.DoBatchRemove();
                        RemovedCount = 0;
                    }
            }
        }
    }


    private class ItemInfoEqualityComparer : IEqualityComparer<ItemInfo>
    {
        private readonly bool _matchUnresolved;

        public ItemInfoEqualityComparer(bool matchUnresolved)
        {
            _matchUnresolved = matchUnresolved;
        }

        bool IEqualityComparer<ItemInfo>.Equals(ItemInfo x, ItemInfo y)
        {
            if (ReferenceEquals(x, y))
                return true;
            return x == null ? y == null : x.Equals(y, _matchUnresolved);
        }

        int IEqualityComparer<ItemInfo>.GetHashCode(ItemInfo x)
        {
            return x.GetHashCode();
        }
    }


    private class ChangeInfo
    {
        public ChangeInfo(InternalSelectedItemsStorage toAdd, InternalSelectedItemsStorage toRemove)
        {
            ToAdd = toAdd;
            ToRemove = toRemove;
        }

        public InternalSelectedItemsStorage ToAdd { get; }
        public InternalSelectedItemsStorage ToRemove { get; }
    }
}