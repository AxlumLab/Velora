// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input;
using System.Windows.Media;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.ComboBox)]
#if OLD_AUTOMATION
[Automation(AccessibilityControlType = "ListItem")]
#endif
public class ComboBoxItem : ListBoxItem
{
    static ComboBoxItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ComboBoxItem),
            new FrameworkPropertyMetadata(typeof(ComboBoxItem)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ComboBoxItem));
    }


    private static readonly DependencyPropertyKey IsHighlightedPropertyKey =
        DependencyProperty.RegisterReadOnly("IsHighlighted", typeof(bool), typeof(ComboBoxItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsHighlightedProperty =
        IsHighlightedPropertyKey.DependencyProperty;

    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
        protected set => SetValue(IsHighlightedPropertyKey, BooleanBoxes.Box(value));
    }


    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        e.Handled = true;

        var parent = ParentComboBox;

        parent?.NotifyComboBoxItemMouseDown(this);

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        e.Handled = true;

        var parent = ParentComboBox;

        parent?.NotifyComboBoxItemMouseUp(this);

        base.OnMouseLeftButtonUp(e);
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        e.Handled = true;

        var parent = ParentComboBox;

        parent?.NotifyComboBoxItemEnter(this);

        base.OnMouseEnter(e);
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        // If this is selected, we need to update ParentComboBox.Text
        // Scenario:
        //      <ComboBox Width="200" Height="20" IsEditable="True" MaxDropDownHeight="50">
        //          <Text>item1</Text>
        //          <Text>Item2</Text>
        //          <ComboBoxItem IsSelected="True">item3</ComboBoxItem>
        //      </ComboBox>
        // In this case ComboBox will try to update Text property as soon as it get
        // SelectionChanged event. However, at that time ComboBoxItem.Content is not
        // parse yet. So, Content is null. This causes ComboBox.Text to be "".
        //
        ComboBox parent;
        if (IsSelected && null != (parent = ParentComboBox)) parent.SelectedItemUpdated();

        // When the content of the combobox item is a UIElement,
        // combobox will create a visual clone of the item which needs
        // to update even when the combobox is closed
        SetFlags(newContent is UIElement, VisualFlags.IsLayoutIslandRoot);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        e.Handled = true;

        var parent = ParentComboBox;

        parent?.NotifyComboBoxItemEnter(this);

        base.OnGotKeyboardFocus(e);
    }


    private ComboBox ParentComboBox => ParentSelector as ComboBox;

    internal void SetIsHighlighted(bool isHighlighted)
    {
        IsHighlighted = isHighlighted;
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static readonly DependencyObjectType _dType;
}