// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   base Parser class that parses XML markup into an Avalon Element Tree
//

using System.IO;
using System.Text;
using System.Windows.Markup.Primitives;
using System.Xml;

namespace System.Windows.Markup;

public static class XamlWriter
{
    public static string Save(object obj)
    {
        // Validate input arguments
        ArgumentNullException.ThrowIfNull(obj);

        // Create TextWriter
        StringBuilder sb = new();
        TextWriter writer = new StringWriter(sb, TypeConverterHelper.InvariantEnglishUS);

        try
        {
            Save(obj, writer);
        }
        finally
        {
            // Close writer
            writer.Close();
        }

        return sb.ToString();
    }

    public static void Save(object obj, TextWriter writer)
    {
        // Validate input arguments
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(writer);

        // Create XmlTextWriter
        XmlTextWriter xmlWriter = new(writer);

        MarkupWriter.SaveAsXml(xmlWriter, obj);
    }

    public static void Save(object obj, Stream stream)
    {
        // Validate input arguments
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(stream);

        // Create XmlTextWriter
        XmlTextWriter xmlWriter = new(stream, null);

        MarkupWriter.SaveAsXml(xmlWriter, obj);
    }

    public static void Save(object obj, XmlWriter xmlWriter)
    {
        // Validate input arguments
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(xmlWriter);

        try
        {
            MarkupWriter.SaveAsXml(xmlWriter, obj);
        }
        finally
        {
            xmlWriter.Flush();
        }
    }

    public static void Save(object obj, XamlDesignerSerializationManager manager)
    {
        // Validate input arguments
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(manager);

        MarkupWriter.SaveAsXml(manager.XmlWriter, obj, manager);
    }
}