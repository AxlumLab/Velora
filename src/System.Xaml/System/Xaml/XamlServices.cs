// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Xaml;

[SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
    Justification = "The IDisposable types in this class don't require dispose.")]
public static class XamlServices
{
    // The main function is Load(XamlReader)
    // all the other helper functions call this.
    // This allows the policy that the 2nd arg defaults to ObjectWriter
    // to be in one place.

    public static object Parse(string xaml)
    {
        ArgumentNullException.ThrowIfNull(xaml);

        StringReader stringReader = new(xaml);
        using var xmlReader = XmlReader.Create(stringReader);
        XamlXmlReader xamlReader = new(xmlReader);
        return Load(xamlReader);
    }

    public static object Load(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        using var xmlReader = XmlReader.Create(fileName);
        XamlXmlReader xamlReader = new(xmlReader);
        return Load(xamlReader);
    }

    public static object Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var xmlReader = XmlReader.Create(stream);
        XamlXmlReader xamlReader = new(xmlReader);
        return Load(xamlReader);
    }

    public static object Load(TextReader textReader)
    {
        ArgumentNullException.ThrowIfNull(textReader);

        using var xmlReader = XmlReader.Create(textReader);
        XamlXmlReader xamlReader = new(xmlReader);
        return Load(xamlReader);
    }

    public static object Load(XmlReader xmlReader)
    {
        ArgumentNullException.ThrowIfNull(xmlReader);

        using XamlXmlReader xamlReader = new(xmlReader);
        return Load(xamlReader);
    }

    // -----  Base case Load.

    public static object Load(XamlReader xamlReader)
    {
        ArgumentNullException.ThrowIfNull(xamlReader);

        XamlObjectWriter objectWriter = new(xamlReader.SchemaContext);

        Transform(xamlReader, objectWriter);

        return objectWriter.Result;
    }

    public static void Transform(XamlReader xamlReader, XamlWriter xamlWriter)
    {
        // arguments are validated by the callee here.
        Transform(xamlReader, xamlWriter, true);
    }

    public static void Transform(XamlReader xamlReader, XamlWriter xamlWriter, bool closeWriter)
    {
        ArgumentNullException.ThrowIfNull(xamlReader);

        ArgumentNullException.ThrowIfNull(xamlWriter);

        var xamlLineInfo = xamlReader as IXamlLineInfo;
        var xamlLineInfoConsumer = xamlWriter as IXamlLineInfoConsumer;
        var shouldPassLineNumberInfo = false;
        if (xamlLineInfo is not null && xamlLineInfo.HasLineInfo
                                     && xamlLineInfoConsumer is not null && xamlLineInfoConsumer.ShouldProvideLineInfo)
            shouldPassLineNumberInfo = true;

        while (xamlReader.Read())
        {
            if (shouldPassLineNumberInfo)
                if (xamlLineInfo.LineNumber != 0)
                    xamlLineInfoConsumer.SetLineInfo(xamlLineInfo.LineNumber, xamlLineInfo.LinePosition);

            xamlWriter.WriteNode(xamlReader);
        }

        if (closeWriter) xamlWriter.Close();
    }

    public static string Save(object instance)
    {
        var sw = new StringWriter(CultureInfo.CurrentCulture);
        using (var xw = XmlWriter.Create(sw, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true }))
        {
            Save(xw, instance);
        }

        return sw.ToString();
    }

    public static void Save(string fileName, object instance)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        //
        // At this point it can only be empty
        if (string.IsNullOrEmpty(fileName)) throw new ArgumentException(SR.StringIsNullOrEmpty, nameof(fileName));

        using var writer =
            XmlWriter.Create(fileName, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true });
        Save(writer, instance);
        writer.Flush();
    }

    public static void Save(Stream stream, object instance)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true });
        Save(writer, instance);
        writer.Flush();
    }

    public static void Save(TextWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);
        using var xmlWriter =
            XmlWriter.Create(writer, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true });
        Save(xmlWriter, instance);
        xmlWriter.Flush();
    }

    public static void Save(XmlWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);
        using XamlXmlWriter xamlWriter = new(writer, new XamlSchemaContext());
        Save(xamlWriter, instance);
    }

    public static void Save(XamlWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);

        XamlObjectReader objectReader = new(instance, writer.SchemaContext);

        Transform(objectReader, writer);
    }
}