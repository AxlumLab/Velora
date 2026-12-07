// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   base Parser class that parses XML markup into an Avalon Element Tree
//

using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Baml2006;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;
using System.Xaml;
using System.Xml;
using MS.Internal;
using MS.Internal.Xaml.Context;
using MS.Utility;
using MS.Win32;

namespace System.Windows.Markup;

public class XamlReader
{
    public static object Parse(string xamlText)
    {
        return Parse(xamlText, false);
    }

    public static object Parse(string xamlText, bool useRestrictiveXamlReader)
    {
        StringReader stringReader = new(xamlText);
        var xmlReader = XmlReader.Create(stringReader);
        return Load(xmlReader, useRestrictiveXamlReader);
    }

    public static object Parse(string xamlText, ParserContext parserContext)
    {
        return Parse(xamlText, parserContext, false);
    }

    public static object Parse(string xamlText, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        Stream xamlStream = new MemoryStream(UTF8Encoding.Default.GetBytes(xamlText));
        return Load(xamlStream, parserContext, useRestrictiveXamlReader);
    }

    public static object Load(Stream stream)
    {
        return Load(stream, null, false);
    }

    public static object Load(Stream stream, bool useRestrictiveXamlReader)
    {
        return Load(stream, null, useRestrictiveXamlReader);
    }

    public static object Load(XmlReader reader)
    {
        return Load(reader, false);
    }

    public static object Load(XmlReader reader, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        return Load(reader, null, XamlParseMode.Synchronous, useRestrictiveXamlReader);
    }

    public static object Load(Stream stream, ParserContext parserContext)
    {
        return Load(stream, parserContext, false);
    }

    public static object Load(Stream stream, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(stream);
        parserContext ??= new ParserContext();

        var reader = XmlReader.Create(stream, null, parserContext);
        var tree = Load(reader, parserContext, XamlParseMode.Synchronous,
            useRestrictiveXamlReader || parserContext.FromRestrictiveReader);
        stream.Close();
        return tree;
    }

    public object LoadAsync(Stream stream)
    {
        return LoadAsync(stream, false);
    }

    public object LoadAsync(Stream stream, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(stream);
        _stream = stream;

        if (_objectWriter != null)
            // A XamlReader instance cannot be shared across two load operations
            throw new InvalidOperationException(SR.ParserCannotReuseXamlReader);

        return LoadAsync(stream, null, useRestrictiveXamlReader);
    }

    public object LoadAsync(XmlReader reader)
    {
        return LoadAsync(reader, null, false);
    }

    public object LoadAsync(XmlReader reader, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return LoadAsync(reader, null, useRestrictiveXamlReader);
    }

    public object LoadAsync(Stream stream, ParserContext parserContext)
    {
        return LoadAsync(stream, parserContext, false);
    }

    public object LoadAsync(Stream stream, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(stream);
        _stream = stream;

        if (_objectWriter != null)
            // A XamlReader instance cannot be shared across two load operations
            throw new InvalidOperationException(SR.ParserCannotReuseXamlReader);

        parserContext ??= new ParserContext();

        XmlTextReader reader = new(stream, XmlNodeType.Document, parserContext)
        {
            DtdProcessing = DtdProcessing.Prohibit
        };
        return LoadAsync(reader, parserContext, useRestrictiveXamlReader);
    }

    internal static bool ShouldReWrapException(Exception e, Uri baseUri)
    {
        if (e is XamlParseException xpe)
            // If we can set, the BaseUri, rewrap; otherwise we don't need to
            return xpe.BaseUri == null && baseUri != null;
        // Not an XPE, so we need to wrap it
        return true;
    }

    private object LoadAsync(XmlReader reader, ParserContext parserContext)
    {
        return LoadAsync(reader, parserContext, false);
    }

