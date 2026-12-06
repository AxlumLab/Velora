// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Contents:  MarkupObject and MarkupProperty implementation for 
//             DependencyObject
//
//
//  Class hierarchy in this file:
//
//      (MarkupObject)
//          ElementMarkupObject
//  
//      (MarkupProperty)
//          ElementPropertyBase
//              ElementObjectPropertyBase
//                  ElementProperty
//                  ElementPseudoPropertyBase
//                      ElementKey
//                      ElementConstructorArgument
//                      ElementItemsPseudoProperty
//                      ElementDictionaryItemsPseudoProperty
//          ElementStringValueProperty
//

using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Reflection;

namespace System.Windows.Markup.Primitives;

internal class ElementMarkupObject : MarkupObject
{
    private static readonly object _shouldSerializeCacheLock = new();
    private static readonly Hashtable _shouldSerializeCache = new();
    private static readonly Type[] _shouldSerializeArgsObject = [typeof(DependencyObject)];
    private static readonly Type[] _shouldSerializeArgsManager = [typeof(XamlDesignerSerializationManager)];
    private static readonly Type[] _shouldSerializeArgsMode = [typeof(XamlWriterMode)];

    private static readonly Type[] _shouldSerializeArgsObjectManager =
        [typeof(DependencyObject), typeof(XamlDesignerSerializationManager)];

    private static Attribute[] _propertyAttributes = [new PropertyFilterAttribute(PropertyFilterOptions.SetValues)];

    private readonly object _instance;
    private ElementKey _key;

    internal ElementMarkupObject(object instance, XamlDesignerSerializationManager manager)
    {
        Debug.Assert(instance != null);
        _instance = instance;
        Context = new ElementObjectContext(this, null);
        Manager = manager;
    }

    public override Type ObjectType => _instance.GetType();

    public override object Instance => _instance;

    public override AttributeCollection Attributes => TypeDescriptor.GetAttributes(ObjectType);

    internal IValueSerializerContext Context { get; private set; }

