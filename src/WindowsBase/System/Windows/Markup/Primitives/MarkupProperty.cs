// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;

namespace System.Windows.Markup.Primitives;

public abstract class MarkupProperty
{
    internal MarkupProperty()
    {
    }

    public abstract string Name { get; }

    public abstract Type PropertyType { get; }

    internal bool IsCollectionProperty
    {
        get
        {
            var propertyType = PropertyType;

            return typeof(IList).IsAssignableFrom(propertyType) ||
                   typeof(IDictionary).IsAssignableFrom(propertyType) ||
                   propertyType.IsArray;
        }
    }

    public virtual PropertyDescriptor PropertyDescriptor => null;

    public virtual DependencyProperty DependencyProperty => null;

    public virtual bool IsAttached => false;

    public virtual bool IsConstructorArgument => false;

    public virtual bool IsValueAsString => false;

    public virtual bool IsContent => false;

    public virtual bool IsKey => false;

    public virtual bool IsComposite => false;

    public abstract object Value { get; }

    public abstract string StringValue { get; }

    public abstract IEnumerable<Type> TypeReferences { get; }

    public abstract IEnumerable<MarkupObject> Items { get; }

    public abstract AttributeCollection Attributes { get; }

    internal virtual void VerifyOnlySerializableTypes()
    {
    }
}