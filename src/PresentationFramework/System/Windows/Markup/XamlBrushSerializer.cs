// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   XamlSerializer used to persist Brush objects in Baml
//

#if PBTCOMPILER
using System.Reflection;

namespace MS.Internal.Markup
#else
using System.IO;
using System.Windows.Media;


namespace System.Windows.Markup;
#endif

internal class XamlBrushSerializer : XamlSerializer
{
    public override bool ConvertStringToCustomBinary(
        BinaryWriter writer, // Writer into the baml stream
        string stringValue) // String to convert
    {
#if !PBTCOMPILER
        return SolidColorBrush.SerializeOn(writer, stringValue.Trim());
#else
        return SerializeOn(writer, stringValue.Trim());
#endif
    }

#if !PBTCOMPILER

    public override object ConvertCustomBinaryToObject(
        BinaryReader reader)
    {
        // ********* VERY IMPORTANT NOTE *****************
        // If this method is changed, then BamlPropertyCustomRecord.GetCustomValue() needs
        // to be correspondingly changed as well
        // ********* VERY IMPORTANT NOTE *****************
        return SolidColorBrush.DeserializeFrom(reader);
    }
#else
    private static bool SerializeOn(BinaryWriter writer, string stringValue)
    {
        if (writer == null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        KnownColor knownColor = KnownColors.ColorStringToKnownColor(stringValue);
#if !PBTCOMPILER
        // ***************** NOTE *****************
        // This section under #if !PBTCOMPILER is not needed in XamlBrushSerializer.cs
        // because XamlBrushSerializer.SerializeOn() is only compiled when PBTCOMPILER is set. 
        // If this code were tried to be compiled in XamlBrushSerializer.cs, it wouldn't compile
        // becuase of missing definition of s_knownSolidColorBrushStringCache. 
        // This code is added in XamlBrushSerializer.cs nevertheless for maintaining consistency in the codebase
        // between XamlBrushSerializer.SerializeOn() and SolidColorBrush.SerializeOn().
        // ***************** NOTE *****************
        lock (s_knownSolidColorBrushStringCache)
        {
            SolidColorBrush scb; 
            if (s_knownSolidColorBrushStringCache.ContainsValue(stringValue))
            {
                knownColor = KnownColors.ArgbStringToKnownColor(stringValue);
            }
        }
#endif 
        if (knownColor != KnownColor.UnknownColor)
        {
            // Serialize values of the type "Red", "Blue" and other names
            writer.Write((byte)SerializationBrushType.KnownSolidColor);
            writer.Write((uint)knownColor);
            return true;
        }
        else
        {
            // Serialize values of the type "#F00", "#0000FF" and other hex color values.
            // We don't have a good way to check if this is valid without running the 
            // converter at this point, so just store the string if it has at least a
            // minimum length of 4.
            stringValue = stringValue.Trim();
            if (stringValue.Length > 3)
            {
                writer.Write((byte)SerializationBrushType.OtherColor);
                writer.Write(stringValue);
                return true;
            }
        }

        return false;
    }

    // This enum is used to identify brush types for deserialization in the 
    // ConvertCustomBinaryToObject method.
    internal enum SerializationBrushType : byte
    {
        Unknown = 0,
        KnownSolidColor = 1,
        OtherColor = 2,
    }
#endif
}