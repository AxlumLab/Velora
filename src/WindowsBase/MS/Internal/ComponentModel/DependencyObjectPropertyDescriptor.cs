// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;

namespace MS.Internal.ComponentModel;

internal sealed class DependencyObjectPropertyDescriptor : PropertyDescriptor
{
    private static readonly Binder _dpBinder = new AttachedPropertyMethodSelector();

    private static readonly object _nullMethodSentinel = new();

    // Synchronized by "_getMethodCache".  Note these are "reflection"
    // member infos and should only be passed types returned from
    // GetReflectionType.
    private static readonly Hashtable _getMethodCache = new();

    // Synchronized by "_setMethodCache".  Note these are "reflection"
    // member infos and should only be passed types returned from
    // GetReflectionType.
    private static readonly Hashtable _setMethodCache = new();

    // Synchronization object for Attributes property.  This would be better to be a
    // member than a static value, but the need for a lock on Attributes is very
    // rare and isn't worth the additional space this would take up as a member
    private static readonly object _attributeSyncLock = new();

    // These are constructed on demand and cleared when our cache is
    // cleared.  They are all reflection types.
    private static Type[] _dpType;
    private static Type _boolType;
    private static Type _attributeType;
    private static Type _attachedPropertyBrowsableType;

    private readonly PropertyDescriptor _property;
    private bool _queriedResetMethod;
    private bool _queriedShouldSerializeMethod;
    private MethodInfo _resetMethod;

    // These are reflection method infos, and should only be passed types
    // returned from GetReflectionType.
    private MethodInfo _shouldSerializeMethod;
    private Dictionary<DependencyObject, PropertyChangeTracker> _trackers;


    internal DependencyObjectPropertyDescriptor(PropertyDescriptor property, DependencyProperty dp, Type objectType)
        : base(dp.Name, null)
    {
        _property = property;
        DependencyProperty = dp;

        Debug.Assert(property != null && dp != null);
        Debug.Assert(property is not DependencyObjectPropertyDescriptor, "Wrapping a DP in a DP");

        ComponentType = property.ComponentType;
        Metadata = DependencyProperty.GetMetadata(objectType);
    }

    internal DependencyObjectPropertyDescriptor(DependencyProperty dp, Type ownerType)
        : base(string.Concat(dp.OwnerType.Name, ".", dp.Name), null)
    {
        DependencyProperty = dp;
        ComponentType = ownerType;
        Metadata = DependencyProperty.GetMetadata(ownerType);
    }


    public override AttributeCollection Attributes
    {
        get
        {
            // The Attributes
            // property on PropertyDescriptor is not as thread
            // safe as it should be.  There are instances when
            // it can return null during contention.  Our fix is
            // to detect this case and lock.  Note that this isn't
            // 100% because not all property descriptors are
            // DependencyObjectPropertyDescriptors.  

            var attrs = base.Attributes;
            if (attrs == null)
                lock (_attributeSyncLock)
                {
                    attrs = base.Attributes;
                    Debug.Assert(attrs != null);
                }

            return attrs;
        }
    }

    public override Type ComponentType { get; }

    public override bool IsReadOnly
    {
        get
        {
            // It is a lot cheaper to get DP metadata
            // than it is to calculate attributes.  While
            // the attributes do factor in DP metadata, short
            // circuit for this common case.
            var readOnly = DependencyProperty.ReadOnly;
            if (!readOnly) readOnly = Attributes.Contains(ReadOnlyAttribute.Yes);
            return readOnly;
        }
    }

    public override Type PropertyType => DependencyProperty.PropertyType;

    public override bool SupportsChangeEvents => true;


    internal DependencyProperty DependencyProperty { get; }


    internal bool IsAttached => _property == null;

    internal PropertyMetadata Metadata { get; }


    internal static Type AttachedPropertyBrowsableAttributeType
    {
        get
        {
            var attachedPropertyBrowsableType = _attachedPropertyBrowsableType;
            if (attachedPropertyBrowsableType == null)
            {
                attachedPropertyBrowsableType =
                    TypeDescriptor.GetReflectionType(typeof(AttachedPropertyBrowsableAttribute));
                _attachedPropertyBrowsableType = attachedPropertyBrowsableType;
            }

            return attachedPropertyBrowsableType;
        }
    }

    private static Type AttributeType
    {
        get
        {
            var attributeType = _attributeType;
            if (attributeType == null)
            {
                attributeType = TypeDescriptor.GetReflectionType(typeof(Attribute));
                _attributeType = attributeType;
            }

            return attributeType;
        }
    }

