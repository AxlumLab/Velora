// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: This class provides a XamlXmlReader implementation that implements an allow-list of legal
// types when calling into the Read method, meant to prevent instantiation of unexpected types.
//

using System.IO.Packaging;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Xaml;
using System.Xml;
using MS.Internal;

namespace System.Windows.Markup;

internal class RestrictiveXamlXmlReader : XamlXmlReader
{
    private const string AllowedTypesForRestrictiveXamlContexts =
        @"SOFTWARE\Microsoft\.NETFramework\Windows Presentation Foundation\XPSAllowedTypes";

    private static readonly HashSet<string> AllXamlNamespaces = new(XamlLanguage.XamlNamespaces);
    private static readonly Type DependencyObjectType = typeof(DependencyObject);
    private static readonly Type UriType = typeof(Uri);
    private static readonly Type ImageSourceType = typeof(ImageSource);
    private static readonly HashSet<string> SafeTypesFromRegistry = ReadAllowedTypesForRestrictedXamlContexts();

    private readonly HashSet<Type> _safeTypesSet = new()
    {
        typeof(ResourceDictionary),
        typeof(StaticResourceExtension),
        typeof(FigureStructure),
        typeof(ListItemStructure),
        typeof(ListStructure),
        typeof(NamedElement),
        typeof(ParagraphStructure),
        typeof(SectionStructure),
        typeof(StoryBreak),
        typeof(StoryFragment),
        typeof(StoryFragments),
        typeof(TableCellStructure),
        typeof(TableRowGroupStructure),
        typeof(TableRowStructure),
        typeof(TableStructure),
        typeof(LinkTarget)
    };

    private XamlMember _currentMember;

    public RestrictiveXamlXmlReader(XmlReader xmlReader, XamlSchemaContext schemaContext,
        XamlXmlReaderSettings settings) : base(xmlReader, schemaContext, settings)
    {
    }

    internal RestrictiveXamlXmlReader(XmlReader xmlReader, XamlSchemaContext schemaContext,
        XamlXmlReaderSettings settings, List<Type> safeTypes) : base(xmlReader, schemaContext, settings)
    {
        if (safeTypes != null)
            foreach (var safeType in safeTypes)
                _safeTypesSet.Add(safeType);
    }