    internal XamlDesignerSerializationManager Manager { get; }

    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        var valueSerializer = ValueSerializer.GetSerializerFor(ObjectType, Context);
        if (valueSerializer != null && valueSerializer.CanConvertToString(_instance, Context))
        {
            yield return new ElementStringValueProperty(this);
            if (_key != null) yield return _key;
        }
        else
        {
            Dictionary<string, string> constructorArguments = null;

            // if this markup item is the value of property in attribute form and the instance
            // it represents is a MarkupExtension, then we return any properties that are 
            // constructor arguments as ElementConstructorArgument markup properties
            if (mapToConstructorArgs && _instance is MarkupExtension)
                if (TryGetConstructorInfoArguments(_instance, out var parameters, out var arguments))
                {
                    var i = 0;
                    foreach (var value in arguments)
                    {
                        constructorArguments ??= new Dictionary<string, string>();
                        // store a list of the parameters that are constructor arguments
                        // so that we don't return those properties again
                        constructorArguments.Add(parameters[i].Name, parameters[i].Name);

                        yield return new ElementConstructorArgument(value, parameters[i++].ParameterType, this);
                    }
                }

            foreach (PropertyDescriptor descriptor in TypeDescriptor.GetProperties(_instance))
            {
                var visibility = descriptor.SerializationVisibility;

                if (visibility != DesignerSerializationVisibility.Hidden &&
                    (!descriptor.IsReadOnly || visibility == DesignerSerializationVisibility.Content) &&
                    ShouldSerialize(descriptor, _instance, Manager))
                {
                    if (visibility == DesignerSerializationVisibility.Content)
                    {
                        // Ensure the collection has content
                        var value = descriptor.GetValue(_instance);
                        if (value == null) continue;

                        if (value is ICollection collection && collection.Count < 1) continue;
                        if (value is IEnumerable enumerable && !enumerable.GetEnumerator().MoveNext()) continue;
                    }

                    if (constructorArguments != null)
                        if (descriptor.Attributes[typeof(ConstructorArgumentAttribute)] is ConstructorArgumentAttribute
                                constructorArgumentAttribute &&
                            constructorArguments.ContainsKey(constructorArgumentAttribute.ArgumentName))
                            // Skip this property, it has already been represented by a constructor parameter
                            continue;

                    yield return new ElementProperty(this, descriptor);
                }
            }

            if (_instance is IDictionary dictionary)
            {
                yield return new ElementDictionaryItemsPseudoProperty(dictionary, typeof(IDictionary), this);
            }
            else
            {
                if (_instance is IEnumerable enumerable && enumerable.GetEnumerator().MoveNext())
                    yield return new ElementItemsPseudoProperty(enumerable, typeof(IEnumerable), this);
            }

            if (_key != null) yield return _key;
        }
    }

    public override void AssignRootContext(IValueSerializerContext context)
    {
        Context = new ElementObjectContext(this, context);
    }

    internal void SetKey(ElementKey key)
    {
        _key = key;
    }

    private static bool ShouldSerialize(PropertyDescriptor pd, object instance,
        XamlDesignerSerializationManager manager)
    {
        MethodInfo shouldSerializeMethod;
        var invokeInstance = instance;

        var dpd = DependencyPropertyDescriptor.FromProperty(pd);
        if (dpd != null && dpd.IsAttached)
        {
            var ownerType = dpd.DependencyProperty.OwnerType;
            var propertyName = dpd.DependencyProperty.Name;
            var keyName = $"{propertyName}!";
            if (!TryGetShouldSerializeMethod(new ShouldSerializeKey(ownerType, keyName), out shouldSerializeMethod))
            {
                var methodName = $"ShouldSerialize{propertyName}";
                shouldSerializeMethod = ownerType.GetMethod(methodName, BindingFlags.Static |
                                                                        BindingFlags.NonPublic | BindingFlags.Public,
                    null, _shouldSerializeArgsObject, null);
                if (shouldSerializeMethod == null)
                    shouldSerializeMethod = ownerType.GetMethod(methodName, BindingFlags.Static |
                                                                            BindingFlags.NonPublic |
                                                                            BindingFlags.Public, null,
                        _shouldSerializeArgsManager, null);
                if (shouldSerializeMethod == null)
                    shouldSerializeMethod = ownerType.GetMethod(methodName, BindingFlags.Static |
                                                                            BindingFlags.NonPublic |
                                                                            BindingFlags.Public, null,
                        _shouldSerializeArgsMode, null);
                if (shouldSerializeMethod == null)
                    shouldSerializeMethod = ownerType.GetMethod(methodName, BindingFlags.Static |
                                                                            BindingFlags.NonPublic |
                                                                            BindingFlags.Public, null,
                        _shouldSerializeArgsObjectManager, null);
                if (shouldSerializeMethod != null && shouldSerializeMethod.ReturnType != typeof(bool))
                    shouldSerializeMethod = null;
                CacheShouldSerializeMethod(new ShouldSerializeKey(ownerType, keyName), shouldSerializeMethod);
            }

            invokeInstance = null; // static method
        }
        else
        {
            if (!TryGetShouldSerializeMethod(new ShouldSerializeKey(instance.GetType(), pd.Name),
                    out shouldSerializeMethod))
            {
                var instanceType = instance.GetType();
                var methodName = $"ShouldSerialize{pd.Name}";
                shouldSerializeMethod = instanceType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Static |
                                                                           BindingFlags.NonPublic | BindingFlags.Public,
                    null, _shouldSerializeArgsObject, null);
                if (shouldSerializeMethod == null)
                    shouldSerializeMethod = instanceType.GetMethod(methodName,
                        BindingFlags.Instance | BindingFlags.Static |
                        BindingFlags.NonPublic | BindingFlags.Public, null, _shouldSerializeArgsManager, null);
                if (shouldSerializeMethod == null)
                    shouldSerializeMethod = instanceType.GetMethod(methodName,
                        BindingFlags.Instance | BindingFlags.Static |
                        BindingFlags.NonPublic | BindingFlags.Public, null, _shouldSerializeArgsMode, null);
                if (shouldSerializeMethod == null)
                    shouldSerializeMethod = instanceType.GetMethod(methodName,
                        BindingFlags.Instance | BindingFlags.Static |
                        BindingFlags.NonPublic | BindingFlags.Public, null, _shouldSerializeArgsObjectManager, null);
                if (shouldSerializeMethod != null && shouldSerializeMethod.ReturnType != typeof(bool))
                    shouldSerializeMethod = null;
                CacheShouldSerializeMethod(new ShouldSerializeKey(instanceType, pd.Name), shouldSerializeMethod);
            }
        }

        if (shouldSerializeMethod != null)
        {
            var parameters = shouldSerializeMethod.GetParameters();
            if (parameters != null)
            {
                object[] args;
                if (parameters.Length == 1)
                {
                    if (parameters[0].ParameterType == typeof(DependencyObject))
                        args = [instance as DependencyObject];
                    else if (parameters[0].ParameterType == typeof(XamlWriterMode))
                        args = [manager.XamlWriterMode];
                    else
                        args = [manager];
                }
                else
                {
                    args = [instance as DependencyObject, manager];
                }

                return (bool)shouldSerializeMethod.Invoke(invokeInstance, args);
            }
        }

        return pd.ShouldSerializeValue(instance);
    }

    private static bool TryGetShouldSerializeMethod(ShouldSerializeKey key, out MethodInfo methodInfo)
    {
        var value = _shouldSerializeCache[key];
        if (value == null || value == _shouldSerializeCacheLock)
        {
            // The _shouldSerializeCacheLock is used as a sentinal for null
            methodInfo = null;
            return value != null;
        }

        methodInfo = value as MethodInfo;
        return true;
    }

    private static void CacheShouldSerializeMethod(ShouldSerializeKey key, MethodInfo methodInfo)
    {
        // The instance stored in _shouldSerializeCacheLock is used as a sentinal for null
        // The avoids having to perform two lookups in the Hashtable to detect a cached null value.
        var value = methodInfo ?? _shouldSerializeCacheLock;
        lock (_shouldSerializeCacheLock)
        {
            _shouldSerializeCache[key] = value;
        }
    }

    private bool TryGetConstructorInfoArguments(object instance, out ParameterInfo[] parameters,
        out ICollection arguments)
    {
        // Detect if the instance should be constructed using constructor parameters by
        // seeing if it can be converted to an instance descriptor that uses a constructor.
        var converter = TypeDescriptor.GetConverter(instance);
        if (converter != null && converter.CanConvertTo(Context, typeof(InstanceDescriptor)))
        {
            InstanceDescriptor instanceDescriptor;
            try
            {
                instanceDescriptor = converter.ConvertTo(Context, TypeConverterHelper.InvariantEnglishUS,
                    instance, typeof(InstanceDescriptor)) as InstanceDescriptor;
            }
            catch (InvalidOperationException)
            {
                // If we get this just ignore the converter
                instanceDescriptor = null;
            }
            catch (NotSupportedException)
            {
                // If we get this just ignore the converter
                instanceDescriptor = null;
            }

            if (instanceDescriptor != null)
            {
                var ctorInfo = instanceDescriptor.MemberInfo as ConstructorInfo;
                if (ctorInfo != null)
                {
                    var ctorParameters = ctorInfo.GetParameters();

                    if (ctorParameters != null && ctorParameters.Length == instanceDescriptor.Arguments.Count)
                    {
                        parameters = ctorParameters;
                        arguments = instanceDescriptor.Arguments;
                        return true;
                    }
                }
            }
        }

        parameters = null;
        arguments = null;
        return false;
    }

    private sealed class ElementObjectContext : ValueSerializerContextWrapper, IValueSerializerContext
    {
        private readonly ElementMarkupObject _object;

        public ElementObjectContext(ElementMarkupObject obj, IValueSerializerContext baseContext) : base(baseContext)
        {
            _object = obj;
        }

        object ITypeDescriptorContext.Instance => _object.Instance;
    }

    private struct ShouldSerializeKey
    {
        public ShouldSerializeKey(Type type, string propertyName)
        {
            _type = type;
            _propertyName = propertyName;
        }

        public override bool Equals(object obj)
        {
            if (obj is not ShouldSerializeKey) return false;
            var other = (ShouldSerializeKey)obj;
            return other._type == _type && other._propertyName == _propertyName;
        }


        public static bool operator ==(ShouldSerializeKey key1, ShouldSerializeKey key2)
        {
            return key1.Equals(key2);
        }

        public static bool operator !=(ShouldSerializeKey key1, ShouldSerializeKey key2)
        {
            return !key1.Equals(key2);
        }

        public override int GetHashCode()
        {
            return _type.GetHashCode() ^ _propertyName.GetHashCode();
        }

        private readonly Type _type;
        private readonly string _propertyName;
    }
}

