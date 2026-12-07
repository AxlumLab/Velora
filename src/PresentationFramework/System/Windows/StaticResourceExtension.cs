// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Class for Xaml markup extension for static resource references.
*
*
\***************************************************************************/

using System.Windows.Diagnostics;
using System.Windows.Markup;
using System.Xaml;

namespace System.Windows;

[MarkupExtensionReturnType(typeof(object))]
[Localizability(LocalizationCategory.NeverLocalize)] // cannot be localized
public class StaticResourceExtension : MarkupExtension
{
    private object _resourceKey;

    public StaticResourceExtension()
    {
    }

    public StaticResourceExtension(
        object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        _resourceKey = resourceKey;
    }

    [ConstructorArgument("resourceKey")]
    public object ResourceKey
    {
        get => _resourceKey;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _resourceKey = value;
        }
    }

    internal virtual DeferredResourceReference PrefetchedValue => null;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (ResourceKey is SystemResourceKey) return (ResourceKey as SystemResourceKey).Resource;

        return ProvideValueInternal(serviceProvider, false);
    }

    internal object ProvideValueInternal(IServiceProvider serviceProvider, bool allowDeferredReference)
    {
        var value = TryProvideValueInternal(serviceProvider, allowDeferredReference,
            false /* mustReturnDeferredResourceReference */);

        if (value == DependencyProperty.UnsetValue)
            throw new Exception(SR.Format(SR.ParserNoResource, ResourceKey.ToString()));
        return value;
    }

    internal object TryProvideValueInternal(IServiceProvider serviceProvider, bool allowDeferredReference,
        bool mustReturnDeferredResourceReference)
    {
        if (!ResourceDictionaryDiagnostics.HasStaticResourceResolvedListeners)
            return TryProvideValueImpl(serviceProvider, allowDeferredReference, mustReturnDeferredResourceReference);

        return TryProvideValueWithDiagnosticEvent(serviceProvider, allowDeferredReference,
            mustReturnDeferredResourceReference);
    }

    private object TryProvideValueWithDiagnosticEvent(IServiceProvider serviceProvider, bool allowDeferredReference,
        bool mustReturnDeferredResourceReference)
    {
        if (serviceProvider.GetService(typeof(IProvideValueTarget)) is not IProvideValueTarget provideValueTarget ||
            provideValueTarget.TargetObject == null || provideValueTarget.TargetProperty == null
            || ResourceDictionaryDiagnostics.ShouldIgnoreProperty(provideValueTarget.TargetProperty))
            // if there's no target, or target is ignorable, get the value the quick way.
            return TryProvideValueImpl(serviceProvider, allowDeferredReference, mustReturnDeferredResourceReference);

        ResourceDictionaryDiagnostics.LookupResult result;
        object value;
        var success = false;

        try
        {
            // request a result of the lookup
            result = ResourceDictionaryDiagnostics.RequestLookupResult(this);

            // do the lookup - the ResourceDictionary that resolves the reference will fill in the result
            value = TryProvideValueImpl(serviceProvider, allowDeferredReference, mustReturnDeferredResourceReference);

            // for the purposes of diagnostics, a deferred reference is a success -
            // we only need the dictionary that holds the value, not the value itself
            if (value is DeferredResourceReference deferredReference)
            {
                success = true;
                var dict = deferredReference.Dictionary;
                if (dict != null)
                    // the result may not have been recorded yet
                    ResourceDictionaryDiagnostics.RecordLookupResult(ResourceKey, dict);
            }
            else
            {
                success = value != DependencyProperty.UnsetValue;
            }
        }
        finally
        {
            // revert the request
            ResourceDictionaryDiagnostics.RevertRequest(this, success);
        }

        // raise the diagnostic event
        if (success)
            ResourceDictionaryDiagnostics.OnStaticResourceResolved(provideValueTarget.TargetObject,
                provideValueTarget.TargetProperty, result);

        return value;
    }

    private object TryProvideValueImpl(IServiceProvider serviceProvider, bool allowDeferredReference,
        bool mustReturnDeferredResourceReference)
    {
        // Get prefetchedValue
        var prefetchedValue = PrefetchedValue;

        object value;
        if (prefetchedValue == null)
        {
            // Do a normal look up.
            value = FindResourceInEnviroment(serviceProvider, allowDeferredReference,
                mustReturnDeferredResourceReference);
        }
        else
        {
            // If we have a Deferred Value, first check the current parse stack for a better (nearer)
            // value.  This happens when this is a parse of deferred content and there is another
            // Resource Dictionary availible above this, yet still part of this deferred content.
            // This searches up to the outer most enclosing resource dictionary.
            value = FindResourceInDeferredContent(serviceProvider, allowDeferredReference,
                mustReturnDeferredResourceReference);

            // If we didn't find a new value in this part of deferred content
            // then use the existing prefetchedValue (DeferredResourceReference)
            if (value == DependencyProperty.UnsetValue)
                value = allowDeferredReference
                    ? prefetchedValue
                    : prefetchedValue.GetValue(BaseValueSourceInternal.Unknown);
        }

#if WPF_XPLAT
        if (!allowDeferredReference && value is ResourceReferenceExpression rre)
        {
            value = rre.ResourceKey is SystemResourceKey srk
                ? srk.Resource
                : SystemResources.FindResourceInternal(rre.ResourceKey, false, false) ?? DependencyProperty.UnsetValue;
        }
#endif

        return value;
    }

    private ResourceDictionary FindTheResourceDictionary(IServiceProvider serviceProvider, bool isDeferredContentSearch)
    {
        if (serviceProvider.GetService(typeof(IXamlSchemaContextProvider)) is not IXamlSchemaContextProvider
            schemaContextProvider)
            throw new InvalidOperationException(SR.Format(SR.MarkupExtensionNoContext, GetType().Name,
                "IXamlSchemaContextProvider"));

        if (serviceProvider.GetService(typeof(IAmbientProvider)) is not IAmbientProvider ambientProvider)
            throw new InvalidOperationException(SR.Format(SR.MarkupExtensionNoContext, GetType().Name,
                "IAmbientProvider"));

        var schemaContext = schemaContextProvider.SchemaContext;

        // This seems like a lot of work to do on every Provide Value
        // but that types and properties are cached in the schema.
        //
        var feXType = schemaContext.GetXamlType(typeof(FrameworkElement));
        var styleXType = schemaContext.GetXamlType(typeof(Style));
        var templateXType = schemaContext.GetXamlType(typeof(FrameworkTemplate));
        var appXType = schemaContext.GetXamlType(typeof(Application));
        var fceXType = schemaContext.GetXamlType(typeof(FrameworkContentElement));

        var fceResourcesProperty = fceXType.GetMember("Resources");
        var feResourcesProperty = feXType.GetMember("Resources");
        var styleResourcesProperty = styleXType.GetMember("Resources");
        var styleBasedOnProperty = styleXType.GetMember("BasedOn");
        var templateResourcesProperty = templateXType.GetMember("Resources");
        var appResourcesProperty = appXType.GetMember("Resources");

        XamlType[] types = [schemaContext.GetXamlType(typeof(ResourceDictionary))];

        IEnumerable<AmbientPropertyValue> ambientValues = null;

        ambientValues = ambientProvider.GetAllAmbientValues(null, // ceilingTypes
            isDeferredContentSearch,
            types,
            fceResourcesProperty,
            feResourcesProperty,
            styleResourcesProperty,
            styleBasedOnProperty,
            templateResourcesProperty,
            appResourcesProperty);

        List<AmbientPropertyValue> ambientList;
        ambientList = ambientValues as List<AmbientPropertyValue>;
        Debug.Assert(ambientList != null,
            "IAmbientProvider.GetAllAmbientValues no longer returns List<>, please copy the list");

        for (var i = 0; i < ambientList.Count; i++)
        {
            var ambientValue = ambientList[i];

            if (ambientValue.Value is ResourceDictionary)
            {
                var resourceDictionary = (ResourceDictionary)ambientValue.Value;
                if (resourceDictionary.Contains(ResourceKey)) return resourceDictionary;
            }

            if (ambientValue.Value is Style style)
            {
                var resourceDictionary = style.FindResourceDictionary(ResourceKey);
                if (resourceDictionary != null) return resourceDictionary;
            }
        }

        return null;
    }

    internal object FindResourceInDeferredContent(IServiceProvider serviceProvider, bool allowDeferredReference,
        bool mustReturnDeferredResourceReference)
    {
        var dictionaryWithKey = FindTheResourceDictionary(serviceProvider, /* isDeferredContentSearch */ true);
        var value = DependencyProperty.UnsetValue;

        if (dictionaryWithKey != null)
            value = dictionaryWithKey.Lookup(ResourceKey, allowDeferredReference, mustReturnDeferredResourceReference,
                false);
        if (mustReturnDeferredResourceReference && value == DependencyProperty.UnsetValue)
            value = new DeferredResourceReferenceHolder(ResourceKey, value);
        return value;
    }

    private object FindResourceInAppOrSystem(IServiceProvider serviceProvider,
        bool allowDeferredReference,
        bool mustReturnDeferredResourceReference)
    {
        object val;
        if (!SystemResources.IsSystemResourcesParsing)
            val = FrameworkElement.FindResourceFromAppOrSystem(ResourceKey,
                out var source,
                false, // disableThrowOnResourceFailure
                allowDeferredReference,
                mustReturnDeferredResourceReference);
        else
            val = SystemResources.FindResourceInternal(ResourceKey,
                allowDeferredReference,
                mustReturnDeferredResourceReference);
        return val;
    }


    private object FindResourceInEnviroment(IServiceProvider serviceProvider,
        bool allowDeferredReference,
        bool mustReturnDeferredResourceReference)
    {
        var dictionaryWithKey = FindTheResourceDictionary(serviceProvider, /* isDeferredContentSearch */ false);

        if (dictionaryWithKey != null)
        {
            var value = dictionaryWithKey.Lookup(ResourceKey, allowDeferredReference,
                mustReturnDeferredResourceReference, false);
            return value;
        }

        // Look at app or themes
        var val = FindResourceInAppOrSystem(serviceProvider, allowDeferredReference,
            mustReturnDeferredResourceReference);
        val ??= DependencyProperty.UnsetValue;

        if (mustReturnDeferredResourceReference)
            if (val is not DeferredResourceReference)
                val = new DeferredResourceReferenceHolder(ResourceKey, val);

        return val;
    }
}