    private static HashSet<string> ReadAllowedTypesForRestrictedXamlContexts()
    {
        HashSet<string> allowedTypesFromRegistry = new();
#if !WPF_XPLAT
        try
        {
            // n.b. Registry64 uses the 32-bit registry in 32-bit operating systems.
            // The registry key should have this format and is consistent across netfx & netcore:
            //
            // [HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\.NETFramework\Windows Presentation Foundation\XPSAllowedTypes]
            // "SomeValue1"="Contoso.Controls.MyControl"
            // "SomeValue2"="Fabrikam.Controls.MyOtherControl"
            // ...
            //
            // The value names aren't important. The value data should match Type.FullName (including namespace but not assembly).
            // If any value data is exactly "*", this serves as a global opt-out and allows everything through the system.
            using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            {
                if (hklm != null)
                {
                    using (RegistryKey xpsDangerKey = hklm.OpenSubKey(AllowedTypesForRestrictiveXamlContexts, false))
                    {
                        if (xpsDangerKey != null)
                        {
                            foreach (string typeName in xpsDangerKey.GetValueNames())
                            {
                                object value = xpsDangerKey.GetValue(typeName);
                                if (value != null)
                                {
                                    allowedTypesFromRegistry.Add(value.ToString());
                                }
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // do nothing
        }
#endif
        return allowedTypesFromRegistry;
    }

    public override bool Read()
    {
        bool result;
        var skippingDepth = 0;

        while (result = base.Read())
            if (skippingDepth <= 0)
            {
                if (NodeType == Xaml.XamlNodeType.StartMember && Member is not XamlDirective)
                    _currentMember = Member;
                else if (NodeType is Xaml.XamlNodeType.EndMember or Xaml.XamlNodeType.EndObject) _currentMember = null;

                if ((NodeType == Xaml.XamlNodeType.StartObject && !IsAllowedType(Type.UnderlyingType)) ||
                    (NodeType == Xaml.XamlNodeType.StartMember && Member is XamlDirective directive &&
                     !IsAllowedDirective(directive)) ||
                    (!FrameworkAppContextSwitches.OptOutOfRestrictiveXamlUriBlock &&
                     NodeType == Xaml.XamlNodeType.Value && IsBlockedUriValue()))
                {
                    if (NodeType == Xaml.XamlNodeType.Value)
                        _currentMember = null;
                    else
                        skippingDepth = 1;
                }
                else
                {
                    break;
                }
            }
            else
            {
                switch (NodeType)
                {
                    case Xaml.XamlNodeType.StartObject:
                    case Xaml.XamlNodeType.StartMember:
                    case Xaml.XamlNodeType.GetObject:
                        skippingDepth += 1;
                        break;

                    case Xaml.XamlNodeType.EndObject:
                    case Xaml.XamlNodeType.EndMember:
                        skippingDepth -= 1;
                        break;
                }
            }

        return result;
    }

    private bool IsBlockedUriValue()
    {
        if (_currentMember == null) return false;

        // NavigateUri (on Hyperlink / FixedPage) requires a user click to navigate
        // and is already guarded by NavigationService.IsUnsafe + RestrictiveXamlContext.
        // Only auto-fetching properties (Image.Source, MediaElement.Source) need blocking.
        if (string.Equals(_currentMember.Name, "NavigateUri", StringComparison.Ordinal)) return false;
        var memberType = _currentMember.Type?.UnderlyingType;
        if (memberType == null) return false;

        var isUriFetch = memberType == UriType || UriType.IsAssignableFrom(memberType)
                                               || memberType == ImageSourceType ||
                                               ImageSourceType.IsAssignableFrom(memberType);
        if (!isUriFetch) return false;

        if (Value is not string value) return false;

        if (value.StartsWith("\\\\", StringComparison.Ordinal)) return true;

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            // Non-pack absolute URIs (http, https, file, ftp, ...) always auto-fetch
            // from an external origin and are blocked.
            if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
                return true;

            // pack:// URIs are only safe when they refer to the application's own
            // packaged resources (pack://application:,,, or pack://siteoforigin:,,,).
            // A pack URI whose authority encodes a foreign package origin
            // (e.g. pack://http:,,123.45.67.89,attack.zip/malicious.png) must NOT be
            // treated as safe just because the outer scheme is "pack".
            var authority = uri.Authority ?? string.Empty;
            if (authority.StartsWith("application:", StringComparison.OrdinalIgnoreCase)
                || authority.StartsWith("siteoforigin:", StringComparison.OrdinalIgnoreCase))
                return false;

            // Foreign-package pack URI: only allow it when we are inside an active XPS
            // load AND it resolves to a part of the very same package being loaded.
            // Everything else (cross-package refs, remote-authority pack URIs) is blocked.
            if (XpsLoadingContext.IsActive
                && XpsLoadingContext.IsUriAllowedInCurrentContext(uri))
                return false;

            return true;
        }

        return false;
    }

    private bool IsAllowedDirective(XamlDirective directive)
    {
        // If the global opt-out switch is enabled, all directives are allowed.
        if (SafeTypesFromRegistry.Contains("*")) return true;

        // If this isn't a XAML directive, allow it through.
        // This allows XML directives and other non-XAML directives through.
        // This largely follows the logic at XamlMember.Equals, but we trigger for *any*
        // overlapping namespace rather than requiring the namespace sets to match exactly.
        var isXamlDirective = false;
        foreach (var xmlns in directive.GetXamlNamespaces())
            if (AllXamlNamespaces.Contains(xmlns))
            {
                isXamlDirective = true;
                break;
            }

        if (!isXamlDirective) return true;

        // The following is an exhaustive list of all allowed XAML directives.
        if (directive.Name == XamlLanguage.Items.Name ||
            directive.Name == XamlLanguage.Key.Name ||
            directive.Name == XamlLanguage.Name.Name ||
            Member == XamlLanguage.PositionalParameters)
            return true;

        // This is a XAML directive but isn't in the allow-list; forbid it.
        return false;
    }

    private bool IsAllowedType(Type type)
    {
        // If the global opt-out switch is enabled, or if this type has been explicitly
        // allow-listed (or is null, meaning this is a proxy which will be checked elsewhere),
        // then it can come through.
        if (type is null || SafeTypesFromRegistry.Contains("*") || _safeTypesSet.Contains(type) ||
            SafeTypesFromRegistry.Contains(type.FullName)) return true;

        // We also have an implicit allow list which consists of:
        // - primitives (int, etc.); and
        // - any DependencyObject-derived type which exists in the System.Windows.* namespace.

        var isValidNamespace = type.Namespace != null &&
                               (type.Namespace.Equals("System.Windows", StringComparison.Ordinal) ||
                                type.Namespace.StartsWith("System.Windows.", StringComparison.Ordinal));
        var isValidSubClass = type.IsSubclassOf(DependencyObjectType);
        var isValidPrimitive = type.IsPrimitive;

        if (isValidPrimitive || (isValidNamespace && isValidSubClass))
        {
            if (!FrameworkAppContextSwitches.OptOutOfNavigationTypeRestrictiveXamlBlock &&
                IsNavigationOrBrowserType(type)) return false;

            // Add it to the explicit allow list to make future lookups on this instance faster.
            _safeTypesSet.Add(type);
            return true;
        }

        // Otherwise, it didn't exist on any of our allow lists.
        return false;
    }

    private static bool IsNavigationOrBrowserType(Type type)
    {
        if (type == null) return false;
        return typeof(WebBrowser).IsAssignableFrom(type)
               || typeof(Frame).IsAssignableFrom(type)
               || typeof(NavigationWindow).IsAssignableFrom(type)
               || typeof(SoundPlayerAction).IsAssignableFrom(type)
               || typeof(MediaElement).IsAssignableFrom(type);
    }
}