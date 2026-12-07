// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   class for the main TypeConverterContext object passed to type converters
//

using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Xml;
using MS.Internal.Xaml.Parser;
#if PBTCOMPILER
namespace MS.Internal.Markup
#else

namespace System.Windows.Markup;
#endif

#if PBTCOMPILER
internal interface IUriContext
{
    Uri BaseUri
    {
        get;
        set;
    }
}
#endif

#if PBTCOMPILER
internal class ParserContext : IUriContext
#else
public class ParserContext : IUriContext
#endif
{
    // First frame is maintained off of the _freezeStack to avoid allocating
    // a Stack<FreezeStackFlag> for the common case where Freeze isn't specified.
    private FreezeStackFrame _currentFreezeStackFrame;

#if !PBTCOMPILER
    // When cloning, it isn't necessary to copy this cache of freezables.
    // This cache allows frozen freezables to use a shared instance and save on memory.
    private Dictionary<string, Freezable> _freezeCache;
#endif

    private Stack _freezeStack;
#if !PBTCOMPILER
#endif
    private Stack _langSpaceStack;

    private int _lineNumber; // number of lines between the start of the file and

    // our starting point (the starting point of this context)
    private int _linePosition; // default start ot left of first character which is a zero
    private BamlMapTable _mapTable;
    private Dictionary<Type, Dictionary<string, SpecialBracketCharacters>> _masterBracketCharacterCache;
    private int _repeat;
    private Type _targetType;


    private XamlTypeMapper _xamlTypeMapper;
    internal Assembly LocalAssembly { get; set; }
    internal object RootObjectInstance { get; set; }
    private string _xmlLang = string.Empty;
    private string _xmlSpace = string.Empty;

    private XmlnsDictionary _xmlnsDictionary;

    public ParserContext()
    {
        Initialize();
    }


#if !PBTCOMPILER

    public ParserContext(XmlParserContext xmlParserContext)
    {
        if (xmlParserContext == null) throw new ArgumentNullException(nameof(xmlParserContext));

        _xmlLang = xmlParserContext.XmlLang;

        var typeConverter = TypeDescriptor.GetConverter(typeof(XmlSpace));
        if (typeConverter != null)
            _xmlSpace = typeConverter.ConvertToString(null, TypeConverterHelper.InvariantEnglishUS,
                xmlParserContext.XmlSpace);
        else
            _xmlSpace = string.Empty;

        _xmlnsDictionary = new XmlnsDictionary();

        if (xmlParserContext.BaseURI != null && xmlParserContext.BaseURI.Length > 0)
            BaseUri = new Uri(xmlParserContext.BaseURI, UriKind.RelativeOrAbsolute);

        var xmlnsManager = xmlParserContext.NamespaceManager;

        if (null != xmlnsManager)
            foreach (string key in xmlnsManager)
                _xmlnsDictionary.Add(key, xmlnsManager.LookupNamespace(key));
    }
#endif

#if !PBTCOMPILER
    internal ParserContext(XmlReader xmlReader)
    {
        if (xmlReader.BaseURI != null && xmlReader.BaseURI.Length != 0) BaseUri = new Uri(xmlReader.BaseURI);

        XmlLang = xmlReader.XmlLang;

        if (xmlReader.XmlSpace != Xml.XmlSpace.None) XmlSpace = xmlReader.XmlSpace.ToString();
    }
#endif

#if !PBTCOMPILER
    internal ParserContext(ParserContext parserContext)
    {
        _xmlLang = parserContext.XmlLang;
        _xmlSpace = parserContext.XmlSpace;
        _xamlTypeMapper = parserContext.XamlTypeMapper;
        _mapTable = parserContext.MapTable;
        BaseUri = parserContext.BaseUri;
        _masterBracketCharacterCache = parserContext.MasterBracketCharacterCache;

        RootElement = parserContext.RootElement;
        if (parserContext._nameScopeStack != null)
            _nameScopeStack = (Stack)parserContext._nameScopeStack.Clone();
        else
            _nameScopeStack = null;

        // Don't want to force the lazy init so we just set privates
        SkipJournaledProperties = parserContext.SkipJournaledProperties;

        _xmlnsDictionary = null;

        // when there are no namespace prefix mappings in incoming ParserContext,
        // we are not going to create an empty XmlnsDictionary.
        if (parserContext._xmlnsDictionary != null &&
            parserContext._xmlnsDictionary.Count > 0)
        {
            _xmlnsDictionary = new XmlnsDictionary();

            var xmlDictionaryFrom = parserContext.XmlnsDictionary;

            if (null != xmlDictionaryFrom)
                foreach (string key in xmlDictionaryFrom.Keys)
                    _xmlnsDictionary[key] = xmlDictionaryFrom[key];
        }
    }
#endif

    public XmlnsDictionary XmlnsDictionary
    {
        get
        {
            // Entry Point to others, initialize if null.
            _xmlnsDictionary ??= new XmlnsDictionary();

            return _xmlnsDictionary;
        }
    }

    public string XmlLang
    {
        get => _xmlLang;
        set
        {
            EndRepeat();
            _xmlLang = value ?? string.Empty;
        }
    }

    // (Why isn't this of type XmlSpace?)
    public string XmlSpace
    {
        get => _xmlSpace;
        set
        {
            EndRepeat();
            _xmlSpace = value;
        }
    }

    //
    // TargetType
    //
    // Keep track of the Style/Template TargetType's in the current context.  This allows Setters etc
    // to interpret properties without walking up the reader stack to see it.  This is internal and
    // hard-coded to target type, but the intent in the future is to generalize this so that we don't
    // have to have the custom parser, and so that the designer can provide the same contextual information.
    //
    internal Type TargetType
    {
        get { return _targetType; }

#if !PBTCOMPILER
        set
        {
            EndRepeat();
            _targetType = value;
        }
#endif
    }

    // Items specific to XAML

    public XamlTypeMapper XamlTypeMapper
    {
        get => _xamlTypeMapper;
        set
        {
            // The BamlMapTable must always be kept in sync with the XamlTypeMapper.  If
            // the XamlTypeMapper changes, then the map table must also be reset.
            if (_xamlTypeMapper != value)
            {
                _xamlTypeMapper = value;
                _mapTable = new BamlMapTable(value);
                _xamlTypeMapper.MapTable = _mapTable;
            }
        }
    }
#if !PBTCOMPILER
    internal Stack NameScopeStack
    {
        get
        {
            _nameScopeStack ??= new Stack(2);

            return _nameScopeStack;
        }
    }
#endif


    internal bool FromRestrictiveReader { get; set; }

    internal int LineNumber
    {
        get { return _lineNumber; }
#if !PBTCOMPILER
        set { _lineNumber = value; }
#endif
    }


    internal int LinePosition
    {
        get { return _linePosition; }
#if !PBTCOMPILER
        set { _linePosition = value; }
#endif
    }


    internal BamlMapTable MapTable
    {
        get { return _mapTable; }
#if !PBTCOMPILER
        set
        {
            // The XamlTypeMapper and the map table must always be kept in sync.  If the
            // map table changes, update the XamlTypeMapper also
            if (_mapTable != value)
            {
                _mapTable = value;
                _xamlTypeMapper = _mapTable.XamlTypeMapper;
                _xamlTypeMapper.MapTable = _mapTable;
            }
        }
#endif
    }

    internal Dictionary<Type, Dictionary<string, SpecialBracketCharacters>> MasterBracketCharacterCache
    {
        get
        {
            _masterBracketCharacterCache ??= new Dictionary<Type, Dictionary<string, SpecialBracketCharacters>>();

            return _masterBracketCharacterCache;
        }
    }

    public Uri BaseUri { get; set; }

    // Initialize the ParserContext to a known, default state.  DO NOT wipe out
    // data that may be able to be shared between seperate parses, such as the
    // xamlTypeMapper and the map table.
    internal void Initialize()
    {
        _xmlnsDictionary = null; // created on its first use
#if !PBTCOMPILER
        _nameScopeStack = null;
#endif
        _xmlLang = string.Empty;
        _xmlSpace = string.Empty;
    }

    internal Dictionary<string, SpecialBracketCharacters> InitBracketCharacterCacheForType(Type type)
    {
        if (!MasterBracketCharacterCache.ContainsKey(type))
        {
            var map = BuildBracketCharacterCacheForType(type);
            MasterBracketCharacterCache.Add(type, map);
        }

        return MasterBracketCharacterCache[type];
    }

    internal void PushScope()
    {
        _repeat++;
        _currentFreezeStackFrame.IncrementRepeatCount();

        // Wait till the context needs XmlnsDictionary, create on first use.
        _xmlnsDictionary?.PushScope();
    }

    internal void PopScope()
    {
        // Pop state off of the _langSpaceStack
        if (_repeat > 0)
        {
            _repeat--;
        }
        else
        {
            if (null != _langSpaceStack && _langSpaceStack.Count > 0)
            {
                _repeat = (int)_langSpaceStack.Pop();
                _targetType = (Type)_langSpaceStack.Pop();
                _xmlSpace = (string)_langSpaceStack.Pop();
                _xmlLang = (string)_langSpaceStack.Pop();
            }
        }

        // Pop state off of _currentFreezeStackFrame
        if (!_currentFreezeStackFrame.DecrementRepeatCount())
            // If the end of the current frame has been reached, pop
            // the next frame off the freeze stack
            _currentFreezeStackFrame = (FreezeStackFrame)_freezeStack.Pop();

        // Wait till the context needs XmlnsDictionary, create on first use.
        _xmlnsDictionary?.PopScope();
    }

    public static implicit operator XmlParserContext(ParserContext parserContext)
    {
        return ToXmlParserContext(parserContext);
    }


    public static XmlParserContext ToXmlParserContext(ParserContext parserContext)
    {
        if (parserContext == null) throw new ArgumentNullException(nameof(parserContext));

        XmlNamespaceManager xmlnsMgr = new(new NameTable());
        var xmlSpace = Xml.XmlSpace.None;

        if (parserContext.XmlSpace != null && parserContext.XmlSpace.Length != 0)
        {
            var typeConverter = TypeDescriptor.GetConverter(typeof(XmlSpace));
            if (null != typeConverter)
                try
                {
                    xmlSpace = (XmlSpace)typeConverter.ConvertFromString(null, TypeConverterHelper.InvariantEnglishUS,
                        parserContext.XmlSpace);
                }
                catch (FormatException) // If it's not a valid space value, ignore it
                {
                    xmlSpace = Xml.XmlSpace.None;
                }
        }

        // We start getting Keys list only if we have non-empty dictionary

        if (parserContext._xmlnsDictionary != null)
            foreach (string key in parserContext._xmlnsDictionary.Keys)
                xmlnsMgr.AddNamespace(key, parserContext._xmlnsDictionary[key]);

        XmlParserContext xmlParserContext = new(null, xmlnsMgr, parserContext.XmlLang, xmlSpace);
        if (parserContext.BaseUri == null)
        {
            xmlParserContext.BaseURI = null;
        }
        else
        {
            var serializedSafe =
                parserContext.BaseUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.SafeUnescaped);
            Uri sameUri = new(serializedSafe);
            var cannonicalString = sameUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
            xmlParserContext.BaseURI = cannonicalString;
        }

        return xmlParserContext;
    }

    // Reset stack to default state
    private void EndRepeat()
    {
        if (_repeat > 0)
        {
            if (null == _langSpaceStack) _langSpaceStack = new Stack(1);

            _langSpaceStack.Push(XmlLang);
            _langSpaceStack.Push(XmlSpace);
            _langSpaceStack.Push(TargetType);
            _langSpaceStack.Push(_repeat);
            _repeat = 0;
        }
    }

    // Return a new Parser context that has the same instance variables as this instance, with
    // only scope dependent variables deep copied.  Variables that are not dependent on scope
    // (such as the baml map table) are not deep copied.