internal abstract class ElementPropertyBase : MarkupProperty
{
    private static readonly List<Type> EmptyTypes = new();

    private static Dictionary<Type, Type> _keyTypeMap;
    private IValueSerializerContext _context;

    private bool _isComposite;
    private bool _isCompositeCalculated;

    public ElementPropertyBase(XamlDesignerSerializationManager manager)
    {
        Manager = manager;
    }

    public override bool IsComposite
    {
        get
        {
            if (!_isCompositeCalculated)
            {
                _isCompositeCalculated = true;
                var value = Value;

                if (value == null)
                    _isComposite = true;
                else if (value is string && PropertyType.IsAssignableFrom(typeof(object)))
                    _isComposite = false;
                else if (value is MarkupExtension)
                    _isComposite = true;
                else
                    _isComposite = !CanConvertToString(value);
            }

            return _isComposite;
        }
    }

    public override string StringValue
    {
        get
        {
            if (IsComposite) return string.Empty;

            var value = Value;
            if (value is string stringValue) return stringValue;

            var serializer = GetValueSerializer();
            if (serializer == null) return string.Empty;

            return serializer.ConvertToString(value, Context);
        }
    }

    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            var value = Value;
            if (value != null)
            {
                if (PropertyDescriptor != null && (PropertyDescriptor.IsReadOnly ||
                                                   (!PropertyIsAttached(PropertyDescriptor) &&
                                                    PropertyType == value.GetType() &&
                                                    // These types the serializer will synthesize a start element when
                                                    // reading them in
                                                    (typeof(IList).IsAssignableFrom(PropertyType) ||
                                                     typeof(IDictionary).IsAssignableFrom(PropertyType) ||
                                                     typeof(Freezable).IsAssignableFrom(PropertyType) ||
                                                     typeof(FrameworkElementFactory).IsAssignableFrom(PropertyType)) &&
                                                    HasNoSerializableProperties(value) &&
                                                    !IsEmpty(value))))
                {
                    if (value is IDictionary dictionary)
                    {
                        var keyType = GetDictionaryKeyType(dictionary);

                        // Attempt to emit the contents of the dictionary in a more deterministic
                        // order. This is not guarenteed to be deterministic because it uses ToString
                        // which is not guarenteed to be unique for each value. Keys with non-unique
                        // ToString() values will not be emitted deterministically.
                        var entries = new DictionaryEntry[dictionary.Count];
                        dictionary.CopyTo(entries, 0);
                        Array.Sort(entries,
                            delegate(DictionaryEntry one, DictionaryEntry two)
                            {
                                return string.Compare(one.Key.ToString(), two.Key.ToString());
                            });
                        foreach (var entry in entries)
                        {
                            ElementMarkupObject subItem
                                = new(
                                    ElementProperty.CheckForMarkupExtension(typeof(object), entry.Value, Context,
                                        false), Manager);

                            subItem.SetKey(new ElementKey(entry.Key, keyType, subItem));
                            yield return subItem;
                        }
                    }
                    else
                    {
                        if (value is IEnumerable items)
                        {
                            foreach (var o in items)
                            {
                                MarkupObject subItem
                                    = new ElementMarkupObject(
                                        ElementProperty.CheckForMarkupExtension(typeof(object), o, Context, false),
                                        Manager);

                                yield return subItem;
                            }
                        }
                        else
                        {
                            if (PropertyType == typeof(FrameworkElementFactory) && value is FrameworkElementFactory)
                            {
                                MarkupObject subItem =
                                    new FrameworkElementFactoryMarkupObject(value as FrameworkElementFactory, Manager);
                                yield return subItem;
                            }
                            else
                            {
                                MarkupObject subItem
                                    = new ElementMarkupObject(
                                        ElementProperty.CheckForMarkupExtension(typeof(object), value, Context, true),
                                        Manager);

                                yield return subItem;
                            }
                        }
                    }
                }
                else
                {
                    MarkupObject subItem
                        = new ElementMarkupObject(
                            ElementProperty.CheckForMarkupExtension(typeof(object), value, Context, true), Manager);

                    yield return subItem;
                }
            }
            else
            {
                MarkupObject subItem = new ElementMarkupObject(new NullExtension(), Manager);
                yield return subItem;
            }
        }
    }

    protected IValueSerializerContext Context
    {
        get
        {
            _context ??= new ElementPropertyContext(this, GetItemContext());
            return _context;
        }
    }

    internal XamlDesignerSerializationManager Manager { get; }

    public override IEnumerable<Type> TypeReferences
    {
        get
        {
            var serializer = GetValueSerializer();
            if (serializer == null)
                return EmptyTypes;
            return serializer.TypeReferences(Value, Context);
        }
    }

    private bool PropertyIsAttached(PropertyDescriptor descriptor)
    {
        var dependencyPropertyDescriptor = DependencyPropertyDescriptor.FromProperty(PropertyDescriptor);
        return dependencyPropertyDescriptor != null && dependencyPropertyDescriptor.IsAttached;
    }

    private bool HasNoSerializableProperties(object value)
    {
        if (value is FrameworkElementFactory)
            return true;
        ElementMarkupObject item = new(value, Manager);
        foreach (var property in item.Properties)
            if (!property.IsContent)
                return false;

        return true;
    }

    private bool IsEmpty(object value)
    {
        if (value is IEnumerable collection)
        {
            foreach (var o in collection)
                return false;
            return true;
        }

        return false;
    }

    protected bool CanConvertToString(object value)
    {
        // See if this value can be converted to a string by a value serializer or type converter

        if (value == null) return false;

        var serializer = GetValueSerializer();
        return serializer != null && serializer.CanConvertToString(value, Context);
    }

    protected abstract IValueSerializerContext GetItemContext();
    protected abstract Type GetObjectType();

    private ValueSerializer GetValueSerializer()
    {
        var descriptor = PropertyDescriptor;
        if (descriptor == null)
        {
            var property = DependencyProperty;
            if (property != null)
                descriptor = DependencyPropertyDescriptor.FromProperty(property, GetObjectType());
        }

        if (descriptor != null)
            return ValueSerializer.GetSerializerFor(descriptor, GetItemContext());
        return ValueSerializer.GetSerializerFor(PropertyType, GetItemContext());
    }

    private static Type GetDictionaryKeyType(IDictionary value)
    {
        var type = value.GetType();

        _keyTypeMap ??= new Dictionary<Type, Type>();
        if (!_keyTypeMap.TryGetValue(type, out var result))
        {
            foreach (var interfaceType in type.GetInterfaces())
                if (interfaceType.IsGenericType)
                {
                    var genericTypeDefinition = interfaceType.GetGenericTypeDefinition();
                    if (genericTypeDefinition == typeof(IDictionary<,>))
                        return interfaceType.GetGenericArguments()[0];
                }

            result = typeof(object);
            _keyTypeMap[type] = result;
        }

        return result;
    }

    private sealed class ElementPropertyContext : ValueSerializerContextWrapper, IValueSerializerContext
    {
        private readonly ElementPropertyBase _property;

        public ElementPropertyContext(ElementPropertyBase property, IValueSerializerContext baseContext)
            : base(baseContext)
        {
            _property = property;
        }

        PropertyDescriptor ITypeDescriptorContext.PropertyDescriptor => _property.PropertyDescriptor;
    }
}

