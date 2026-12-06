// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Data;

namespace System.Windows.Controls;

public abstract class DataGridBoundColumn : DataGridColumn
{
    public static readonly DependencyProperty ElementStyleProperty =
        DependencyProperty.Register(
            "ElementStyle",
            typeof(Style),
            typeof(DataGridBoundColumn),
            new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty EditingElementStyleProperty =
        DependencyProperty.Register(
            "EditingElementStyle",
            typeof(Style),
            typeof(DataGridBoundColumn),
            new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));


    private BindingBase _binding;

    static DataGridBoundColumn()
    {
        SortMemberPathProperty.OverrideMetadata(typeof(DataGridBoundColumn),
            new FrameworkPropertyMetadata(null, OnCoerceSortMemberPath));
    }

    public virtual BindingBase Binding
    {
        get => _binding;

        set
        {
            if (_binding != value)
            {
                var oldBinding = _binding;
                _binding = value;
                CoerceValue(IsReadOnlyProperty);
                CoerceValue(SortMemberPathProperty);
                OnBindingChanged(oldBinding, _binding);
            }
        }
    }


    public Style ElementStyle
    {
        get => (Style)GetValue(ElementStyleProperty);
        set => SetValue(ElementStyleProperty, value);
    }

    public Style EditingElementStyle
    {
        get => (Style)GetValue(EditingElementStyleProperty);
        set => SetValue(EditingElementStyleProperty, value);
    }


    public override BindingBase ClipboardContentBinding
    {
        get => base.ClipboardContentBinding ?? Binding;

        set => base.ClipboardContentBinding = value;
    }


    private static object OnCoerceSortMemberPath(DependencyObject d, object baseValue)
    {
        var column = (DataGridBoundColumn)d;
        var sortMemberPath = (string)baseValue;

        if (string.IsNullOrEmpty(sortMemberPath))
        {
            var bindingSortMemberPath = DataGridHelper.GetPathFromBinding(column.Binding as Binding);
            if (!string.IsNullOrEmpty(bindingSortMemberPath)) sortMemberPath = bindingSortMemberPath;
        }

        return sortMemberPath;
    }

    protected override bool OnCoerceIsReadOnly(bool baseValue)
    {
        if (DataGridHelper.IsOneWay(_binding)) return true;

        // only call the base if we dont want to force IsReadOnly true
        return base.OnCoerceIsReadOnly(baseValue);
    }

    protected virtual void OnBindingChanged(BindingBase oldBinding, BindingBase newBinding)
    {
        NotifyPropertyChanged(nameof(Binding));
    }

    internal void ApplyBinding(DependencyObject target, DependencyProperty property)
    {
        var binding = Binding;
        if (binding != null)
            BindingOperations.SetBinding(target, property, binding);
        else
            BindingOperations.ClearBinding(target, property);
    }

    internal void ApplyStyle(bool isEditing, bool defaultToElementStyle, FrameworkElement element)
    {
        var style = PickStyle(isEditing, defaultToElementStyle);
        if (style != null) element.Style = style;
    }

    private Style PickStyle(bool isEditing, bool defaultToElementStyle)
    {
        var style = isEditing ? EditingElementStyle : ElementStyle;
        if (isEditing && defaultToElementStyle && style == null) style = ElementStyle;

        return style;
    }


    protected internal override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is DataGridCell cell)
        {
            var isCellEditing = cell.IsEditing;
            if (string.Equals(propertyName, "Binding", StringComparison.Ordinal) ||
                (string.Equals(propertyName, "ElementStyle", StringComparison.Ordinal) && !isCellEditing) ||
                (string.Equals(propertyName, "EditingElementStyle", StringComparison.Ordinal) && isCellEditing))
            {
                cell.BuildVisualTree();
                return;
            }
        }

        base.RefreshCellContent(element, propertyName);
    }
}