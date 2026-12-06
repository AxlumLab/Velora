// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input;

namespace System.Windows.Controls;

public class DataGridCheckBoxColumn : DataGridBoundColumn
{
    public static readonly DependencyProperty IsThreeStateProperty =
        CheckBox.IsThreeStateProperty.AddOwner(
            typeof(DataGridCheckBoxColumn),
            new FrameworkPropertyMetadata(false, NotifyPropertyChangeForRefreshContent));


    private static Style _defaultElementStyle;
    private static Style _defaultEditingElementStyle;

    static DataGridCheckBoxColumn()
    {
        ElementStyleProperty.OverrideMetadata(typeof(DataGridCheckBoxColumn),
            new FrameworkPropertyMetadata(DefaultElementStyle));
        EditingElementStyleProperty.OverrideMetadata(typeof(DataGridCheckBoxColumn),
            new FrameworkPropertyMetadata(DefaultEditingElementStyle));
    }


    public static Style DefaultElementStyle
    {
        get
        {
            if (_defaultElementStyle == null)
            {
                Style baseStyle = null;
                if (ThemeManager.IsFluentThemeEnabled)
                    baseStyle = Application.Current.FindResource(typeof(CheckBox)) as Style;

                Style style = new(typeof(CheckBox), baseStyle);

                // When not in edit mode, the end-user should not be able to toggle the state
                style.Setters.Add(new Setter(UIElement.IsHitTestVisibleProperty, false));
                style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
                style.Setters.Add(new Setter(CheckBox.HorizontalAlignmentProperty, HorizontalAlignment.Center));
                style.Setters.Add(new Setter(CheckBox.VerticalAlignmentProperty, VerticalAlignment.Top));

                style.Seal();
                _defaultElementStyle = style;
            }

            return _defaultElementStyle;
        }
    }

    public static Style DefaultEditingElementStyle
    {
        get
        {
            if (_defaultEditingElementStyle == null)
            {
                Style baseStyle = null;
                if (ThemeManager.IsFluentThemeEnabled)
                    baseStyle = Application.Current.FindResource(typeof(CheckBox)) as Style;

                Style style = new(typeof(CheckBox), baseStyle);

                style.Setters.Add(new Setter(CheckBox.HorizontalAlignmentProperty, HorizontalAlignment.Center));
                style.Setters.Add(new Setter(CheckBox.VerticalAlignmentProperty, VerticalAlignment.Top));

                style.Seal();
                _defaultEditingElementStyle = style;
            }

            return _defaultEditingElementStyle;
        }
    }

    public bool IsThreeState
    {
        get => (bool)GetValue(IsThreeStateProperty);
        set => SetValue(IsThreeStateProperty, value);
    }


    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        return GenerateCheckBox( /* isEditing = */ false, cell);
    }

    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        return GenerateCheckBox( /* isEditing = */ true, cell);
    }

    private CheckBox GenerateCheckBox(bool isEditing, DataGridCell cell)
    {
        var checkBox = cell != null ? cell.Content as CheckBox : null;
        checkBox ??= new CheckBox();

        checkBox.IsThreeState = IsThreeState;

        ApplyStyle(isEditing, /* defaultToElementStyle = */ true, checkBox);
        ApplyBinding(checkBox, CheckBox.IsCheckedProperty);

        return checkBox;
    }

    protected internal override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is DataGridCell cell && string.Equals(propertyName, "IsThreeState", StringComparison.Ordinal))
        {
            if (cell.Content is CheckBox checkBox) checkBox.IsThreeState = IsThreeState;
        }
        else
        {
            base.RefreshCellContent(element, propertyName);
        }
    }

    protected override object PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        if (editingElement is CheckBox checkBox)
        {
            checkBox.Focus();
            var uneditedValue = checkBox.IsChecked;

            // If a click or a space key invoked the begin edit, then do an immediate toggle
            if ((IsMouseLeftButtonDown(editingEventArgs) && IsMouseOver(checkBox, editingEventArgs)) ||
                IsSpaceKeyDown(editingEventArgs))
                checkBox.IsChecked = uneditedValue != true;

            return uneditedValue;
        }

        return (bool?)false;
    }

    internal override void OnInput(InputEventArgs e)
    {
        // Space key down will begin edit mode
        if (IsSpaceKeyDown(e)) BeginEdit(e, true);
    }

    private static bool IsMouseLeftButtonDown(RoutedEventArgs e)
    {
        return e is MouseButtonEventArgs mouseArgs &&
               mouseArgs.ChangedButton == MouseButton.Left &&
               mouseArgs.ButtonState == MouseButtonState.Pressed;
    }

    private static bool IsMouseOver(CheckBox checkBox, RoutedEventArgs e)
    {
        // This element is new, so the IsMouseOver property will not have been updated
        // yet, but there is enough information to do a hit-test.
        return checkBox.InputHitTest(((MouseButtonEventArgs)e).GetPosition(checkBox)) != null;
    }

    private static bool IsSpaceKeyDown(RoutedEventArgs e)
    {
        return e is KeyEventArgs keyArgs &&
               keyArgs.RoutedEvent == Keyboard.KeyDownEvent &&
               (keyArgs.KeyStates & KeyStates.Down) == KeyStates.Down &&
               keyArgs.Key == Key.Space;
    }
}