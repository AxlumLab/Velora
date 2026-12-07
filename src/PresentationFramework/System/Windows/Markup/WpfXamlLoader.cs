// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Baml2006;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Diagnostics;
using System.Windows.Navigation;
using System.Xaml;
using System.Xaml.Permissions;
using MS.Internal;
using MS.Internal.Xaml.Context;
using MS.Utility;

namespace System.Windows.Markup;

internal class WpfXamlLoader
{
    private static readonly Lazy<XamlMember> XmlSpace = new(() =>
        new WpfXamlMember(XmlAttributeProperties.XmlSpaceProperty, true));

    public static object Load(Xaml.XamlReader xamlReader, bool skipJournaledProperties, Uri baseUri,
        object rootObject = null)
    {
        var settings = XamlReader.CreateObjectWriterSettings();
        if (rootObject != null) settings.RootObjectInstance = rootObject;
        var result = Load(xamlReader, null, skipJournaledProperties, rootObject, settings, baseUri);
        EnsureXmlNamespaceMaps(result, xamlReader.SchemaContext);
        return result;
    }

    public static object LoadDeferredContent(Xaml.XamlReader xamlReader, IXamlObjectWriterFactory writerFactory,
        bool skipJournaledProperties, object rootObject, XamlObjectWriterSettings parentSettings, Uri baseUri)
    {
        var settings = XamlReader.CreateObjectWriterSettings(parentSettings);
        // Don't set settings.RootObject because this isn't the real root
        return Load(xamlReader, writerFactory, skipJournaledProperties, rootObject, settings, baseUri);
    }

    public static object LoadBaml(Xaml.XamlReader xamlReader, bool skipJournaledProperties,
        object rootObject, XamlAccessLevel accessLevel, Uri baseUri)
    {
        var settings = XamlReader.CreateObjectWriterSettingsForBaml();
        settings.RootObjectInstance = rootObject;
        settings.AccessLevel = accessLevel;
        var result = Load(xamlReader, null, skipJournaledProperties, rootObject, settings, baseUri);
        EnsureXmlNamespaceMaps(result, xamlReader.SchemaContext);
        return result;
    }

    internal static void EnsureXmlNamespaceMaps(object rootObject, XamlSchemaContext schemaContext)
    {
        if (rootObject is not DependencyObject depObj) return;
        // If a user passed in custom mappings via XamlTypeMapper, we need to preserve thos
        // in the XmlNamespaceMaps property. Otherwise, we can just leave it empty and let all
        // type resolutions fall back to the shared SchemaContext.
        Hashtable namespaceMaps;
        if (schemaContext is not XamlTypeMapper.XamlTypeMapperSchemaContext typeMapperContext)
            namespaceMaps = new Hashtable();
        else
            namespaceMaps = typeMapperContext.GetNamespaceMapHashList();
        depObj.SetValue(XmlAttributeProperties.XmlNamespaceMapsProperty, namespaceMaps);
    }

    private static object Load(Xaml.XamlReader xamlReader, IXamlObjectWriterFactory writerFactory,
        bool skipJournaledProperties, object rootObject, XamlObjectWriterSettings settings, Uri baseUri)
    {
        XamlObjectWriter xamlWriter = null;
        XamlContextStack<WpfXamlFrame> stack = new(() => new WpfXamlFrame());
        var persistId = 1;

        settings.AfterBeginInitHandler = delegate(object sender, XamlObjectEventArgs args)
        {
            if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
                    EventTrace.Level.Verbose))
            {
                var lineNumber = -1;
                var linePosition = -1;

                if (xamlReader is IXamlLineInfo ixli && ixli.HasLineInfo)
                {
                    lineNumber = ixli.LineNumber;
                    linePosition = ixli.LinePosition;
                }

                EventTrace.EventProvider.TraceEvent(
                    EventTrace.Event.WClientParseXamlBamlInfo,
                    EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Verbose,
                    args.Instance == null ? 0 : PerfService.GetPerfElementID(args.Instance),
                    lineNumber,
                    linePosition);
            }

            var uiElement = args.Instance as UIElement;
            uiElement?.SetPersistId(persistId++);

            XamlSourceInfoHelper.SetXamlSourceInfo(args.Instance, args, baseUri);

