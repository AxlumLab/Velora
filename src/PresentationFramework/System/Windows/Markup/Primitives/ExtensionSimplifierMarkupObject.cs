// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Text;

namespace System.Windows.Markup.Primitives;

internal class MarkupObjectWrapper : MarkupObject
{
    private readonly MarkupObject _baseObject;

    public MarkupObjectWrapper(MarkupObject baseObject)
    {
        _baseObject = baseObject;
    }

    public override AttributeCollection Attributes => _baseObject.Attributes;

    public override Type ObjectType => _baseObject.ObjectType;

    public override object Instance => _baseObject.Instance;

    public override void AssignRootContext(IValueSerializerContext context)
    {
        _baseObject.AssignRootContext(context);
    }

    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        return _baseObject.GetProperties(mapToConstructorArgs);
    }
}

internal class MarkupPropertyWrapper : MarkupProperty
{
    private readonly MarkupProperty _baseProperty;

    /*
    protected MarkupProperty BaseProperty
    {
        get { return _baseProperty; }
    }
    */

    public MarkupPropertyWrapper(MarkupProperty baseProperty)
    {
        _baseProperty = baseProperty;
    }

    public override AttributeCollection Attributes => _baseProperty.Attributes;

    public override IEnumerable<MarkupObject> Items => _baseProperty.Items;

    public override string Name => _baseProperty.Name;

    public override Type PropertyType => _baseProperty.PropertyType;

    public override string StringValue => _baseProperty.StringValue;

    public override IEnumerable<Type> TypeReferences => _baseProperty.TypeReferences;

    public override object Value => _baseProperty.Value;

    public override DependencyProperty DependencyProperty => _baseProperty.DependencyProperty;

    public override bool IsAttached => _baseProperty.IsAttached;

    public override bool IsComposite => _baseProperty.IsComposite;

    public override bool IsConstructorArgument => _baseProperty.IsConstructorArgument;

    public override bool IsKey => _baseProperty.IsKey;

    public override bool IsValueAsString => _baseProperty.IsValueAsString;

    public override bool IsContent => _baseProperty.IsContent;

    public override PropertyDescriptor PropertyDescriptor => _baseProperty.PropertyDescriptor;

    internal override void VerifyOnlySerializableTypes()
    {
        _baseProperty.VerifyOnlySerializableTypes();
    }
}

internal class ExtensionSimplifierMarkupObject : MarkupObjectWrapper
{
    private IValueSerializerContext _context;

    public ExtensionSimplifierMarkupObject(MarkupObject baseObject, IValueSerializerContext context)
        : base(baseObject)
    {
        _context = context;
    }

    private IEnumerable<MarkupProperty> GetBaseProperties(bool mapToConstructorArgs)
    {
        return base.GetProperties(mapToConstructorArgs);
    }

    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        foreach (var property in GetBaseProperties(mapToConstructorArgs))
            yield return new ExtensionSimplifierProperty(property, _context);
    }

    public override void AssignRootContext(IValueSerializerContext context)
    {
        _context = context;
        base.AssignRootContext(context);
    }
}

internal class ExtensionSimplifierProperty : MarkupPropertyWrapper
{
    private const int EXTENSIONLENGTH = 9; // the number of characters in the string "Extension"
    private readonly IValueSerializerContext _context;

    public ExtensionSimplifierProperty(MarkupProperty baseProperty, IValueSerializerContext context) : base(
        baseProperty)
    {
        _context = context;
    }