    private object LoadAsync(XmlReader reader, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        parserContext ??= new ParserContext();

        _xmlReader = reader;
        object rootObject = null;
        if (parserContext.BaseUri == null ||
            string.IsNullOrEmpty(parserContext.BaseUri.ToString()))
        {
            if (reader.BaseURI == null ||
                string.IsNullOrEmpty(reader.BaseURI))
                parserContext.BaseUri = BaseUriHelper.PackAppBaseUri;
            else
                parserContext.BaseUri = new Uri(reader.BaseURI);
        }

        _baseUri = parserContext.BaseUri;
        XamlXmlReaderSettings settings = new()
        {
            IgnoreUidsOnPropertyElements = true,
            BaseUri = parserContext.BaseUri,
            ProvideLineInfo = true,
            LocalAssembly = parserContext.LocalAssembly ?? ResolveLocalAssembly(parserContext.BaseUri)
        };
        var schemaContext = parserContext.XamlTypeMapper != null
            ? parserContext.XamlTypeMapper.SchemaContext
            : GetWpfSchemaContext();

        try
        {
            _textReader = useRestrictiveXamlReader || parserContext.FromRestrictiveReader
                ? new RestrictiveXamlXmlReader(reader, schemaContext, settings)
                : new XamlXmlReader(reader, schemaContext, settings);

            _stack = new XamlContextStack<WpfXamlFrame>(() => new WpfXamlFrame());

            var objectSettings = CreateObjectWriterSettings();
            objectSettings.AfterBeginInitHandler = delegate(object sender, XamlObjectEventArgs args)
            {
                if (rootObject == null)
                {
                    rootObject = args.Instance;
                    _styleConnector = rootObject as IStyleConnector;
                }

                var uiElement = args.Instance as UIElement;
                uiElement?.SetPersistId(_persistId++);

                if (args.Instance is DependencyObject dObject && _stack.CurrentFrame.XmlnsDictionary != null)
                {
                    var dictionary = _stack.CurrentFrame.XmlnsDictionary;
                    dictionary.Seal();

                    XmlAttributeProperties.SetXmlnsDictionary(dObject, dictionary);
                }

                if (_textReader is RestrictiveXamlXmlReader)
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

            _objectWriter = new XamlObjectWriter(_textReader.SchemaContext, objectSettings);
            _parseCancelled = false;
            _skipJournaledProperties = parserContext.SkipJournaledProperties;

            XamlMember synchronousModeProperty =
                _textReader.SchemaContext.GetXamlDirective("http://schemas.microsoft.com/winfx/2006/xaml",
                    "SynchronousMode");
            XamlMember synchronousRecordProperty =
                _textReader.SchemaContext.GetXamlDirective("http://schemas.microsoft.com/winfx/2006/xaml",
                    "AsyncRecords");

            var xamlReader = _textReader;

            var xamlLineInfo = xamlReader as IXamlLineInfo;
            var xamlLineInfoConsumer = _objectWriter as IXamlLineInfoConsumer;
            var shouldPassLineNumberInfo = false;
            if (xamlLineInfo != null && xamlLineInfo.HasLineInfo
                                     && xamlLineInfoConsumer != null && xamlLineInfoConsumer.ShouldProvideLineInfo)
                shouldPassLineNumberInfo = true;

            var async = false;
            var lastPropWasSyncMode = false;
            var lastPropWasSyncRecords = false;

            while (!_textReader.IsEof)
            {
                WpfXamlLoader.TransformNodes(xamlReader, _objectWriter, true /*onlyLoadOneNode*/,
                    _skipJournaledProperties, shouldPassLineNumberInfo, xamlLineInfo, xamlLineInfoConsumer, _stack,
                    _styleConnector);

                if (xamlReader.NodeType == Xaml.XamlNodeType.StartMember)
                {
                    if (xamlReader.Member == synchronousModeProperty)
                        lastPropWasSyncMode = true;
                    else if (xamlReader.Member == synchronousRecordProperty) lastPropWasSyncRecords = true;
                }
                else if (xamlReader.NodeType == Xaml.XamlNodeType.Value)
                {
                    if (lastPropWasSyncMode)
                    {
                        if (xamlReader.Value as string == "Async") async = true;
                    }
                    else if (lastPropWasSyncRecords)
                    {
                        if (xamlReader.Value is int)
                            _maxAsynxRecords = (int)xamlReader.Value;
                        else if (xamlReader.Value is string)
                            _maxAsynxRecords = int.Parse(xamlReader.Value as string,
                                TypeConverterHelper.InvariantEnglishUS);
                    }
                }
                else if (xamlReader.NodeType == Xaml.XamlNodeType.EndMember)
                {
                    lastPropWasSyncMode = false;
                    lastPropWasSyncRecords = false;
                }

                if (async && rootObject != null)
                    break;
            }
        }
        catch (Exception e)
        {
            // Don't wrap critical exceptions or already-wrapped exceptions.
            if (CriticalExceptions.IsCriticalException(e) || !ShouldReWrapException(e, parserContext.BaseUri)) throw;
            RewrapException(e, parserContext.BaseUri);
        }

        if (!_textReader.IsEof)
            Post();
        //ThreadStart threadStart = new ThreadStart(ReadXamlAsync);
        //Thread thread = new Thread(threadStart);
        //thread.Start();
        else
            TreeBuildComplete();

        if (rootObject is DependencyObject)
        {
            if (parserContext.BaseUri != null && !string.IsNullOrEmpty(parserContext.BaseUri.ToString()))
                (rootObject as DependencyObject).SetValue(BaseUriHelper.BaseUriProperty, parserContext.BaseUri);
            //else
            //    (rootObject as DependencyObject).SetValue(BaseUriHelper.BaseUriProperty, BaseUriHelper.PackAppBaseUri);
            WpfXamlLoader.EnsureXmlNamespaceMaps(rootObject, schemaContext);
        }

        var app = rootObject as Application;
        app?.ApplicationMarkupBaseUri = GetBaseUri(settings.BaseUri);

        return rootObject;
    }

    // We need to rewrap exceptions to get them into standard form of XPE -> base exception
    internal static void RewrapException(Exception e, Uri baseUri)
    {
        RewrapException(e, null, baseUri);
    }

    internal static void RewrapException(Exception e, IXamlLineInfo lineInfo, Uri baseUri)
    {
        throw WrapException(e, lineInfo, baseUri);
    }

    internal static XamlParseException WrapException(Exception e, IXamlLineInfo lineInfo, Uri baseUri)
    {
        var baseException = e.InnerException ?? e;
        if (baseException is XamlParseException)
        {
            var xe = (XamlParseException)baseException;
            xe.BaseUri ??= baseUri;
            if (lineInfo != null && xe.LinePosition == 0 && xe.LineNumber == 0)
            {
                xe.LinePosition = lineInfo.LinePosition;
                xe.LineNumber = lineInfo.LineNumber;
            }

            return xe;
        }

        if (e is XamlException)
        {
            var xe = (XamlException)e;
            return new XamlParseException(xe.Message, xe.LineNumber, xe.LinePosition, baseUri, baseException);
        }
        else if (e is XmlException xe)
        {
            return new XamlParseException(xe.Message, xe.LineNumber, xe.LinePosition, baseUri, baseException);
        }
        else
        {
            if (lineInfo != null)
                return new XamlParseException(e.Message, lineInfo.LineNumber, lineInfo.LinePosition, baseUri,
                    baseException);

            return new XamlParseException(e.Message, baseException);
        }
    }

    internal void Post()
    {
        Post(DispatcherPriority.Background);
    }

    internal void Post(DispatcherPriority priority)
    {
        DispatcherOperationCallback callback = Dispatch;
        Dispatcher.CurrentDispatcher.BeginInvoke(priority, callback, this);
    }

    private object Dispatch(object o)
    {
        DispatchParserQueueEvent((XamlReader)o);
        return null;
    }

    private void DispatchParserQueueEvent(XamlReader xamlReader)
    {
        xamlReader.HandleAsyncQueueItem();
    }

    private const int AsyncLoopTimeout = 200;

    internal virtual void HandleAsyncQueueItem()
    {
        try
        {
            var startTickCount = SafeNativeMethods.GetTickCount();
            //bool moreData = true;

            // for debugging, can set the Maximum Async records to
            // read via markup
            // x:AsyncRecords="3" would loop three times
            var maxRecords = _maxAsynxRecords;

            var xamlReader = _textReader;

            var xamlLineInfo = xamlReader as IXamlLineInfo;
            var xamlLineInfoConsumer = _objectWriter as IXamlLineInfoConsumer;
            var shouldPassLineNumberInfo = false;
            if (xamlLineInfo != null && xamlLineInfo.HasLineInfo
                                     && xamlLineInfoConsumer != null && xamlLineInfoConsumer.ShouldProvideLineInfo)
                shouldPassLineNumberInfo = true;

            XamlMember synchronousRecordProperty =
                _textReader.SchemaContext.GetXamlDirective(XamlLanguage.Xaml2006Namespace, "AsyncRecords");

            while (!xamlReader.IsEof && !_parseCancelled)
            {
                WpfXamlLoader.TransformNodes(xamlReader, _objectWriter, true /*onlyLoadOneNode*/,
                    _skipJournaledProperties, shouldPassLineNumberInfo, xamlLineInfo, xamlLineInfoConsumer, _stack,
                    _styleConnector);

                if (xamlReader.NodeType == Xaml.XamlNodeType.Value &&
                    _stack.CurrentFrame.Property == synchronousRecordProperty)
                {
                    if (xamlReader.Value is int)
                        _maxAsynxRecords = (int)xamlReader.Value;
                    else if (xamlReader.Value is string)
                        _maxAsynxRecords = int.Parse(xamlReader.Value as string,
                            TypeConverterHelper.InvariantEnglishUS);
                    maxRecords = _maxAsynxRecords;
                }

                //Debug.Assert (1 >= RootList.Count, "Multiple roots not supported in async mode");

                // check the timeout
                var elapsed = SafeNativeMethods.GetTickCount() - startTickCount;

                // check for rollover
                if (elapsed < 0)
                    startTickCount = 0; // reset to 0,
                else if (elapsed > AsyncLoopTimeout) break;

                // decrement and compare with zero so the unitialized -1  and zero case
                // doesn't break the loop.
                if (--maxRecords == 0) break;
            }
        }
        catch (XamlParseException e)
        {
            _parseException = e;
        }
        catch (Exception e)
        {
            if (CriticalExceptions.IsCriticalException(e) || !ShouldReWrapException(e, _baseUri))
                _parseException = e;
            else
                _parseException = WrapException(e, null, _baseUri);
        }
        finally
        {
            if (_parseException != null || _parseCancelled)
            {
                TreeBuildComplete();
            }
            else
            {
                // if not at the EndOfDocument then post another work item
                if (!_textReader.IsEof)
                    Post();
                else
                    // Building of the Tree is complete.
                    TreeBuildComplete();
            }
        }
    }

    internal void TreeBuildComplete()
    {
        //if (ParseCompleted != null)
        //{
        if (LoadCompleted != null)
            // Fire the ParseCompleted event asynchronously
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Normal,
                (DispatcherOperationCallback)delegate
                {
                    LoadCompleted(this, new AsyncCompletedEventArgs(_parseException, _parseCancelled, null));
                    return null;
                },
                null);
        //}
        _xmlReader.Close();
        _objectWriter = null;
        _stream = null;
        _textReader = null;
        _stack = null;
    }


