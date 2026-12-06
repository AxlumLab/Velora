// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//   XamlSerializer used to persist path data into Baml. 
//


using System.IO;
using MS.Internal;
#if PBTCOMPILER
using System.Reflection;
using System.Collections.Generic;

namespace MS.Internal.Markup
#else

namespace System.Windows.Markup;
#endif


internal class XamlPathDataSerializer : XamlSerializer
{
    public override bool ConvertStringToCustomBinary(
        BinaryWriter writer, // Writer into the baml stream
        string stringValue) // String to convert
    {
        Parsers.PathMinilanguageToBinary(writer, stringValue);

        return true;
    }


#if !PBTCOMPILER

    public override object ConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        return Parsers.DeserializeStreamGeometry(reader);
    }

    public static object StaticConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        return Parsers.DeserializeStreamGeometry(reader);
    }
#endif
}