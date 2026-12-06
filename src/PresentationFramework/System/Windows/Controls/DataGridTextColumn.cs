// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls;

public class DataGridTextColumn : DataGridBoundColumn
{
    public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(
            typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily, FrameworkPropertyMetadataOptions.Inherits,
                NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(
            typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(SystemFonts.ThemeMessageFontSize, FrameworkPropertyMetadataOptions.Inherits,
                NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty FontStyleProperty =
        TextElement.FontStyleProperty.AddOwner(
            typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontStyle, FrameworkPropertyMetadataOptions.Inherits,
                NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner(
            typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontWeight, FrameworkPropertyMetadataOptions.Inherits,
                NotifyPropertyChangeForRefreshContent));

    public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(
            typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits,
                NotifyPropertyChangeForRefreshContent));


    private static Style _defaultElementStyle;
    private static Style _defaultEditingElementStyle;

    static DataGridTextColumn()
    {
        ElementStyleProperty.OverrideMetadata(typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(DefaultElementStyle));
        EditingElementStyleProperty.OverrideMetadata(typeof(DataGridTextColumn),
            new FrameworkPropertyMetadata(DefaultEditingElementStyle));
    }


    public static Style DefaultElementStyle
    {
        get
        {
            if (_defaultElementStyle == null)
            {
                Style style = new(typeof(TextBlock));

                // Use the same margin used on the TextBox to provide space for the caret
                style.Setters.Add(new Setter(TextBlock.MarginProperty, new Thickness(2.0, 0.0, 2.0, 0.0)));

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
                Style style = new(typeof(TextBox));

                style.Setters.Add(new Setter(TextBox.BorderThicknessProperty, new Thickness(0.0)));
                style.Setters.Add(new Setter(TextBox.PaddingProperty, new Thickness(0.0)));

                style.Seal();
                _defaultEditingElementStyle = style;
            }

            return _defaultEditingElementStyle;
        }
    }

    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    [TypeConverter(typeof(FontSizeConverter))]
    [Localizability(LocalizationCategory.None)]
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }


    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        TextBlock textBlock = new();

        SyncProperties(textBlock);

        ApplyStyle( /* isEditing = */ false, /* defaultToElementStyle = */ false, textBlock);
        ApplyBinding(textBlock, TextBlock.TextProperty);

        DataGridHelper.RestoreFlowDirection(textBlock, cell);

        return textBlock;
    }

    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        TextBox textBox = new();

        SyncProperties(textBox);

        ApplyStyle( /* isEditing = */ true, /* defaultToElementStyle = */ false, textBox);
        ApplyBinding(textBox, TextBox.TextProperty);

        DataGridHelper.RestoreFlowDirection(textBox, cell);