internal abstract class ElementObjectPropertyBase : ElementPropertyBase
{
    protected readonly ElementMarkupObject _object;

    protected ElementObjectPropertyBase(ElementMarkupObject obj) : base(obj.Manager)
    {
        Debug.Assert(obj != null);
        _object = obj;
    }

    protected override IValueSerializerContext GetItemContext()
    {
        return _object.Context;
    }

    protected override Type GetObjectType()
    {
        return _object.ObjectType;
    }
}

internal class ElementProperty : ElementObjectPropertyBase
{
    private readonly PropertyDescriptor _descriptor;
    private DependencyProperty _dependencyProperty;
    private bool _isAttached;
    private bool _isDependencyPropertyCached;

    internal ElementProperty(ElementMarkupObject obj, PropertyDescriptor descriptor) : base(obj)
    {
        Debug.Assert(descriptor != null);
        _descriptor = descriptor;
    }

    public override string Name => _descriptor.Name;

    public override Type PropertyType => _descriptor.PropertyType;

    public override PropertyDescriptor PropertyDescriptor => _descriptor;

    public override bool IsAttached
    {
        get
        {
            UpdateDependencyProperty();
            return _isAttached;
        }
    }

    public override DependencyProperty DependencyProperty
    {
        get
        {
            UpdateDependencyProperty();
            return _dependencyProperty;
        }
    }

