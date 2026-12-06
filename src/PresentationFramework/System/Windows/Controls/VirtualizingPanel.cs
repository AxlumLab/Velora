// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;

// IItemContainerGenerator

namespace System.Windows.Controls;

public abstract class VirtualizingPanel : Panel
{
    public static readonly DependencyProperty IsVirtualizingProperty =
        DependencyProperty.RegisterAttached("IsVirtualizing", typeof(bool), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnVirtualizationPropertyChanged));

    public static readonly DependencyProperty VirtualizationModeProperty =
        DependencyProperty.RegisterAttached("VirtualizationMode", typeof(VirtualizationMode), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(VirtualizationMode.Standard, FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnVirtualizationPropertyChanged));

    public static readonly DependencyProperty IsVirtualizingWhenGroupingProperty =
        DependencyProperty.RegisterAttached("IsVirtualizingWhenGrouping", typeof(bool), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnVirtualizationPropertyChanged, CoerceIsVirtualizingWhenGrouping));

    public static readonly DependencyProperty ScrollUnitProperty =
        DependencyProperty.RegisterAttached("ScrollUnit", typeof(ScrollUnit), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(ScrollUnit.Item, FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnVirtualizationPropertyChanged));


    public static readonly DependencyProperty CacheLengthProperty =
        DependencyProperty.RegisterAttached("CacheLength", typeof(VirtualizationCacheLength), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(new VirtualizationCacheLength(1.0),
                FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged),
            ValidateCacheSizeBeforeOrAfterViewport);

    public static readonly DependencyProperty CacheLengthUnitProperty =
        DependencyProperty.RegisterAttached("CacheLengthUnit", typeof(VirtualizationCacheLengthUnit),
            typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(VirtualizationCacheLengthUnit.Page,
                FrameworkPropertyMetadataOptions.AffectsMeasure, OnVirtualizationPropertyChanged));

    public static readonly DependencyProperty IsContainerVirtualizableProperty =
        DependencyProperty.RegisterAttached("IsContainerVirtualizable", typeof(bool), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(true));

    internal static readonly DependencyProperty ShouldCacheContainerSizeProperty =
        DependencyProperty.RegisterAttached("ShouldCacheContainerSize", typeof(bool), typeof(VirtualizingPanel),
            new FrameworkPropertyMetadata(true));

    public bool CanHierarchicallyScrollAndVirtualize => CanHierarchicallyScrollAndVirtualizeCore;

    protected virtual bool CanHierarchicallyScrollAndVirtualizeCore => false;

    public IItemContainerGenerator ItemContainerGenerator => Generator;

    public double GetItemOffset(UIElement child)
    {
        return GetItemOffsetCore(child);
    }

    protected virtual double GetItemOffsetCore(UIElement child)
    {
        return 0;
    }

    public static bool GetIsVirtualizing(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsVirtualizingProperty);
    }

    public static void SetIsVirtualizing(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsVirtualizingProperty, value);
    }

    public static VirtualizationMode GetVirtualizationMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (VirtualizationMode)element.GetValue(VirtualizationModeProperty);
    }

    public static void SetVirtualizationMode(DependencyObject element, VirtualizationMode value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(VirtualizationModeProperty, value);
    }

    public static bool GetIsVirtualizingWhenGrouping(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsVirtualizingWhenGroupingProperty);
    }

    public static void SetIsVirtualizingWhenGrouping(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsVirtualizingWhenGroupingProperty, value);
    }

    public static ScrollUnit GetScrollUnit(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (ScrollUnit)element.GetValue(ScrollUnitProperty);
    }

    public static void SetScrollUnit(DependencyObject element, ScrollUnit value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ScrollUnitProperty, value);
    }

    public static VirtualizationCacheLength GetCacheLength(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (VirtualizationCacheLength)element.GetValue(CacheLengthProperty);
    }

    public static void SetCacheLength(DependencyObject element, VirtualizationCacheLength value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(CacheLengthProperty, value);
    }

    public static VirtualizationCacheLengthUnit GetCacheLengthUnit(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (VirtualizationCacheLengthUnit)element.GetValue(CacheLengthUnitProperty);
    }

    public static void SetCacheLengthUnit(DependencyObject element, VirtualizationCacheLengthUnit value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(CacheLengthUnitProperty, value);
    }

    public static bool GetIsContainerVirtualizable(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsContainerVirtualizableProperty);
    }

    public static void SetIsContainerVirtualizable(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsContainerVirtualizableProperty, value);
    }

    internal static bool GetShouldCacheContainerSize(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        if (VirtualizingStackPanel.IsVSP45Compat) return (bool)element.GetValue(ShouldCacheContainerSizeProperty);

        // this property can cause infinite loops.  Suppose element X sets this
        // to false, so that we don't cache the size of X.  When X leaves
        // the viewport, we will estimate its size using the average container
        // size (that average doesn't include X).  When it returns, we will
        // use the actual size.  This difference can cause infinite re-measure
        // or bad scroll result (scroll to the wrong offset) when X is near
        // the edge of the viewport.
        //
        // The property is only set on the DataGridRow that hosts the
        // NewItemPlaceholder.  The intent was to avoid treating a
        // DataGrid as having non-uniform containers only on account of the
        // NewItem row.   While this helps a common case (a non-grouped
        // DataGrid whose containers are all the same, except the placeholder
        // which is different), it doesn't justify breaking other cases.
        //
        // Ignore the value (always return true).  This fixes the loops and
        // bad scrolls, and only increases perf in the case mentioned above,
        // and even then only memory consumption (hashtable lookup is O(1)),
        // and only proportional to the number of items the user actually
        // scrolls into view.
        return true;
    }

    private static bool ValidateCacheSizeBeforeOrAfterViewport(object value)
    {
        var cacheLength = (VirtualizationCacheLength)value;
        return DoubleUtil.GreaterThanOrClose(cacheLength.CacheBeforeViewport, 0.0) &&
               DoubleUtil.GreaterThanOrClose(cacheLength.CacheAfterViewport, 0.0);
    }

    private static object CoerceIsVirtualizingWhenGrouping(DependencyObject d, object baseValue)
    {
        var isVirtualizing = GetIsVirtualizing(d);
        return isVirtualizing && (bool)baseValue;
    }

    internal static void OnVirtualizationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ItemsControl ic)
        {
            var p = ic.ItemsHost;
            if (p != null)
            {
                p.InvalidateMeasure();
                var itemsPresenter = VisualTreeHelper.GetParent(p) as ItemsPresenter;
                itemsPresenter?.InvalidateMeasure();

                if (d is TreeView)
                {
                    var dp = e.Property;
                    if (dp == VirtualizingStackPanel.IsVirtualizingProperty ||
                        dp == IsVirtualizingWhenGroupingProperty ||
                        dp == VirtualizingStackPanel.VirtualizationModeProperty ||
                        dp == ScrollUnitProperty)
                        VirtualizationPropertyChangePropagationRecursive(ic, p);
                }
            }
        }
    }

    private static void VirtualizationPropertyChangePropagationRecursive(DependencyObject parent, Panel itemsHost)
    {
        var children = itemsHost.InternalChildren;
        var childrenCount = children.Count;
        for (var i = 0; i < childrenCount; i++)
            if (children[i] is IHierarchicalVirtualizationAndScrollInfo virtualizingChild)
            {
                TreeViewItem.IsVirtualizingPropagationHelper(parent, (DependencyObject)virtualizingChild);

                var childItemsHost = virtualizingChild.ItemsHost;
                if (childItemsHost != null)
                    VirtualizationPropertyChangePropagationRecursive((DependencyObject)virtualizingChild,
                        childItemsHost);
            }
    }

    internal override void GenerateChildren()
    {
        // Do nothing. Subclasses will use the exposed generator to generate children.
    }

    protected void AddInternalChild(UIElement child)
    {
        AddInternalChild(InternalChildren, child);
    }

    protected void InsertInternalChild(int index, UIElement child)
    {
        InsertInternalChild(InternalChildren, index, child);
    }

    protected void RemoveInternalChildRange(int index, int range)
    {
        RemoveInternalChildRange(InternalChildren, index, range);
    }

    // This is internal as an optimization for VirtualizingStackPanel (so it doesn't need to re-query InternalChildren repeatedly)
    internal static void AddInternalChild(UIElementCollection children, UIElement child)
    {
        children.AddInternal(child);
    }

    // This is internal as an optimization for VirtualizingStackPanel (so it doesn't need to re-query InternalChildren repeatedly)
    internal static void InsertInternalChild(UIElementCollection children, int index, UIElement child)
    {
        children.InsertInternal(index, child);
    }

    // This is internal as an optimization for VirtualizingStackPanel (so it doesn't need to re-query InternalChildren repeatedly)
    internal static void RemoveInternalChildRange(UIElementCollection children, int index, int range)
    {
        children.RemoveRangeInternal(index, range);
    }


    protected virtual void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
    }

    public bool ShouldItemsChangeAffectLayout(bool areItemChangesLocal, ItemsChangedEventArgs args)
    {
        return ShouldItemsChangeAffectLayoutCore(areItemChangesLocal, args);
    }

    protected virtual bool ShouldItemsChangeAffectLayoutCore(bool areItemChangesLocal, ItemsChangedEventArgs args)
    {
        return true;
    }

    protected virtual void OnClearChildren()
    {
    }

    public void BringIndexIntoViewPublic(int index)
    {
        BringIndexIntoView(index);
    }

    protected internal virtual void BringIndexIntoView(int index)
    {
    }

    // This method returns a bool to indicate if or not the panel layout is affected by this collection change
    internal override bool OnItemsChangedInternal(object sender, ItemsChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
            case NotifyCollectionChangedAction.Remove:
            case NotifyCollectionChangedAction.Replace:
            case NotifyCollectionChangedAction.Move:
                // Don't allow Panel's code to run for add/remove/replace/move
                break;

            default:
                base.OnItemsChangedInternal(sender, args);
                break;
        }

        OnItemsChanged(sender, args);

        return ShouldItemsChangeAffectLayout(true /*areItemChangesLocal*/, args);
    }

    internal override void OnClearChildrenInternal()
    {
        OnClearChildren();
    }
}