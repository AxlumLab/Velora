// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  ServiceProvider class that is passed into MarkupExtensions.ProvideValue method
*  that understands the ParserContext.
*
*
\***************************************************************************/

using System.Windows.Media;

namespace System.Windows.Markup;

internal class ProvideValueServiceProvider : IServiceProvider, IProvideValueTarget, IXamlTypeResolver, IUriContext,
    IFreezeFreezables
{
    // Data

    private readonly ParserContext _context;
    private object _targetObject;

    private object _targetProperty;
    // Construction

    internal ProvideValueServiceProvider(ParserContext context)
    {
        _context = context;
    }

    internal ProvideValueServiceProvider()
    {
    }

    bool IFreezeFreezables.FreezeFreezables => _context.FreezeFreezables;

    bool IFreezeFreezables.TryFreeze(string value, Freezable freezable)
    {
        return _context.TryCacheFreezable(value, freezable);
    }

    Freezable IFreezeFreezables.TryGetFreezable(string value)
    {
        return _context.TryGetFreezable(value);
    }

    // IProvideValueTarget implementation

    object IProvideValueTarget.TargetObject => _targetObject;

    object IProvideValueTarget.TargetProperty => _targetProperty;


    // IServiceProvider implementation (this is the way to get to the
    // above interface implementations).

    public object GetService(Type service)
    {
        // IProvideValueTarget is the only implementation that
        // doesn't need the ParserContext

        if (service == typeof(IProvideValueTarget)) return this;

        if (_context != null)
        {
            if (service == typeof(IXamlTypeResolver)) return this;

            if (service == typeof(IUriContext)) return this;

            if (service == typeof(IFreezeFreezables)) return this;
        }


        return null;
    }

    // IUriContext implementation

    Uri IUriContext.BaseUri
    {
        get => _context.BaseUri;
        set => throw new NotSupportedException(SR.ParserProvideValueCantSetUri);
    }


    // IXamlTypeResolver implementation

    Type IXamlTypeResolver.Resolve(string qualifiedTypeName) // E.g. foo:Class
    {
        return _context.XamlTypeMapper.GetTypeFromBaseString(qualifiedTypeName, _context, true);
    }

    // Set the TargetObject/Property (for use by IProvideValueTarget).

    internal void SetData(object targetObject, object targetProperty)
    {
        _targetObject = targetObject;
        _targetProperty = targetProperty;
    }

    // Clear the TargetObject/Property (after a call to ProvideValue)

    internal void ClearData()
    {
        _targetObject = _targetProperty = null;
    }
}