// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Markup.Primitives;

public abstract class MarkupObject
{
    internal MarkupObject()
    {
    }

    public abstract Type ObjectType { get; }

    public abstract object Instance { get; }

    public virtual IEnumerable<MarkupProperty> Properties => GetProperties(true);

    public abstract AttributeCollection Attributes { get; }
    internal abstract IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs);

    public abstract void AssignRootContext(IValueSerializerContext context);
}