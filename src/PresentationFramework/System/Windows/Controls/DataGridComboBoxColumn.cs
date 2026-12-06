// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls;

public class DataGridComboBoxColumn : DataGridColumn
{
    public static readonly DependencyProperty ElementStyleProperty =
        DataGridBoundColumn.ElementStyleProperty.AddOwner(typeof(DataGridComboBoxColumn),
            new FrameworkPropertyMetadata(DefaultElementStyle));

    public static readonly DependencyProperty EditingElementStyleProperty =
        DataGridBoundColumn.EditingElementStyleProperty.AddOwner(typeof(DataGridComboBoxColumn),
            new FrameworkPropertyMetadata(DefaultEditingElementStyle));

    public static readonly DependencyProperty ItemsSourceProperty =
        ComboBox.ItemsSourceProperty.AddOwner(typeof(DataGridComboBoxColumn),
            new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty DisplayMemberPathProperty =
        ComboBox.DisplayMemberPathProperty.AddOwner(typeof(DataGridComboBoxColumn),
            new FrameworkPropertyMetadata(string.Empty, NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty SelectedValuePathProperty =
        ComboBox.SelectedValuePathProperty.AddOwner(typeof(DataGridComboBoxColumn),
            new FrameworkPropertyMetadata(string.Empty, NotifyPropertyChangeForRefreshContent));


    private static Style _defaultElementStyle;
    private BindingBase _selectedItemBinding;

    private BindingBase _selectedValueBinding;
    private BindingBase _textBinding;

    static DataGridComboBoxColumn()
    {
        SortMemberPathProperty.OverrideMetadata(typeof(DataGridComboBoxColumn),
            new FrameworkPropertyMetadata(null, OnCoerceSortMemberPath));
    }

    public static ComponentResourceKey TextBlockComboBoxStyleKey =>
        SystemResourceKey.DataGridComboBoxColumnTextBlockComboBoxStyleKey;

    private BindingBase EffectiveBinding
    {
        get
        {
            if (SelectedItemBinding != null) return SelectedItemBinding;

            if (SelectedValueBinding != null) return SelectedValueBinding;

            return TextBinding;
        }
    }

    public virtual BindingBase SelectedValueBinding
    {
        get => _selectedValueBinding;

        set
        {
            if (_selectedValueBinding != value)
            {
                var oldBinding = _selectedValueBinding;
                _selectedValueBinding = value;
                CoerceValue(IsReadOnlyProperty);
                CoerceValue(SortMemberPathProperty);
                OnSelectedValueBindingChanged(oldBinding, _selectedValueBinding);
            }
        }
    }

    public virtual BindingBase SelectedItemBinding
    {
        get => _selectedItemBinding;

        set
        {
            if (_selectedItemBinding != value)
            {
                var oldBinding = _selectedItemBinding;
                _selectedItemBinding = value;
                CoerceValue(IsReadOnlyProperty);
                CoerceValue(SortMemberPathProperty);
                OnSelectedItemBindingChanged(oldBinding, _selectedItemBinding);
            }
        }
    }

    public virtual BindingBase TextBinding
    {
        get => _textBinding;

        set
        {
            if (_textBinding != value)
            {
                var oldBinding = _textBinding;
                _textBinding = value;
                CoerceValue(IsReadOnlyProperty);
                CoerceValue(SortMemberPathProperty);
                OnTextBindingChanged(oldBinding, _textBinding);
            }
        }
    }


    public static Style DefaultElementStyle
    {
        get
        {
            if (_defaultElementStyle == null)
            {
                Style style = new(typeof(ComboBox));

                // Set IsSynchronizedWithCurrentItem to false by default
                style.Setters.Add(new Setter(ComboBox.IsSynchronizedWithCurrentItemProperty, false));

                style.Seal();
                _defaultElementStyle = style;
            }

            return _defaultElementStyle;
        }
    }

    public static Style DefaultEditingElementStyle =>
        // return the same as that of DefaultElementStyle
        DefaultElementStyle;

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
        get => base.ClipboardContentBinding ?? EffectiveBinding;

        set => base.ClipboardContentBinding = value;
    }


    public IEnumerable ItemsSource
    {
        get => (IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public string SelectedValuePath
    {
        get => (string)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }


    private static object OnCoerceSortMemberPath(DependencyObject d, object baseValue)
    {
        var column = (DataGridComboBoxColumn)d;
        var sortMemberPath = (string)baseValue;

        if (string.IsNullOrEmpty(sortMemberPath))
        {
            var bindingSortMemberPath = DataGridHelper.GetPathFromBinding(column.EffectiveBinding as Binding);
            if (!string.IsNullOrEmpty(bindingSortMemberPath)) sortMemberPath = bindingSortMemberPath;
        }

        return sortMemberPath;
    }

    protected override bool OnCoerceIsReadOnly(bool baseValue)
    {
        if (DataGridHelper.IsOneWay(EffectiveBinding)) return true;

        // only call the base if we dont want to force IsReadOnly true
        return base.OnCoerceIsReadOnly(baseValue);
    }

    protected virtual void OnSelectedValueBindingChanged(BindingBase oldBinding, BindingBase newBinding)
    {
        NotifyPropertyChanged(nameof(SelectedValueBinding));
    }

    protected virtual void OnSelectedItemBindingChanged(BindingBase oldBinding, BindingBase newBinding)
    {
        NotifyPropertyChanged(nameof(SelectedItemBinding));
    }

    protected virtual void OnTextBindingChanged(BindingBase oldBinding, BindingBase newBinding)
    {
        NotifyPropertyChanged(nameof(TextBinding));
    }

    private void ApplyStyle(bool isEditing, bool defaultToElementStyle, FrameworkElement element)
    {
        var style = PickStyle(isEditing, defaultToElementStyle);
        if (style != null) element.Style = style;
    }

    internal void ApplyStyle(bool isEditing, bool defaultToElementStyle, FrameworkContentElement element)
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

    private static void ApplyBinding(BindingBase binding, DependencyObject target, DependencyProperty property)
    {
        if (binding != null)
            BindingOperations.SetBinding(target, property, binding);
        else
            BindingOperations.ClearBinding(target, property);
    }


    protected internal override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is DataGridCell cell)
        {
            var isCellEditing = cell.IsEditing;
            if ((string.Equals(propertyName, "ElementStyle", StringComparison.Ordinal) && !isCellEditing) ||
                (string.Equals(propertyName, "EditingElementStyle", StringComparison.Ordinal) && isCellEditing))
            {
                cell.BuildVisualTree();
            }
            else
            {
                var comboBox = cell.Content as ComboBox;
                switch (propertyName)
                {
                    case "SelectedItemBinding":
                        ApplyBinding(SelectedItemBinding, comboBox, ComboBox.SelectedItemProperty);
                        break;
                    case "SelectedValueBinding":
                        ApplyBinding(SelectedValueBinding, comboBox, ComboBox.SelectedValueProperty);
                        break;
                    case "TextBinding":
                        ApplyBinding(TextBinding, comboBox, ComboBox.TextProperty);
                        break;
                    case "SelectedValuePath":
                        DataGridHelper.SyncColumnProperty(this, comboBox, ComboBox.SelectedValuePathProperty,
                            SelectedValuePathProperty);
                        break;
                    case "DisplayMemberPath":
                        DataGridHelper.SyncColumnProperty(this, comboBox, ComboBox.DisplayMemberPathProperty,
                            DisplayMemberPathProperty);
                        break;
                    case "ItemsSource":
                        DataGridHelper.SyncColumnProperty(this, comboBox, ComboBox.ItemsSourceProperty,
                            ItemsSourceProperty);
                        break;
                    default:
                        base.RefreshCellContent(element, propertyName);
                        break;
                }
            }
        }
        else
        {
            base.RefreshCellContent(element, propertyName);
        }
    }


    private object GetComboBoxSelectionValue(ComboBox comboBox)
    {
        if (SelectedItemBinding != null) return comboBox.SelectedItem;

        if (SelectedValueBinding != null) return comboBox.SelectedValue;

        return comboBox.Text;
    }


    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        TextBlockComboBox comboBox = new();

        ApplyStyle( /* isEditing = */ false, /* defaultToElementStyle = */ false, comboBox);
        ApplyColumnProperties(comboBox);

        DataGridHelper.RestoreFlowDirection(comboBox, cell);

        return comboBox;
    }

    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        ComboBox comboBox = new();

        ApplyStyle( /* isEditing = */ true, /* defaultToElementStyle = */ false, comboBox);
        ApplyColumnProperties(comboBox);

        DataGridHelper.RestoreFlowDirection(comboBox, cell);

        return comboBox;
    }

