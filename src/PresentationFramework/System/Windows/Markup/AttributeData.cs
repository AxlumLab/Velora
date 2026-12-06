// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  AttributeContext and  *AttributeData
*
\***************************************************************************/

#if !PBTCOMPILER

#endif

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal enum AttributeContext
{
    Unknown,
    Property,
    RoutedEvent,
    ClrEvent,
    Code
}

// Class to cache attribute information relating to compact syntax properties,
// so that they can be expanded into complex notation after processing all the
// 'regular' properties.
internal class AttributeData : DefAttributeData
{
    internal short ExtensionTypeId; // TypeId of a simple ME when it is the value of a property.
    internal object Info; // DependencyProperty or MethodInfo or ClrInfo associated with property to set.
    internal bool IsValueNestedExtension; // True if the value of a simple ME is another simple ME.
    internal bool IsValueTypeExtension; // True if the value of a simple ME is a TypeExtension.

    internal string PropertyName; // Name of this property.
    internal Type SerializerType; // Type of serializer (if any)

    internal AttributeData(
        string targetAssemblyName,
        string targetFullName,
        Type targetType,
        string args,
        Type declaringType,
        string propertyName,
        object info,
        Type serializerType,
        int lineNumber,
        int linePosition,
        int depth,
        string targetNamespaceUri,
        short extensionTypeId,
        bool isValueNestedExtension,
        bool isValueTypeExtension,
        bool isSimple) :
        base(targetAssemblyName, targetFullName, targetType, args, declaringType,
            targetNamespaceUri, lineNumber, linePosition, depth, isSimple)
    {
        PropertyName = propertyName;
        SerializerType = serializerType;
        ExtensionTypeId = extensionTypeId;
        IsValueNestedExtension = isValueNestedExtension;
        IsValueTypeExtension = isValueTypeExtension;
        Info = info;
    }

    internal bool IsTypeExtension => ExtensionTypeId == (short)KnownElements.TypeExtension;

    internal bool IsStaticExtension => ExtensionTypeId == (short)KnownElements.StaticExtension;
}

// Class to cache attribute information relating to complex def attribute
// syntax properties, so that they can be expanded into complex notation
// after processing all the 'regular' properties.
internal class DefAttributeData
{
    internal string Args; // arguments with *typename() stripped off
    internal Type DeclaringType; // Type where Attribute is declared
    internal int Depth; // Xml element depth of start of attribute
    internal bool IsSimple; // True if the attribute is a simple property
    internal int LineNumber; // Line for this attribute
    internal int LinePosition; // Position for this attribute
    internal string TargetAssemblyName; // Assembly name where TargetType is defined
    internal string TargetFullName; // Full string name of target type
    internal string TargetNamespaceUri; // xmlns namespace uri of the TargetType ME that owns propertyName.

    internal Type TargetType; // Target type

    internal DefAttributeData(
        string targetAssemblyName,
        string targetFullName,
        Type targetType,
        string args,
        Type declaringType,
        string targetNamespaceUri,
        int lineNumber,
        int linePosition,
        int depth,
        bool isSimple)
    {
        TargetType = targetType;
        DeclaringType = declaringType;
        TargetFullName = targetFullName;
        TargetAssemblyName = targetAssemblyName;
        Args = args;
        TargetNamespaceUri = targetNamespaceUri;
        LineNumber = lineNumber;
        LinePosition = linePosition;
        Depth = depth;
        IsSimple = isSimple;
    }

    internal bool IsUnknownExtension => TargetType == typeof(MarkupExtensionParser.UnknownMarkupExtension);
}