            if (args.Instance is DependencyObject dObject && stack.CurrentFrame.XmlnsDictionary != null)
            {
                var dictionary = stack.CurrentFrame.XmlnsDictionary;
                dictionary.Seal();

                XmlAttributeProperties.SetXmlnsDictionary(dObject, dictionary);
            }

            stack.CurrentFrame.Instance = args.Instance;

            if (xamlReader is RestrictiveXamlXmlReader && args != null)
            {
                if (args.Instance is ResourceDictionary rd)
                    rd.IsUnsafe = true;
                else if (args.Instance is Frame frame)
                    frame.NavigationService.IsUnsafe = true;
                else if (args.Instance is NavigationWindow nw)
                    nw.NavigationService.IsUnsafe = true;
                else if (!FrameworkAppContextSwitches.OptOutOfRestrictiveXamlNavigationBlock &&
                         args.Instance is DependencyObject rootElement)
                    RestrictiveXamlContext.SetIsRestrictivelyLoaded(rootElement, true);
            }
        };
        if (writerFactory != null)
            xamlWriter = writerFactory.GetXamlObjectWriter(settings);
        else
            xamlWriter = new XamlObjectWriter(xamlReader.SchemaContext, settings);

        IXamlLineInfo xamlLineInfo = null;
        try
        {
            //Handle Line Numbers
            xamlLineInfo = xamlReader as IXamlLineInfo;
            var xamlLineInfoConsumer = xamlWriter as IXamlLineInfoConsumer;
            var shouldPassLineNumberInfo = false;
            if (xamlLineInfo != null && xamlLineInfo.HasLineInfo
                                     && xamlLineInfoConsumer != null && xamlLineInfoConsumer.ShouldProvideLineInfo)
                shouldPassLineNumberInfo = true;

            var styleConnector = rootObject as IStyleConnector;
            TransformNodes(xamlReader, xamlWriter,
                false /*onlyLoadOneNode*/,
                skipJournaledProperties,
                shouldPassLineNumberInfo, xamlLineInfo, xamlLineInfoConsumer,
                stack, styleConnector);
            xamlWriter.Close();
            return xamlWriter.Result;
        }
        catch (Exception e)
        {
            // Don't wrap critical exceptions or already-wrapped exceptions.
            if (MS.Internal.CriticalExceptions.IsCriticalException(e) ||
                !XamlReader.ShouldReWrapException(e, baseUri)) throw;
            XamlReader.RewrapException(e, xamlLineInfo, baseUri);
            return null; // this should never be executed
        }
    }

    internal static void TransformNodes(Xaml.XamlReader xamlReader, XamlObjectWriter xamlWriter,
        bool onlyLoadOneNode,
        bool skipJournaledProperties,
        bool shouldPassLineNumberInfo, IXamlLineInfo xamlLineInfo, IXamlLineInfoConsumer xamlLineInfoConsumer,
        XamlContextStack<WpfXamlFrame> stack,
        IStyleConnector styleConnector)
    {
        while (xamlReader.Read())
        {
            if (shouldPassLineNumberInfo)
                if (xamlLineInfo.LineNumber != 0)
                    xamlLineInfoConsumer.SetLineInfo(xamlLineInfo.LineNumber, xamlLineInfo.LinePosition);

            switch (xamlReader.NodeType)
            {
                case Xaml.XamlNodeType.NamespaceDeclaration:
                    xamlWriter.WriteNode(xamlReader);
                    if (stack.Depth == 0 || stack.CurrentFrame.Type != null)
                    {
                        stack.PushScope();
                        // Need to create an XmlnsDictionary.  
                        // Look up stack to see if we have one earlier
                        //  If so, use that.  Otherwise new a xmlnsDictionary                        
                        var iteratorFrame = stack.CurrentFrame;
                        while (iteratorFrame != null)
                        {
                            if (iteratorFrame.XmlnsDictionary != null)
                            {
                                stack.CurrentFrame.XmlnsDictionary =
                                    new XmlnsDictionary(iteratorFrame.XmlnsDictionary);
                                break;
                            }

                            iteratorFrame = (WpfXamlFrame)iteratorFrame.Previous;
                        }

                        if (stack.CurrentFrame.XmlnsDictionary == null)
                            stack.CurrentFrame.XmlnsDictionary =
                                new XmlnsDictionary();
                    }

                    stack.CurrentFrame.XmlnsDictionary.Add(xamlReader.Namespace.Prefix, xamlReader.Namespace.Namespace);
                    break;
                case Xaml.XamlNodeType.StartObject:
                    WriteStartObject(xamlReader, xamlWriter, stack);
                    break;
                case Xaml.XamlNodeType.GetObject:
                    xamlWriter.WriteNode(xamlReader);
                    // If there wasn't a namespace node before this get object, need to pushScope.
                    if (stack.CurrentFrame.Type != null) stack.PushScope();
                    stack.CurrentFrame.Type = stack.PreviousFrame.Property.Type;
                    break;
                case Xaml.XamlNodeType.EndObject:
                    xamlWriter.WriteNode(xamlReader);
                    // Freeze if required
                    if (stack.CurrentFrame.FreezeFreezable)
                        if (xamlWriter.Result is Freezable freezable && freezable.CanFreeze)
                            freezable.Freeze();

                    if (xamlWriter.Result is DependencyObject dependencyObject && stack.CurrentFrame.XmlSpace.HasValue)
                        XmlAttributeProperties.SetXmlSpace(dependencyObject,
                            stack.CurrentFrame.XmlSpace.Value ? "default" : "preserve");
                    stack.PopScope();
                    break;
                case Xaml.XamlNodeType.StartMember:
                    // ObjectWriter should NOT process PresentationOptions:Freeze directive since it is Unknown
                    // The space directive node stream should not be written because it induces object instantiation,
                    // and the Baml2006Reader can produce space directives prematurely.
                    if (!(xamlReader.Member.IsDirective &&
                          (xamlReader.Member == XamlReaderHelper.Freeze
#if WPF_XPLAT
                           || xamlReader.Member == XamlLanguage.Shared
#endif
                          )) &&
                        xamlReader.Member != XmlSpace.Value &&
                        xamlReader.Member != XamlLanguage.Space)
                        xamlWriter.WriteNode(xamlReader);

                    stack.CurrentFrame.Property = xamlReader.Member;
                    if (skipJournaledProperties)
                        if (!stack.CurrentFrame.Property.IsDirective)
                        {
                            var wpfMember = stack.CurrentFrame.Property as WpfXamlMember;
                            if (wpfMember != null)
                            {
                                var prop = wpfMember.DependencyProperty;

                                if (prop != null)
                                    if (prop.GetMetadata(stack.CurrentFrame.Type.UnderlyingType) is
                                            FrameworkPropertyMetadata metadata && metadata.Journal)
                                    {
                                        // Ignore the BAML for this member, unless it declares a value that wasn't journaled - namely a binding or a dynamic resource
                                        var count = 1;
                                        while (xamlReader.Read())
                                        {
                                            switch (xamlReader.NodeType)
                                            {
                                                case Xaml.XamlNodeType.StartMember:
                                                    count++;
                                                    break;
                                                case Xaml.XamlNodeType.StartObject:
                                                    var xamlType = xamlReader.Type;
                                                    var bindingBaseType =
                                                        xamlType.SchemaContext.GetXamlType(typeof(BindingBase));
                                                    var dynamicResourceType =
                                                        xamlType.SchemaContext.GetXamlType(
                                                            typeof(DynamicResourceExtension));
                                                    if (count == 1 && (xamlType.CanAssignTo(bindingBaseType) ||
                                                                       xamlType.CanAssignTo(dynamicResourceType)))
                                                    {
                                                        count = 0;
                                                        WriteStartObject(xamlReader, xamlWriter, stack);
                                                    }

                                                    break;
                                                case Xaml.XamlNodeType.EndMember:
                                                    count--;
                                                    if (count == 0)
                                                    {
                                                        xamlWriter.WriteNode(xamlReader);
                                                        stack.CurrentFrame.Property = null;
                                                    }

                                                    break;
                                                case Xaml.XamlNodeType.Value:
                                                    if (xamlReader.Value is DynamicResourceExtension value)
                                                        WriteValue(xamlReader, xamlWriter, stack, styleConnector);
                                                    break;
                                            }

                                            if (count == 0)
                                                break;
                                        }

                                        Debug.Assert(count == 0, "Mismatch StartMember/EndMember");
                                    }
                            }
                        }

                    break;
                case Xaml.XamlNodeType.EndMember:
                    var currentFrame = stack.CurrentFrame;
                    var currentProperty = currentFrame.Property;
                    // ObjectWriter should not process PresentationOptions:Freeze directive nodes since it is unknown
                    // The space directive node stream should not be written because it induces object instantiation,
                    // and the Baml2006Reader can produce space directives prematurely.
                    if (!(currentProperty.IsDirective &&
                          (currentProperty == XamlReaderHelper.Freeze
#if WPF_XPLAT
                           || currentProperty == XamlLanguage.Shared
#endif
                          )) &&
                        currentProperty != XmlSpace.Value &&
                        currentProperty != XamlLanguage.Space)
                        xamlWriter.WriteNode(xamlReader);
                    currentFrame.Property = null;
                    break;
                case Xaml.XamlNodeType.Value:
                    WriteValue(xamlReader, xamlWriter, stack, styleConnector);
                    break;
                default:
                    xamlWriter.WriteNode(xamlReader);
                    break;
            }

            //Only do this loop for one node if loadAsync
            if (onlyLoadOneNode) return;
        }
    }

    private static void WriteValue(Xaml.XamlReader xamlReader, XamlObjectWriter xamlWriter,
        XamlContextStack<WpfXamlFrame> stack, IStyleConnector styleConnector)
    {
        if (stack.CurrentFrame.Property.IsDirective && stack.CurrentFrame.Property == XamlLanguage.Shared)
        {
            if (bool.TryParse(xamlReader.Value as string, out var isShared))
                if (!isShared)
                    if (xamlReader is not Baml2006Reader)
#if WPF_XPLAT
                        return;
#else
                        throw new XamlParseException(SR.SharedAttributeInLooseXaml);
#endif
#if WPF_XPLAT
            return;
#endif
        }

        // ObjectWriter should not process PresentationOptions:Freeze directive nodes since it is unknown
        if (stack.CurrentFrame.Property.IsDirective && stack.CurrentFrame.Property == XamlReaderHelper.Freeze)
        {
            var freeze = Convert.ToBoolean(xamlReader.Value, TypeConverterHelper.InvariantEnglishUS);
            stack.CurrentFrame.FreezeFreezable = freeze;
            var bamlReader = xamlReader as Baml2006Reader;
            bamlReader?.FreezeFreezables = freeze;
        }
        // The space directive node stream should not be written because it induces object instantiation,
        // and the Baml2006Reader can produce space directives prematurely.
        else if (stack.CurrentFrame.Property == XmlSpace.Value || stack.CurrentFrame.Property == XamlLanguage.Space)
        {
            if (typeof(DependencyObject).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
            {
                Debug.Assert(xamlReader.Value is string,
                    "XmlAttributeProperties.XmlSpaceProperty has the type string.");
                stack.CurrentFrame.XmlSpace = (string)xamlReader.Value == "default";
            }
        }
        else
        {
            // Ideally we should check if we're inside FrameworkTemplate's Content and not register those.
            // However, checking if the instance is null accomplishes the same with a much smaller perf impact.
            if (styleConnector != null &&
                stack.CurrentFrame.Instance != null &&
                stack.CurrentFrame.Property == XamlLanguage.ConnectionId &&
                typeof(Style).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
                styleConnector.Connect((int)xamlReader.Value, stack.CurrentFrame.Instance);

            xamlWriter.WriteNode(xamlReader);
        }
    }

    private static void WriteStartObject(Xaml.XamlReader xamlReader, XamlObjectWriter xamlWriter,
        XamlContextStack<WpfXamlFrame> stack)
    {
        xamlWriter.WriteNode(xamlReader);
        // If there's a frame but no Type, that means there
        // was a namespace. Just set the Type
        if (stack.Depth != 0 && stack.CurrentFrame.Type == null)
        {
            stack.CurrentFrame.Type = xamlReader.Type;
        }
        else
        {
            // Propagate the FreezeFreezable property from the current stack frame
            stack.PushScope();
            stack.CurrentFrame.Type = xamlReader.Type;
            if (stack.PreviousFrame.FreezeFreezable) stack.CurrentFrame.FreezeFreezable = true;
        }
    }
}