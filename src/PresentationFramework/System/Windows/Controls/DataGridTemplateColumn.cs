// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Data;

namespace System.Windows.Controls;

public class DataGridTemplateColumn : DataGridColumn
{
    public static readonly DependencyProperty CellTemplateProperty = DependencyProperty.Register(
        "CellTemplate",
        typeof(DataTemplate),
        typeof(DataGridTemplateColumn),
        new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty CellTemplateSelectorProperty = DependencyProperty.Register(
        "CellTemplateSelector",
        typeof(DataTemplateSelector),
        typeof(DataGridTemplateColumn),
        new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty CellEditingTemplateProperty = DependencyProperty.Register(
        "CellEditingTemplate",
        typeof(DataTemplate),
        typeof(DataGridTemplateColumn),
        new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty CellEditingTemplateSelectorProperty = DependencyProperty.Register(
        "CellEditingTemplateSelector",
        typeof(DataTemplateSelector),
        typeof(DataGridTemplateColumn),
        new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));

    static DataGridTemplateColumn()
    {
        CanUserSortProperty.OverrideMetadata(
            typeof(DataGridTemplateColumn),
            new FrameworkPropertyMetadata(null, OnCoerceTemplateColumnCanUserSort));
        SortMemberPathProperty.OverrideMetadata(
            typeof(DataGridTemplateColumn),
            new FrameworkPropertyMetadata(OnTemplateColumnSortMemberPathChanged));
    }


    public DataTemplate CellTemplate
    {
        get => (DataTemplate)GetValue(CellTemplateProperty);
        set => SetValue(CellTemplateProperty, value);
    }

    public DataTemplateSelector CellTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(CellTemplateSelectorProperty);
        set => SetValue(CellTemplateSelectorProperty, value);
    }

    public DataTemplate CellEditingTemplate
    {
        get => (DataTemplate)GetValue(CellEditingTemplateProperty);
        set => SetValue(CellEditingTemplateProperty, value);
    }

    public DataTemplateSelector CellEditingTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(CellEditingTemplateSelectorProperty);
        set => SetValue(CellEditingTemplateSelectorProperty, value);
    }


    private static void OnTemplateColumnSortMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var column = (DataGridTemplateColumn)d;
        column.CoerceValue(CanUserSortProperty);
    }

    private static object OnCoerceTemplateColumnCanUserSort(DependencyObject d, object baseValue)
    {
        var templateColumn = (DataGridTemplateColumn)d;
        if (string.IsNullOrEmpty(templateColumn.SortMemberPath)) return false;

        return OnCoerceCanUserSort(d, baseValue);
    }

    private void ChooseCellTemplateAndSelector(bool isEditing, out DataTemplate template,
        out DataTemplateSelector templateSelector)
    {
        template = null;
        templateSelector = null;

        if (isEditing)
        {
            template = CellEditingTemplate;
            templateSelector = CellEditingTemplateSelector;
        }

        if (template == null && templateSelector == null)
        {
            template = CellTemplate;
            templateSelector = CellTemplateSelector;
        }
    }


    private FrameworkElement LoadTemplateContent(bool isEditing, object dataItem, DataGridCell cell)
    {
        ChooseCellTemplateAndSelector(isEditing, out var template, out var templateSelector);
        if (template != null || templateSelector != null)
        {
            ContentPresenter contentPresenter = new();
            BindingOperations.SetBinding(contentPresenter, ContentPresenter.ContentProperty, new Binding());
            contentPresenter.ContentTemplate = template;
            contentPresenter.ContentTemplateSelector = templateSelector;
            return contentPresenter;
        }

        return null;
    }

    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        return LoadTemplateContent( /* isEditing = */ false, dataItem, cell);
    }

    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        return LoadTemplateContent( /* isEditing = */ true, dataItem, cell);
    }


    protected internal override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is DataGridCell cell)
        {
            var isCellEditing = cell.IsEditing;

            if ((!isCellEditing &&
                 (string.Equals(propertyName, "CellTemplate", StringComparison.Ordinal) ||
                  string.Equals(propertyName, "CellTemplateSelector", StringComparison.Ordinal))) ||
                (isCellEditing &&
                 (string.Equals(propertyName, "CellEditingTemplate", StringComparison.Ordinal) ||
                  string.Equals(propertyName, "CellEditingTemplateSelector", StringComparison.Ordinal))))
            {
                cell.BuildVisualTree();
                return;
            }
        }

        base.RefreshCellContent(element, propertyName);
    }
}