    public void CancelAsync()
    {
        _parseCancelled = true;
    }

    public event AsyncCompletedEventHandler LoadCompleted;


    internal static XamlObjectWriterSettings CreateObjectWriterSettings()
    {
        XamlObjectWriterSettings owSettings = new()
        {
            IgnoreCanConvert = true,
            PreferUnconvertedDictionaryKeys = true
        };
        return owSettings;
    }

    internal static XamlObjectWriterSettings CreateObjectWriterSettings(XamlObjectWriterSettings parentSettings)
    {
        var owSettings = CreateObjectWriterSettings();
        if (parentSettings != null)
        {
            owSettings.SkipDuplicatePropertyCheck = parentSettings.SkipDuplicatePropertyCheck;
            owSettings.AccessLevel = parentSettings.AccessLevel;
            owSettings.SkipProvideValueOnRoot = parentSettings.SkipProvideValueOnRoot;
            owSettings.SourceBamlUri = parentSettings.SourceBamlUri;
        }

        return owSettings;
    }

    internal static XamlObjectWriterSettings CreateObjectWriterSettingsForBaml()
    {
        var owSettings = CreateObjectWriterSettings();
        owSettings.SkipDuplicatePropertyCheck = true;
        return owSettings;
    }

    internal static Baml2006ReaderSettings CreateBamlReaderSettings()
    {
        Baml2006ReaderSettings brSettings = new()
        {
            IgnoreUidsOnPropertyElements = true
        };
        return brSettings;
    }