    private static Type BoolType
    {
        get
        {
            var boolType = _boolType;
            if (boolType == null)
            {
                boolType = TypeDescriptor.GetReflectionType(typeof(bool));
                _boolType = boolType;
            }

            return boolType;
        }
    }

    private static Type[] DpType
    {
        get
        {
            var dpType = _dpType;
            if (dpType == null)
            {
                dpType = [TypeDescriptor.GetReflectionType(typeof(DependencyObject))];
                _dpType = dpType;
            }

            return dpType;
        }
    }


    public override bool CanResetValue(object component)
    {
        // All DPs that have values set can be reset
        return ShouldSerializeValue(component);
    }

    public override object GetValue(object component)
    {
        var DO = FromObj(component);
        return DO.GetValue(DependencyProperty);
    }

    public override void ResetValue(object component)
    {
        if (!_queriedResetMethod)
        {
            _resetMethod = GetSpecialMethod("Reset");
            _queriedResetMethod = true;
        }

        var DO = FromObj(component);

        if (_resetMethod != null)
        {
            // See if we need to pass parameters to this method.  When
            // _property == null, this is an attached property and
            // the method is static.  When _property != null, this
            // is a direct property and the method is instanced.

            if (_property == null)
                _resetMethod.Invoke(null, [DO]);
            else
                _resetMethod.Invoke(DO, null);
        }
        else
        {
            DO.ClearValue(DependencyProperty);
        }
    }

    public override void SetValue(object component, object value)
    {
        var DO = FromObj(component);
        DO.SetValue(DependencyProperty, value);
    }

    public override bool ShouldSerializeValue(object component)
    {
        var DO = FromObj(component);
        var shouldSerialize = DO.ShouldSerializeProperty(DependencyProperty);

        // The of precedence is that a property should be serialized if the ShouldSerializeProperty
        // method returns true and either ShouldSerializeXXX does not exist or it exists and returns true.

        if (shouldSerialize)
        {
            // If we have a ShouldSerialize method, use it

            if (!_queriedShouldSerializeMethod)
            {
                var method = GetSpecialMethod("ShouldSerialize");

                if (method != null && method.ReturnType == BoolType) _shouldSerializeMethod = method;
                _queriedShouldSerializeMethod = true;
            }

            if (_shouldSerializeMethod != null)
            {
                // See if we need to pass parameters to this method.  When
                // _property == null, this is an attached property and
                // the method is static.  When _property != null, this
                // is a direct property and the method is instanced.

                if (_property == null)
                    shouldSerialize = (bool)_shouldSerializeMethod.Invoke(null, [DO]);
                else
                    shouldSerialize = (bool)_shouldSerializeMethod.Invoke(DO, null);
            }
        }

        return shouldSerialize;
    }

    public override void AddValueChanged(object component, EventHandler handler)
    {
        // Potentially optimize this if the individual cost of a change tracker is too high.

        var DO = FromObj(component);
        _trackers ??= new Dictionary<DependencyObject, PropertyChangeTracker>();

        if (!_trackers.TryGetValue(DO, out var tracker))
        {
            tracker = new PropertyChangeTracker(DO, DependencyProperty);
            _trackers.Add(DO, tracker);
        }

        tracker.Changed += handler;
    }

    public override void RemoveValueChanged(object component, EventHandler handler)
    {
        if (_trackers == null) return;
        var DO = FromObj(component);

        if (_trackers.TryGetValue(DO, out var tracker))
        {
            tracker.Changed -= handler;
            if (tracker.CanClose)
            {
                tracker.Close();
                _trackers.Remove(DO);
            }
        }
    }


    internal static void ClearCache()
    {
        lock (_getMethodCache)
        {
            _getMethodCache.Clear();
        }

        lock (_setMethodCache)
        {
            _setMethodCache.Clear();
        }

        _dpType = null;
        _boolType = null;
        _attributeType = null;
        _attachedPropertyBrowsableType = null;
    }

    internal static MethodInfo GetAttachedPropertyMethod(DependencyProperty dp)
    {
        // Check the cache.  This property descriptor is cached by the
        // dependency object provider, but there is a unique property descriptor
        // for each type an attached property can be attached to.  Therefore,
        // caching this method lookup for a DP makes sense.

        MethodInfo method;

        // TypeDescriptor offers a feature called a "reflection type", which 
        // is an indirection to another type we should reflect on.  Anywhere
        // we rely on raw reflection we should be using GetReflectionType.
        // Also the returning type may change if someone added or removed
        // a provider, so we need to detect this in our cache invalidation 
        // logic.

        var reflectionType = TypeDescriptor.GetReflectionType(dp.OwnerType);

        var methodObj = _getMethodCache[dp];
        method = methodObj as MethodInfo;

        if (methodObj == null || (method != null && !ReferenceEquals(method.DeclaringType, reflectionType)))
        {
            var f = BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;
            var methodName = string.Concat("Get", dp.Name);
            method = reflectionType.GetMethod(methodName, f, _dpBinder, DpType, null);

            lock (_getMethodCache)
            {
                _getMethodCache[dp] = method ?? _nullMethodSentinel;
            }
        }

        return method;
    }


