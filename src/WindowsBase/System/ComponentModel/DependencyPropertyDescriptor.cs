// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Windows;
using MS.Internal.ComponentModel;

namespace System.ComponentModel;

public sealed class DependencyPropertyDescriptor : PropertyDescriptor
{
    // Synchronized by "_cache"
    private static readonly Dictionary<object, DependencyPropertyDescriptor> _cache =
        new(
            ReferenceEqualityComparer.Instance
        );

    private static readonly Dictionary<object, DependencyPropertyDescriptor> _ignorePropertyTypeCache =
        new(
            ReferenceEqualityComparer.Instance
        );


    private PropertyDescriptor _property;


    private DependencyPropertyDescriptor(PropertyDescriptor property, string name, Type componentType,
        DependencyProperty dp, bool isAttached) : base(name, null)
    {
        Debug.Assert(property != null || !isAttached,
            "Demand-load of property descriptor is only supported for direct properties");

        _property = property;
        ComponentType = componentType;
        DependencyProperty = dp;
        IsAttached = isAttached;
        Metadata = DependencyProperty.GetMetadata(componentType);
    }


    public DependencyProperty DependencyProperty { get; }

    public bool IsAttached { get; }

    public PropertyMetadata Metadata { get; }

    //
    // The following properties simply route to the underlying property descriptor.
    //

    public override Type ComponentType { get; }

    public override bool IsReadOnly => Property.IsReadOnly;

    public override Type PropertyType => DependencyProperty.PropertyType;

    public override AttributeCollection Attributes => Property.Attributes;

    public override string Category => Property.Category;

    public override string Description => Property.Description;

    public override bool DesignTimeOnly => Property.DesignTimeOnly;

    public override string DisplayName => Property.DisplayName;

    public override TypeConverter Converter
    {
        get
        {
            // We only support public type converters, in order to avoid asserts.
            var typeConverter = Property.Converter;
            if (typeConverter.GetType().IsPublic) return typeConverter;

            return null;
        }
    }


    public override bool IsBrowsable => Property.IsBrowsable;

    public override bool IsLocalizable => Property.IsLocalizable;

    public override bool SupportsChangeEvents => Property.SupportsChangeEvents;

    public CoerceValueCallback DesignerCoerceValueCallback
    {
        get => DependencyProperty.DesignerCoerceValueCallback;
        set => DependencyProperty.DesignerCoerceValueCallback = value;
    }


    // Return the property descriptor we're wrapping.  We may have to get
    // this on demand if it wasn't passed into our constructor
    private PropertyDescriptor Property
    {
        get
        {
            if (_property == null)
            {
                _property = TypeDescriptor.GetProperties(ComponentType)[Name];
                // This should not normally happen.  If it does, it means
                // that someone has messed around with metadata and has
                // removed this property from the type's metadata.  We know
                // that there is really a CLR property, however, because
                // we are dealing with a direct property (only direct
                // properties can have their property descriptor delay
                // loaded).  So, we can magically create one directly
                // from the CLR property through TypeDescriptor.
                _property ??= TypeDescriptor.CreateProperty(ComponentType, Name, DependencyProperty.PropertyType);
            }

            return _property;
        }
    }


    public static DependencyPropertyDescriptor FromProperty(PropertyDescriptor property)
    {
        ArgumentNullException.ThrowIfNull(property);

        DependencyPropertyDescriptor dpd;
        bool found;

        lock (_cache)
        {
            found = _cache.TryGetValue(property, out dpd);
        }

        if (found) return dpd;

        // Locate the dependency property.  We do this a fast way
        // by searching for InternalPropertyDescriptor, and a slow
        // way, by looking for an attribute.  The fast way works unless
        // someone has added another layer of metadata overrides to
        // TypeDescriptor.

        DependencyProperty dp = null;
        var isAttached = false;

        if (property is DependencyObjectPropertyDescriptor idpd)
        {
            dp = idpd.DependencyProperty;
            isAttached = idpd.IsAttached;
        }
        else
        {
            if (property.Attributes[typeof(DependencyPropertyAttribute)] is DependencyPropertyAttribute dpa)
            {
                dp = dpa.DependencyProperty;
                isAttached = dpa.IsAttached;
            }
        }

        if (dp != null)
        {
            dpd = new DependencyPropertyDescriptor(property, property.Name, property.ComponentType, dp, isAttached);

            lock (_cache)
            {
                _cache[property] = dpd;
            }
        }

        return dpd;
    }


    internal static DependencyPropertyDescriptor FromProperty(DependencyProperty dependencyProperty, Type ownerType,
        Type targetType, bool ignorePropertyType)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        ArgumentNullException.ThrowIfNull(targetType);

        // We have a different codepath here for attached and direct
        // properties.  For direct properties, we route through Type
        // Descriptor because we need the underlying CLR property descriptor
        // to create our wrapped property.  For attached properties, all we
        // need is the dp and the object type and we can create an attached
        // property descriptor based on that.  We must special case attached
        // properties here because TypeDescriptor will only return attached
        // properties for instances, not types.

        DependencyPropertyDescriptor dpd = null;