    public override object Value
    {
        get
        {
            object value;

            var DP = DependencyProperty;

            // For DPs, we use ReadLocalValue to find the property, and handle
            // unset values.
            if (DP != null)
            {
                var DO = _object.Instance as DependencyObject;
                Debug.Assert(DO != null);

                // get the local value of the DP
                value = DO.ReadLocalValue(DP);

                // Expressions require special handling

                if (value is Expression expression)
                {
                    // Special-case: Expressions always get converted to an ME if 
                    // possible (and requested), and get de-referenced otherwise.

                    var converter = TypeDescriptor.GetConverter(value);

                    if (Manager.XamlWriterMode == XamlWriterMode.Expression &&
                        converter.CanConvertTo(typeof(MarkupExtension)))
                        value = converter.ConvertTo(expression, typeof(MarkupExtension));
                    else
                        value = expression.GetValue(DO, DP);
                }

                // If the expression gave us UnsetValue, fall back to the default.
                if (value == DependencyProperty.UnsetValue) value = DP.GetDefaultValue(DO.DependencyObjectType);
            }

            // If this is the VisualTree property of a template, we have to do special processing.
            // Long-term plan is to replace this with an attribute on the type, that tells us how
            // to serialize its content.
            else if ((Name == "Template" || Name == "VisualTree")
                     &&
                     Context.Instance is FrameworkTemplate
                     &&
                     (Context.Instance as FrameworkTemplate).HasContent)
            {
                // Instantiate the template, in un-optimized form.  This makes the template content
                // load as if it were loaded from xaml outside a template.  The only exception is that
                // TemplateBinding's will show up as a TemplateBindingExtension.

                value = (Context.Instance as FrameworkTemplate).LoadContent();
            }

            // Otherwise, get the value from the property descriptor.                
            else
            {
                value = _descriptor.GetValue(_object.Instance);
            }


            // Convert the resulting value from above into a MarkupExtension, if necessary/possible,
            // but only if there is no value serializer; if the type supports conversion to both
            // string and ME, we give preference to the string conversion.

            if (value is not MarkupExtension && !CanConvertToString(value))
                value = CheckForMarkupExtension(PropertyType, value, Context, true);

            return value;
        }
    }