#if !PBTCOMPILER
    internal ParserContext ScopedCopy()
    {
        return ScopedCopy(true /* copyNameScopeStack */);
    }
#endif

#if !PBTCOMPILER
    internal ParserContext ScopedCopy(bool copyNameScopeStack)
    {
        ParserContext context = new()
        {
            BaseUri = BaseUri,
            SkipJournaledProperties = SkipJournaledProperties,
            _xmlLang = _xmlLang,
            _xmlSpace = _xmlSpace,
            _repeat = _repeat,
            _lineNumber = _lineNumber,
            _linePosition = _linePosition,
            IsDebugBamlStream = IsDebugBamlStream,
            _mapTable = _mapTable,
            _xamlTypeMapper = _xamlTypeMapper,
            _targetType = _targetType,

            StreamCreatedAssembly = StreamCreatedAssembly,
            RootElement = RootElement,
            StyleConnector = StyleConnector
        };

        // Copy the name scope stack, if necessary.

        if (_nameScopeStack != null && copyNameScopeStack)
            context._nameScopeStack = _nameScopeStack != null ? (Stack)_nameScopeStack.Clone() : null;
        else
            context._nameScopeStack = null;

        // Deep copy only selected scope dependent instance variables
        context._langSpaceStack = _langSpaceStack != null ? (Stack)_langSpaceStack.Clone() : null;

        if (_xmlnsDictionary != null)
            context._xmlnsDictionary = new XmlnsDictionary(_xmlnsDictionary);
        else
            context._xmlnsDictionary = null;

        context._currentFreezeStackFrame = _currentFreezeStackFrame;
        context._freezeStack = _freezeStack != null ? (Stack)_freezeStack.Clone() : null;

        return context;
    }
