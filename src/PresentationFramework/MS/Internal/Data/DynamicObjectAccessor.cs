// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Accessors for dynamic objects
//

using SW = System.Windows; // SR

namespace MS.Internal.Data;

internal class DynamicObjectAccessor
{
    protected DynamicObjectAccessor(Type ownerType, string propertyName)
    {
        OwnerType = ownerType;
        PropertyName = propertyName;
    }

    public Type OwnerType { get; }

    public string PropertyName { get; }

    public bool IsReadOnly => false;
    public Type PropertyType => typeof(object);

    public static string MissingMemberErrorString(object target, string name)
    {
        return SW.SR.Format(SW.SR.PropertyPathNoProperty, target, "Items");
    }
}

internal abstract class DynamicPropertyAccessor : DynamicObjectAccessor
{
    protected DynamicPropertyAccessor(Type ownerType, string propertyName)
        : base(ownerType, propertyName)
    {
    }

    public abstract object GetValue(object component);

    public abstract void SetValue(object component, object value);
}

internal abstract class DynamicIndexerAccessor : DynamicObjectAccessor
{
    protected DynamicIndexerAccessor(Type ownerType, string propertyName)
        : base(ownerType, propertyName)
    {
    }

    public abstract object GetValue(object component, object[] args);

    public abstract void SetValue(object component, object[] args, object value);
}