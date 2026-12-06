// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: ItemsPresenter object - site of the panel for layout of groups or items.
//
// Specs:       Data Styling.mht
//

using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.NeverLocalize)]
public class ItemsPresenter : FrameworkElement
{
    internal static readonly DependencyProperty TemplateProperty =
        DependencyProperty.Register(
            "Template",
            typeof(ItemsPanelTemplate),
            typeof(ItemsPresenter),
            new FrameworkPropertyMetadata(
                null, // default value
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnTemplateChanged));


    private ItemsPanelTemplate _templateCache;


    internal ItemsControl Owner { get; private set; }

    internal ItemContainerGenerator Generator { get; private set; }

    // Internal Helper so the FrameworkElement could see this property
    internal override FrameworkTemplate TemplateInternal => Template;

    // Internal Helper so the FrameworkElement could see the template cache
    internal override FrameworkTemplate TemplateCache
    {
        get => _templateCache;
        set => _templateCache = (ItemsPanelTemplate)value;
    }


    private ItemsPanelTemplate Template
    {
        get => _templateCache;
        set => SetValue(TemplateProperty, value);
    }

    internal override void OnPreApplyTemplate()
    {
        base.OnPreApplyTemplate();
        AttachToOwner();
    }

    public override void OnApplyTemplate()
    {
        // verify that the template produced a panel with no children
        if (GetVisualChild(0) is not Panel panel || VisualTreeHelper.GetChildrenCount(panel) > 0)
            throw new InvalidOperationException(SR.ItemsPanelNotSingleNode);

        OnPanelChanged(this, EventArgs.Empty);

        base.OnApplyTemplate();
    }


    protected override Size MeasureOverride(Size constraint)
    {
        return Helper.MeasureElementWithSingleChild(this, constraint);
    }


    protected override Size ArrangeOverride(Size arrangeSize)
    {
        return Helper.ArrangeElementWithSingleChild(this, arrangeSize);
    }

    // Internal helper so FrameworkElement could see call the template changed virtual
    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        OnTemplateChanged((ItemsPanelTemplate)oldTemplate, (ItemsPanelTemplate)newTemplate);
    }

    // Property invalidation callback invoked when TemplateProperty is invalidated
    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ip = (ItemsPresenter)d;
        StyleHelper.UpdateTemplateCache(ip, (FrameworkTemplate)e.OldValue, (FrameworkTemplate)e.NewValue,
            TemplateProperty);
    }

    protected virtual void OnTemplateChanged(ItemsPanelTemplate oldTemplate, ItemsPanelTemplate newTemplate)
    {
    }


    internal static ItemsPresenter FromPanel(Panel panel)
    {
        if (panel == null)
            return null;

        return panel.TemplatedParent as ItemsPresenter;
    }

    internal static ItemsPresenter FromGroupItem(GroupItem groupItem)
    {
        if (groupItem == null)
            return null;

        if (VisualTreeHelper.GetParent(groupItem) is not Visual parent)
            return null;

        return VisualTreeHelper.GetParent(parent) as ItemsPresenter;
    }

    internal override void OnAncestorChanged()
    {
        if (TemplatedParent == null)
        {
            UseGenerator(null);
            ClearPanel();
        }

        base.OnAncestorChanged();
    }


    // initialize (called during measure, from ApplyTemplate)
    private void AttachToOwner()
    {
        var templatedParent = TemplatedParent;
        var owner = templatedParent as ItemsControl;
        ItemContainerGenerator generator;

        if (owner != null)
        {
            // top-level presenter - get information from ItemsControl
            generator = owner.ItemContainerGenerator;
        }
        else
        {
            // subgroup presenter - get information from GroupItem
            var parentGI = templatedParent as GroupItem;
            var parentIP = FromGroupItem(parentGI);

            if (parentIP != null)
                owner = parentIP.Owner;

            generator = parentGI?.Generator;
        }

        Owner = owner;
        UseGenerator(generator);

        // create the panel, based either on ItemsControl.ItemsPanel or GroupStyle.Panel
        ItemsPanelTemplate template = null;
        var groupStyle = Generator?.GroupStyle;
        if (groupStyle != null)
        {
            // If GroupStyle.Panel is set then we dont honor ItemsControl.IsVirtualizing
            template = groupStyle.Panel;
            if (template == null)
            {
                // create default Panels
                if (VirtualizingPanel.GetIsVirtualizingWhenGrouping(owner))
                    template = GroupStyle.DefaultVirtualizingStackPanel;
                else
                    template = GroupStyle.DefaultStackPanel;
            }
        }
        else
        {
            // Its a leaf-level ItemsPresenter, therefore pick ItemsControl.ItemsPanel
            template = Owner?.ItemsPanel;
        }

        Template = template;
    }

    private void UseGenerator(ItemContainerGenerator generator)
    {
        if (generator == Generator)
            return;

        Generator?.PanelChanged -= OnPanelChanged;
        Generator = generator;
        Generator?.PanelChanged += OnPanelChanged;
    }

    private void OnPanelChanged(object sender, EventArgs e)
    {
        // something has changed that affects the ItemsPresenter.
        // Re-measure.  This will recalculate everything from scratch.
        InvalidateMeasure();

        //
        // If we're under a ScrollViewer then its ScrollContentPresenter needs to
        // be updated to work with the new panel.
        //

        if (Parent is ScrollViewer parent)
        {
            // If our logical parent is a ScrollViewer then the visual parent is a ScrollContentPresenter.
            var scp = VisualTreeHelper.GetParent(this) as ScrollContentPresenter;

            scp?.HookupScrollingComponents();
        }
    }

    // workaround, pending bug 953483.  The panel is
    // being removed from the tree, so it should release
    // its resources (chiefly - stop listening for generator's
    // ItemsChanged event).  Until there's a mechanism for
    // this, just mark the panel as a non-ItemsHost, so
    // that the next time it gets ItemsChanged it will
    // stop listening.  (See also bug 942265)
    private void ClearPanel()
    {
        var oldPanel = VisualChildrenCount > 0 ? GetVisualChild(0) as Panel : null;
        Type type = null;

        if (Template != null)
        {
            // Get the type of the template content's root

            // Is this a FEF-based template?
            if (Template.VisualTree != null)
            {
                type = Template.VisualTree.Type;
            }

            // Or, is it a (non-empty) Baml-based template?
            else if (Template.HasXamlNodeContent)
            {
                var xType = Template.Template.RootType;
                type = xType.UnderlyingType;
            }
        }

        if (oldPanel != null && oldPanel.GetType() == type) oldPanel.IsItemsHost = false;
    }
}