#endif

    //
    // This is called by a user of a parser context when it is a good time to drop unnecessary
    // references (today, just an empty stack).
    //

#if !PBTCOMPILER
    internal void TrimState()
    {
        if (_nameScopeStack != null && _nameScopeStack.Count == 0) _nameScopeStack = null;
    }
#endif

    // Return a new Parser context that has the same instance variables as this instance,
    // will all scoped and non-scoped complex properties deep copied.
#if !PBTCOMPILER
    internal ParserContext Clone()
    {
        var context = ScopedCopy();

        // Deep copy only selected instance variables
        context._mapTable = _mapTable?.Clone();
        context._xamlTypeMapper = _xamlTypeMapper?.Clone();

        // Connect the XamlTypeMapper and bamlmaptable
        context._xamlTypeMapper.MapTable = context._mapTable;
        context._mapTable.XamlTypeMapper = context._xamlTypeMapper;

        return context;
    }
#endif

    private Dictionary<string, SpecialBracketCharacters> BuildBracketCharacterCacheForType(Type extensionType)
    {
        Dictionary<string, SpecialBracketCharacters> cache = new(StringComparer.OrdinalIgnoreCase);
        var propertyInfo = extensionType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        Type constructorArgumentType = null;
        Type markupExtensionBracketCharacterType = null;

        foreach (var property in propertyInfo)
        {
            var propertyName = property.Name;
            string constructorArgumentName = null;
            var customAttributes = CustomAttributeData.GetCustomAttributes(property);
            SpecialBracketCharacters bracketCharacters = null;
            foreach (var attributeData in customAttributes)
            {
                var attributeType = attributeData.AttributeType;
                var xamlAssembly = attributeType.Assembly;
                if (constructorArgumentType == null || markupExtensionBracketCharacterType == null)
                {
                    constructorArgumentType =
                        xamlAssembly.GetType("System.Windows.Markup.ConstructorArgumentAttribute");
                    markupExtensionBracketCharacterType =
                        xamlAssembly.GetType("System.Windows.Markup.MarkupExtensionBracketCharactersAttribute");
                }

                if (attributeType.IsAssignableFrom(constructorArgumentType))
                {
                    constructorArgumentName = attributeData.ConstructorArguments[0].Value as string;
                }
                else if (attributeType.IsAssignableFrom(markupExtensionBracketCharacterType))
                {
                    bracketCharacters ??= new SpecialBracketCharacters();

                    bracketCharacters.AddBracketCharacters((char)attributeData.ConstructorArguments[0].Value,
                        (char)attributeData.ConstructorArguments[1].Value);
                }
            }

            if (bracketCharacters != null)
            {
                bracketCharacters.EndInit();
                cache.Add(propertyName, bracketCharacters);
                if (constructorArgumentName != null) cache.Add(constructorArgumentName, bracketCharacters);
            }
        }

        return cache.Count == 0 ? null : cache;
    }

    // Struct that maintains both the freezeFreezable state & stack depth
    // between freezeFreezable state changes
    private struct FreezeStackFrame
    {
        internal void IncrementRepeatCount()
        {
            _repeatCount++;
        }

        // Returns false when the count reaches 0 such that the decrement can not occur
        internal bool DecrementRepeatCount()
        {
            if (_repeatCount > 0)
            {
                _repeatCount--;
                return true;
            }

            return false;
        }

#if !PBTCOMPILER
        // Accessors for private state
        internal bool FreezeFreezables { get; private set; }

        // Reset's this frame to a new scope.  Only used with _currentFreezeStackFrame.
        internal void Reset(bool freezeFreezables)
        {
            FreezeFreezables = freezeFreezables;
            _repeatCount = 0;
        }

        // Whether or not Freezeables with the current scope should be Frozen            

#endif

        // The number of frames until the next state change.
        // We need to know how many times PopScope() is called until the 
        // state changes.  That information is tracked by _repeatCount.
        private int _repeatCount;
    }