    public override AttributeCollection Attributes => _descriptor.Attributes;

    private void UpdateDependencyProperty()
    {
        if (!_isDependencyPropertyCached)
        {
            var dpDesc = DependencyPropertyDescriptor.FromProperty(_descriptor);
            if (dpDesc != null)
            {
                _dependencyProperty = dpDesc.DependencyProperty;
                _isAttached = dpDesc.IsAttached;
            }

            _isDependencyPropertyCached = true;
        }
    }

    //
    //  Check for values that can be converted into markup extensions, either because
    //  they are a well known type ((null, arrays, enums, and types), or because they
    //  can be type converted into an ME.
    //

    internal static object CheckForMarkupExtension(
        Type propertyType,
        object value,
        IValueSerializerContext context,
        bool convertEnums)
    {
        // null => NullExtension

        if (value == null) return new NullExtension();

        // See if the type has a type converter that can create a MarkupExtension
        // (Have to do this after the null check so that GetConverter doesn't get
        // an invalid argument.)

        var converter = TypeDescriptor.GetConverter(value);
        if (converter.CanConvertTo(context, typeof(MarkupExtension)))
            // The type provides a converter that creates a MarkupExtension.
            return converter.ConvertTo(context, TypeConverterHelper.InvariantEnglishUS, value, typeof(MarkupExtension));

        // System.Type => TypeExtension

        var type = value as Type;
        if (type != null)
        {
            // If the property is declared to be a type already, we don't need to convert it
            // into {x:Type} syntax.

            if (propertyType == typeof(Type)) return value;

            return new TypeExtension(type);
        }

        // Enums => StaticExtension

        if (convertEnums)
            if (value is Enum enumValue)
            {
                var typeSerializer = context.GetValueSerializerFor(typeof(Type));
                Debug.Assert(typeSerializer != null, "typeSerializer for Enum was null");
                var typeName = typeSerializer.ConvertToString(enumValue.GetType(), context);
                return new StaticExtension($"{typeName}.{enumValue}");
            }

        // Arrays => ArrayExtension

        if (value is Array array) return new ArrayExtension(array);

        // Otherwise, value is unchanged.

        return value;
    }
}

