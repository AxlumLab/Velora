// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.KnownBoxes;
// DesignerSerializationVisibility
// Helper


namespace System.Windows.Controls;

[StyleTypedProperty(Property = "ColumnHeaderContainerStyle", StyleTargetType = typeof(GridViewColumnHeader))]
[ContentProperty("Columns")]
public class GridView : ViewBase, IAddChild
{
    public static readonly DependencyProperty ColumnCollectionProperty
        = DependencyProperty.RegisterAttached(
            "ColumnCollection",
            typeof(GridViewColumnCollection),
            typeof(GridView));


    public static readonly DependencyProperty ColumnHeaderContainerStyleProperty =
        DependencyProperty.Register(
            "ColumnHeaderContainerStyle",
            typeof(Style),
            typeof(GridView)
        );


    public static readonly DependencyProperty ColumnHeaderTemplateProperty =
        DependencyProperty.Register(
            "ColumnHeaderTemplate",
            typeof(DataTemplate),
            typeof(GridView),
            new FrameworkPropertyMetadata(
                OnColumnHeaderTemplateChanged)
        );


    public static readonly DependencyProperty ColumnHeaderTemplateSelectorProperty =
        DependencyProperty.Register(
            "ColumnHeaderTemplateSelector",
            typeof(DataTemplateSelector),
            typeof(GridView),
            new FrameworkPropertyMetadata(
                OnColumnHeaderTemplateSelectorChanged)
        );


    public static readonly DependencyProperty ColumnHeaderStringFormatProperty =
        DependencyProperty.Register(
            "ColumnHeaderStringFormat",
            typeof(string),
            typeof(GridView)
        );


    public static readonly DependencyProperty AllowsColumnReorderProperty =
        DependencyProperty.Register(
            "AllowsColumnReorder",
            typeof(bool),
            typeof(GridView),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox /* default value */
            )
        );


    public static readonly DependencyProperty ColumnHeaderContextMenuProperty =
        DependencyProperty.Register(
            "ColumnHeaderContextMenu",
            typeof(ContextMenu),
            typeof(GridView)
        );


    public static readonly DependencyProperty ColumnHeaderToolTipProperty =
        DependencyProperty.Register(
            "ColumnHeaderToolTip",
            typeof(object),
            typeof(GridView)
        );


    private GridViewColumnCollection _columns;


    // For all the DPs on GridView, null is treated as unset,
    // because it's impossible to distinguish null and unset.
    // Change a property between null and unset, PropertyChangedCallback will not be called.


    public static ResourceKey GridViewScrollViewerStyleKey => SystemResourceKey.GridViewScrollViewerStyleKey;

    public static ResourceKey GridViewStyleKey => SystemResourceKey.GridViewStyleKey;

    public static ResourceKey GridViewItemContainerStyleKey => SystemResourceKey.GridViewItemContainerStyleKey;


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public GridViewColumnCollection Columns
    {
        get
        {
            _columns ??= new GridViewColumnCollection
            {
                // Give the collection a back-link, this is used for the inheritance context
                Owner = this,
                InViewMode = true
            };

            return _columns;
        }
    }

    public Style ColumnHeaderContainerStyle
    {
        get => (Style)GetValue(ColumnHeaderContainerStyleProperty);
        set => SetValue(ColumnHeaderContainerStyleProperty, value);
    }


    public DataTemplate ColumnHeaderTemplate
    {
        get => (DataTemplate)GetValue(ColumnHeaderTemplateProperty);
        set => SetValue(ColumnHeaderTemplateProperty, value);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector ColumnHeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(ColumnHeaderTemplateSelectorProperty);
        set => SetValue(ColumnHeaderTemplateSelectorProperty, value);
    }


    public string ColumnHeaderStringFormat
    {
        get => (string)GetValue(ColumnHeaderStringFormatProperty);
        set => SetValue(ColumnHeaderStringFormatProperty, value);
    }

    public bool AllowsColumnReorder
    {
        get => (bool)GetValue(AllowsColumnReorderProperty);
        set => SetValue(AllowsColumnReorderProperty, value);
    }

    public ContextMenu ColumnHeaderContextMenu
    {
        get => (ContextMenu)GetValue(ColumnHeaderContextMenuProperty);
        set => SetValue(ColumnHeaderContextMenuProperty, value);
    }

    public object ColumnHeaderToolTip
    {
        get => GetValue(ColumnHeaderToolTipProperty);
        set => SetValue(ColumnHeaderToolTipProperty, value);
    }


    protected internal override object DefaultStyleKey => GridViewStyleKey;

    protected internal override object ItemContainerDefaultStyleKey => GridViewItemContainerStyleKey;


    internal GridViewHeaderRowPresenter HeaderRowPresenter { get; set; }


    void IAddChild.AddChild(object column)
    {
        AddChild(column);
    }

    void IAddChild.AddText(string text)
    {
        AddText(text);
    }

    protected virtual void AddChild(object column)
    {
        if (column is GridViewColumn c)
            Columns.Add(c);
        else
            throw new InvalidOperationException(SR.ListView_IllegalChildrenType);
    }

    protected virtual void AddText(string text)
    {
        AddChild(text);
    }

    public override string ToString()
    {
        return SR.Format(SR.ToStringFormatString_GridView, GetType(), Columns.Count);
    }

    protected internal override IViewAutomationPeer GetAutomationPeer(ListView parent)
    {
        return new GridViewAutomationPeer(this, parent);
    }


    public static GridViewColumnCollection GetColumnCollection(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (GridViewColumnCollection)element.GetValue(ColumnCollectionProperty);
    }

    public static void SetColumnCollection(DependencyObject element, GridViewColumnCollection collection)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ColumnCollectionProperty, collection);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool ShouldSerializeColumnCollection(DependencyObject obj)
    {
        if (obj is ListViewItem listViewItem)
            if (listViewItem.ParentSelector is ListView listView)
                if (listView.View is GridView gridView)
                {
                    // if GridViewColumnCollection attached on ListViewItem is Details.Columns, it should't be serialized.
                    var localValue = listViewItem.ReadLocalValue(ColumnCollectionProperty) as GridViewColumnCollection;
                    return localValue != gridView.Columns;
                }

        return true;
    }

    private static void OnColumnHeaderTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (GridView)d;

        // Check to prevent Template and TemplateSelector at the same time
        Helper.CheckTemplateAndTemplateSelector("GridViewColumnHeader", ColumnHeaderTemplateProperty,
            ColumnHeaderTemplateSelectorProperty, dv);
    }

    private static void OnColumnHeaderTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dv = (GridView)d;

        // Check to prevent Template and TemplateSelector at the same time
        Helper.CheckTemplateAndTemplateSelector("GridViewColumnHeader", ColumnHeaderTemplateProperty,
            ColumnHeaderTemplateSelectorProperty, dv);
    }


    protected internal override void PrepareItem(ListViewItem item)
    {
        base.PrepareItem(item);

        // attach GridViewColumnCollection to ListViewItem.
        SetColumnCollection(item, _columns);
    }

    protected internal override void ClearItem(ListViewItem item)
    {
        item.ClearValue(ColumnCollectionProperty);

        base.ClearItem(item);
    }


    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);

        if (_columns != null)
            foreach (var column in _columns)
                column.OnInheritanceContextChanged(args);
    }

    // Propagate theme changes to contained headers
    internal override void OnThemeChanged()
    {
        if (_columns != null)
            for (var i = 0; i < _columns.Count; i++)
                _columns[i].OnThemeChanged();
    }
}