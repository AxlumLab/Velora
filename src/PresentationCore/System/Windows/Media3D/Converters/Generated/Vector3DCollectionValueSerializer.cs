// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Markup;

namespace System.Windows.Media.Media3D.Converters;

public class Vector3DCollectionValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        // Validate the input type
        if (value is not Vector3DCollection) return false;

        return true;
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (value != null) return Vector3DCollection.Parse(value);

        return base.ConvertFromString(value, context);
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is Vector3DCollection instance)
            return instance.ConvertToString(null, Markup.TypeConverterHelper.InvariantEnglishUS);

        return base.ConvertToString(value, context);
    }
}