    internal static XamlSchemaContextSettings CreateSchemaContextSettings()
    {
        XamlSchemaContextSettings xscSettings = new()
        {
            SupportMarkupExtensionsWithDuplicateArity = true
        };
        return xscSettings;
    }

    private static readonly System.Collections.Generic.HashSet<System.Reflection.Assembly> s_preloadedAssemblies = new();
    private static readonly object s_preloadLock = new();

    private static void EnsureReferencedAssembliesLoaded(System.Reflection.Assembly localAssembly)
    {
        if (localAssembly == null)
            return;

        lock (s_preloadLock)
        {
            if (!s_preloadedAssemblies.Add(localAssembly))
                return;
        }

        foreach (var refName in localAssembly.GetReferencedAssemblies())
        {
            try
            {
                System.Reflection.Assembly.Load(refName);
            }
            catch
            {
            }
        }
    }

    private static System.Reflection.Assembly ResolveLocalAssembly(Uri baseUri)
    {
        if (baseUri == null || !BaseUriHelper.IsPackApplicationUri(baseUri))
            return null;

        try
        {
            var partUri = System.IO.Packaging.PackUriHelper.GetPartUri(baseUri);
            if (partUri == null)
                return null;

            BaseUriHelper.GetAssemblyNameAndPart(partUri, out _, out var assemblyName, out var assemblyVersion,
                out var assemblyKey);
            if (string.IsNullOrEmpty(assemblyName))
                return null;

            return BaseUriHelper.GetLoadedAssembly(assemblyName, assemblyVersion, assemblyKey);
        }
        catch
        {
            return null;
        }
    }