        return textBox;
    }

    private void SyncProperties(FrameworkElement e)
    {
        DataGridHelper.SyncColumnProperty(this, e, TextElement.FontFamilyProperty, FontFamilyProperty);
        DataGridHelper.SyncColumnProperty(this, e, TextElement.FontSizeProperty, FontSizeProperty);
        DataGridHelper.SyncColumnProperty(this, e, TextElement.FontStyleProperty, FontStyleProperty);
        DataGridHelper.SyncColumnProperty(this, e, TextElement.FontWeightProperty, FontWeightProperty);
        DataGridHelper.SyncColumnProperty(this, e, TextElement.ForegroundProperty, ForegroundProperty);
    }

    protected internal override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is DataGridCell cell)
            if (cell.Content is FrameworkElement textElement)
                switch (propertyName)
                {
                    case "FontFamily":
                        DataGridHelper.SyncColumnProperty(this, textElement, TextElement.FontFamilyProperty,
                            FontFamilyProperty);
                        break;
                    case "FontSize":
                        DataGridHelper.SyncColumnProperty(this, textElement, TextElement.FontSizeProperty,
                            FontSizeProperty);
                        break;
                    case "FontStyle":
                        DataGridHelper.SyncColumnProperty(this, textElement, TextElement.FontStyleProperty,
                            FontStyleProperty);
                        break;
                    case "FontWeight":
                        DataGridHelper.SyncColumnProperty(this, textElement, TextElement.FontWeightProperty,
                            FontWeightProperty);
                        break;
                    case "Foreground":
                        DataGridHelper.SyncColumnProperty(this, textElement, TextElement.ForegroundProperty,
                            ForegroundProperty);
                        break;
                }

        base.RefreshCellContent(element, propertyName);
    }


    protected override object PrepareCellForEdit(FrameworkElement editingElement, RoutedEventArgs editingEventArgs)
    {
        if (editingElement is TextBox textBox)
        {
            textBox.Focus();

            var originalValue = textBox.Text;

            if (editingEventArgs is TextCompositionEventArgs textArgs)
            {
                // If text input started the edit, then replace the text with what was typed.
                var inputText = ConvertTextForEdit(textArgs.Text);
                textBox.Text = inputText;

                // Place the caret after the end of the text.
                textBox.Select(inputText.Length, 0);
            }
            else
            {
                // If a mouse click started the edit, then place the caret under the mouse.
                if (editingEventArgs is not MouseButtonEventArgs mouseArgs ||
                    !PlaceCaretOnTextBox(textBox, Mouse.GetPosition(textBox)))
                    // If the mouse isn't over the textbox or something else started the edit, then select the text.
                    textBox.SelectAll();
            }

            return originalValue;
        }

        return null;
    }

    // convert text the user has typed into the appropriate string to enter into the editable TextBox
    private string ConvertTextForEdit(string s)
    {
        // Backspace becomes the empty string
        if (s == "\b") s = string.Empty;

        return s;
    }

    protected override void CancelCellEdit(FrameworkElement editingElement, object uneditedValue)
    {
        DataGridHelper.CacheFlowDirection(editingElement,
            editingElement != null ? editingElement.Parent as DataGridCell : null);

        base.CancelCellEdit(editingElement, uneditedValue);
    }

    protected override bool CommitCellEdit(FrameworkElement editingElement)
    {
        DataGridHelper.CacheFlowDirection(editingElement,
            editingElement != null ? editingElement.Parent as DataGridCell : null);

        return base.CommitCellEdit(editingElement);
    }

    private static bool PlaceCaretOnTextBox(TextBox textBox, Point position)
    {
        var characterIndex = textBox.GetCharacterIndexFromPoint(position, /* snapToText = */ false);
        if (characterIndex >= 0)
        {
            textBox.Select(characterIndex, 0);
            return true;
        }

        return false;
    }

    internal override void OnInput(InputEventArgs e)
    {
        // Text input will start an edit.
        // Escape is meant to be for CancelEdit. But DataGrid
        // may not handle KeyDown event for Escape if nothing
        // is cancelable. Such KeyDown if unhandled by others
        // will ultimately get promoted to TextInput and be handled
        // here. But BeginEdit on escape could be confusing to the user.
        // Hence escape key is special case and BeginEdit is performed if
        // there is atleast one non espace key character.
        if (DataGridHelper.HasNonEscapeCharacters(e as TextCompositionEventArgs))
            BeginEdit(e, true);
        else if (DataGridHelper.IsImeProcessed(e as KeyEventArgs))
            if (DataGridOwner != null)
            {
                var cell = DataGridOwner.CurrentCellContainer;
                if (cell != null && !cell.IsEditing)
                {
                    Debug.Assert(e.RoutedEvent == Keyboard.PreviewKeyDownEvent,
                        "We should only reach here on the PreviewKeyDown event because the TextBox within is expected to handle the preview event and hence trump the successive KeyDown event.");

                    BeginEdit(e, false);

                    //
                    // The TextEditor for the TextBox establishes contact with the IME
                    // engine lazily at background priority. However in this case we
                    // want to IME engine to know about the TextBox in earnest before
                    // PostProcessing this input event. Only then will the IME key be
                    // recorded in the TextBox. Hence the call to synchronously drain
                    // the Dispatcher queue.
                    //
                    Dispatcher.Invoke(delegate { }, DispatcherPriority.Background);
                }
            }
    }
}