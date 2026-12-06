// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Value serializer for ImageSource instances
//
//

using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

public class ImageSourceValueSerializer : ValueSerializer
{
    public override bool CanConvertFromString(string value, IValueSerializerContext context)
    {
        return true;
    }

    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        return value is ImageSource imageSource && imageSource.CanSerializeToString();
    }

    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (!string.IsNullOrEmpty(value))
        {
            var uriHolder = TypeConverterHelper.GetUriFromUriContext(context, value);
            return BitmapFrame.CreateFromUriOrStream(
                uriHolder.BaseUri,
                uriHolder.OriginalUri,
                null,
                BitmapCreateOptions.None,
                BitmapCacheOption.Default,
                null
            );
        }

        return base.ConvertFromString(value, context);
    }

    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is ImageSource imageSource)
            return imageSource.ConvertToString(null, Markup.TypeConverterHelper.InvariantEnglishUS);
        return base.ConvertToString(value, context);
    }
}