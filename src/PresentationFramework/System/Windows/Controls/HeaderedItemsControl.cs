// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

[DefaultProperty("Header")]
[Localizability(LocalizationCategory.Menu)]
public class HeaderedItemsControl : ItemsControl
{
    [CommonDependencyProperty] public static readonly DependencyProperty HeaderProperty =
        HeaderedContentControl.HeaderProperty.AddOwner(
            typeof(HeaderedItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderChanged));

    private static readonly DependencyPropertyKey HasHeaderPropertyKey =
        HeaderedContentControl.HasHeaderPropertyKey;

    [CommonDependencyProperty] public static readonly DependencyProperty HasHeaderProperty =
        HeaderedContentControl.HasHeaderProperty.AddOwner(typeof(HeaderedItemsControl));

    [CommonDependencyProperty] public static readonly DependencyProperty HeaderTemplateProperty =
        HeaderedContentControl.HeaderTemplateProperty.AddOwner(
            typeof(HeaderedItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderTemplateChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        HeaderedContentControl.HeaderTemplateSelectorProperty.AddOwner(
            typeof(HeaderedItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderTemplateSelectorChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(
            "HeaderStringFormat",
            typeof(string),
            typeof(HeaderedItemsControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderStringFormatChanged));


    [Bindable(true)]
    [CustomCategory("Content")]
    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    [Bindable(false)] [Browsable(false)] public bool HasHeader => (bool)GetValue(HasHeaderProperty);

    [Bindable(true)]
    [CustomCategory("Content")]
    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }


    [Bindable(true)]
    [CustomCategory("Content")]
    public string HeaderStringFormat
    {
        get => (string)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            var header = Header;

            if (ReadControlFlag(ControlBoolFlags.HeaderIsNotLogical) || header == null) return base.LogicalChildren;

            return new HeaderedItemsModelTreeEnumerator(this, base.LogicalChildren, header);
        }
    }

    // return true if the Header is a data item
    private bool HeaderIsItem
    {
        get => ReadControlFlag(ControlBoolFlags.HeaderIsItem);
        set => WriteControlFlag(ControlBoolFlags.HeaderIsItem, value);
    }

    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedItemsControl)d;

        ctrl.SetValue(HasHeaderPropertyKey, e.NewValue != null ? BooleanBoxes.TrueBox : BooleanBoxes.FalseBox);
        ctrl.OnHeaderChanged(e.OldValue, e.NewValue);
    }

    protected virtual void OnHeaderChanged(object oldHeader, object newHeader)
    {
        // if Header should not be treated as a logical child, there's
        // nothing to do
        if (!IsHeaderLogical())
            return;

        RemoveLogicalChild(oldHeader);
        AddLogicalChild(newHeader);
    }

