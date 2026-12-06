// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Controls;

public class DataGridHyperlinkColumn : DataGridBoundColumn
{
    public static readonly DependencyProperty TargetNameProperty =
        Hyperlink.TargetNameProperty.AddOwner(
            typeof(DataGridHyperlinkColumn),
            new FrameworkPropertyMetadata(null, NotifyPropertyChangeForRefreshContent));


    private BindingBase _contentBinding;

    static DataGridHyperlinkColumn()
    {
        ElementStyleProperty.OverrideMetadata(typeof(DataGridHyperlinkColumn),
            new FrameworkPropertyMetadata(DefaultElementStyle));
        EditingElementStyleProperty.OverrideMetadata(typeof(DataGridHyperlinkColumn),
            new FrameworkPropertyMetadata(DefaultEditingElementStyle));
    }

    public string TargetName
    {
        get => (string)GetValue(TargetNameProperty);
        set => SetValue(TargetNameProperty, value);
    }

    public BindingBase ContentBinding
    {
        get => _contentBinding;

        set
        {
            if (_contentBinding != value)
            {
                var oldValue = _contentBinding;
                _contentBinding = value;
                OnContentBindingChanged(oldValue, value);
            }
        }
    }


    public static Style DefaultElementStyle => DataGridTextColumn.DefaultElementStyle;

    public static Style DefaultEditingElementStyle => DataGridTextColumn.DefaultEditingElementStyle;

    protected virtual void OnContentBindingChanged(BindingBase oldBinding, BindingBase newBinding)
    {
        NotifyPropertyChanged(nameof(ContentBinding));
    }

    private void ApplyContentBinding(DependencyObject target, DependencyProperty property)
    {
        if (ContentBinding != null)
            BindingOperations.SetBinding(target, property, ContentBinding);
        else if (Binding != null)
            BindingOperations.SetBinding(target, property, Binding);
        else
            BindingOperations.ClearBinding(target, property);
    }


    protected internal override void RefreshCellContent(FrameworkElement element, string propertyName)
    {
        if (element is DataGridCell cell && !cell.IsEditing)
        {
            if (string.Equals(propertyName, "ContentBinding", StringComparison.Ordinal))
                cell.BuildVisualTree();
            else if (string.Equals(propertyName, "TargetName", StringComparison.Ordinal))
                if (cell.Content is TextBlock outerBlock && outerBlock.Inlines.Count > 0)
                {
                    var link = outerBlock.Inlines.FirstInline as Hyperlink;
                    link?.TargetName = TargetName;
                }
        }
        else
        {
            base.RefreshCellContent(element, propertyName);
        }
    }


    protected override FrameworkElement GenerateElement(DataGridCell cell, object dataItem)
    {
        TextBlock outerBlock = new();
        Hyperlink link = new();
        InlineUIContainer inlineContainer = new();
        ContentPresenter innerContentPresenter = new();

        outerBlock.Inlines.Add(link);
        link.Inlines.Add(inlineContainer);
        inlineContainer.Child = innerContentPresenter;

        link.TargetName = TargetName;

        ApplyStyle( /* isEditing = */ false, /* defaultToElementStyle = */ false, outerBlock);
        ApplyBinding(link, Hyperlink.NavigateUriProperty);
        ApplyContentBinding(innerContentPresenter, ContentPresenter.ContentProperty);

        DataGridHelper.RestoreFlowDirection(outerBlock, cell);

        return outerBlock;
    }

    protected override FrameworkElement GenerateEditingElement(DataGridCell cell, object dataItem)
    {
        TextBox textBox = new();

        ApplyStyle( /* isEditing = */ true, /* defaultToElementStyle = */ false, textBox);
        ApplyBinding(textBox, TextBox.TextProperty);

        DataGridHelper.RestoreFlowDirection(textBox, cell);

        return textBox;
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
                var inputText = textArgs.Text;
                textBox.Text = inputText;

                // Place the caret after the end of the text.
                textBox.Select(inputText.Length, 0);
            }
            else
            {
                // If something else started the edit, then select the text
                textBox.SelectAll();
            }

            return originalValue;
        }

        return null;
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