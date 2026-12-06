// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   XamlSerializer used to persist collections of 3D points in Baml
//

#if PBTCOMPILER
using System.Reflection;

namespace MS.Internal.Markup
#else
using System.IO;
using System.Windows.Media;
using MS.Internal.Media;

namespace System.Windows.Markup;
#endif


internal class XamlPointCollectionSerializer : XamlSerializer
{
    public override bool ConvertStringToCustomBinary(
        BinaryWriter writer, // Writer into the baml stream
        string stringValue) // String to convert
    {
        return XamlSerializationHelper.SerializePoint(writer, stringValue);
    }


#if !PBTCOMPILER

    public override object ConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        return PointCollection.DeserializeFrom(reader);
    }

    public static object StaticConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        return PointCollection.DeserializeFrom(reader);
    }
#endif
}