#if !PBTCOMPILER
    internal bool SkipJournaledProperties { get; set; }

    //
    // The Assembly which hosts the Baml stream.
    // 
    internal Assembly StreamCreatedAssembly { get; set; }
#endif

#if !PBTCOMPILER
    internal bool IsDebugBamlStream { get; set; }

    internal object RootElement { get; set; }

    // If this is false (default), then the parser does not own the stream and so if 
    // it has any defer loaded content, it needs to copy it into a byte array since
    // the owner\caller will close the stream when parsing is complete. Currently, this
    // is set to true only by the theme engine since the stream is a system-wide resource
    // an dso will always be open for teh lifetime of the process laoding the theme and so
    // it can be re-used for perf reasons.
    internal bool OwnsBamlStream { get; set; }
#endif

#if !PBTCOMPILER


    internal IStyleConnector StyleConnector { get; set; }

    // Keep a cached ProvideValueProvider so that we don't have to keep re-creating one.
    internal ProvideValueServiceProvider ProvideValueProvider
    {
        get
        {
            _provideValueServiceProvider ??= new ProvideValueServiceProvider(this);

            return _provideValueServiceProvider;
        }
    }

    internal List<object[]> StaticResourcesStack
    {
        get
        {
            _staticResourcesStack ??= new List<object[]>();

            return _staticResourcesStack;
        }
    }

    internal bool InDeferredSection => _staticResourcesStack != null && _staticResourcesStack.Count > 0;