internal class ElementStringValueProperty : MarkupProperty
{
    private readonly ElementMarkupObject _object;

    internal ElementStringValueProperty(ElementMarkupObject obj)
    {
        _object = obj;
    }

    public override string Name => "StringValue";

    public override Type PropertyType => typeof(string);

    public override bool IsValueAsString => true;

    public override object Value => StringValue;

    public override string StringValue
    {
        get
        {
            var serializer = ValueSerializer.GetSerializerFor(_object.ObjectType, _object.Context);
            Debug.Assert(serializer != null && serializer.CanConvertToString(_object.Instance, _object.Context),
                "StringValue property value created for a type that cannot be converted to string");
            return serializer.ConvertToString(_object.Instance, _object.Context);
        }
    }

    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            Debug.WriteLine("ElementMarkupObject.Items is not implemented");
            return null;
        }
    }

    public override AttributeCollection Attributes => AttributeCollection.Empty;

    public override IEnumerable<Type> TypeReferences
    {
        get
        {
            var serializer = ValueSerializer.GetSerializerFor(_object.ObjectType, _object.Context);
            Debug.Assert(serializer != null && serializer.CanConvertToString(_object.Instance, _object.Context),
                "StringValue property value created for a type that cannot be converted to string");
            return serializer.TypeReferences(_object.Instance, _object.Context);
        }
    }
}