    protected override AttributeCollection CreateAttributeCollection()
    {
        MergeAttributes();
        return base.CreateAttributeCollection();
    }


    private static DependencyObject FromObj(object value)
    {
        // This indirection is necessary to support
        // the "association" feature of type descriptor.  This feature
        // alows one object to mimic the API of another.
        return (DependencyObject)TypeDescriptor.GetAssociation(typeof(DependencyObject), value);
    }

    private AttributeCollection GetAttachedPropertyAttributes()
    {
        var mi = GetAttachedPropertyMethod(DependencyProperty);

        if (mi != null)
        {
            var attrType = AttributeType;
            var attrArray = (Attribute[])mi.GetCustomAttributes(attrType, true);

            var propertyReflectionType = TypeDescriptor.GetReflectionType(DependencyProperty.PropertyType);
            var typeAttrArray = (Attribute[])propertyReflectionType.GetCustomAttributes(attrType, true);
            if (typeAttrArray != null && typeAttrArray.Length > 0)
            {
                // Merge attrArry and typeAttrArray
                var mergedAttrArray = new Attribute[attrArray.Length + typeAttrArray.Length];
                Array.Copy(attrArray, mergedAttrArray, attrArray.Length);
                Array.Copy(typeAttrArray, 0, mergedAttrArray, attrArray.Length, typeAttrArray.Length);
                attrArray = mergedAttrArray;
            }

            // Look for and expand AttributeProvider attributes.  These are attributes
            // that allow a method to adopt attributes from another location.  This
            // allows generic properties, such as "public object DataSource {get; set;}",
            // to share a common set of attributes.

            Attribute[] addAttrs = null;

            foreach (var attr in attrArray)
                if (attr is AttributeProviderAttribute pa)
                {
                    var providerType = Type.GetType(pa.TypeName);
                    if (providerType != null)
                    {
                        Attribute[] paAttrs = null;
                        if (!string.IsNullOrEmpty(pa.PropertyName))
                        {
                            var milist = providerType.GetMember(pa.PropertyName);
                            if (milist.Length > 0 && milist[0] != null)
                                paAttrs = (Attribute[])milist[0].GetCustomAttributes(typeof(Attribute), true);
                        }
                        else
                        {
                            paAttrs = (Attribute[])providerType.GetCustomAttributes(typeof(Attribute), true);
                        }

                        if (paAttrs != null)
                        {
                            if (addAttrs == null)
                            {
                                addAttrs = paAttrs;
                            }
                            else
                            {
                                var newArray = new Attribute[addAttrs.Length + paAttrs.Length];
                                addAttrs.CopyTo(newArray, 0);
                                paAttrs.CopyTo(newArray, addAttrs.Length);
                                addAttrs = newArray;
                            }
                        }
                    }
                }

            // See if we gathered additional attributes.  These are always lower priority
            // and therefore get tacked onto the end of the list
            if (addAttrs != null)
            {
                var newArray = new Attribute[addAttrs.Length + attrArray.Length];
                attrArray.CopyTo(newArray, 0);
                addAttrs.CopyTo(newArray, attrArray.Length);
                attrArray = newArray;
            }

            return new AttributeCollection(attrArray);
        }

        return AttributeCollection.Empty;
    }

    private static MethodInfo GetAttachedPropertySetMethod(DependencyProperty dp)
    {
        // Check the cache.  This property descriptor is cached by the
        // dependency object provider, but there is a unique property descriptor
        // for each type an attached property can be attached to.  Therefore,
        // caching this method lookup for a DP makes sense.

        MethodInfo method;

        // TypeDescriptor offers a feature called a "reflection type", which 
        // is an indirection to another type we should reflect on.  Anywhere
        // we rely on raw reflection we should be using GetReflectionType.
        // Also the returning type may change if someone added or removed
        // a provider, so we need to detect this in our cache invalidation 
        // logic.

        var reflectionType = TypeDescriptor.GetReflectionType(dp.OwnerType);

        var methodObj = _setMethodCache[dp];
        method = methodObj as MethodInfo;

        if (methodObj == null || (method != null && !ReferenceEquals(method.DeclaringType, reflectionType)))
        {
            var f = BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;
            var methodName = string.Concat("Set", dp.Name);

            Type[] paramTypes =
            [
                DpType[0],
                TypeDescriptor.GetReflectionType(dp.PropertyType)
            ];

            method = reflectionType.GetMethod(methodName, f, _dpBinder, paramTypes, null);

            lock (_setMethodCache)
            {
                _setMethodCache[dp] = method ?? _nullMethodSentinel;
            }
        }

        return method;
    }

