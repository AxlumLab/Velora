// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Placeholder PropertyInfo used in SourceValueState when the corresponding
//      property in SourceValueInfo is really a named indexed property (from VB).
//

using System.Globalization;
using System.Reflection;

namespace MS.Internal.Data;

internal class IndexerPropertyInfo : PropertyInfo
{
    private IndexerPropertyInfo()
    {
    }

    internal static IndexerPropertyInfo Instance { get; } = new();


    public override PropertyAttributes Attributes => throw new NotImplementedException();

    public override bool CanRead => true;

    public override bool CanWrite => false;

    public override Type PropertyType => typeof(object);

    public override Type DeclaringType => throw new NotImplementedException();

    public override string Name => "IndexerProperty";

    public override Type ReflectedType => throw new NotImplementedException();

    public override MethodInfo[] GetAccessors(bool nonPublic)
    {
        throw new NotImplementedException();
    }

    public override MethodInfo GetGetMethod(bool nonPublic)
    {
        return null;
    }

    public override ParameterInfo[] GetIndexParameters()
    {
        return [];
    }

    public override MethodInfo GetSetMethod(bool nonPublic)
    {
        return null;
    }

    public override object GetValue(object obj, BindingFlags invokeAttr, Binder binder, object[] index,
        CultureInfo culture)
    {
        // This is the only interesting line.  GetValue returns the base object itself.
        return obj;
    }

    public override void SetValue(object obj, object value, BindingFlags invokeAttr, Binder binder, object[] index,
        CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    public override object[] GetCustomAttributes(Type attributeType, bool inherit)
    {
        throw new NotImplementedException();
    }

    public override object[] GetCustomAttributes(bool inherit)
    {
        throw new NotImplementedException();
    }

    public override bool IsDefined(Type attributeType, bool inherit)
    {
        throw new NotImplementedException();
    }
}