    internal static WpfSharedBamlSchemaContext BamlSharedSchemaContext => _bamlSharedContext.Value;
    internal static WpfSharedBamlSchemaContext XamlV3SharedSchemaContext => _xamlV3SharedContext.Value;

    public static XamlSchemaContext GetWpfSchemaContext()
    {
        return _xamlSharedContext.Value;
    }


    // Note this is the internal entry point for XPS.  XPS calls here so
    // its reader is not wrapped with a Markup Compat Reader.
    internal static object Load(
        XmlReader reader,
        ParserContext parserContext,
        XamlParseMode parseMode)
    {
        return Load(reader, parserContext, parseMode, false);
    }

    internal static object Load(
        XmlReader reader,
        ParserContext parserContext,
        XamlParseMode parseMode,
        bool useRestrictiveXamlReader)
    {
        return Load(reader, parserContext, parseMode, useRestrictiveXamlReader, null);
    }

    internal static object Load(
        XmlReader reader,
        ParserContext parserContext,
        XamlParseMode parseMode,
        bool useRestrictiveXamlReader,
        List<Type> safeTypes)
    {
        if (parseMode is XamlParseMode.Uninitialized or
            XamlParseMode.Asynchronous)
        {
            XamlReader xamlReader = new();
            return xamlReader.LoadAsync(reader, parserContext, useRestrictiveXamlReader);
        }

        parserContext ??= new ParserContext();

#if DEBUG_CLR_MEM
        bool clrTracingEnabled = false;
        // Use local pass variable to correctly log nested parses.
        int pass = 0;

        if (CLRProfilerControl.ProcessIsUnderCLRProfiler &&
           (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
        {
            clrTracingEnabled = true;
            pass = ++_CLRXamlPass;
            CLRProfilerControl.CLRLogWriteLine("Begin_XamlParse_{0}", pass);
        }
#endif // DEBUG_CLR_MEM

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml, EventTrace.Event.WClientParseXmlBegin,
            parserContext.BaseUri);

        if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Start, TraceMarkup.Load);
        object root = null;
        try
        {
            if (parserContext.BaseUri == null ||
                string.IsNullOrEmpty(parserContext.BaseUri.ToString()))
            {
                if (reader.BaseURI == null ||
                    string.IsNullOrEmpty(reader.BaseURI))
                    parserContext.BaseUri = BaseUriHelper.PackAppBaseUri;
                else
                    parserContext.BaseUri = new Uri(reader.BaseURI);
            }

            var localAssembly = parserContext.LocalAssembly ?? ResolveLocalAssembly(parserContext.BaseUri);
            EnsureReferencedAssembliesLoaded(localAssembly);
            XamlXmlReaderSettings settings = new()
            {
                IgnoreUidsOnPropertyElements = true,
                BaseUri = parserContext.BaseUri,
                ProvideLineInfo = true,
                LocalAssembly = localAssembly
            };

            var schemaContext = parserContext.XamlTypeMapper != null
                ? parserContext.XamlTypeMapper.SchemaContext
                : GetWpfSchemaContext();
            var xamlXmlReader = useRestrictiveXamlReader || parserContext.FromRestrictiveReader
                ? new RestrictiveXamlXmlReader(reader, schemaContext, settings, safeTypes)
                : new XamlXmlReader(reader, schemaContext, settings);
            root = Load(xamlXmlReader, parserContext);
            reader.Close();
        }
        catch (Exception e)
        {
            // Don't wrap critical exceptions or already-wrapped exceptions.
            if (CriticalExceptions.IsCriticalException(e) || !ShouldReWrapException(e, parserContext.BaseUri)) throw;
            RewrapException(e, parserContext.BaseUri);
        }
        finally
        {
            if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Stop, TraceMarkup.Load, root);

            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml, EventTrace.Event.WClientParseXmlEnd,
                parserContext.BaseUri);

#if DEBUG_CLR_MEM
            if (clrTracingEnabled && (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
            {
                CLRProfilerControl.CLRLogWriteLine("End_XamlParse_{0}", pass);
            }
#endif // DEBUG_CLR_MEM
        }

        return root;
    }

