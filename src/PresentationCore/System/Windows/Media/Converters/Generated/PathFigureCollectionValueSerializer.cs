// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Markup;

namespace System.Windows.Media.Converters;

public class PathFigureCollectionValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        // When invoked by the serialization engine we can convert to string only for some instances
        if (value is not PathFigureCollection) return false;

        var instance = (PathFigureCollection)value;

        return instance.CanSerializeToString();
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (value != null) return PathFigureCollection.Parse(value);

        return base.ConvertFromString(value, context);
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is PathFigureCollection instance)
        {
            // When invoked by the serialization engine we can convert to string only for some instances
            if (!instance.CanSerializeToString())
                // Let base throw an exception.
                return base.ConvertToString(value, context);

            return instance.ConvertToString(null, Markup.TypeConverterHelper.InvariantEnglishUS);
        }

        return base.ConvertToString(value, context);
    }
}