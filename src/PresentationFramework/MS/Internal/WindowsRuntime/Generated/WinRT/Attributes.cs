// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace WinRT;

[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class ProjectedRuntimeClassAttribute : Attribute
{
    public ProjectedRuntimeClassAttribute(string defaultInterfaceProp)
    {
        DefaultInterfaceProperty = defaultInterfaceProp;
    }

    public string DefaultInterfaceProperty { get; }
}

[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class ObjectReferenceWrapperAttribute : Attribute
{
    public ObjectReferenceWrapperAttribute(string objectReferenceField)
    {
        ObjectReferenceField = objectReferenceField;
    }

    public string ObjectReferenceField { get; }
}

[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Delegate | AttributeTargets.Struct |
    AttributeTargets.Enum, Inherited = false)]
internal sealed class WindowsRuntimeTypeAttribute : Attribute
{
}