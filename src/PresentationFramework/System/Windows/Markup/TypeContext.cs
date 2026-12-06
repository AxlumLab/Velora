// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   class for the main TypeConverterContext object passed to type converters
//

using System.ComponentModel;

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class TypeConvertContext : ITypeDescriptorContext
{
    public void OnComponentChanged()
    {
    }

    public bool OnComponentChanging()
    {
        return false;
    }

    public virtual object GetService(Type serviceType)
    {
        if (serviceType == typeof(IUriContext)) return ParserContext;
        // temporary code to optimize Paints.White etc, until this is done
        // in a more generic fashion in SolidPaint ctor
        if (serviceType == typeof(string)) return _attribStringValue;

#if PBTCOMPILER
        return null;
#else
        // Check for the other provided services

        var serviceProvider = ParserContext.ProvideValueProvider;
        return serviceProvider.GetService(serviceType);
#endif
    }


    public IContainer Container => null;

    public object Instance => null;

    public PropertyDescriptor PropertyDescriptor => null;

#if !PBTCOMPILER
    // Make the ParserContext available internally as an optimization.
    public ParserContext ParserContext { get; }
#endif


#if !PBTCOMPILER
    public TypeConvertContext(ParserContext parserContext)
    {
        ParserContext = parserContext;
    }
#endif

    // temporary code to optimize Paints.White etc, until this is done
    // in a more generic fashion in SolidPaint ctor

#if PBTCOMPILER
    public TypeConvertContext(ParserContext parserContext, string originalAttributeValue)
    {
        _parserContext = parserContext;
        _attribStringValue = originalAttributeValue;
    }
#endif


    // _attribStringValue is never set when !PBTCOMPILER
#pragma warning disable 0649
    private string _attribStringValue;
#pragma warning restore 0649
}