    private MethodInfo GetSpecialMethod(string methodPrefix)
    {
        var flags = BindingFlags.Public | BindingFlags.NonPublic;
        Type[] types;
        Type reflectionType;

        if (_property == null)
        {
            // Attached property
            types = DpType;
            flags |= BindingFlags.Static;

            // TypeDescriptor offers a feature called a "reflection type", which 
            // is an indirection to another type we should reflect on.  Anywyere
            // we rely on raw reflection we should be using GetReflectionType.

            reflectionType = TypeDescriptor.GetReflectionType(DependencyProperty.OwnerType);
        }
        else
        {
            // Direct property
            types = Type.EmptyTypes;
            flags |= BindingFlags.Instance;

            // TypeDescriptor offers a feature called a "reflection type", which 
            // is an indirection to another type we should reflect on.  Anywyere
            // we rely on raw reflection we should be using GetReflectionType.

            reflectionType = TypeDescriptor.GetReflectionType(_property.ComponentType);
        }

        var methodName = string.Concat(methodPrefix, DependencyProperty.Name);

        // According to spec, ShouldSerialize and Reset can be non-public.  So we should
        // assert ReflectionPermission here, like TypeDescriptor does.  But since every
        // assert is a security risk, we'll take the compatibility hit, and leave it out.

        var methodInfo = reflectionType.GetMethod(methodName, flags, _dpBinder, types, null);

        if (methodInfo != null)
            // We don't support non-public ShouldSerialize/ClearValue methods.  We could just look
            // for public methods in the first place, but then authors might get confused as
            // to why their non-public method didn't get found, especially because the CLR
            // TypeDescriptor does find and use non-public methods.
            if (!methodInfo.IsPublic)
                throw new InvalidOperationException(SR.Format(SR.SpecialMethodMustBePublic, methodInfo.Name));

        return methodInfo;
    }

    private void MergeAttributes()
    {
        AttributeCollection baseAttributes;

        if (_property != null)
            baseAttributes = _property.Attributes;
        else
            baseAttributes = GetAttachedPropertyAttributes();

        List<Attribute> newAttributes = new(baseAttributes.Count + 1);

        var readOnly = false;

        foreach (Attribute a in baseAttributes)
        {
            var attrToAdd = a;

            if (a is DefaultValueAttribute defAttr)
            {
                // DP metadata always overrides CLR metadata for
                // default value.
                attrToAdd = null;
            }
            else
            {
                if (a is ReadOnlyAttribute roAttr)
                {
                    // DP metata is the merge of CLR metadata for
                    // read only
                    readOnly = roAttr.IsReadOnly;
                    attrToAdd = null;
                }
            }

            if (attrToAdd != null) newAttributes.Add(attrToAdd);
        }

        // Always include the metadata choice
        readOnly |= DependencyProperty.ReadOnly;

        // If we are an attached property and non-read only, the lack of a
        // set method will make us read only.
        if (_property == null && !readOnly && GetAttachedPropertySetMethod(DependencyProperty) == null) readOnly = true;

        // Add our own DependencyPropertyAttribute
        DependencyPropertyAttribute dpa = new(DependencyProperty, _property == null);
        newAttributes.Add(dpa);

        // Add DefaultValueAttribute if the DP has a default
        // value
        if (Metadata.DefaultValue != DependencyProperty.UnsetValue)
            newAttributes.Add(new DefaultValueAttribute(Metadata.DefaultValue));

        // And add a read only attribute if needed
        if (readOnly) newAttributes.Add(new ReadOnlyAttribute(true));

        // Inject these attributes into our attribute array.  There
        // is a quirk to the way this works.  Attributes as they
        // are returned by the CLR and by AttributeCollection are in
        // priority order with the attributes at the front of the list
        // taking precidence over those at the end.  Attributes
        // handed to MemberDescriptor's AttributeArray, however, are
        // in reverse priority order so the "last one in wins".  Therefore
        // we need to reverse the array.

        Attribute[] attrArray = [.. newAttributes];
        for (var idx = 0; idx < attrArray.Length / 2; idx++)
        {
            var swap = attrArray.Length - idx - 1;
            var t = attrArray[idx];
            attrArray[idx] = attrArray[swap];
            attrArray[swap] = t;
        }

        AttributeArray = attrArray;
    }
}