    internal static object Load(
        Xaml.XamlReader xamlReader,
        ParserContext parserContext)
    {
        parserContext ??= new ParserContext();

        // In some cases, the application constructor is not run prior to loading,
        // causing the loader not to recognize URIs beginning with "pack:" or "application:".
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientParseXamlBegin, parserContext.BaseUri);

        var root = WpfXamlLoader.Load(xamlReader, parserContext.SkipJournaledProperties, parserContext.BaseUri,
            parserContext.RootObjectInstance);

        if (root is DependencyObject dObject)
            if (parserContext.BaseUri != null && !string.IsNullOrEmpty(parserContext.BaseUri.ToString()))
                dObject.SetValue(BaseUriHelper.BaseUriProperty, parserContext.BaseUri);

        var app = root as Application;
        app?.ApplicationMarkupBaseUri = GetBaseUri(parserContext.BaseUri);

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientParseXamlEnd, parserContext.BaseUri);

        return root;
    }

    public static object Load(Xaml.XamlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        object root = null;
        try
        {
            root = Load(reader, null);
        }
        catch (Exception e)
        {
            var uriContext = reader as IUriContext;
            var baseUri = uriContext?.BaseUri;
            // Don't wrap critical exceptions or already-wrapped exceptions.
            if (CriticalExceptions.IsCriticalException(e) || !ShouldReWrapException(e, baseUri)) throw;
            RewrapException(e, baseUri);
        }
        finally
        {
            if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Stop, TraceMarkup.Load, root);

            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml, EventTrace.Event.WClientParseXmlEnd);

#if DEBUG_CLR_MEM
            if (clrTracingEnabled && (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
            {
                CLRProfilerControl.CLRLogWriteLine("End_XamlParse_{0}", pass);
            }
#endif // DEBUG_CLR_MEM
        }

        return root;
    }

    internal static object LoadBaml(
        Stream stream,
        ParserContext parserContext,
        object parent,
        bool closeStream)
    {
        object root = null;

#if DEBUG_CLR_MEM
        bool clrTracingEnabled = false;
        // Use local pass variable to correctly log nested parses.
        int pass = 0;

        if (CLRProfilerControl.ProcessIsUnderCLRProfiler &&
           (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
        {
            clrTracingEnabled = true;
            pass = ++_CLRBamlPass;
            CLRProfilerControl.CLRLogWriteLine("Begin_BamlParse_{0}", pass);
        }
#endif // DEBUG_CLR_MEM

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientParseBamlBegin, parserContext.BaseUri);

        if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Start, TraceMarkup.Load);

        try
        {
            //
            // If the stream contains info about the Assembly that created it,
            // set StreamCreatedAssembly from the stream instance.
            //
            var streamInfo = stream as IStreamInfo;
            if (streamInfo != null) parserContext.StreamCreatedAssembly = streamInfo.Assembly;

            var readerSettings = CreateBamlReaderSettings();
            readerSettings.BaseUri = parserContext.BaseUri;
            readerSettings.LocalAssembly = streamInfo.Assembly;
            // We do not set OwnsStream = true so the Baml2006Reader will not close the stream.
            // Calling code is responsible for disposing the stream
            if (readerSettings.BaseUri == null || string.IsNullOrEmpty(readerSettings.BaseUri.ToString()))
                readerSettings.BaseUri = BaseUriHelper.PackAppBaseUri;

            var reader = new Baml2006ReaderInternal(stream, new Baml2006SchemaContext(readerSettings.LocalAssembly),
                readerSettings, parent);

            // We don't actually use the GeneratedInternalTypeHelper any more.
            // But for v3 compat, don't allow loading of internals in PT unless there is one.
            Type internalTypeHelper = null;
            if (streamInfo.Assembly != null)
                try
                {
                    internalTypeHelper = XamlTypeMapper.GetInternalTypeHelperTypeFromAssembly(parserContext);
                }
                // This can perform attribute reflection which will fail if the assembly has unresolvable
                // attributes. If that happens, just assume there is no helper.
                catch (Exception e)
                {
                    if (CriticalExceptions.IsCriticalException(e)) throw;
                }

            if (internalTypeHelper != null)
            {
#if WPF_XPLAT
                root = WpfXamlLoader.LoadBaml(reader, parserContext.SkipJournaledProperties, parent, null,
                    parserContext.BaseUri);
#else
                XamlAccessLevel accessLevel = XamlAccessLevel.AssemblyAccessTo(streamInfo.Assembly);
                root =
 WpfXamlLoader.LoadBaml(reader, parserContext.SkipJournaledProperties, parent, accessLevel, parserContext.BaseUri);
#endif
            }
            else
            {
                root = WpfXamlLoader.LoadBaml(reader, parserContext.SkipJournaledProperties, parent, null,
                    parserContext.BaseUri);
            }

            var dObject = root as DependencyObject;
            dObject?.SetValue(BaseUriHelper.BaseUriProperty, readerSettings.BaseUri);

            var app = root as Application;
            app?.ApplicationMarkupBaseUri = GetBaseUri(readerSettings.BaseUri);

            Debug.Assert(parent == null || root == parent);
        }

        finally
        {
            if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Stop, TraceMarkup.Load, root);

            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
                EventTrace.Event.WClientParseBamlEnd, parserContext.BaseUri);

            if (closeStream && stream != null) stream.Close();