        if (ownerType.GetProperty(dependencyProperty.Name) != null)
        {
            // For direct properties we don't want to get the property descriptor
            // yet because it is very expensive.  Delay it until needed.

            lock (_ignorePropertyTypeCache)
            {
                _ignorePropertyTypeCache.TryGetValue(dependencyProperty, out dpd);
            }

            if (dpd == null)
            {
                // Create a new DPD based on the type information we have.  It 
                // will fill in the property descriptor by calling TypeDescriptor
                // when needed.

                dpd = new DependencyPropertyDescriptor(null, dependencyProperty.Name, targetType, dependencyProperty,
                    false);

                lock (_ignorePropertyTypeCache)
                {
                    _ignorePropertyTypeCache[dependencyProperty] = dpd;
                }
            }
        }
        else
        {
            if (ownerType.GetMethod("Get" + dependencyProperty.Name) == null &&
                ownerType.GetMethod("Set" + dependencyProperty.Name) == null)
                return null;

            // If it isn't a direct property, we treat it as attached unless it is internal.
            // We should never release internal properties to the user

            PropertyDescriptor prop =
                DependencyObjectProvider.GetAttachedPropertyDescriptor(dependencyProperty, targetType);
            if (prop != null) dpd = FromProperty(prop);
        }

        return dpd;
    }

    public static DependencyPropertyDescriptor FromProperty(DependencyProperty dependencyProperty, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        ArgumentNullException.ThrowIfNull(targetType);

        // We have a different codepath here for attached and direct
        // properties.  For direct properties, we route through Type
        // Descriptor because we need the underlying CLR property descriptor
        // to create our wrapped property.  For attached properties, all we
        // need is the dp and the object type and we can create an attached
        // property descriptor based on that.  We must special case attached
        // properties here because TypeDescriptor will only return attached
        // properties for instances, not types.

        DependencyPropertyDescriptor dpd = null;
        var dpKind = DependencyObjectProvider.GetDependencyPropertyKind(dependencyProperty, targetType);

        if (dpKind.IsDirect)
        {
            // For direct properties we don't want to get the property descriptor
            // yet because it is very expensive.  Delay it until needed.

            lock (_cache)
            {
                _cache.TryGetValue(dependencyProperty, out dpd);
            }

            if (dpd == null)
            {
                // Create a new DPD based on the type information we have.  It 
                // will fill in the property descriptor by calling TypeDescriptor
                // when needed.

                dpd = new DependencyPropertyDescriptor(null, dependencyProperty.Name, targetType, dependencyProperty,
                    false);

                lock (_cache)
                {
                    _cache[dependencyProperty] = dpd;
                }
            }
        }
        else if (!dpKind.IsInternal)
        {
            // If it isn't a direct property, we treat it as attached unless it is internal.
            // We should never release internal properties to the user

            PropertyDescriptor prop =
                DependencyObjectProvider.GetAttachedPropertyDescriptor(dependencyProperty, targetType);
            if (prop != null) dpd = FromProperty(prop);
        }

        return dpd;
    }

    public static DependencyPropertyDescriptor FromName(string name, Type ownerType, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(ownerType);
        ArgumentNullException.ThrowIfNull(targetType);

        var dp = DependencyProperty.FromName(name, ownerType);
        if (dp != null) return FromProperty(dp, targetType);

        return null;
    }

    public static DependencyPropertyDescriptor FromName(string name, Type ownerType, Type targetType,
        bool ignorePropertyType)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(ownerType);
        ArgumentNullException.ThrowIfNull(targetType);

        var dp = DependencyProperty.FromName(name, ownerType);
        if (dp != null)
        {
            if (ignorePropertyType)
                try
                {
                    return FromProperty(dp, ownerType, targetType, ignorePropertyType);
                }
                catch (AmbiguousMatchException)
                {
                    return FromProperty(dp, targetType);
                }

            return FromProperty(dp, targetType);
        }

        return null;
    }

    public override bool Equals(object obj)
    {
        if (obj is DependencyPropertyDescriptor dp && dp.DependencyProperty == DependencyProperty &&
            dp.ComponentType == ComponentType) return true;

        return false;
    }

    public override int GetHashCode()
    {
        return DependencyProperty.GetHashCode() ^ ComponentType.GetHashCode();
    }

    public override string ToString()
    {
        return Name;
    }

    //
    // The following methods simply route to the underlying property descriptor.
    //

    public override bool CanResetValue(object component)
    {
        return Property.CanResetValue(component);
    }

    public override object GetValue(object component)
    {
        return Property.GetValue(component);
    }

    public override void ResetValue(object component)
    {
        Property.ResetValue(component);
    }

    public override void SetValue(object component, object value)
    {
        Property.SetValue(component, value);
    }

    public override bool ShouldSerializeValue(object component)
    {
        return Property.ShouldSerializeValue(component);
    }

    public override void AddValueChanged(object component, EventHandler handler)
    {
        Property.AddValueChanged(component, handler);
    }

    public override void RemoveValueChanged(object component, EventHandler handler)
    {
        Property.RemoveValueChanged(component, handler);
    }

    public override PropertyDescriptorCollection GetChildProperties(object instance, Attribute[] filter)
    {
        return Property.GetChildProperties(instance, filter);
    }

    public override object GetEditor(Type editorBaseType)
    {
        return Property.GetEditor(editorBaseType);
    }


    internal static void ClearCache()
    {
        lock (_cache)
        {
            _cache.Clear();
        }
    }
}