    public override bool IsComposite
    {
        get
        {
            // See if we can convert an extension into a string.
            if (!base.IsComposite)
                // If it is already a string then we can.
                return false;

            // If the property is a collection, this property is a composite.
            if (IsCollectionProperty) return true;

            var first = true;
            foreach (var item in Items)
            {
                // If there is more than one MarkupExtension, we can't.
                // If it is not a markup extension we can't.
                if (!first ||
                    !typeof(MarkupExtension).IsAssignableFrom(item.ObjectType))
                    return true;
                first = false;

                // If any of the properties are composite we can't. This is recursive to this
                // routine because of the wrapping below.
                item.AssignRootContext(_context);
                foreach (var property in item.Properties)
                    if (property.IsComposite)
                        return true;
            }

            // We can turn this into a string if we have seen at least one item
            return first;
        }
    }

    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            // Wrap all of the items from the property we are wrapping.
            foreach (var baseItem in GetBaseItems())
            {
                ExtensionSimplifierMarkupObject item = new(baseItem, _context);
                item.AssignRootContext(_context);
                yield return item;
            }
        }
    }

    public override string StringValue
    {
        get
        {
            string result = null;

            if (!base.IsComposite)
            {
                // Escape the text as necessary to avoid being mistaken for a MarkupExtension.
                result = MarkupExtensionParser.AddEscapeToLiteralString(base.StringValue);
            }
            else
            {
                // Convert the markup extension into a string
                foreach (var item in Items)
                {
                    result = ConvertMarkupItemToString(item);
                    break;
                }

                if (result == null)
                {
                    Debug.Fail("No items where found and IsComposite return true");
                    result = "";
                }
            }

            return result;
        }
    }

    private IEnumerable<MarkupObject> GetBaseItems()
    {
        return base.Items;
    }

    private string ConvertMarkupItemToString(MarkupObject item)
    {
        var typeSerializer = _context.GetValueSerializerFor(typeof(Type));
        Debug.Assert(typeSerializer != null, "Could not retrieve typeSerializer for Type");

        // Serialize the markup extension into a string
        StringBuilder resultBuilder = new();
        resultBuilder.Append('{');

        var typeName = typeSerializer.ConvertToString(item.ObjectType, _context);

        if (typeName.EndsWith("Extension", StringComparison.Ordinal))
            // The "Extension" suffix is optional, much like the Attribute suffix of an Attribute.
            // The normalized version is without the suffix.
            resultBuilder.Append(typeName, 0, typeName.Length - EXTENSIONLENGTH);
        else
            resultBuilder.Append(typeName);

        var first = true;
        var propertyWritten = false;

        foreach (var property in item.Properties)
        {
            resultBuilder.Append(first ? " " : ", ");

            first = false;
            if (!property.IsConstructorArgument)
            {
                resultBuilder.Append(property.Name);
                resultBuilder.Append('=');
                propertyWritten = true;
            }
            else
            {
                Debug.Assert(!propertyWritten,
                    "An argument was returned after a property was set. All arguments must be returned first and in order");
            }

            ReadOnlySpan<char> value = property.StringValue;

            if (!value.IsEmpty)
            {
                if (value[0] == '{')
                {
                    if (value.Length > 1 && value[1] == '}')
                    {
                        // It is a literal quote, remove the literals and write the text with escapes.
                        value = value[2..];
                    }
                    else
                    {
                        // It is a nested markup-extension, just insert the text literally.
                        resultBuilder.Append(value);
                        continue;
                    }
                }

                // Escape the string
                for (var i = 0; i < value.Length; i++)
                {
                    var ch = value[i];
                    switch (ch)
                    {
                        case '{':
                            resultBuilder.Append(@"\{");
                            break;
                        case '}':
                            resultBuilder.Append(@"\}");
                            break;
                        case ',':
                            resultBuilder.Append(@"\,");
                            break;
                        default:
                            resultBuilder.Append(ch);
                            break;
                    }
                }
            }
        }

        resultBuilder.Append('}');

        return resultBuilder.ToString();
    }

    internal override void VerifyOnlySerializableTypes()
    {
        base.VerifyOnlySerializableTypes();

        if (base.IsComposite)
            foreach (var item in Items)
            {
                MarkupWriter.VerifyTypeIsSerializable(item.ObjectType);

                foreach (var property in item.Properties) property.VerifyOnlySerializableTypes();
            }
    }
}