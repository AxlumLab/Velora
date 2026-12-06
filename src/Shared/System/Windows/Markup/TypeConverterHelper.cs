// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Specifies that the whitespace surrounding an element should be trimmed.

using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Xaml.Replacements;

#if SYSTEM_XAML
using System.Xaml.Replacements;

#else
#nullable disable
#pragma warning disable CS8632
#endif

#if PBTCOMPILER
namespace MS.Internal.Markup
#elif SYSTEM_XAML
namespace System.Xaml
#else
namespace System.Windows.Markup
#endif
{


internal static class TypeConverterHelper
{
    internal static CultureInfo InvariantEnglishUS { get; } = CultureInfo.InvariantCulture;

    internal static Type? GetConverterType(Type type)
    {
        Debug.Assert(type is not null, "Null passed for type to GetConverterType");

        // Try looking for the TypeConverter for the type using reflection.
        var converterName = ReflectionHelper.GetTypeConverterAttributeData(type, out var converterType);
        return converterType ?? GetConverterTypeFromName(converterName);
    }

    private static Type? GetConverterTypeFromName(string? converterName)
    {
        Type? converterType = null;

        if (!string.IsNullOrEmpty(converterName))
        {
            converterType = ReflectionHelper.GetQualifiedType(converterName);

            if (converterType is not null)
                // Validate that this is an accessible type converter.
                if (!ReflectionHelper.IsPublicType(converterType))
                {
#if PBTCOMPILER
                        if (!ReflectionHelper.IsInternalType(converterType) ||
                            !ReflectionHelper.IsInternalAllowedOnType(converterType))
                        {
#endif
                    converterType = null;
#if PBTCOMPILER
                        }
#endif
                }
        }

        return converterType;
    }
#if !SYSTEM_XAML
    internal static Type GetCoreConverterTypeFromCustomType(Type type)
    {
        Type converterType = null;
        if (type.IsEnum)
            // Need to handle Enums types specially as they require a ctor that
            // takes the underlying type, but at compile time we only need to know
            // the Type of the Converter and not an actual instance of it.
            converterType = typeof(EnumConverter);
        else if (typeof(int).IsAssignableFrom(type))
            converterType = typeof(Int32Converter);
        else if (typeof(short).IsAssignableFrom(type))
            converterType = typeof(Int16Converter);
        else if (typeof(long).IsAssignableFrom(type))
            converterType = typeof(Int64Converter);
        else if (typeof(uint).IsAssignableFrom(type))
            converterType = typeof(UInt32Converter);
        else if (typeof(ushort).IsAssignableFrom(type))
            converterType = typeof(UInt16Converter);
        else if (typeof(ulong).IsAssignableFrom(type))
            converterType = typeof(UInt64Converter);
        else if (typeof(bool).IsAssignableFrom(type))
            converterType = typeof(BooleanConverter);
        else if (typeof(double).IsAssignableFrom(type))
            converterType = typeof(DoubleConverter);
        else if (typeof(float).IsAssignableFrom(type))
            converterType = typeof(SingleConverter);
        else if (typeof(byte).IsAssignableFrom(type))
            converterType = typeof(ByteConverter);
        else if (typeof(sbyte).IsAssignableFrom(type))
            converterType = typeof(SByteConverter);
        else if (typeof(char).IsAssignableFrom(type))
            converterType = typeof(CharConverter);
        else if (typeof(decimal).IsAssignableFrom(type))
            converterType = typeof(DecimalConverter);
        else if (typeof(TimeSpan).IsAssignableFrom(type))
            converterType = typeof(TimeSpanConverter);
        else if (typeof(Guid).IsAssignableFrom(type))
            converterType = typeof(GuidConverter);
        else if (typeof(string).IsAssignableFrom(type))
            converterType = typeof(StringConverter);
        else if (typeof(CultureInfo).IsAssignableFrom(type))
            converterType = typeof(CultureInfoConverter);
        else if (typeof(Type).IsAssignableFrom(type))
            converterType = typeof(TypeTypeConverter);
        else if (typeof(DateTime).IsAssignableFrom(type)) converterType = typeof(DateTimeConverter2);

        return converterType;
    }
#endif

#if !SYSTEM_XAML
    internal static MemberInfo GetMemberInfoForPropertyConverter(object dpOrPiOrMi)
    {
        MemberInfo memberInfo = dpOrPiOrMi as PropertyInfo;

        if (memberInfo == null)
        {
            MethodInfo methodInfo;
#if !PBTCOMPILER

            if (dpOrPiOrMi is DependencyProperty dp)
            {
                // While parsing styles or templates, we end up getting a DependencyProperty,
                // even for non-attached cases. In this case, we try fetching the CLR
                // property info and getting its attributes.
                memberInfo = dp.OwnerType.GetProperty(
                    dp.Name,
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);

                // We failed to get a CLR wrapper for the DependencyProperty, so we
                // assume that this is an attached property and look for the MethodInfo
                // for the static getter.
                if (memberInfo == null)
                    // Get the method member that defines the DependencyProperty
                    memberInfo = dp.OwnerType.GetMethod(
                        "Get" + dp.Name,
                        BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Static | BindingFlags.FlattenHierarchy);
            }
            else
#endif
            if ((methodInfo = dpOrPiOrMi as MethodInfo) != null)
            {
                // miSetter may not be a MethodInfo when we are dealing with event handlers that
                // belong to local assemblies. One such case is encountered when building DrtCompiler.
                if (methodInfo.GetParameters().Length == 1)
                    // Use Getter of the attached property
                    memberInfo = methodInfo;
                else
                    // Use the Setter of the attached property (if any)
                    memberInfo = methodInfo.DeclaringType.GetMethod(
                        $"Get{methodInfo.Name.Substring("Set".Length)}",
                        BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Static | BindingFlags.FlattenHierarchy);
            }
        }

        return memberInfo;
    }

    internal static Type GetConverterType(MemberInfo memberInfo)
    {
        Debug.Assert(null != memberInfo, "Null passed for memberInfo to GetConverterType");

        // Try looking for the TypeConverter for the type using reflection.
        var converterName = ReflectionHelper.GetTypeConverterAttributeData(memberInfo, out var converterType);
        return converterType ?? GetConverterTypeFromName(converterName);
    }
#endif
#if !PBTCOMPILER
    private static TypeConverter? GetCoreConverterFromCoreType(Type type)
    {
        TypeConverter? typeConverter = null;
        if (type == typeof(int))
            typeConverter = new Int32Converter();
        else if (type == typeof(short))
            typeConverter = new Int16Converter();
        else if (type == typeof(long))
            typeConverter = new Int64Converter();
        else if (type == typeof(uint))
            typeConverter = new UInt32Converter();
        else if (type == typeof(ushort))
            typeConverter = new UInt16Converter();
        else if (type == typeof(ulong))
            typeConverter = new UInt64Converter();
        else if (type == typeof(bool))
            typeConverter = new BooleanConverter();
        else if (type == typeof(double))
            typeConverter = new DoubleConverter();
        else if (type == typeof(float))
            typeConverter = new SingleConverter();
        else if (type == typeof(byte))
            typeConverter = new ByteConverter();
        else if (type == typeof(sbyte))
            typeConverter = new SByteConverter();
        else if (type == typeof(char))
            typeConverter = new CharConverter();
        else if (type == typeof(decimal))
            typeConverter = new DecimalConverter();
        else if (type == typeof(TimeSpan))
            typeConverter = new TimeSpanConverter();
        else if (type == typeof(Guid))
            typeConverter = new GuidConverter();
        else if (type == typeof(string))
            typeConverter = new StringConverter();
        else if (type == typeof(CultureInfo))
            typeConverter = new CultureInfoConverter();
#if !SYSTEM_XAML
        else if (type == typeof(Type))
            typeConverter = new TypeTypeConverter();
#else
        else if (type == typeof(Type))
            typeConverter = new TypeTypeConverter();
#endif
        else if (type == typeof(DateTime))
            typeConverter = new DateTimeConverter2();
        else if (ReflectionHelper.IsNullableType(type)) typeConverter = new NullableConverter(type);

        return typeConverter;
    }

    internal static TypeConverter? GetCoreConverterFromCustomType(Type type)
    {
        TypeConverter? typeConverter = null;
        if (type.IsEnum)
            // Need to handle Enums types specially as they require a ctor that
            // takes the underlying type.
            typeConverter = new EnumConverter(type);
        else if (typeof(int).IsAssignableFrom(type))
            typeConverter = new Int32Converter();
        else if (typeof(short).IsAssignableFrom(type))
            typeConverter = new Int16Converter();
        else if (typeof(long).IsAssignableFrom(type))
            typeConverter = new Int64Converter();
        else if (typeof(uint).IsAssignableFrom(type))
            typeConverter = new UInt32Converter();
        else if (typeof(ushort).IsAssignableFrom(type))
            typeConverter = new UInt16Converter();
        else if (typeof(ulong).IsAssignableFrom(type))
            typeConverter = new UInt64Converter();
        else if (typeof(bool).IsAssignableFrom(type))
            typeConverter = new BooleanConverter();
        else if (typeof(double).IsAssignableFrom(type))
            typeConverter = new DoubleConverter();
        else if (typeof(float).IsAssignableFrom(type))
            typeConverter = new SingleConverter();
        else if (typeof(byte).IsAssignableFrom(type))
            typeConverter = new ByteConverter();
        else if (typeof(sbyte).IsAssignableFrom(type))
            typeConverter = new SByteConverter();
        else if (typeof(char).IsAssignableFrom(type))
            typeConverter = new CharConverter();
        else if (typeof(decimal).IsAssignableFrom(type))
            typeConverter = new DecimalConverter();
        else if (typeof(TimeSpan).IsAssignableFrom(type))
            typeConverter = new TimeSpanConverter();
        else if (typeof(Guid).IsAssignableFrom(type))
            typeConverter = new GuidConverter();
        else if (typeof(string).IsAssignableFrom(type))
            typeConverter = new StringConverter();
        else if (typeof(CultureInfo).IsAssignableFrom(type))
            typeConverter = new CultureInfoConverter();
#if !SYSTEM_XAML
        else if (typeof(Type).IsAssignableFrom(type))
            typeConverter = new TypeTypeConverter();
#else
        else if (type == typeof(Type))
            typeConverter = new TypeTypeConverter();
#endif
        else if (typeof(DateTime).IsAssignableFrom(type))
            typeConverter = new DateTimeConverter2();
        else if (typeof(Uri).IsAssignableFrom(type)) typeConverter = new TypeUriConverter();

        return typeConverter;
    }

    internal static TypeConverter GetTypeConverter(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        var typeConverter = GetCoreConverterFromCoreType(type);

        if (typeConverter is null)
        {
            var converterType = GetConverterType(type);
            if (converterType is not null)
                typeConverter = Activator.CreateInstance(converterType,
                    BindingFlags.Instance | BindingFlags.CreateInstance | BindingFlags.Public,
                    null,
                    null,
                    InvariantEnglishUS) as TypeConverter;
            else
                typeConverter = GetCoreConverterFromCustomType(type);

            typeConverter ??= new TypeConverter();
        }

        return typeConverter;
    }
#endif
}
}