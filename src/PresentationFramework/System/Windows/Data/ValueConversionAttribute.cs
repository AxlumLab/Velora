// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: allows the author of a IValueConverter
//              to specify what source and target property types the 
//              ValueConverter is capable of converting
//
// Specs:       Data Binding.mht
//

namespace System.Windows.Data;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class ValueConversionAttribute : Attribute
{
    public ValueConversionAttribute(Type sourceType, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(sourceType);
        ArgumentNullException.ThrowIfNull(targetType);
        SourceType = sourceType;
        TargetType = targetType;
    }

    public Type SourceType { get; }

    public Type TargetType { get; }

    public Type ParameterType { get; set; }

    // Type ID is used to remove redundant attributes by 
    // putting all attributes in a dictionary of [TypeId, Attribute].
    // If you want AllowMultiple attributes to work with designers,
    // you must override TypeId.  The default implementation returns
    // this.GetType(), which is appropriate for AllowMultiple = false, but
    // not for AllowMultiple = true;
    public override object TypeId =>
        // the attribute itself will be used as a key to the dictionary
        this;

    public override int GetHashCode()
    {
        // the default implementation does some funky enumeration over its fields
        // we can do better and use the 2 mandatory fields source/targetType's hash codes
        return SourceType.GetHashCode() + TargetType.GetHashCode();
    }
}