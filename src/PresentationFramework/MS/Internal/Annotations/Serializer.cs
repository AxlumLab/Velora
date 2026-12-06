// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     Serializer performs the boot-strapping to call the public implementations
//     of IXmlSerializable for the Annotation object model.  This would normally
//     be done by XmlSerializer but its slow and causes an assembly to be generated
//     at runtime.  API-wise third-parties can still use XmlSerializer but we
//     choose not to for our purposes.
//

using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace MS.Internal.Annotations;

internal class Serializer
{
    // XmlRootAttribute - specifies the ElementName and Namespace for 
    // the node to read/write
    private readonly XmlRootAttribute _attribute;

    // Constructor used to create instances when deserializing
    private readonly ConstructorInfo _ctor;

    public Serializer(Type type)
    {
        Invariant.Assert(type != null);

        // Find the XmlRootAttribute for the type
        var attributes = type.GetCustomAttributes(false);
        foreach (var obj in attributes)
        {
            _attribute = obj as XmlRootAttribute;
            if (_attribute != null)
                break;
        }

        Invariant.Assert(_attribute != null, "Internal Serializer used for a type with no XmlRootAttribute.");

        // Get the default constructor for the type
        _ctor = type.GetConstructor([]);
    }

    public void Serialize(XmlWriter writer, object obj)
    {
        Invariant.Assert(writer != null && obj != null);

        var serializable = obj as IXmlSerializable;
        Invariant.Assert(serializable != null, "Internal Serializer used for a type that isn't IXmlSerializable.");

        writer.WriteStartElement(_attribute.ElementName, _attribute.Namespace);
        serializable.WriteXml(writer);
        writer.WriteEndElement();
    }

    public object Deserialize(XmlReader reader)
    {
        Invariant.Assert(reader != null);

        var serializable = (IXmlSerializable)_ctor.Invoke([]);

        // If this is a brand-new stream we need to jump into it
        if (reader.ReadState == ReadState.Initial) reader.Read();

        serializable.ReadXml(reader);

        return serializable;
    }
}