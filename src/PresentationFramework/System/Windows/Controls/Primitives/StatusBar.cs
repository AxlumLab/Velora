// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls.Primitives;

[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(StatusBarItem))]
public class StatusBar : ItemsControl
{
    public static readonly DependencyProperty ItemContainerTemplateSelectorProperty =
        MenuBase.ItemContainerTemplateSelectorProperty.AddOwner(
            typeof(StatusBar),
            new FrameworkPropertyMetadata(new DefaultItemContainerTemplateSelector()));

    public static readonly DependencyProperty UsesItemContainerTemplateProperty =
        MenuBase.UsesItemContainerTemplateProperty.AddOwner(typeof(StatusBar));

    private static readonly DependencyObjectType _dType;


    private object _currentItem;


    static StatusBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(StatusBar), new FrameworkPropertyMetadata(typeof(StatusBar)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(StatusBar));

        IsTabStopProperty.OverrideMetadata(typeof(StatusBar), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        ItemsPanelTemplate template = new(new FrameworkElementFactory(typeof(DockPanel)));
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(typeof(StatusBar), new FrameworkPropertyMetadata(template));

        ControlsTraceLogger.AddControl(TelemetryControls.StatusBar);
    }

    public ItemContainerTemplateSelector ItemContainerTemplateSelector
    {
        get => (ItemContainerTemplateSelector)GetValue(ItemContainerTemplateSelectorProperty);
        set => SetValue(ItemContainerTemplateSelectorProperty, value);
    }

    public bool UsesItemContainerTemplate
    {
        get => (bool)GetValue(UsesItemContainerTemplateProperty);
        set => SetValue(UsesItemContainerTemplateProperty, value);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    public static ResourceKey SeparatorStyleKey => SystemResourceKey.StatusBarSeparatorStyleKey;

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        var ret = item is StatusBarItem or Separator;
        if (!ret) _currentItem = item;

        return ret;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        var currentItem = _currentItem;
        _currentItem = null;

        if (UsesItemContainerTemplate)
        {
            var itemContainerTemplate = ItemContainerTemplateSelector.SelectTemplate(currentItem, this);
            if (itemContainerTemplate != null)
            {
                object itemContainer = itemContainerTemplate.LoadContent();
                if (itemContainer is StatusBarItem or Separator) return itemContainer as DependencyObject;

                throw new InvalidOperationException(SR.Format(SR.InvalidItemContainer, GetType().Name,
                    nameof(StatusBarItem), nameof(Separator), itemContainer));
            }
        }

        return new StatusBarItem();
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        if (element is Separator separator)
        {
            var vs = separator.GetValueSource(StyleProperty, null, out var hasModifiers);
            if (vs <= BaseValueSourceInternal.ImplicitReference)
                separator.SetResourceReference(StyleProperty, SeparatorStyleKey);
            separator.DefaultStyleKey = SeparatorStyleKey;
        }
    }

    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item)
    {
        if (item is Separator) return false;

        return base.ShouldApplyItemContainerStyle(container, item);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new StatusBarAutomationPeer(this);
    }
}