    private void ApplyColumnProperties(ComboBox comboBox)
    {
        ApplyBinding(SelectedItemBinding, comboBox, ComboBox.SelectedItemProperty);
        ApplyBinding(SelectedValueBinding, comboBox, ComboBox.SelectedValueProperty);
        ApplyBinding(TextBinding, comboBox, ComboBox.TextProperty);

        DataGridHelper.SyncColumnProperty(this, comboBox, ComboBox.SelectedValuePathProperty,
            SelectedValuePathProperty);
        DataGridHelper.SyncColumnProperty(this, comboBox, ComboBox.DisplayMemberPathProperty,
            DisplayMemberPathProperty);
        DataGridHelper.SyncColumnProperty(this, comboBox, ComboBox.ItemsSourceProperty, ItemsSourceProperty);
    }


    protected override object PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        if (editingElement is ComboBox comboBox)
        {
            comboBox.Focus();
            var originalValue = GetComboBoxSelectionValue(comboBox);

            if (IsComboBoxOpeningInputEvent(editingEventArgs)) comboBox.IsDropDownOpen = true;

            return originalValue;
        }

        return null;
    }

    protected override void CancelCellEdit(FrameworkElement editingElement, object uneditedValue)
    {
        if (editingElement is ComboBox cb && cb.EditableTextBoxSite != null)
        {
            DataGridHelper.CacheFlowDirection(cb.EditableTextBoxSite, cb.Parent as DataGridCell);
            DataGridHelper.CacheFlowDirection(cb, cb.Parent as DataGridCell);
        }

        base.CancelCellEdit(editingElement, uneditedValue);
    }

    protected override bool CommitCellEdit(FrameworkElement editingElement)
    {
        if (editingElement is ComboBox cb && cb.EditableTextBoxSite != null)
        {
            DataGridHelper.CacheFlowDirection(cb.EditableTextBoxSite, cb.Parent as DataGridCell);
            DataGridHelper.CacheFlowDirection(cb, cb.Parent as DataGridCell);
        }

        return base.CommitCellEdit(editingElement);
    }

    internal override void OnInput(InputEventArgs e)
    {
        if (IsComboBoxOpeningInputEvent(e)) BeginEdit(e, true);
    }

    private static bool IsComboBoxOpeningInputEvent(RoutedEventArgs e)
    {
        if (e is KeyEventArgs keyArgs && keyArgs.RoutedEvent == Keyboard.KeyDownEvent &&
            (keyArgs.KeyStates & KeyStates.Down) == KeyStates.Down)
        {
            var isAltDown = (keyArgs.KeyboardDevice.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt;

            // We want to handle the ALT key. Get the real key if it is Key.System.
            var key = keyArgs.Key;
            if (key == Key.System) key = keyArgs.SystemKey;

            // F4 alone or ALT+Up or ALT+Down will open the drop-down
            return (key == Key.F4 && !isAltDown) ||
                   ((key == Key.Up || key == Key.Down) && isAltDown);
        }

        return false;
    }


    internal class TextBlockComboBox : ComboBox
    {
        static TextBlockComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBlockComboBox),
                new FrameworkPropertyMetadata(TextBlockComboBoxStyleKey));
            KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(TextBlockComboBox),
                new FrameworkPropertyMetadata(false));
        }
    }
}