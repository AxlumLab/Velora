// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Data;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls.Primitives;

[TemplatePart(Name = ElementContentName, Type = typeof(ContentControl))]
public sealed class DatePickerTextBox : TextBox
{
    private const string ElementContentName = "PART_Watermark";


    internal static readonly DependencyProperty WatermarkProperty = DependencyProperty.Register(
        "Watermark", typeof(object), typeof(DatePickerTextBox), new PropertyMetadata(OnWatermarkPropertyChanged));


    private ContentControl elementContent;


    static DatePickerTextBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DatePickerTextBox),
            new FrameworkPropertyMetadata(typeof(DatePickerTextBox)));
        TextProperty.OverrideMetadata(typeof(DatePickerTextBox),
            new FrameworkPropertyMetadata(OnVisualStatePropertyChanged));
    }

    public DatePickerTextBox()
    {
        SetCurrentValue(WatermarkProperty, SR.DatePickerTextBox_DefaultWatermarkText);
        Loaded += OnLoaded;
        IsEnabledChanged += OnDatePickerTextBoxIsEnabledChanged;
    }

    internal object Watermark
    {
        get => GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }


    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        elementContent = ExtractTemplatePart<ContentControl>(ElementContentName);

        // We dont want to expose watermark property as public yet, because there
        // is a good chance in future that the implementation will change when
        // a WatermarkTextBox control gets implemented. This is mostly to
        // mimc SL. Hence setting the binding in code rather than in control template.
        if (elementContent != null)
        {
            Binding watermarkBinding = new("Watermark")
            {
                Source = this
            };
            elementContent.SetBinding(ContentControl.ContentProperty, watermarkBinding);
        }

        OnWatermarkChanged();
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        if (IsEnabled)
            if (!string.IsNullOrEmpty(Text))
                Select(0, Text.Length);
    }


    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyTemplate();
    }

    internal override void ChangeVisualState(bool useTransitions)
    {
        base.ChangeVisualState(useTransitions);

        // Update the WatermarkStates group
        if (Watermark != null && string.IsNullOrEmpty(Text))
            VisualStates.GoToState(this, useTransitions, VisualStates.StateWatermarked,
                VisualStates.StateUnwatermarked);
        else
            VisualStates.GoToState(this, useTransitions, VisualStates.StateUnwatermarked);
    }

    private T ExtractTemplatePart<T>(string partName) where T : DependencyObject
    {
        var obj = GetTemplateChild(partName);
        return ExtractTemplatePart<T>(partName, obj);
    }

    private static T ExtractTemplatePart<T>(string partName, DependencyObject obj) where T : DependencyObject
    {
        Debug.Assert(
            obj is null or T,
            string.Format(CultureInfo.InvariantCulture, SR.DatePickerTextBox_TemplatePartIsOfIncorrectType, partName,
                typeof(T).Name));
        return obj as T;
    }

    private void OnDatePickerTextBoxIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(e.NewValue is bool);
        var isEnabled = (bool)e.NewValue;

        SetCurrentValueInternal(IsReadOnlyProperty, BooleanBoxes.Box(!isEnabled));
    }

    private void OnWatermarkChanged()
    {
        if (elementContent != null)
            if (Watermark is Control watermarkControl)
            {
                watermarkControl.IsTabStop = false;
                watermarkControl.IsHitTestVisible = false;
            }
    }

    private static void OnWatermarkPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var datePickerTextBox = sender as DatePickerTextBox;
        Debug.Assert(datePickerTextBox != null, "The source is not an instance of a DatePickerTextBox!");
        datePickerTextBox.OnWatermarkChanged();
        datePickerTextBox.UpdateVisualState();
    }
}