// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

[DefaultProperty("Content")]
[ContentProperty("Content")]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public class ContentControl : Control, IAddChild
{
    [CommonDependencyProperty] public static readonly DependencyProperty ContentProperty =
        DependencyProperty.Register(
            "Content",
            typeof(object),
            typeof(ContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnContentChanged));

    private static readonly DependencyPropertyKey HasContentPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "HasContent",
            typeof(bool),
            typeof(ContentControl),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.None));

    [CommonDependencyProperty] public static readonly DependencyProperty HasContentProperty =
        HasContentPropertyKey.DependencyProperty;

    [CommonDependencyProperty] public static readonly DependencyProperty ContentTemplateProperty =
        DependencyProperty.Register(
            "ContentTemplate",
            typeof(DataTemplate),
            typeof(ContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnContentTemplateChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ContentTemplateSelectorProperty =
        DependencyProperty.Register(
            "ContentTemplateSelector",
            typeof(DataTemplateSelector),
            typeof(ContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnContentTemplateSelectorChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ContentStringFormatProperty =
        DependencyProperty.Register(
            "ContentStringFormat",
            typeof(string),
            typeof(ContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnContentStringFormatChanged));

    private static readonly DependencyObjectType _dType;

    static ContentControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ContentControl),
            new FrameworkPropertyMetadata(typeof(ContentControl)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ContentControl));

        ControlsTraceLogger.AddControl(TelemetryControls.ContentControl);
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            var content = Content;

            if (ContentIsNotLogical || content == null) return EmptyEnumerator.Instance;

            // If the current ContentControl is in a Template.VisualTree and is meant to host
            // the content for the container then that content shows up as the logical child
            // for the container and not for the current ContentControl.
            var templatedParent = TemplatedParent;
            if (templatedParent != null)
                if (content is DependencyObject d)
                {
                    var logicalParent = LogicalTreeHelper.GetParent(d);
                    if (logicalParent != null && logicalParent != this) return EmptyEnumerator.Instance;
                }

            return new ContentModelTreeEnumerator(this, content);
        }
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    public object Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    [Browsable(false)] [ReadOnly(true)] public bool HasContent => (bool)GetValue(HasContentProperty);


    [Bindable(true)]
    [CustomCategory("Content")]
    public DataTemplate ContentTemplate
    {
        get => (DataTemplate)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector ContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(ContentTemplateSelectorProperty);
        set => SetValue(ContentTemplateSelectorProperty, value);
    }


    [Bindable(true)]
    [CustomCategory("Content")]
    public string ContentStringFormat
    {
        get => (string)GetValue(ContentStringFormatProperty);
        set => SetValue(ContentStringFormatProperty, value);
    }


    //
    //  Private Methods
    //

    internal bool ContentIsNotLogical
    {
        get => ReadControlFlag(ControlBoolFlags.ContentIsNotLogical);
        set => WriteControlFlag(ControlBoolFlags.ContentIsNotLogical, value);
    }

    internal bool ContentIsItem
    {
        get => ReadControlFlag(ControlBoolFlags.ContentIsItem);
        set => WriteControlFlag(ControlBoolFlags.ContentIsItem, value);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 4;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    void IAddChild.AddChild(object value)
    {
        AddChild(value);
    }

    void IAddChild.AddText(string text)
    {
        AddText(text);
    }


    internal override string GetPlainText()
    {
        return ContentObjectToString(Content);
    }

    internal static string ContentObjectToString(object content)
    {
        if (content != null)
        {
            if (content is FrameworkElement feContent) return feContent.GetPlainText();

            return content.ToString();
        }

        return string.Empty;
    }

    internal void PrepareContentControl(object item,
        DataTemplate itemTemplate,
        DataTemplateSelector itemTemplateSelector,
        string itemStringFormat)
    {
        if (item != this)
        {
            // don't treat Content as a logical child
            ContentIsNotLogical = true;

            // copy styles from the ItemsControl
            if (ContentIsItem || !HasNonDefaultValue(ContentProperty))
            {
                Content = item;
                ContentIsItem = true;
            }

            if (itemTemplate != null)
                SetValue(ContentTemplateProperty, itemTemplate);
            if (itemTemplateSelector != null)
                SetValue(ContentTemplateSelectorProperty, itemTemplateSelector);
            if (itemStringFormat != null)
                SetValue(ContentStringFormatProperty, itemStringFormat);
        }
        else
        {
            ContentIsNotLogical = false;
        }
    }

    internal void ClearContentControl(object item)
    {
        if (item != this)
            if (ContentIsItem)
                Content = BindingExpressionBase.DisconnectedItem;
    }

    // Lets derived classes control the serialization behavior for Content DP
    [EditorBrowsable(EditorBrowsableState.Never)]
    public virtual bool ShouldSerializeContent()
    {
        return ReadLocalValue(ContentProperty) != DependencyProperty.UnsetValue;
    }

    protected virtual void AddChild(object value)
    {
        // if conent is the first child or being cleared, set directly
        if (Content == null || value == null)
            Content = value;
        else
            throw new InvalidOperationException(SR.ContentControlCannotHaveMultipleContent);
    }

    protected virtual void AddText(string text)
    {
        AddChild(text);
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentControl)d;
        ctrl.SetValue(HasContentPropertyKey, e.NewValue != null ? BooleanBoxes.TrueBox : BooleanBoxes.FalseBox);

        ctrl.OnContentChanged(e.OldValue, e.NewValue);
    }

    protected virtual void OnContentChanged(object oldContent, object newContent)
    {
        // Remove the old content child
        RemoveLogicalChild(oldContent);

        // if Content should not be treated as a logical child, there's
        // nothing to do
        if (ContentIsNotLogical)
            return;

        if (newContent is DependencyObject d)
        {
            var logicalParent = LogicalTreeHelper.GetParent(d);
            if (logicalParent != null)
            {
                if (TemplatedParent != null && FrameworkObject.IsEffectiveAncestor(logicalParent, this))
                    // In the case that this ContentControl belongs in a parent template 
                    // and represents the content of a parent, we do not wish to change 
                    // the logical ancestry of the content.
                    return;

                // If the new content was previously hooked up to the logical
                // tree then we sever it from the old parent. 
                LogicalTreeHelper.RemoveLogicalChild(logicalParent, newContent);
            }
        }

        // Add the new content child
        AddLogicalChild(newContent);
    }

    private static void OnContentTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentControl)d;
        ctrl.OnContentTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
    }

    protected virtual void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        Helper.CheckTemplateAndTemplateSelector("Content", ContentTemplateProperty, ContentTemplateSelectorProperty,
            this);
    }

    private static void OnContentTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentControl)d;
        ctrl.OnContentTemplateSelectorChanged((DataTemplateSelector)e.NewValue, (DataTemplateSelector)e.NewValue);
    }

    protected virtual void OnContentTemplateSelectorChanged(DataTemplateSelector oldContentTemplateSelector,
        DataTemplateSelector newContentTemplateSelector)
    {
        Helper.CheckTemplateAndTemplateSelector("Content", ContentTemplateProperty, ContentTemplateSelectorProperty,
            this);
    }

    private static void OnContentStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentControl)d;
        ctrl.OnContentStringFormatChanged((string)e.OldValue, (string)e.NewValue);
    }

    protected virtual void OnContentStringFormatChanged(string oldContentStringFormat, string newContentStringFormat)
    {
    }
}