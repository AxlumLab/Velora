// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Manages the ContextStack for a particular run of Serialization.
//

using System.ComponentModel;
using System.Xml;

namespace System.Windows.Markup;

//This class is derived from ServiceProviders because
//some codes in PresentationCore need to access method
//provided in ServiceProviders but XamlDesignerSerializationManager
//is in PresentationFramework. When XamlDesignerSerializationManager
//moved into base or core, we should consider move the methods
//in ServiceProviders into XamlDesignerSerializationManager.
public class XamlDesignerSerializationManager : ServiceProviders
{
    private XamlWriterMode _xamlWriterMode; // Serialization modes

    public XamlDesignerSerializationManager(XmlWriter xmlWriter)
    {
        _xamlWriterMode = XamlWriterMode.Value;
        XmlWriter = xmlWriter;
    }


    public XamlWriterMode XamlWriterMode
    {
        get => _xamlWriterMode;

        set
        {
            // Validate Input Arguments
            if (!IsValidXamlWriterMode(value))
                throw new InvalidEnumArgumentException("value", (int)value, typeof(XamlWriterMode));

            _xamlWriterMode = value;
        }
    }

    internal XmlWriter XmlWriter { get; private set; }


    internal void ClearXmlWriter()
    {
        XmlWriter = null;
    }


    private static bool IsValidXamlWriterMode(XamlWriterMode value)
    {
        return value is XamlWriterMode.Value
            or XamlWriterMode.Expression;
    }
}