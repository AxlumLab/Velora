// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   A generic class that allow instantiation of a tree of Framework[Content]Elements. 
//   This is used to specify an overall master template for a Control. The control 
//   author defines the default ControlTemplate and the app author can override this.
//
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Navigation;
// PageFunctionBase
// DesignerSerializationVisibilityAttribute & DefaultValue

// DependsOnAttribute

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[DictionaryKeyProperty("TargetType")]
public class ControlTemplate : FrameworkTemplate
{
    // Target type is FrameworkElement by default
    internal static readonly Type DefaultTargetType = typeof(Control);


    private Type _targetType;
    private TriggerCollection _triggers;

    public ControlTemplate()
    {
    }

    public ControlTemplate(Type targetType)
    {
        ValidateTargetType(targetType, "targetType");
        _targetType = targetType;
    }


    [Ambient]
    [DefaultValue(null)]
    public Type TargetType
    {
        get => _targetType;
        set
        {
            ValidateTargetType(value, "value");
            CheckSealed();
            _targetType = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [DependsOn("VisualTree")]
    [DependsOn("Template")]
    public TriggerCollection Triggers
    {
        get
        {
            if (_triggers == null)
            {
                _triggers = new TriggerCollection();

                // If the template has been sealed prior to this the newly 
                // created TriggerCollection also needs to be sealed
                if (IsSealed) _triggers.Seal();
            }

            return _triggers;
        }
    }


    //
    //  TargetType for ControlTemplate. This is override is 
    //  so FrameworkTemplate can see this property.
    //
    internal override Type TargetTypeInternal
    {
        get
        {
            if (TargetType != null) return TargetType;

            return DefaultTargetType;
        }
    }

    //
    //  Collection of Triggers for a ControlTemplate. This is 
    //  override is so FrameworkTemplate can see this property.
    //
    internal override TriggerCollection TriggersInternal => Triggers;


    protected override void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
        // Must have a non-null feTemplatedParent
        ArgumentNullException.ThrowIfNull(templatedParent);

        // The target type of a ControlTemplate must match the 
        // type of the Control that it is being applied to
        if (_targetType != null && !_targetType.IsInstanceOfType(templatedParent))
            throw new ArgumentException(SR.Format(SR.TemplateTargetTypeMismatch, _targetType.Name,
                templatedParent.GetType().Name));

        // One cannot use a ControlTemplate to template a Control that isn't associated with it
        if (templatedParent.TemplateInternal != this)
            throw new ArgumentException(SR.MustNotTemplateUnassociatedControl);
    }


    // Validate against two rules
    //  1. targetType must not null
    //  2. targetType must be a Control or a subclass of it
    private void ValidateTargetType(Type targetType, string argName)
    {
        if (targetType == null) throw new ArgumentNullException(argName);
        if (!typeof(Control).IsAssignableFrom(targetType) &&
            !typeof(Page).IsAssignableFrom(targetType) &&
            !typeof(PageFunctionBase).IsAssignableFrom(targetType))
            throw new ArgumentException(SR.Format(SR.InvalidControlTemplateTargetType, targetType.Name));
    }

    // Subclasses must provide a way for the parser to directly set the
    // target type.
    internal override void SetTargetTypeInternal(Type targetType)
    {
        TargetType = targetType;
    }
}