// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   XamlSerializer is used to persist an object instance to xaml markup
//

using System.IO;

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class XamlSerializer
{
    internal const string DefNamespacePrefix = "x"; // Used to emit Definitions namespace prefix

    internal const string
        DefNamespace = "http://schemas.microsoft.com/winfx/2006/xaml"; // Used to emit Definitions namespace

    internal const string ArrayTag = "Array"; // Used to emit the x:Array tag
    internal const string ArrayTagTypeAttribute = "Type"; // Used to emit the x:Type attribute for Array

    internal virtual void ConvertXamlToBaml(
        XamlReaderHelper tokenReader,
        ParserContext context,
        XamlNode xamlNode,
        BamlRecordWriter bamlWriter)
    {
        throw new InvalidOperationException(SR.InvalidDeSerialize);
    }

    public virtual bool ConvertStringToCustomBinary(
        BinaryWriter writer, // Writer into the baml stream
        string stringValue) // String to convert
    {
        throw new InvalidOperationException(SR.InvalidCustomSerialize);
    }

    public virtual object ConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        throw new InvalidOperationException(SR.InvalidCustomSerialize);
    }

    internal virtual object GetDictionaryKey(
        BamlRecord bamlRecord,
        ParserContext parserContext)
    {
        return null;
    }
#if !PBTCOMPILER
#endif

#if !PBTCOMPILER

    internal virtual void ConvertXamlToObject(
        XamlReaderHelper tokenReader,
        ReadWriteStreamManager streamManager,
        ParserContext context,
        XamlNode xamlNode,
        BamlRecordReader reader)
    {
        throw new InvalidOperationException(SR.InvalidDeSerialize);
    }

    internal virtual void ConvertBamlToObject(
        BamlRecordReader reader, // Current reader that is processing records
        BamlRecord bamlRecord, // Record read in that triggered serializer
        ParserContext context) // Context
    {
        throw new InvalidOperationException(SR.InvalidDeSerialize);
    }

#endif

#if !PBTCOMPILER
#endif
}