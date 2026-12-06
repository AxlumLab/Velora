// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Baml2006;
using System.Windows.Markup;
using System.Xaml;

namespace System.Windows;

public class DeferrableContentConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (typeof(Stream).IsAssignableFrom(sourceType) || sourceType == typeof(byte[])) return true;

        return base.CanConvertFrom(context, sourceType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value != null)
        {
            ArgumentNullException.ThrowIfNull(context);

            var xamlSchemaContext =
                RequireService<IXamlSchemaContextProvider>(context).SchemaContext;
            if (xamlSchemaContext is not Baml2006SchemaContext schemaContext)
                throw new InvalidOperationException(SR.ExpectedBamlSchemaContext);

            var objectWriterFactory =
                RequireService<IXamlObjectWriterFactory>(context);
            var ipvt =
                RequireService<IProvideValueTarget>(context);
            var rootObjectProvider =
                RequireService<IRootObjectProvider>(context);

            if (ipvt.TargetObject is not ResourceDictionary dictionary)
                throw new InvalidOperationException(SR.ExpectedResourceDictionaryTarget);

            var stream = value as Stream;
            if (stream == null)
                if (value is byte[] bytes)
                    stream = new MemoryStream(bytes);

            if (stream == null) throw new InvalidOperationException(SR.ExpectedBinaryContent);

            // we shouldn't pass around the service provider
            DeferrableContent deferrableContext = new(stream, schemaContext,
                objectWriterFactory, context, rootObjectProvider.RootObject);
            return deferrableContext;
        }

        return base.ConvertFrom(context, culture, value);
    }

    private static T RequireService<T>(IServiceProvider provider) where T : class
    {
        if (provider.GetService(typeof(T)) is not T result)
            throw new InvalidOperationException(SR.Format(SR.DeferringLoaderNoContext,
                nameof(DeferrableContentConverter), typeof(T).Name));
        return result;
    }
}