    private static void OnHeaderTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedItemsControl)d;
        ctrl.OnHeaderTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
    }

    protected virtual void OnHeaderTemplateChanged(DataTemplate oldHeaderTemplate, DataTemplate newHeaderTemplate)
    {
        Helper.CheckTemplateAndTemplateSelector("Header", HeaderTemplateProperty, HeaderTemplateSelectorProperty, this);
    }

    private static void OnHeaderTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedItemsControl)d;
        ctrl.OnHeaderTemplateSelectorChanged((DataTemplateSelector)e.OldValue, (DataTemplateSelector)e.NewValue);
    }

    protected virtual void OnHeaderTemplateSelectorChanged(DataTemplateSelector oldHeaderTemplateSelector,
        DataTemplateSelector newHeaderTemplateSelector)
    {
        Helper.CheckTemplateAndTemplateSelector("Header", HeaderTemplateProperty, HeaderTemplateSelectorProperty, this);
    }

    private static void OnHeaderStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedItemsControl)d;
        ctrl.OnHeaderStringFormatChanged((string)e.OldValue, (string)e.NewValue);
    }

    protected virtual void OnHeaderStringFormatChanged(string oldHeaderStringFormat, string newHeaderStringFormat)
    {
    }


    internal void PrepareHeaderedItemsControl(object item, ItemsControl parentItemsControl)
    {
        var headerIsNotLogical = item != this;
        // don't treat Header as a logical child
        WriteControlFlag(ControlBoolFlags.HeaderIsNotLogical, headerIsNotLogical);

        // copy styles from parent ItemsControl
        PrepareItemsControl(item, parentItemsControl);

        if (headerIsNotLogical)
        {
            if (HeaderIsItem || !HasNonDefaultValue(HeaderProperty))
            {
                Header = item;
                HeaderIsItem = true;
            }

            var itemTemplate = parentItemsControl.ItemTemplate;
            var itemTemplateSelector = parentItemsControl.ItemTemplateSelector;
            var itemStringFormat = parentItemsControl.ItemStringFormat;

            if (itemTemplate != null) SetValue(HeaderTemplateProperty, itemTemplate);
            if (itemTemplateSelector != null) SetValue(HeaderTemplateSelectorProperty, itemTemplateSelector);
            if (itemStringFormat != null &&
                Helper.HasDefaultValue(this, HeaderStringFormatProperty))
                SetValue(HeaderStringFormatProperty, itemStringFormat);

            PrepareHierarchy(item, parentItemsControl);
        }
    }

    internal void ClearHeaderedItemsControl(object item)
    {
        ClearItemsControl(item);

        if (item != this)
            if (HeaderIsItem)
                Header = BindingExpressionBase.DisconnectedItem;
    }

    internal override string GetPlainText()
    {
        return ContentControl.ContentObjectToString(Header);
    }


    public override string ToString()
    {
        var typeText = GetType().ToString();
        var headerText = string.Empty;
        var itemCount = 0;
        var valuesDefined = false;

        // Accessing Header's content may be thread sensitive
        if (CheckAccess())
        {
            headerText = ContentControl.ContentObjectToString(Header);
            // HasItems may be wrong when underlying collection does not notify,
            // but this function should try to return what's consistent with ItemsControl state.
            itemCount = HasItems ? Items.Count : 0;
            valuesDefined = true;
        }
        else
        {
            //Not on dispatcher, try posting to the dispatcher with 20ms timeout
            Dispatcher.Invoke(DispatcherPriority.Send, new TimeSpan(0, 0, 0, 0, 20), new DispatcherOperationCallback(
                delegate
                {
                    headerText = ContentControl.ContentObjectToString(Header);
                    // HasItems may be wrong when underlying collection does not notify,
                    // but this function should try to return what's consistent with ItemsControl state.
                    itemCount = HasItems ? Items.Count : 0;
                    valuesDefined = true;
                    return null;
                }), null);
        }

        // If header and items count are defined
        if (valuesDefined)
            return SR.Format(SR.ToStringFormatString_HeaderedItemsControl, typeText, headerText, itemCount);

        // Not able to access the dispatcher
        return typeText;
    }


    // As a convenience for hierarchical data, get the header template and
    // if it's a HierarchicalDataTemplate, set the ItemsSource, ItemTemplate,
    // ItemTemplateSelector, and ItemStringFormat properties from the template.
    private void PrepareHierarchy(object item, ItemsControl parentItemsControl)
    {
        // get the effective header template
        var headerTemplate = HeaderTemplate;

        if (headerTemplate == null)
        {
            var selector = HeaderTemplateSelector;
            if (selector != null) headerTemplate = selector.SelectTemplate(item, this);

            headerTemplate ??= (DataTemplate)FindTemplateResourceInternal(this, item, typeof(DataTemplate));
        }

        // if the effective template is a HierarchicalDataTemplate, forward
        // the special properties
        if (headerTemplate is HierarchicalDataTemplate hTemplate)
        {
            var templateMatches = ItemTemplate == parentItemsControl.ItemTemplate;
            var containerStyleMatches = ItemContainerStyle == parentItemsControl.ItemContainerStyle;

            if (hTemplate.ItemsSource != null && !HasNonDefaultValue(ItemsSourceProperty))
                SetBinding(ItemsSourceProperty, hTemplate.ItemsSource);

            if (hTemplate.IsItemStringFormatSet && ItemStringFormat == parentItemsControl.ItemStringFormat)
            {
                // if the HDT defines a string format, turn off the
                // forwarding of ItemTemplate[Selector] (which would get in the way).
                ClearValue(ItemTemplateProperty);
                ClearValue(ItemTemplateSelectorProperty);

                // forward the HDT's string format
                ClearValue(ItemStringFormatProperty);
                var setItemStringFormat = hTemplate.ItemStringFormat != null;
                if (setItemStringFormat) ItemStringFormat = hTemplate.ItemStringFormat;
            }

            if (hTemplate.IsItemTemplateSelectorSet && ItemTemplateSelector == parentItemsControl.ItemTemplateSelector)
            {
                // if the HDT defines a template selector, turn off the
                // forwarding of ItemTemplate (which would get in the way).
                ClearValue(ItemTemplateProperty);

                // forward the HDT's template selector
                ClearValue(ItemTemplateSelectorProperty);
                var setItemTemplateSelector = hTemplate.ItemTemplateSelector != null;
                if (setItemTemplateSelector) ItemTemplateSelector = hTemplate.ItemTemplateSelector;
            }

            if (hTemplate.IsItemTemplateSet && templateMatches)
            {
                // forward the HDT's template
                ClearValue(ItemTemplateProperty);
                var setItemTemplate = hTemplate.ItemTemplate != null;
                if (setItemTemplate) ItemTemplate = hTemplate.ItemTemplate;
            }

            if (hTemplate.IsItemContainerStyleSelectorSet &&
                ItemContainerStyleSelector == parentItemsControl.ItemContainerStyleSelector)
            {
                // if the HDT defines a container-style selector, turn off the
                // forwarding of ItemContainerStyle (which would get in the way).
                ClearValue(ItemContainerStyleProperty);

                // forward the HDT's container-style selector
                ClearValue(ItemContainerStyleSelectorProperty);
                var setItemContainerStyleSelector = hTemplate.ItemContainerStyleSelector != null;
                if (setItemContainerStyleSelector) ItemContainerStyleSelector = hTemplate.ItemContainerStyleSelector;
            }

            if (hTemplate.IsItemContainerStyleSet && containerStyleMatches)
            {
                // forward the HDT's container style
                ClearValue(ItemContainerStyleProperty);
                var setItemContainerStyle = hTemplate.ItemContainerStyle != null;
                if (setItemContainerStyle) ItemContainerStyle = hTemplate.ItemContainerStyle;
            }

            if (hTemplate.IsAlternationCountSet && AlternationCount == parentItemsControl.AlternationCount)
            {
                // forward the HDT's alternation count
                ClearValue(AlternationCountProperty);
                var setAlternationCount = true;
                if (setAlternationCount) AlternationCount = hTemplate.AlternationCount;
            }

            if (hTemplate.IsItemBindingGroupSet && ItemBindingGroup == parentItemsControl.ItemBindingGroup)
            {
                // forward the HDT's ItemBindingGroup
                ClearValue(ItemBindingGroupProperty);
                var setItemBindingGroup = hTemplate.ItemBindingGroup != null;
                if (setItemBindingGroup) ItemBindingGroup = hTemplate.ItemBindingGroup;
            }
        }
    }

    // return true if the dp is bound via the given Binding
    private bool IsBound(DependencyProperty dp, Binding binding)
    {
        BindingExpressionBase bindExpr = BindingOperations.GetBindingExpression(this, dp);
        return bindExpr != null && bindExpr.ParentBindingBase == binding;
    }

    // return true if the Header should be a logical child
    private bool IsHeaderLogical()
    {
        // use cached result, if available
        if (ReadControlFlag(ControlBoolFlags.HeaderIsNotLogical))
            return false;

        // if Header property is data-bound, it should not be logical
        if (BindingOperations.IsDataBound(this, HeaderProperty))
        {
            WriteControlFlag(ControlBoolFlags.HeaderIsNotLogical, true);
            return false;
        }

        // otherwise, Header is logical
        return true;
    }
}