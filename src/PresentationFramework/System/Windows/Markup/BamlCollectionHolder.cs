// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Reflection;

namespace System.Windows.Markup;

// Helper class that holds a collection for a property.  This class
// replaces the old BamlDictionaryHolder and BamlArrayHolder classes
internal class BamlCollectionHolder
{
    private readonly short _attributeId;
    private readonly BamlRecordReader _reader;

    private bool _isPropertyValueSet;
    private IHaveResources _resourcesParent; // for fast-tracking Resources properties

    internal BamlCollectionHolder()
    {
    }

    internal BamlCollectionHolder(BamlRecordReader reader, object parent, short attributeId) :
        this(reader, parent, attributeId, true)
    {
    }

    internal BamlCollectionHolder(BamlRecordReader reader, object parent, short attributeId, bool needDefault)
    {
        _reader = reader;
        Parent = parent;
        PropertyDefinition = new WpfPropertyDefinition(reader, attributeId, parent is DependencyObject);
        _attributeId = attributeId;

        if (needDefault) InitDefaultValue();

        CheckReadOnly();
    }

    // the collection stored for a given property
    internal object Collection { get; set; }

    // helper that casts the collection as an IList
    internal IList List => Collection as IList;

    // helper that casts the collection as an IDictionary
    internal IDictionary Dictionary => Collection as IDictionary;

    // helper that casts the collection as an ArrayExtension
    internal ArrayExtension ArrayExt => Collection as ArrayExtension;

    // the default collection to be used in case the property does not have an explicit tag
    internal object DefaultCollection { get; private set; }

    // the PropertyDefinition associated with the BamlCollectionHolder's property
    internal WpfPropertyDefinition PropertyDefinition { get; }

    // the return type of the BamlCollectionHolder's property's getter
    internal Type PropertyType =>
        _resourcesParent != null ? typeof(ResourceDictionary) : PropertyDefinition.PropertyType;

    // the parent object of this collection holder
    internal object Parent { get; }

    // returns true if the property cannot be set
    internal bool ReadOnly { get; set; }

    // returns true if the property has an explicit tag, so items should not be added to it directly
    internal bool IsClosed { get; set; }

    internal string AttributeName => _reader.GetPropertyNameFromAttributeId(_attributeId);

    // set the property associated with the collection holder to the value of the holder's collection
    internal void SetPropertyValue()
    {
        // Do if the property value has not been set before this
        if (!_isPropertyValueSet)
        {
            _isPropertyValueSet = true;

            // the order of precedence is the fast-tracked Resources property, then DP, then the attached property
            // setter, then the property info
            if (_resourcesParent != null)
            {
                _resourcesParent.Resources = (ResourceDictionary)Collection;
            }
            else if (PropertyDefinition.DependencyProperty != null)
            {
                var dpParent = Parent as DependencyObject;
                if (dpParent == null) _reader.ThrowException(nameof(SR.ParserParentDO), Parent.ToString());
                _reader.SetDependencyValue(dpParent, PropertyDefinition.DependencyProperty, Collection);
            }
            else if (PropertyDefinition.AttachedPropertySetter != null)
            {
                PropertyDefinition.AttachedPropertySetter.Invoke(null, [Parent, Collection]);
            }
            else if (PropertyDefinition.PropertyInfo != null)
            {
                PropertyDefinition.PropertyInfo.SetValue(Parent,
                    Collection, BindingFlags.Instance |
                                BindingFlags.Public | BindingFlags.FlattenHierarchy,
                    null, null, TypeConverterHelper.InvariantEnglishUS);
            }
            else
            {
                _reader.ThrowException(nameof(SR.ParserCantGetDPOrPi), AttributeName);
            }
        }
    }

    // Initialize the collection holder, by setting its property definition and default value (retrieved
    // from the property definition).
    internal void InitDefaultValue()
    {
        if (AttributeName == "Resources" &&
            Parent is IHaveResources)
        {
            // "Fast Path" handling of Resources non-DP property
            _resourcesParent = (IHaveResources)Parent;
            DefaultCollection = _resourcesParent.Resources;
        }

        // the order of precedence according to the spec is DP, then attached property, then PropertyInfo
        else if (PropertyDefinition.DependencyProperty != null)
        {
            DefaultCollection = ((DependencyObject)Parent).GetValue(PropertyDefinition.DependencyProperty);
        }
        else if (PropertyDefinition.AttachedPropertyGetter != null)
        {
            DefaultCollection = PropertyDefinition.AttachedPropertyGetter.Invoke(null, [Parent]);
        }
        else if (PropertyDefinition.PropertyInfo != null)
        {
            if (PropertyDefinition.IsInternal)
            {
                DefaultCollection = XamlTypeMapper.GetInternalPropertyValue(_reader.ParserContext,
                    _reader.ParserContext.RootElement,
                    PropertyDefinition.PropertyInfo,
                    Parent);

                if (DefaultCollection == null)
                    _reader.ThrowException(nameof(SR.ParserCantGetProperty), PropertyDefinition.Name);
            }
            else
            {
                DefaultCollection = PropertyDefinition.PropertyInfo.GetValue(
                    Parent, BindingFlags.Instance |
                            BindingFlags.Public | BindingFlags.FlattenHierarchy,
                    null, null, TypeConverterHelper.InvariantEnglishUS);
            }
        }
        else
        {
            _reader.ThrowException(nameof(SR.ParserCantGetDPOrPi), AttributeName);
        }
    }

    private void CheckReadOnly()
    {
        if (_resourcesParent == null &&
            (PropertyDefinition.DependencyProperty == null || PropertyDefinition.DependencyProperty.ReadOnly) &&
            (PropertyDefinition.PropertyInfo == null || !PropertyDefinition.PropertyInfo.CanWrite) &&
            PropertyDefinition.AttachedPropertySetter == null)
        {
            if (DefaultCollection == null)
                // if the property is read-only and has a null default value, throw an exception
                _reader.ThrowException(nameof(SR.ParserReadOnlyNullProperty), PropertyDefinition.Name);

            // the property is read-only, so we have to use its default value as the dictionary
            ReadOnly = true;
            Collection = DefaultCollection;
        }
    }
}