#endif

#if !PBTCOMPILER
    // Set/Get whether or not Freezables within the current scope
    // should be Frozen.
    internal bool FreezeFreezables
    {
        get { return _currentFreezeStackFrame.FreezeFreezables; }

        set
        {
            // If the freeze flag isn't actually changing, we don't need to 
            // register a change
            if (value != _currentFreezeStackFrame.FreezeFreezables)
            {
                // When this scope was entered the repeat count was initially incremented,
                // indicating no _freezeFreezables state changes within this scope.
                //
                // Now that a state change has been found, we need to replace that no-op with
                // a directive to restore the old state by un-doing the increment
                // and pushing the stack frame
#if DEBUG
                var canDecrement =
#endif
                    _currentFreezeStackFrame.DecrementRepeatCount();
#if DEBUG
                // We're replacing a no-op with a state change.  Detect if we accidently
                // start replacing actual state changes.  This might happen if we allowed
                // FreezeFreezable to be set twice within the same scope, for
                // example.
                Debug.Assert(canDecrement);
#endif
                // Lazily allocate a _freezeStack if this is the first
                // state change.
                _freezeStack ??= new Stack();

                // Save the old frame
                _freezeStack.Push(_currentFreezeStackFrame);

                // Set the new frame
                _currentFreezeStackFrame.Reset(value);
            }
        }
    }

    internal bool TryCacheFreezable(string value, Freezable freezable)
    {
        if (FreezeFreezables)
            if (freezable.CanFreeze)
            {
                if (!freezable.IsFrozen) freezable.Freeze();
                _freezeCache ??= new Dictionary<string, Freezable>();
                _freezeCache.Add(value, freezable);
                return true;
            }

        return false;
    }

    internal Freezable TryGetFreezable(string value)
    {
        Freezable freezable = null;
        _freezeCache?.TryGetValue(value, out freezable);

        return freezable;
    }
#endif

#if !PBTCOMPILER
    private ProvideValueServiceProvider _provideValueServiceProvider;
    private Stack _nameScopeStack;
    private List<object[]> _staticResourcesStack;

    // RootElement for the Page scoping [temporary, should be something like page name or baseUri]
#endif
}