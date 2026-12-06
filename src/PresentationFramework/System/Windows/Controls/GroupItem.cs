// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: GroupItem object - root of the UI subtree generated for a CollectionViewGroup
//
// Specs:       Data Styling.mht
//

using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls;

public class GroupItem : ContentControl, IHierarchicalVirtualizationAndScrollInfo, IContainItemStorage
{
    private const string ExpanderHeaderPartName = "HeaderSite";

    internal static readonly UncommonField<bool> MustDisableVirtualizationField = new();
    internal static readonly UncommonField<bool> InBackgroundLayoutField = new();

    internal static readonly UncommonField<Thickness> DesiredPixelItemsSizeCorrectionFactorField = new();

    internal static readonly UncommonField<HierarchicalVirtualizationConstraints>
        HierarchicalVirtualizationConstraintsField =
            new();

    internal static readonly UncommonField<HierarchicalVirtualizationHeaderDesiredSizes>
        HierarchicalVirtualizationHeaderDesiredSizesField =
            new();

    internal static readonly UncommonField<HierarchicalVirtualizationItemDesiredSizes>
        HierarchicalVirtualizationItemDesiredSizesField =
            new();

    private static readonly DependencyObjectType _dType;


    private FrameworkElement _header;

    static GroupItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GroupItem), new FrameworkPropertyMetadata(typeof(GroupItem)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(GroupItem));

        // GroupItems should not be focusable by default
        FocusableProperty.OverrideMetadata(typeof(GroupItem), new FrameworkPropertyMetadata(false));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(GroupItem),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }


    internal ItemContainerGenerator Generator { get; set; }


    private ItemsControl ParentItemsControl
    {
        get
        {
            DependencyObject parent = this;
            do
            {
                parent = VisualTreeHelper.GetParent(parent);
                if (parent is ItemsControl parentItemsControl) return parentItemsControl;
            } while (parent != null);

            return null;
        }
    }

    internal IContainItemStorage ParentItemStorageProvider
    {
        get
        {
            var parentPanel = VisualTreeHelper.GetParent(this);
            if (parentPanel != null)
            {
                var owner = ItemsControl.GetItemsOwnerInternal(parentPanel);
                return owner as IContainItemStorage;
            }

            return null;
        }
    }

    internal Panel ItemsHost { get; set; }

    private ItemsPresenter ItemsHostPresenter
    {
        get
        {
            if (Expander != null) return Helper.FindTemplatedDescendant<ItemsPresenter>(Expander, Expander);

            return Helper.FindTemplatedDescendant<ItemsPresenter>(this, this);
        }
    }

    internal Expander Expander { get; private set; }

    private FrameworkElement ExpanderHeader
    {
        get
        {
            if (Expander != null) return Expander.GetTemplateChild(ExpanderHeaderPartName) as FrameworkElement;

            return null;
        }
    }

    private FrameworkElement HeaderElement
    {
        get
        {
            FrameworkElement headerElement = null;
            if (_header != null)
                headerElement = _header;
            else if (Expander != null)
                // Look for Expander. We special case for Expander since its a very common usage of grouping.
                headerElement = ExpanderHeader;
            return headerElement;
        }
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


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


    HierarchicalVirtualizationConstraints IHierarchicalVirtualizationAndScrollInfo.Constraints
    {
        get => HierarchicalVirtualizationConstraintsField.GetValue(this);
        set
        {
            if (value.CacheLengthUnit == VirtualizationCacheLengthUnit.Page)
                throw new InvalidOperationException(SR.PageCacheSizeNotAllowed);
            HierarchicalVirtualizationConstraintsField.SetValue(this, value);
        }
    }

    HierarchicalVirtualizationHeaderDesiredSizes IHierarchicalVirtualizationAndScrollInfo.HeaderDesiredSizes
    {
        get
        {
            var headerElement = HeaderElement;
            Size pixelHeaderSize = new();

            if (IsVisible && headerElement != null)
            {
                pixelHeaderSize = headerElement.DesiredSize;
                Helper.ApplyCorrectionFactorToPixelHeaderSize(ParentItemsControl, this, ItemsHost, ref pixelHeaderSize);
            }

            Size logicalHeaderSize = new(DoubleUtil.GreaterThanZero(pixelHeaderSize.Width) ? 1 : 0,
                DoubleUtil.GreaterThanZero(pixelHeaderSize.Height) ? 1 : 0);

            return new HierarchicalVirtualizationHeaderDesiredSizes(logicalHeaderSize, pixelHeaderSize);
        }
    }

    HierarchicalVirtualizationItemDesiredSizes IHierarchicalVirtualizationAndScrollInfo.ItemDesiredSizes
    {
        get => Helper.ApplyCorrectionFactorToItemDesiredSizes(this, ItemsHost);
        set => HierarchicalVirtualizationItemDesiredSizesField.SetValue(this, value);
    }

    Panel IHierarchicalVirtualizationAndScrollInfo.ItemsHost => ItemsHost;

    bool IHierarchicalVirtualizationAndScrollInfo.MustDisableVirtualization
    {
        get => MustDisableVirtualizationField.GetValue(this);
        set => MustDisableVirtualizationField.SetValue(this, value);
    }

    bool IHierarchicalVirtualizationAndScrollInfo.InBackgroundLayout
    {
        get => InBackgroundLayoutField.GetValue(this);
        set => InBackgroundLayoutField.SetValue(this, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new GroupItemAutomationPeer(this);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _header = GetTemplateChild("PART_Header") as FrameworkElement;

        // GroupItem is generally re-templated to have an Expander.
        // Look for an Expander and store its Header size.g
        Expander = Helper.FindTemplatedDescendant<Expander>(this, this);

        //
        // ItemValueStorage:  restore saved values for this item onto the new container
        //
        if (Expander != null)
        {
            var itemsControl = ParentItemsControl;
            if (itemsControl != null && VirtualizingPanel.GetIsVirtualizingWhenGrouping(itemsControl))
                Helper.SetItemValuesOnContainer(itemsControl, Expander,
                    itemsControl.ItemContainerGenerator.ItemFromContainer(this));

            Expander.Expanded += OnExpanded;
        }
    }

    private static void OnExpanded(object sender, RoutedEventArgs e)
    {
        if (sender is GroupItem groupItem && groupItem.Expander != null && groupItem.Expander.IsExpanded)
        {
            var itemsControl = groupItem.ParentItemsControl;
            if (itemsControl != null && VirtualizingPanel.GetIsVirtualizing(itemsControl) &&
                VirtualizingPanel.GetVirtualizationMode(itemsControl) == VirtualizationMode.Recycling)
            {
                var itemsHostPresenter = groupItem.ItemsHostPresenter;
                if (itemsHostPresenter != null)
                {
                    // In case a GroupItem that wasn't previously expanded is now
                    // recycled to represent an entity that is expanded, we face a situation
                    // where the ItemsHost isn't connected yet but we do need to synchronously
                    // remeasure the sub tree through the ItemsPresenter leading up to the
                    // ItemsHost panel. If we didnt do this the offsets could get skewed.
                    groupItem.InvalidateMeasure();
                    Helper.InvalidateMeasureOnPath(itemsHostPresenter, groupItem, false /*duringMeasure*/);
                }
            }
        }
    }

    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        base.OnTemplateChangedInternal(oldTemplate, newTemplate);

        Expander?.Expanded -= OnExpanded;
        Expander = null;

        ItemsHost = null;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        arrangeSize = base.ArrangeOverride(arrangeSize);

        Helper.ComputeCorrectionFactor(ParentItemsControl, this, ItemsHost, HeaderElement);

        return arrangeSize;
    }

    internal override string GetPlainText()
    {
        if (Content is CollectionViewGroup cvg && cvg.Name != null) return cvg.Name.ToString();

        return base.GetPlainText();
    }


    internal void PrepareItemContainer(object item, ItemsControl parentItemsControl)
    {
        if (Generator == null)
            return; // user-declared GroupItem - ignore (bug 108423)

        // If a GroupItem is being recycled set back IsItemsHost
        ItemsHost?.IsItemsHost = true;

        var isVirtualizingWhenGrouping = parentItemsControl != null &&
                                         VirtualizingPanel.GetIsVirtualizingWhenGrouping(parentItemsControl);

        // Release any previous containers. Also ensures Items and GroupStyle are hooked up correctly
        if (Generator != null)
        {
            if (!isVirtualizingWhenGrouping)
                Generator.Release();
            else
                Generator.RemoveAllInternal(true /*saveRecycleQueue*/);
        }

        var generator = Generator.Parent;
        var groupStyle = generator.GroupStyle;

        // apply the container style
        var style = groupStyle.ContainerStyle;

        // no ContainerStyle set, try ContainerStyleSelector
        if (style == null)
            if (groupStyle.ContainerStyleSelector != null)
                style = groupStyle.ContainerStyleSelector.SelectStyle(item, this);

        // apply the style, if found
        if (style != null)
        {
            // verify style is appropriate before applying it
            if (!style.TargetType.IsInstanceOfType(this))
                throw new InvalidOperationException(SR.Format(SR.StyleForWrongType, style.TargetType.Name,
                    GetType().Name));

            Style = style;
            WriteInternalFlag2(InternalFlags2.IsStyleSetFromGenerator, true);
        }

        // forward the header template information
        if (ContentIsItem || !HasNonDefaultValue(ContentProperty))
        {
            Content = item;
            ContentIsItem = true;
        }

        if (!HasNonDefaultValue(ContentTemplateProperty))
            ContentTemplate = groupStyle.HeaderTemplate;
        if (!HasNonDefaultValue(ContentTemplateSelectorProperty))
            ContentTemplateSelector = groupStyle.HeaderTemplateSelector;
        if (!HasNonDefaultValue(ContentStringFormatProperty))
            ContentStringFormat = groupStyle.HeaderStringFormat;

        //
        // Clear previously cached items sizes
        //
        Helper.ClearVirtualizingElement(this);

        //
        // ItemValueStorage:  restore saved values for this item onto the new container
        //
        if (isVirtualizingWhenGrouping)
        {
            Helper.SetItemValuesOnContainer(parentItemsControl, this, item);

            if (Expander != null) Helper.SetItemValuesOnContainer(parentItemsControl, Expander, item);
        }
    }

    internal void ClearItemContainer(object item, ItemsControl parentItemsControl)
    {
        if (Generator == null)
            return; // user-declared GroupItem - ignore (bug 108423)

        //
        // ItemValueStorage:  save off values for this container if we're a virtualizing Group.
        //
        if (parentItemsControl != null && VirtualizingPanel.GetIsVirtualizingWhenGrouping(parentItemsControl))
        {
            Helper.StoreItemValues(parentItemsControl, this, item);

            if (Expander != null) Helper.StoreItemValues(parentItemsControl, Expander, item);

            // Tell the panel to clear off all its containers.  This will cause this method to be called
            // recursively down the tree, allowing all descendent data to be stored before we save off
            // the ItemValueStorage DP for this container.

            var vp = ItemsHost as VirtualizingPanel;
            vp?.OnClearChildrenInternal();

            Generator.RemoveAllInternal(true /*saveRecycleQueue*/);
        }
        else
        {
            Generator.Release();
        }

        ClearContentControl(item);
    }
}