// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using System.Windows.Baml2006;
using System.Xaml;

namespace System.Windows;

[TypeConverter(typeof(DeferrableContentConverter))]
public class DeferrableContent
{
    internal DeferrableContent(Stream stream, Baml2006SchemaContext schemaContext,
        IXamlObjectWriterFactory objectWriterFactory, IServiceProvider serviceProvider,
        object rootObject)
    {
        ObjectWriterParentSettings = objectWriterFactory.GetParentSettings();
        var assemblyTargetsFramework2 = false;
        // The local assembly can be null if it is not specified in the XamlReaderSettings.
        if (schemaContext.LocalAssembly != null)
            assemblyTargetsFramework2 =
                schemaContext.LocalAssembly.ImageRuntimeVersion.StartsWith("v2", StringComparison.Ordinal);
        // There is an incompatibility between the framework versions 3 and 4 regarding MarkupExtension resources.
        // In version 3, MarkupExtension resources did not provide values when looked up.
        // In version 4, they do.
        if (assemblyTargetsFramework2) ObjectWriterParentSettings.SkipProvideValueOnRoot = true;
        Stream = stream;
        SchemaContext = schemaContext;
        ObjectWriterFactory = objectWriterFactory;
        ServiceProvider = serviceProvider;
        RootObject = rootObject;
    }

    internal Stream Stream { get; private set; }

    internal Baml2006SchemaContext SchemaContext { get; private set; }
    internal IXamlObjectWriterFactory ObjectWriterFactory { get; private set; }
    internal XamlObjectWriterSettings ObjectWriterParentSettings { get; }
    internal object RootObject { get; private set; }

    // we shouldn't be passing this around since it's not guaranteed to be
    // valid outside the scope of a DeferringContentLoader.Load call.
    internal IServiceProvider ServiceProvider { get; private set; }
}