internal abstract class ElementPseudoPropertyBase : ElementObjectPropertyBase
{
    private readonly Type _type;

    private readonly object _value;

    internal ElementPseudoPropertyBase(object value, Type type, ElementMarkupObject obj) : base(obj)
    {
        _value = value;
        _type = type;
    }

    public override Type PropertyType => _type;

    public override object Value =>
        ElementProperty.CheckForMarkupExtension(PropertyType, _value, Context, true /*convertEnums*/);

    public override AttributeCollection Attributes => AttributeCollection.Empty;

    public override IEnumerable<Type> TypeReferences => Array.Empty<Type>();
}

internal class ElementKey : ElementPseudoPropertyBase
{
    internal ElementKey(object value, Type type, ElementMarkupObject obj) : base(value, type, obj)
    {
    }

    public override string Name => "Key";

    public override bool IsKey => true;
}

internal class ElementConstructorArgument : ElementPseudoPropertyBase
{
    internal ElementConstructorArgument(object value, Type type, ElementMarkupObject obj) : base(value, type, obj)
    {
    }

    public override string Name => "Argument";

    public override bool IsConstructorArgument => true;
}

internal class ElementItemsPseudoProperty : ElementPseudoPropertyBase
{
    private readonly IEnumerable _value;

    internal ElementItemsPseudoProperty(IEnumerable value, Type type, ElementMarkupObject obj) : base(value, type, obj)
    {
        _value = value;
    }

    public override string Name => "Items";

    public override bool IsContent => true;

    public override bool IsComposite => true;

    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            foreach (var instance in _value) yield return new ElementMarkupObject(instance, Manager);
        }
    }
}

internal class ElementDictionaryItemsPseudoProperty : ElementPseudoPropertyBase
{
    private readonly IDictionary _value;

    internal ElementDictionaryItemsPseudoProperty(IDictionary value, Type type, ElementMarkupObject obj) : base(value,
        type, obj)
    {
        _value = value;
    }

    public override string Name => "Entries";

    public override bool IsContent => true;

    public override bool IsComposite => true;

    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            foreach (DictionaryEntry entry in _value)
            {
                ElementMarkupObject item = new(entry.Value, Manager);
                item.SetKey(new ElementKey(entry.Key, typeof(object), item));
                yield return item;
            }
        }
    }
}

internal class ValueSerializerContextWrapper : IValueSerializerContext
{
    private readonly IValueSerializerContext _baseContext;

    public ValueSerializerContextWrapper(IValueSerializerContext baseContext)
    {
        _baseContext = baseContext;
    }

    public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor)
    {
        if (_baseContext != null)
            return _baseContext.GetValueSerializerFor(descriptor);
        return null;
    }

    public ValueSerializer GetValueSerializerFor(Type type)
    {
        if (_baseContext != null)
            return _baseContext.GetValueSerializerFor(type);
        return null;
    }

    public IContainer Container
    {
        get
        {
            if (_baseContext != null)
                return _baseContext.Container;
            return null;
        }
    }

    public object Instance
    {
        get
        {
            if (_baseContext != null)
                return _baseContext.Instance;
            return null;
        }
    }

    public void OnComponentChanged()
    {
        _baseContext?.OnComponentChanged();
    }

    public bool OnComponentChanging()
    {
        if (_baseContext != null)
            return _baseContext.OnComponentChanging();
        return true;
    }

    public PropertyDescriptor PropertyDescriptor
    {
        get
        {
            if (_baseContext != null)
                return _baseContext.PropertyDescriptor;
            return null;
        }
    }

    public object GetService(Type serviceType)
    {
        if (_baseContext != null)
            return _baseContext.GetService(serviceType);
        return null;
    }
}