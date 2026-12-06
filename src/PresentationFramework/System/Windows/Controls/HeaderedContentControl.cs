// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Text)] // can contain localizable text
public class HeaderedContentControl : ContentControl
{
    [CommonDependencyProperty] public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            "Header",
            typeof(object),
            typeof(HeaderedContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderChanged));

    internal static readonly DependencyPropertyKey HasHeaderPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "HasHeader",
            typeof(bool),
            typeof(HeaderedContentControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    [CommonDependencyProperty] public static readonly DependencyProperty HasHeaderProperty =
        HasHeaderPropertyKey.DependencyProperty;

    [CommonDependencyProperty] public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(
            "HeaderTemplate",
            typeof(DataTemplate),
            typeof(HeaderedContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderTemplateChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(
            "HeaderTemplateSelector",
            typeof(DataTemplateSelector),
            typeof(HeaderedContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderTemplateSelectorChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(
            "HeaderStringFormat",
            typeof(string),
            typeof(HeaderedContentControl),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderStringFormatChanged));

    private static readonly DependencyObjectType _dType;

    static HeaderedContentControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(HeaderedContentControl),
            new FrameworkPropertyMetadata(typeof(HeaderedContentControl)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(HeaderedContentControl));
    }


    [Bindable(true)]
    [Category("Content")]
    [Localizability(LocalizationCategory.Label)]
    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    [Bindable(false)] [Browsable(false)] public bool HasHeader => (bool)GetValue(HasHeaderProperty);

    [Bindable(true)]
    [Category("Content")]
    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    [Bindable(true)]
    [Category("Content")]
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }


    [Bindable(true)]
    [CustomCategory("Content")]
    public string HeaderStringFormat
    {
        get => (string)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            var header = Header;

            if (HeaderIsNotLogical || header == null) return base.LogicalChildren;

            return new HeaderedContentModelTreeEnumerator(this, ContentIsNotLogical ? null : Content, header);
        }
    }

    internal bool HeaderIsNotLogical
    {
        get => ReadControlFlag(ControlBoolFlags.HeaderIsNotLogical);
        set => WriteControlFlag(ControlBoolFlags.HeaderIsNotLogical, value);
    }

    internal bool HeaderIsItem
    {
        get => ReadControlFlag(ControlBoolFlags.HeaderIsItem);
        set => WriteControlFlag(ControlBoolFlags.HeaderIsItem, value);
    }


    // Returns the DependencyObjectType for the registered DefaultStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedContentControl)d;

        ctrl.SetValue(HasHeaderPropertyKey, e.NewValue != null ? BooleanBoxes.TrueBox : BooleanBoxes.FalseBox);
        ctrl.OnHeaderChanged(e.OldValue, e.NewValue);
    }

    protected virtual void OnHeaderChanged(object oldHeader, object newHeader)
    {
        RemoveLogicalChild(oldHeader);
        AddLogicalChild(newHeader);
    }

    private static void OnHeaderTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedContentControl)d;
        ctrl.OnHeaderTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
    }

    protected virtual void OnHeaderTemplateChanged(DataTemplate oldHeaderTemplate, DataTemplate newHeaderTemplate)
    {
        Helper.CheckTemplateAndTemplateSelector("Header", HeaderTemplateProperty, HeaderTemplateSelectorProperty, this);
    }

    private static void OnHeaderTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedContentControl)d;

        ctrl.OnHeaderTemplateSelectorChanged((DataTemplateSelector)e.OldValue, (DataTemplateSelector)e.NewValue);
    }

    protected virtual void OnHeaderTemplateSelectorChanged(DataTemplateSelector oldHeaderTemplateSelector,
        DataTemplateSelector newHeaderTemplateSelector)
    {
        Helper.CheckTemplateAndTemplateSelector("Header", HeaderTemplateProperty, HeaderTemplateSelectorProperty, this);
    }

    private static void OnHeaderStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (HeaderedContentControl)d;
        ctrl.OnHeaderStringFormatChanged((string)e.OldValue, (string)e.NewValue);
    }

    protected virtual void OnHeaderStringFormatChanged(string oldHeaderStringFormat, string newHeaderStringFormat)
    {
    }


    internal override string GetPlainText()
    {
        return ContentObjectToString(Header);
    }


    internal void PrepareHeaderedContentControl(object item,
        DataTemplate itemTemplate,
        DataTemplateSelector itemTemplateSelector,
        string stringFormat)
    {
        if (item != this)
        {
            // don't treat Content as a logical child
            ContentIsNotLogical = true;
            HeaderIsNotLogical = true;

            if (ContentIsItem || !HasNonDefaultValue(ContentProperty))
            {
                Content = item;
                ContentIsItem = true;
            }

            // Visuals can't be placed in both Header and Content, but data can
            if (item is not Visual && (HeaderIsItem || !HasNonDefaultValue(HeaderProperty)))
            {
                Header = item;
                HeaderIsItem = true;
            }

            if (itemTemplate != null)
                SetValue(HeaderTemplateProperty, itemTemplate);
            if (itemTemplateSelector != null)
                SetValue(HeaderTemplateSelectorProperty, itemTemplateSelector);
            if (stringFormat != null)
                SetValue(HeaderStringFormatProperty, stringFormat);
        }
        else
        {
            ContentIsNotLogical = false;
        }
    }

    internal void ClearHeaderedContentControl(object item)
    {
        if (item != this)
        {
            if (ContentIsItem) Content = BindingExpressionBase.DisconnectedItem;

            if (HeaderIsItem) Header = BindingExpressionBase.DisconnectedItem;
        }
    }


    public override string ToString()
    {
        var typeText = GetType().ToString();
        var headerText = string.Empty;
        var contentText = string.Empty;
        var valuesDefined = false;

        // Accessing Header's content may be thread sensitive
        if (CheckAccess())
        {
            headerText = ContentObjectToString(Header);
            contentText = ContentObjectToString(Content);
            valuesDefined = true;
        }
        else
        {
            //Not on dispatcher, try posting to the dispatcher with 20ms timeout
            Dispatcher.Invoke(DispatcherPriority.Send, new TimeSpan(0, 0, 0, 0, 20), new DispatcherOperationCallback(
                delegate
                {
                    headerText = ContentObjectToString(Header);
                    contentText = ContentObjectToString(Content);
                    valuesDefined = true;
                    return null;
                }), null);
        }

        // If header and content text are defined
        if (valuesDefined)
            return SR.Format(SR.ToStringFormatString_HeaderedContentControl, typeText, headerText, contentText);

        // Not able to access the dispatcher
        return typeText;
    }
}