#if DEBUG_CLR_MEM
            if (clrTracingEnabled && (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
            {
                CLRProfilerControl.CLRLogWriteLine("End_BamlParse_{0}", pass);
            }
#endif // DEBUG_CLR_MEM
        }

        return root;
    }

    private static Uri GetBaseUri(Uri uri)
    {
        if (uri == null) return MS.Internal.Utility.BindUriHelper.BaseUri;

        if (!uri.IsAbsoluteUri) return new Uri(MS.Internal.Utility.BindUriHelper.BaseUri, uri);

        return uri;
    }

    private static WpfSharedBamlSchemaContext CreateBamlSchemaContext()
    {
        XamlSchemaContextSettings settings = new()
        {
            SupportMarkupExtensionsWithDuplicateArity = true
        };
        return new WpfSharedBamlSchemaContext(settings);
    }

    private static WpfSharedXamlSchemaContext CreateXamlSchemaContext(bool useV3Rules)
    {
        XamlSchemaContextSettings settings = new()
        {
            SupportMarkupExtensionsWithDuplicateArity = true
        };
        return new WpfSharedXamlSchemaContext(settings, useV3Rules);
    }


    private Uri _baseUri;
    private Xaml.XamlReader _textReader;
    private XmlReader _xmlReader;
    private XamlObjectWriter _objectWriter;
    private Stream _stream;
    private bool _parseCancelled;
    private Exception _parseException;
    private int _persistId = 1;
    private bool _skipJournaledProperties;
    private XamlContextStack<WpfXamlFrame> _stack;
    private int _maxAsynxRecords = -1;
    private IStyleConnector _styleConnector;

    private static readonly Lazy<WpfSharedBamlSchemaContext> _bamlSharedContext =
        new(() => CreateBamlSchemaContext());

    private static readonly Lazy<WpfSharedXamlSchemaContext> _xamlSharedContext =
        new(() => CreateXamlSchemaContext(false));

    private static readonly Lazy<WpfSharedXamlSchemaContext> _xamlV3SharedContext =
        new(() => CreateXamlSchemaContext(true));

#if DEBUG_CLR_MEM
    private static int _CLRBamlPass = 0;
    private static int _CLRXamlPass = 0;
#endif
}

internal class WpfXamlFrame : XamlFrame
{
    public bool FreezeFreezable { get; set; }
    public XamlMember Property { get; set; }
    public XamlType Type { get; set; }
    public object Instance { get; set; }
    public XmlnsDictionary XmlnsDictionary { get; set; }
    public bool? XmlSpace { get; set; }

    public override void Reset()
    {
        Type = null;
        Property = null;
        Instance = null;
        XmlnsDictionary = null;
        XmlSpace = null;
        if (FreezeFreezable) FreezeFreezable = false;
    }
}