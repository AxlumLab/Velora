// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: ContentPresenter class
//
// Specs:      Data Styling.mht
//

using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Utility;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public class ContentPresenter : FrameworkElement
{
    [CommonDependencyProperty] public static readonly DependencyProperty RecognizesAccessKeyProperty =
        DependencyProperty.Register(
            "RecognizesAccessKey",
            typeof(bool),
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    // Any change in Content properties affectes layout measurement since
    // a new template may be used. On measurement,
    // ApplyTemplate will be invoked leading to possible application
    // of a new template.
    [CommonDependencyProperty] public static readonly DependencyProperty ContentProperty =
        ContentControl.ContentProperty.AddOwner(
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnContentChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty ContentTemplateProperty =
        ContentControl.ContentTemplateProperty.AddOwner(
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnContentTemplateChanged));


    [CommonDependencyProperty] public static readonly DependencyProperty ContentTemplateSelectorProperty =
        ContentControl.ContentTemplateSelectorProperty.AddOwner(
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnContentTemplateSelectorChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ContentStringFormatProperty =
        DependencyProperty.Register(
            "ContentStringFormat",
            typeof(string),
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata(
                null,
                OnContentStringFormatChanged));

    [CommonDependencyProperty] public static readonly DependencyProperty ContentSourceProperty =
        DependencyProperty.Register(
            "ContentSource",
            typeof(string),
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata("Content"));


    internal static readonly DependencyProperty TemplateProperty =
        DependencyProperty.Register(
            "Template",
            typeof(DataTemplate),
            typeof(ContentPresenter),
            new FrameworkPropertyMetadata(
                null, // default value
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnTemplateChanged));

    private static readonly UncommonField<DataTemplate> XMLFormattingTemplateField = new();
    private static readonly UncommonField<DataTemplate> StringFormattingTemplateField = new();
    private static readonly UncommonField<DataTemplate> AccessTextFormattingTemplateField = new();
    private bool _contentIsItem;
    private XmlLanguage _language;


    private DataTemplate _templateCache;

    static ContentPresenter()
    {
        DataTemplate template;
        FrameworkElementFactory text;
        Binding binding;

        // Default template for strings when hosted in ContentPresener with RecognizesAccessKey=true
        template = new DataTemplate();
        text = CreateAccessTextFactory();
        text.SetValue(AccessText.TextProperty, new TemplateBindingExtension(ContentProperty));
        template.VisualTree = text;
        template.Seal();
        AccessTextContentTemplate = template;

        // Default template for strings
        template = new DataTemplate();
        text = CreateTextBlockFactory();
        text.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(ContentProperty));
        template.VisualTree = text;
        template.Seal();
        StringContentTemplate = template;

        // Default template for XmlNodes
        template = new DataTemplate();
        text = CreateTextBlockFactory();
        binding = new Binding
        {
            XPath = "."
        };
        text.SetBinding(TextBlock.TextProperty, binding);
        template.VisualTree = text;
        template.Seal();
        XmlNodeContentTemplate = template;

        // Default template for UIElements
        template = new UseContentTemplate();
        template.Seal();
        UIElementContentTemplate = template;

        // Default template for everything else
        template = new DefaultTemplate();
        template.Seal();
        DefaultContentTemplate = template;

        // Default template selector
        DefaultTemplateSelector = new DefaultSelector();
    }


    public ContentPresenter()
    {
        Initialize();
    }

    public bool RecognizesAccessKey
    {
        get => (bool)GetValue(RecognizesAccessKeyProperty);
        set => SetValue(RecognizesAccessKeyProperty, BooleanBoxes.Box(value));
    }

    public object Content
    {
        get => GetValue(ContentControl.ContentProperty);
        set => SetValue(ContentControl.ContentProperty, value);
    }

    public DataTemplate ContentTemplate
    {
        get => (DataTemplate)GetValue(ContentControl.ContentTemplateProperty);
        set => SetValue(ContentControl.ContentTemplateProperty, value);
    }

    public DataTemplateSelector ContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(ContentControl.ContentTemplateSelectorProperty);
        set => SetValue(ContentControl.ContentTemplateSelectorProperty, value);
    }


    [Bindable(true)]
    [CustomCategory("Content")]
    public string ContentStringFormat
    {
        get => (string)GetValue(ContentStringFormatProperty);
        set => SetValue(ContentStringFormatProperty, value);
    }

    public string ContentSource
    {
        get => GetValue(ContentSourceProperty) as string;
        set => SetValue(ContentSourceProperty, value);
    }


    internal static DataTemplate AccessTextContentTemplate { get; }

    internal static DataTemplate StringContentTemplate { get; }

    // Internal Helper so the FrameworkElement could see this property
    internal override FrameworkTemplate TemplateInternal => Template;

    // Internal Helper so the FrameworkElement could see the template cache
    internal override FrameworkTemplate TemplateCache
    {
        get => _templateCache;
        set => _templateCache = (DataTemplate)value;
    }

    internal bool TemplateIsCurrent { get; private set; }


    private static DataTemplate XmlNodeContentTemplate { get; }

    private static DataTemplate UIElementContentTemplate { get; }

    private static DataTemplate DefaultContentTemplate { get; }

    private static DefaultSelector DefaultTemplateSelector { get; }

    private DataTemplate FormattingAccessTextContentTemplate
    {
        get
        {
            var template = AccessTextFormattingTemplateField.GetValue(this);
            if (template == null)
            {
                Binding binding = new()
                {
                    StringFormat = ContentStringFormat
                };

                var text = CreateAccessTextFactory();
                text.SetBinding(AccessText.TextProperty, binding);

                template = new DataTemplate
                {
                    VisualTree = text
                };
                template.Seal();

                AccessTextFormattingTemplateField.SetValue(this, template);
            }

            return template;
        }
    }

    private DataTemplate FormattingStringContentTemplate
    {
        get
        {
            var template = StringFormattingTemplateField.GetValue(this);
            if (template == null)
            {
                Binding binding = new()
                {
                    StringFormat = ContentStringFormat
                };

                var text = CreateTextBlockFactory();
                text.SetBinding(TextBlock.TextProperty, binding);

                template = new DataTemplate
                {
                    VisualTree = text
                };
                template.Seal();

                StringFormattingTemplateField.SetValue(this, template);
            }

            return template;
        }
    }

    private DataTemplate FormattingXmlNodeContentTemplate
    {
        get
        {
            var template = XMLFormattingTemplateField.GetValue(this);
            if (template == null)
            {
                Binding binding = new()
                {
                    XPath = ".",
                    StringFormat = ContentStringFormat
                };

                var text = CreateTextBlockFactory();
                text.SetBinding(TextBlock.TextProperty, binding);

                template = new DataTemplate
                {
                    VisualTree = text
                };
                template.Seal();

                XMLFormattingTemplateField.SetValue(this, template);
            }

            return template;
        }
    }


    private DataTemplate Template
    {
        get => _templateCache;
        set => SetValue(TemplateProperty, value);
    }

    // return true if the template was chosen by SelectTemplateForString
    private bool IsUsingDefaultStringTemplate
    {
        get
        {
            if (Template == StringContentTemplate ||
                Template == AccessTextContentTemplate)
                return true;

            DataTemplate template;

            template = StringFormattingTemplateField.GetValue(this);
            if (template != null && template == Template) return true;

            template = AccessTextFormattingTemplateField.GetValue(this);
            if (template != null && template == Template) return true;

            return false;
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 28;

    private void Initialize()
    {
        // Initialize the _templateCache to the default value for TemplateProperty.
        // If the default value is non-null then wire it to the current instance.
        var metadata = TemplateProperty.GetMetadata(DependencyObjectType);
        var defaultValue = (DataTemplate)metadata.DefaultValue;
        if (defaultValue != null)
            OnTemplateChanged(this,
                new DependencyPropertyChangedEventArgs(TemplateProperty, metadata, null, defaultValue));

        DataContext = null; // this presents a uniform view:  CP always has local DC
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentPresenter)d;

        // if we're already marked to reselect the template, there's nothing more to do
        if (!ctrl.TemplateIsCurrent)
            return;

        bool mismatch;

        if (e.NewValue == BindingExpressionBase.DisconnectedItem)
        {
            mismatch = false; // do not change templates when disconnecting
        }
        else if (ctrl.ContentTemplate != null)
        {
            mismatch = false; // explicit template - matches by fiat
        }
        else if (ctrl.ContentTemplateSelector != null)
        {
            mismatch = true; // template selector - always re-select
        }
        else if (ctrl.Template == UIElementContentTemplate)
        {
            mismatch = true; // direct template - always re-apply
            ctrl.Template = null; // and release the old content so it can be re-used elsewhere
        }
        else if (ctrl.Template == DefaultContentTemplate)
        {
            mismatch = true; // default template - always re-apply
        }
        else
        {
            // implicit template - matches if data types agree
            // unused
            var oldDataType = DataTypeForItem(e.OldValue, ctrl, out var type);
            var newDataType = DataTypeForItem(e.NewValue, ctrl, out type);
            mismatch = oldDataType != newDataType;

            // but mismatch if we're displaying strings via a default template
            // and the presence of an AccessKey changes
            if (!mismatch &&
                ctrl.RecognizesAccessKey &&
                ReferenceEquals(typeof(string), newDataType) &&
                ctrl.IsUsingDefaultStringTemplate)
            {
                var oldString = (string)e.OldValue;
                var newString = (string)e.NewValue;
                var oldHasAccessKey = oldString.IndexOf(AccessText.AccessKeyMarker) > -1;
                var newHasAccessKey = newString.IndexOf(AccessText.AccessKeyMarker) > -1;

                if (oldHasAccessKey != newHasAccessKey) mismatch = true;
            }
        }

        // if the content and (old) template don't match, reselect the template
        if (mismatch) ctrl.TemplateIsCurrent = false;

        // keep the DataContext in sync with Content
        if (ctrl.TemplateIsCurrent && ctrl.Template != UIElementContentTemplate) ctrl.DataContext = e.NewValue;
    }

    private static void OnContentTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentPresenter)d;
        ctrl.TemplateIsCurrent = false;
        ctrl.OnContentTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
    }

    protected virtual void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        Helper.CheckTemplateAndTemplateSelector("Content", ContentTemplateProperty, ContentTemplateSelectorProperty,
            this);

        // if ContentTemplate is really changing, remove the old template
        Template = null;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeContentTemplateSelector()
    {
        return false;
    }

    private static void OnContentTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentPresenter)d;
        ctrl.TemplateIsCurrent = false;
        ctrl.OnContentTemplateSelectorChanged((DataTemplateSelector)e.OldValue, (DataTemplateSelector)e.NewValue);
    }

    protected virtual void OnContentTemplateSelectorChanged(DataTemplateSelector oldContentTemplateSelector,
        DataTemplateSelector newContentTemplateSelector)
    {
        Helper.CheckTemplateAndTemplateSelector("Content", ContentTemplateProperty, ContentTemplateSelectorProperty,
            this);

        // if ContentTemplateSelector is really changing (and in use), remove the old template
        Template = null;
    }

    private static void OnContentStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (ContentPresenter)d;
        ctrl.OnContentStringFormatChanged((string)e.OldValue, (string)e.NewValue);
    }

    protected virtual void OnContentStringFormatChanged(string oldContentStringFormat, string newContentStringFormat)
    {
        // force on-demand regeneration of the formatting templates for XML and String content
        XMLFormattingTemplateField.ClearValue(this);
        StringFormattingTemplateField.ClearValue(this);
        AccessTextFormattingTemplateField.ClearValue(this);
    }


    internal override void OnPreApplyTemplate()
    {
        base.OnPreApplyTemplate();

        // If we're inflating our visual tree but our TemplatedParent is null,
        // we might have been removed from the visual tree but not have had
        // our ContentProperty invalidated.  This would mean that when we go
        // to reparent our content, we'll be looking at a stale cache.  Make
        // sure to invalidate the Content property in this case.
        if (TemplatedParent == null)
            // call GetValueCore to get this value from its TemplatedParent
            InvalidateProperty(ContentProperty);

        // If the ContentPresenter is using "default expansion", the result
        // depends on the Language property.  There is no notification when it
        // changes (i.e. no virtual OnLanguageChanged method), but it is marked
        // as AffectsMeasure, so the CP will be re-measured and will call into
        // OnPreApplyTemplate.  At this point, if Language has changed (and if
        // we're actually using it), invalidate the template.  This will cause
        // DoDefaultExpansion to run again with the new language.
        if (_language != null && _language != Language) TemplateIsCurrent = false;

        if (!TemplateIsCurrent)
        {
            EnsureTemplate();
            TemplateIsCurrent = true;
        }
    }


    protected override Size MeasureOverride(Size constraint)
    {
        return Helper.MeasureElementWithSingleChild(this, constraint);
    }


    protected override Size ArrangeOverride(Size arrangeSize)
    {
        return Helper.ArrangeElementWithSingleChild(this, arrangeSize);
    }


    protected virtual DataTemplate ChooseTemplate()
    {
        DataTemplate template = null;
        var content = Content;

        // ContentTemplate has first stab
        template = ContentTemplate;

        // no ContentTemplate set, try ContentTemplateSelector
        if (template == null)
            if (ContentTemplateSelector != null)
                template = ContentTemplateSelector.SelectTemplate(content, this);

        // if that failed, try the default TemplateSelector
        template ??= DefaultTemplateSelector.SelectTemplate(content, this);

        return template;
    }


    internal void PrepareContentPresenter(object item,
        DataTemplate itemTemplate,
        DataTemplateSelector itemTemplateSelector,
        string stringFormat)
    {
        if (item != this)
        {
            // copy templates from parent ItemsControl
            if (_contentIsItem || !HasNonDefaultValue(ContentProperty))
            {
                Content = item;
                _contentIsItem = true;
            }

            if (itemTemplate != null)
                SetValue(ContentTemplateProperty, itemTemplate);
            if (itemTemplateSelector != null)
                SetValue(ContentTemplateSelectorProperty, itemTemplateSelector);
            if (stringFormat != null)
                SetValue(ContentStringFormatProperty, stringFormat);
        }
    }

    internal void ClearContentPresenter(object item)
    {
        if (item != this)
            if (_contentIsItem)
                Content = BindingExpressionBase.DisconnectedItem;
    }

    internal static object DataTypeForItem(object item, DependencyObject target, out Type type)
    {
        if (item == null)
        {
            type = null;
            return null;
        }

        object dataType;
        type = ReflectionHelper.GetReflectionType(item);

        if (SystemXmlLinqHelper.IsXElement(item))
        {
            dataType = SystemXmlLinqHelper.GetXElementTagName(item);
            type = null;
        }
        else if (SystemXmlHelper.IsXmlNode(item))
        {
            dataType = SystemXmlHelper.GetXmlTagName(item, target);
            type = null;
        }
        else if (type == typeof(object))
        {
            dataType = null; // don't search for Object - perf
        }
        else
        {
            dataType = type;
        }

        return dataType;
    }

    // called when a resource change affects implicit data templates
    internal void ReevaluateTemplate()
    {
        // run the template algorithm again
        if (Template != ChooseTemplate())
        {
            // if it chooses a different template, mark the current template
            // as no longer current, and ask for re-measure
            TemplateIsCurrent = false;
            InvalidateMeasure();
        }
    }

    // Internal helper so FrameworkElement could see call the template changed virtual
    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        OnTemplateChanged((DataTemplate)oldTemplate, (DataTemplate)newTemplate);
    }

    // Property invalidation callback invoked when TemplateProperty is invalidated
    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (ContentPresenter)d;
        StyleHelper.UpdateTemplateCache(c, (FrameworkTemplate)e.OldValue, (FrameworkTemplate)e.NewValue,
            TemplateProperty);
    }

    protected virtual void OnTemplateChanged(DataTemplate oldTemplate, DataTemplate newTemplate)
    {
    }


    private void EnsureTemplate()
    {
        var oldTemplate = Template;
        DataTemplate newTemplate = null;

        for (TemplateIsCurrent = false; !TemplateIsCurrent;)
        {
            // normally this loop will execute exactly once.  The only exception
            // is when setting the DataContext causes the ContentTemplate or
            // ContentTemplateSelector to change, presumably because they are
            // themselves data-bound (see bug 128119).  In that case, we need
            // to call ChooseTemplate again, to pick up the new template.
            // We detect this case because _templateIsCurrent is reset to false
            // in OnContentTemplate[Selector]Changed, causing a second iteration
            // of the loop.
            TemplateIsCurrent = true;
            newTemplate = ChooseTemplate();

            // if the template is changing, it's important that the code that cleans
            // up the old template runs while the CP's DataContext is still set to
            // the old Content.  The way to get this effect is:
            //      a. change the template to null
            //      b. change the data context
            //      c. change the template to the new value

            if (oldTemplate != newTemplate) Template = null;

            if (newTemplate != UIElementContentTemplate)
                // set data context to the content, so that the template can bind to
                // properties of the content.
                DataContext = Content;
            else
                // If we're using the content directly, clear the data context.
                // The content expects to inherit.
                ClearValue(DataContextProperty);
        }

        Template = newTemplate;

        // if the template didn't change, we still need to force the content for the template to be regenerated;
        // so call StyleHelper's DoTemplateInvalidations directly
        if (oldTemplate == newTemplate) StyleHelper.DoTemplateInvalidations(this, oldTemplate);
    }

    // Select a template for string content
    private DataTemplate SelectTemplateForString(string s)
    {
        DataTemplate template;
        var format = ContentStringFormat;

        if (RecognizesAccessKey && s.IndexOf(AccessText.AccessKeyMarker) > -1)
            template = string.IsNullOrEmpty(format) ? AccessTextContentTemplate : FormattingAccessTextContentTemplate;
        else
            template = string.IsNullOrEmpty(format) ? StringContentTemplate : FormattingStringContentTemplate;

        return template;
    }


    // Select a template for XML content
    private DataTemplate SelectTemplateForXML()
    {
        return string.IsNullOrEmpty(ContentStringFormat) ? XmlNodeContentTemplate : FormattingXmlNodeContentTemplate;
    }

    // ContentPresenter often has occasion to display text.  The TextBlock it uses
    // should get the values for various text-related properties (foreground, fonts,
    // decoration, trimming) from the governing ContentControl.  The following
    // two methods accomplish this - first for the case where the TextBlock appears
    // in a true template, then for the case where the TextBlock is created on
    // demand via BuildVisualTree.

    // Create a FEF for a AccessText, to be used in a default template
    internal static FrameworkElementFactory CreateAccessTextFactory()
    {
        FrameworkElementFactory text = new(typeof(AccessText));

        return text;
    }

    // Create a FEF for a TextBlock, to be used in a default template
    internal static FrameworkElementFactory CreateTextBlockFactory()
    {
        FrameworkElementFactory text = new(typeof(TextBlock));

        return text;
    }

    // Create a TextBlock, to be used in a default "template" (via BuildVisualTree)
    private static TextBlock CreateTextBlock(ContentPresenter container)
    {
        TextBlock text = new();

        return text;
    }

    // Cache the Language property when it's used by DoDefaultExpansion, so
    // that we can detect changes.  (This could also be done by a virtual
    // OnLanguageChanged method, if FrameworkElement ever defines one.)
    private void CacheLanguage(XmlLanguage language)
    {
        _language = language;
    }


    // Template for displaying UIElements - use the UIElement itself
    private class UseContentTemplate : DataTemplate
    {
        public UseContentTemplate()
        {
            // We need to preserve the treeState cache on a container node
            // even after all its logical children have been added. This is so the
            // construction of the template visual tree nodes can consume the cache.
            // This member helps us know whether we should retain the cache for
            // special scenarios when the visual tree is being built via BuildVisualTree
            CanBuildVisualTree = true;
        }

        internal override bool BuildVisualTree(FrameworkElement container)
        {
            var content = ((ContentPresenter)container).Content;
            if (content is not UIElement e)
            {
                var tc = TypeDescriptor.GetConverter(ReflectionHelper.GetReflectionType(content));
                Debug.Assert(tc.CanConvertTo(typeof(UIElement)));
                e = (UIElement)tc.ConvertTo(content, typeof(UIElement));
            }

            StyleHelper.AddCustomTemplateRoot(container, e);

            return true;
        }
    }


    // template for displaying content when all else fails
    private class DefaultTemplate : DataTemplate
    {
        public DefaultTemplate()
        {
            // We need to preserve the treeState cache on a container node
            // even after all its logical children have been added. This is so the
            // construction of the template visual tree nodes can consume the cache.
            // This member helps us know whether we should retain the cache for
            // special scenarios when the visual tree is being built via BuildVisualTree
            CanBuildVisualTree = true;
        }

        //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
        internal override bool BuildVisualTree(FrameworkElement container)
        {
            var tracingEnabled = EventTrace.IsEnabled(EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Info);
            if (tracingEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientStringBegin,
                    EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Info, "ContentPresenter.BuildVisualTree");
            try
            {
                var cp = (ContentPresenter)container;
                Visual result = DefaultExpansion(cp.Content, cp);
                return result != null;
            }
            finally
            {
                if (tracingEnabled)
                    EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientStringEnd,
                        EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Info,
                        string.Create(CultureInfo.InvariantCulture,
                            $"ContentPresenter.BuildVisualTree for CP {container.GetHashCode()}"));
            }
        }

        private UIElement DefaultExpansion(object content, ContentPresenter container)
        {
            if (content == null)
                return null;

            var textBlock = CreateTextBlock(container);
            textBlock.IsContentPresenterContainer =
                true; // this is done so that the TextBlock does not steal away the logical child
            if (container != null)
                StyleHelper.AddCustomTemplateRoot(
                    container,
                    textBlock,
                    false, // Do not need to check for existing visual parent since we just created it
                    true); // set treeState cache on the Text instance created

            DoDefaultExpansion(textBlock, content, container);

            return textBlock;
        }

        private void DoDefaultExpansion(TextBlock textBlock, object content, ContentPresenter container)
        {
            Debug.Assert(content is not string and not UIElement); // these are handled by different templates


            if (content is Inline inline)
            {
                textBlock.Inlines.Add(inline);
            }
            else
            {
                var succeeded = false;
                string stringFormat;
                var language = container.Language;
                var culture = language.GetSpecificCulture();
                container.CacheLanguage(language);

                if ((stringFormat = container.ContentStringFormat) != null)
                    try
                    {
                        stringFormat = Helper.GetEffectiveStringFormat(stringFormat);
                        textBlock.Text = string.Format(culture, stringFormat, content);
                        succeeded = true;
                    }
                    catch (FormatException)
                    {
                    }

                if (!succeeded)
                {
                    var tc = TypeDescriptor.GetConverter(ReflectionHelper.GetReflectionType(content));
                    TypeContext context = new(content);
                    if (tc != null && tc.CanConvertTo(context, typeof(string)))
                    {
                        textBlock.Text = (string)tc.ConvertTo(context, culture, content, typeof(string));
                    }
                    else
                    {
                        Debug.Assert(!(tc != null &&
                                       tc.CanConvertTo(typeof(UIElement)))); // this is handled by a different template
                        textBlock.Text = string.Format(culture, "{0}", content);
                    }
                }
            }
        }

        // Some type converters need the actual object that will be converted
        // in order to answer the CanConvertTo question.  (WPF's own CommandConverter
        // is an example)   We make this object available
        // via ITypeDescriptorContext.Instance.
        private class TypeContext : ITypeDescriptorContext
        {
            private readonly object _instance;

            public TypeContext(object instance)
            {
                _instance = instance;
            }

            IContainer ITypeDescriptorContext.Container => null;
            object ITypeDescriptorContext.Instance => _instance;
            PropertyDescriptor ITypeDescriptorContext.PropertyDescriptor => null;

            void ITypeDescriptorContext.OnComponentChanged()
            {
            }

            bool ITypeDescriptorContext.OnComponentChanging()
            {
                return false;
            }

            object IServiceProvider.GetService(Type serviceType)
            {
                return null;
            }
        }
    }

    private class DefaultSelector : DataTemplateSelector
    {
        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            DataTemplate template = null;

            // Lookup template for typeof(Content) in resource dictionaries.
            if (item != null)
                template = (DataTemplate)FindTemplateResourceInternal(container, item, typeof(DataTemplate));

            // default templates for well known types:
            if (template == null)
            {
                TypeConverter tc = null;

                if (item is string s)
                    template = ((ContentPresenter)container).SelectTemplateForString(s);
                else if (item is UIElement)
                    template = UIElementContentTemplate;
                else if (SystemXmlHelper.IsXmlNode(item))
                    template = ((ContentPresenter)container).SelectTemplateForXML();
                else if (item is Inline)
                    template = DefaultContentTemplate;
                else if (item != null &&
                         (tc = TypeDescriptor.GetConverter(ReflectionHelper.GetReflectionType(item))) != null &&
                         tc.CanConvertTo(typeof(UIElement)))
                    template = UIElementContentTemplate;
                else
                    template = DefaultContentTemplate;
            }

            return template;
        }
    }
}