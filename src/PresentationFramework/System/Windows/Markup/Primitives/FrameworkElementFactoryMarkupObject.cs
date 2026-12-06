// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Contents:  MarkupObject and MarkupProperty implementations for
//             FrameworkElementFactory
//

using System.Collections;
using System.ComponentModel;

namespace System.Windows.Markup.Primitives;

internal class FrameworkElementFactoryMarkupObject : MarkupObject
{
    private readonly FrameworkElementFactory _factory;

    internal FrameworkElementFactoryMarkupObject(FrameworkElementFactory factory,
        XamlDesignerSerializationManager manager)
    {
        Debug.Assert(factory != null);
        _factory = factory;
        Manager = manager;
    }

    public override AttributeCollection Attributes => TypeDescriptor.GetAttributes(ObjectType);

    public override Type ObjectType
    {
        get
        {
            if (_factory.Type != null)
                return _factory.Type;
            return typeof(string);
        }
    }

    public override object Instance => _factory;

    internal IValueSerializerContext Context { get; private set; }

    internal XamlDesignerSerializationManager Manager { get; }

    public override void AssignRootContext(IValueSerializerContext context)
    {
        Context = context;
    }

    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        // This #if is included to make this implementation easier to test outside the assembly.
        // This is the only place in ElementItem and FrameworkElementItem where internal members
        // are accessed that cannot be easily copied by the host.
        if (_factory.Type == null)
        {
            if (_factory.Text != null) yield return new FrameworkElementFactoryStringContent(_factory, this);
        }
        else
        {
            var propertyValues = _factory.PropertyValues;
            for (var i = 0; i < propertyValues.Count; i++)
                if (propertyValues[i].Property != XmlAttributeProperties.XmlnsDictionaryProperty)
                    yield return new FrameworkElementFactoryProperty(propertyValues[i], this);

            ElementMarkupObject item = new(_factory, Manager);
            foreach (var property in item.Properties)
                if (property.Name == "Triggers" && property.Name == "Storyboard")
                    yield return property;

            if (_factory.FirstChild != null)
            {
                if (_factory.FirstChild.Type == null)
                    yield return new FrameworkElementFactoryStringContent(_factory.FirstChild, this);
                else
                    yield return new FrameworkElementFactoryContent(_factory, this);
            }
        }
    }
}

internal class FrameworkElementFactoryProperty : ElementPropertyBase
{
    private readonly FrameworkElementFactoryMarkupObject _item;
    private PropertyDescriptor _descriptor;

    private bool _descriptorCalculated;

    private PropertyValue _propertyValue;

    public FrameworkElementFactoryProperty(PropertyValue propertyValue, FrameworkElementFactoryMarkupObject item) :
        base(item.Manager)
    {
        _propertyValue = propertyValue;
        _item = item;
    }

    public override PropertyDescriptor PropertyDescriptor
    {
        get
        {
            if (!_descriptorCalculated)
            {
                _descriptorCalculated = true;
                if (DependencyProperty.FromName(_propertyValue.Property.Name, _item.ObjectType) ==
                    _propertyValue.Property)
                    _descriptor = DependencyPropertyDescriptor.FromProperty(_propertyValue.Property, _item.ObjectType);
            }

            return _descriptor;
        }
    }

    public override bool IsAttached => PropertyDescriptor is DependencyPropertyDescriptor pdp && pdp.IsAttached;

    public override AttributeCollection Attributes
    {
        get
        {
            if (_descriptor != null) return _descriptor.Attributes;

            PropertyDescriptor descriptor =
                DependencyPropertyDescriptor.FromProperty(_propertyValue.Property, _item.ObjectType);
            return descriptor.Attributes;
        }
    }

    public override string Name => _propertyValue.Property.Name;

    public override Type PropertyType => _propertyValue.Property.PropertyType;

    public override DependencyProperty DependencyProperty => _propertyValue.Property;

    public override object Value
    {
        get
        {
            switch (_propertyValue.ValueType)
            {
                case PropertyValueType.Set:
                case PropertyValueType.TemplateBinding:
                    return _propertyValue.Value;
                case PropertyValueType.Resource:
                    return new DynamicResourceExtension(_propertyValue.Value);
                default:
                    Debug.Fail("Unexpected property value type");
                    return null;
            }
        }
    }

    protected override IValueSerializerContext GetItemContext()
    {
        return _item.Context;
    }

    protected override Type GetObjectType()
    {
        return _item.ObjectType;
    }
}

internal class FrameworkElementFactoryContent : ElementPropertyBase
{
    private readonly FrameworkElementFactory _factory;

    private readonly FrameworkElementFactoryMarkupObject _item;

    internal FrameworkElementFactoryContent(FrameworkElementFactory factory, FrameworkElementFactoryMarkupObject item) :
        base(item.Manager)
    {
        _item = item;
        _factory = factory;
    }

    public override string Name => "Content";

    public override bool IsContent => true;

    public override bool IsComposite => true;

    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            var child = _factory.FirstChild;
            while (child != null)
            {
                yield return new FrameworkElementFactoryMarkupObject(child, Manager);
                child = child.NextSibling;
            }
        }
    }

    public override AttributeCollection Attributes => new();

    public override Type PropertyType => typeof(IEnumerable);

    public override object Value => _factory;

    protected override IValueSerializerContext GetItemContext()
    {
        return _item.Context;
    }

    protected override Type GetObjectType()
    {
        return _item.ObjectType;
    }
}

internal class FrameworkElementFactoryStringContent : ElementPropertyBase
{
    private readonly FrameworkElementFactory _factory;

    private readonly FrameworkElementFactoryMarkupObject _item;

    internal FrameworkElementFactoryStringContent(FrameworkElementFactory factory,
        FrameworkElementFactoryMarkupObject item)
        : base(item.Manager)
    {
        _item = item;
        _factory = factory;
    }

    public override string Name => "Content";

    public override bool IsContent => true;

    public override bool IsComposite => false;

    public override bool IsValueAsString => true;

    public override IEnumerable<MarkupObject> Items => Array.Empty<MarkupObject>();

    public override AttributeCollection Attributes => new();

    public override Type PropertyType => typeof(string);

    public override object Value => _factory.Text;

    protected override IValueSerializerContext GetItemContext()
    {
        return _item.Context;
    }

    protected override Type GetObjectType()
    {
        return _item.ObjectType;
    }
}