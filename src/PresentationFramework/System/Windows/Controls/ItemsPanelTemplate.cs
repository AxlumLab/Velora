// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: ItemsPanelTemplate describes how ItemsPresenter creates the panel
//     that manages layout of containers for an ItemsControl.
//

namespace System.Windows.Controls;

public class ItemsPanelTemplate : FrameworkTemplate
{
    public ItemsPanelTemplate()
    {
    }

    public ItemsPanelTemplate(FrameworkElementFactory root)
    {
        VisualTree = root;
    }


    //
    //  TargetType for ItemsPanelTemplate. This is override is
    //  so FrameworkTemplate can see this property.
    //
    internal override Type TargetTypeInternal => DefaultTargetType;

    // Target type of ItemsPanelTemplate is ItemsPresenter
    internal static Type DefaultTargetType => typeof(ItemsPresenter);

    // Subclasses must provide a way for the parser to directly set the
    // target type.  For ItemsPanelTemplate, this is not allowed.
    internal override void SetTargetTypeInternal(Type targetType)
    {
        throw new InvalidOperationException(SR.TemplateNotTargetType);
    }


    //
    // ProcessTemplateBeforeSeal
    //
    // This is used in the case of templates defined with FEFs.  For templates
    // in Baml (the typical case), see the OnApply override.
    //
    // 1. Verify that
    //      a. root element is a Panel
    // 2. Set IsItemsHost = true
    //

    internal override void ProcessTemplateBeforeSeal()
    {
        FrameworkElementFactory root;

        if (HasContent)
        {
            // This is a Baml-style template

            // Validate the root type (it must be a Panel)

            var templateHolder = Template;
            var panelType = templateHolder.SchemaContext.GetXamlType(typeof(Panel));
            if (templateHolder.RootType == null || !templateHolder.RootType.CanAssignTo(panelType))
                throw new InvalidOperationException(SR.Format(SR.ItemsPanelNotAPanel, templateHolder.RootType));
        }

        else if ((root = VisualTree) != null)
        {
            // This is a FEF-style template
            if (!typeof(Panel).IsAssignableFrom(root.Type))
                throw new InvalidOperationException(SR.Format(SR.ItemsPanelNotAPanel, root.Type));

            root.SetValue(Panel.IsItemsHostProperty, true);
        }
    }


    protected override void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
        // Must have a non-null feTemplatedParent
        ArgumentNullException.ThrowIfNull(templatedParent);

        // A ItemsPanelTemplate must be applied to an ItemsPresenter
        if (templatedParent is not ItemsPresenter)
            throw new ArgumentException(SR.Format(SR.TemplateTargetTypeMismatch, "ItemsPresenter",
                templatedParent.GetType().Name));
    }
}