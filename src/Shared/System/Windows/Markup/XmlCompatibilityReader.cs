// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Text;
using System.Xml;
#if SYSTEM_XAML
#endif

#if PBTCOMPILER
using MS.Utility;
namespace MS.Internal.Markup
#elif SYSTEM_XAML
namespace System.Xaml
#else
using MS.Internal.WindowsBase;
using System.Windows;

namespace System.Windows.Markup
#endif
{


// <returns>
// true if xmlNamespace is recognized
// </returns>
// <param name=xmlNamespace>
// the namespace to be checked
// </param>
// <param name=newXmlNamespace>
// if the passed in namespace is subsumed, then newXmlNamespace returns the subsuming namespace.
// </param>
internal delegate bool IsXmlNamespaceSupportedCallback(string xmlNamespace, out string newXmlNamespace);

internal delegate void HandleElementCallback(int elementDepth, ref bool more);

internal delegate void HandleAttributeCallback(int elementDepth);

internal sealed class XmlCompatibilityReader : XmlWrappingReader
{
    private const string XmlnsDeclaration = "xmlns";
    private const string MarkupCompatibilityURI = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    private static readonly string[] _predefinedNamespaces = new string[4]
    {
        "http://www.w3.org/2000/xmlns/",
        "http://www.w3.org/XML/1998/namespace",
        "http://www.w3.org/2001/XMLSchema-instance",
        MarkupCompatibilityURI
    };

    private readonly Dictionary<string, HandleAttributeCallback> _attributeHandler = new();
    private readonly Dictionary<string, HandleElementCallback> _elementHandler = new();
    private readonly IsXmlNamespaceSupportedCallback _namespaceCallback;
    private readonly Dictionary<string, string> _namespaceMap = new();
    private string _alternateContent;
    private int _attributePosition; // used for ScanForCompatibility / HandleIgnorable
    private string _choice;
    private string _compatibilityUri;
    private string _currentName; // for Save/Restore ReaderPosition
    private int _depthOffset; // offset for Depth method, to account for elements that should be ignored by client
    private string _fallback;
    private string _ignorable;
    private int _ignoredAttributeCount;

    private bool _inAttribute; // for Save/Restore ReaderPosition
    private Dictionary<string, object> _knownNamespaces;
    private string _mustUnderstand;
    private string _preserveAttributes;
    private string _preserveElements;
    private string _processContent;
    private string _requires;
    private Dictionary<string, object> _subsumingNamespaces;

    private bool isPreviousElementEmpty;
    private int previousElementDepth;

    public XmlCompatibilityReader(XmlReader baseReader)
        : base(baseReader)
    {
        Scope = new CompatibilityScope(null, -1, this);

        foreach (var xmlNamespace in _predefinedNamespaces)
        {
            AddKnownNamespace(xmlNamespace);
            _namespaceMap[xmlNamespace] = xmlNamespace;
            Reader.NameTable.Add(xmlNamespace);
        }

        _elementHandler.Add(AlternateContent, HandleAlternateContent);
        _elementHandler.Add(Choice, HandleChoice);
        _elementHandler.Add(Fallback, HandleFallback);

        _attributeHandler.Add(Ignorable, HandleIgnorable);
        _attributeHandler.Add(MustUnderstand, HandleMustUnderstand);
        _attributeHandler.Add(ProcessContent, HandleProcessContent);
        _attributeHandler.Add(PreserveElements, HandlePreserveElements);
        _attributeHandler.Add(PreserveAttributes, HandlePreserveAttributes);
    }

    public XmlCompatibilityReader(XmlReader baseReader,
        IsXmlNamespaceSupportedCallback isXmlNamespaceSupported)
        : this(baseReader)
    {
        _namespaceCallback = isXmlNamespaceSupported;
    }

    public XmlCompatibilityReader(XmlReader baseReader,
        IsXmlNamespaceSupportedCallback isXmlNamespaceSupported,
        IEnumerable<string> supportedNamespaces)
        : this(baseReader, isXmlNamespaceSupported)
    {
        foreach (var xmlNamespace in supportedNamespaces)
        {
            AddKnownNamespace(xmlNamespace);
            _namespaceMap[xmlNamespace] = xmlNamespace;
        }
    }

#if !PBTCOMPILER
    public XmlCompatibilityReader(XmlReader baseReader,
        IEnumerable<string> supportedNamespaces)
        : this(baseReader, null, supportedNamespaces)
    {
    }
#endif


    public override string Value
    {
        get
        {
            // Look for xmlns
            if (string.Equals(XmlnsDeclaration, Reader.LocalName, StringComparison.Ordinal))
                return LookupNamespace(string.Empty);
            // Look for xmlns: ...
            if (string.Equals(XmlnsDeclaration, Reader.Prefix, StringComparison.Ordinal))
                return LookupNamespace(Reader.LocalName);

            return Reader.Value;
        }
    }

    public override string NamespaceURI => GetMappedNamespace(Reader.NamespaceURI);

    public override int Depth => Reader.Depth - _depthOffset;

    public override bool HasAttributes => AttributeCount != 0;

    public override int AttributeCount => Reader.AttributeCount - _ignoredAttributeCount;

    public bool Normalization
    {
        set
        {
            // review, what if not the XmlTextReader.
            if (Reader is XmlTextReader xmlTextReader) xmlTextReader.Normalization = value;
        }
    }

#if !PBTCOMPILER
    internal Encoding Encoding
    {
        get
        {
            if (Reader is not XmlTextReader textReader) return new UTF8Encoding(true, true);

            return textReader.Encoding;
        }
    }
#endif

    private CompatibilityScope Scope { get; set; }

    private string AlternateContent
    {
        get
        {
            if (_alternateContent is null) _alternateContent = Reader.NameTable.Add("AlternateContent");

            return _alternateContent;
        }
    }

    private string Choice
    {
        get
        {
            if (_choice is null) _choice = Reader.NameTable.Add("Choice");

            return _choice;
        }
    }

    private string Fallback
    {
        get
        {
            if (_fallback is null) _fallback = Reader.NameTable.Add("Fallback");

            return _fallback;
        }
    }

    private string Requires
    {
        get
        {
            if (_requires is null) _requires = Reader.NameTable.Add("Requires");

            return _requires;
        }
    }

    private string Ignorable
    {
        get
        {
            if (_ignorable is null) _ignorable = Reader.NameTable.Add("Ignorable");

            return _ignorable;
        }
    }

    private string MustUnderstand
    {
        get
        {
            if (_mustUnderstand is null) _mustUnderstand = Reader.NameTable.Add("MustUnderstand");

            return _mustUnderstand;
        }
    }

    private string ProcessContent
    {
        get
        {
            if (_processContent is null) _processContent = Reader.NameTable.Add("ProcessContent");

            return _processContent;
        }
    }

    private string PreserveElements
    {
        get
        {
            if (_preserveElements is null) _preserveElements = Reader.NameTable.Add("PreserveElements");

            return _preserveElements;
        }
    }

    private string PreserveAttributes
    {
        get
        {
            if (_preserveAttributes is null) _preserveAttributes = Reader.NameTable.Add("PreserveAttributes");

            return _preserveAttributes;
        }
    }

    private string CompatibilityUri
    {
        get
        {
            if (_compatibilityUri is null) _compatibilityUri = Reader.NameTable.Add(MarkupCompatibilityURI);

            return _compatibilityUri;
        }
    }

    public void DeclareNamespaceCompatibility(string newNamespace, string oldNamespace)
    {
        if (newNamespace != oldNamespace)
        {
            // indicate that newNamespace subsumes another namespace
            AddSubsumingNamespace(newNamespace);

            // If newNamespace is mapped to a namespace,
            string tempNamespace;
            if (_namespaceMap.TryGetValue(newNamespace, out tempNamespace))
                // If we have mapped newNamespace already get the newest name.
                // We don't have to do this recursively because of the code below
                // ensures the map always refers to the newest namespace.
                newNamespace = tempNamespace;

            if (IsSubsumingNamespace(oldNamespace))
            {
                // if we are mapping what was used as a new namespace to a newer name,
                // scan the _newNamespaces dictionary and update the entries. We collect
                // a list to avoid updating the dictionary during enumeration.
                var keysToUpdate = new List<string>();

                foreach (var pair in _namespaceMap)
                    if (pair.Value == oldNamespace)
                        keysToUpdate.Add(pair.Key);

                foreach (var key in keysToUpdate) _namespaceMap[key] = newNamespace;
            }
        }

        _namespaceMap[oldNamespace] = newNamespace;
    }

    public override bool Read()
    {
        // Previous element was an empty element. So if we pushed a scope, then get rid of the scope first.
        if (isPreviousElementEmpty)
        {
            isPreviousElementEmpty = false;
            ScanForEndCompatibility(previousElementDepth);
        }

        var more = Reader.Read(); // passed as ref arg to ReadStartElement and ReadEndElement
        var result = false;

        while (more)
        {
            switch (Reader.NodeType)
            {
                case XmlNodeType.Element:
                {
                    // if the element read should be ignored, read the next element
                    if (!ReadStartElement(ref more)) continue;

                    break;
                }

                case XmlNodeType.EndElement:
                {
                    // if the element read should be ignored, read the next element
                    if (!ReadEndElement(ref more)) continue;

                    break;
                }
            }

            // if the element was read successfully and was not ignored, break and return true
            result = true;
            break;
        }

        return result;
    }

    private bool ReadStartElement(ref bool more)
    {
        // when processing elements, the Reader may advance to another element or attribute,
        // so we save the values of the current element here
        var elementDepth = Reader.Depth;
        var depthOffset = _depthOffset;
        var isEmpty = Reader.IsEmptyElement;
        var namespaceName = NamespaceURI;
        var result = false;

        if (ReferenceEquals(namespaceName, CompatibilityUri))
        {
            // if the element is a markup-compatibility element, we get the appropriate handler for
            // the element type, and call the appropriate delegate.  If the element is not recognized
            // we throw an exception.
            var elementName = Reader.LocalName;
            HandleElementCallback elementCB;
            if (!_elementHandler.TryGetValue(elementName, out elementCB))
                Error(SR.XCRUnknownCompatElement, elementName);

            elementCB(elementDepth, ref more);
        }

        // handle non-markup-compatibility elements
        else
        {
            // check for markup-compatibility attributes and namespaces that should be ignored
            ScanForCompatibility(elementDepth);

            if (ShouldIgnoreNamespace(namespaceName))
            {
                if (Scope.ShouldProcessContent(namespaceName, Reader.LocalName))
                {
                    // if the current element is unknown and has been marked Ignorable and ProcessContent,
                    // then read the next element, and increase depth offset
                    if (Scope.Depth == elementDepth)
                        // if the current element pushed a scope, mark the scope as InProcessContent to
                        // note that for certain logic this scope's parent should be checked
                        Scope.InProcessContent = true;

                    _depthOffset++;
                    more = Reader.Read();
                }
                else
                {
                    // if element should be ignored but not processed, check to see if scope must be popped,
                    // then skip to the next element after the end tag of the current element
                    ScanForEndCompatibility(elementDepth);
                    Reader.Skip();
                }
            }
            else
            {
                if (Scope.InAlternateContent)
                    // if this element is the child of an AlternateContent element, then throw an exception.
                    Error(SR.XCRInvalidACChild, Reader.Name);

                result = true;
            }
        }

        // if the element is empty (e.g. "<a ... />" and we pushed a scope then we need to set a flag
        // to get rid of the scope when we hit the next element.
        // We also need to store the current elementDepth.
        if (isEmpty)
        {
            isPreviousElementEmpty = true;
            previousElementDepth = elementDepth;
            _depthOffset = depthOffset;
        }

        return result;
    }

    private bool ReadEndElement(ref bool more)
    {
        // when reading attributes, the reader's depth increases, so for consistency
        // we store the depth before reading any attributes
        var elementDepth = Reader.Depth;
        var namespaceName = NamespaceURI;
        var result = false; // return value

        if (ReferenceEquals(namespaceName, CompatibilityUri))
        {
            // if the element is a markup-compatibility element, pop a scope, decrement the
            // depth offset and read the next element.
            var elementName = Reader.LocalName;
            if (ReferenceEquals(elementName, AlternateContent))
                if (!Scope.ChoiceSeen)
                    // if the current element was a </mc:AlternateContent>, without any Choice
                    // element children, throw an exception
                    Error(SR.XCRChoiceNotFound);

            _depthOffset--;
            PopScope(); // we know we can pop, so no need to scan
            more = Reader.Read();
        }
        else
        {
            if (ShouldIgnoreNamespace(namespaceName))
            {
                // if current element is Ignorable, then to be on it, it must have been marked
                // ProcessContent.  Pop a scope if the corresponding start element pushed a scope a
                // scope, decrement the depth offset and read the next element.
                Debug.Assert(Scope.ShouldProcessContent(namespaceName, Reader.LocalName));
                ScanForEndCompatibility(elementDepth);
                _depthOffset--;
                more = Reader.Read();
            }
            else
            {
                ScanForEndCompatibility(elementDepth);
                result = true;
            }
        }

        return result;
    }

    public override string GetAttribute(int i)
    {
        string result = null;

        if (_ignoredAttributeCount == 0)
        {
            // if the current element should not ignored any of its attributes, skip extra logic
            result = Reader.GetAttribute(i);
        }
        else
        {
            SaveReaderPosition();

            // move to 'i'th attribute, get its value
            MoveToAttribute(i);
            result = Reader.Value;

            RestoreReaderPosition();
        }

        return result;
    }

    public override string GetAttribute(string name)
    {
        string result = null;

        if (_ignoredAttributeCount == 0)
        {
            // if the current element should not ignored any attributes, call Reader method
            result = Reader.GetAttribute(name);
        }
        else
        {
            SaveReaderPosition();

            // move to "name" attribute
            if (MoveToAttribute(name))
            {
                result = Reader.Value;
                RestoreReaderPosition();
            }
        }

        return result;
    }

    public override string GetAttribute(string localName, string namespaceURI)
    {
        string result = null;

        if (_ignoredAttributeCount == 0 || !ShouldIgnoreNamespace(namespaceURI))
            // if the current element does not have any attributes that should be ignored or
            // the namespace provided is not ignorable, call Reader method
            result = Reader.GetAttribute(localName, namespaceURI);

        return result;
    }

    public override void MoveToAttribute(int i)
    {
        if (_ignoredAttributeCount == 0)
        {
            // if the current element should not ignored any attributes, call Reader method
            Reader.MoveToAttribute(i);
        }
        else if (i < 0 || i >= AttributeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(i));
        }
        else
        {
            // move Reader to first attribute and iterate until 'i'th element found
            Reader.MoveToFirstAttribute();

            while (true)
            {
                if (!ShouldIgnoreNamespace(NamespaceURI))
                    // if attribute should not be ignored, decrement 'i', if i == 0 we've found element
                    if (i-- == 0)
                        break;

                Reader.MoveToNextAttribute();
            }
        }
    }

    public override bool MoveToAttribute(string name)
    {
        bool result;

        if (_ignoredAttributeCount == 0)
        {
            // if the current element should not ignored any attributes, call Reader method
            result = Reader.MoveToAttribute(name);
        }
        else
        {
            SaveReaderPosition();

            result = Reader.MoveToAttribute(name);
            if (result && ShouldIgnoreNamespace(NamespaceURI))
            {
                // if attribute should be ignored, return false and restore state
                result = false;
                RestoreReaderPosition();
            }
        }

        return result;
    }

    public override bool MoveToAttribute(string localName, string namespaceURI)
    {
        bool result;

        if (_ignoredAttributeCount == 0)
        {
            // if the current element should not ignored any attributes, call Reader method
            result = Reader.MoveToAttribute(localName, namespaceURI);
        }
        else
        {
            SaveReaderPosition();

            result = Reader.MoveToAttribute(localName, namespaceURI);

            if (result && ShouldIgnoreNamespace(namespaceURI))
            {
                result = false;
                RestoreReaderPosition();
            }
        }

        return result;
    }

    public override bool MoveToFirstAttribute()
    {
        var result = HasAttributes;

        if (result) MoveToAttribute(0);

        return result;
    }

    public override bool MoveToNextAttribute()
    {
        bool result;

        if (_ignoredAttributeCount == 0)
        {
            // if the current element should not ignored any attributes, call Reader method
            result = Reader.MoveToNextAttribute();
        }
        else
        {
            SaveReaderPosition();

            result = Reader.MoveToNextAttribute();

            if (result)
            {
                result = SkipToKnownAttribute();

                if (!result)
                    // if no more attributes exist that should not be ignored, return false and restore state
                    RestoreReaderPosition();
            }
        }

        return result;
    }

    public override string LookupNamespace(string prefix)
    {
        var namespaceName = Reader.LookupNamespace(prefix);

        if (namespaceName is not null) namespaceName = GetMappedNamespace(namespaceName);

        return namespaceName;
    }


    private void SaveReaderPosition()
    {
        // Save current state so we can go back to the same spot if this fails
        _inAttribute = Reader.NodeType == XmlNodeType.Attribute;
        _currentName = Reader.Name;
    }

    private void RestoreReaderPosition()
    {
        // Restore reader state from SaveReaderPosition
        if (_inAttribute)
            Reader.MoveToAttribute(_currentName);
        else
            Reader.MoveToElement();
    }

    private string GetMappedNamespace(string namespaceName)
    {
        string mappedNamespace;

        // if the namespace is not null, get the mapped namespace (which may be itself)
        if (!_namespaceMap.TryGetValue(namespaceName, out mappedNamespace))
            // if the namespace has not yet been mapped, map it
            mappedNamespace = MapNewNamespace(namespaceName);
        else if (mappedNamespace is null)
            // if the mapped namespace is null, then the namespace was not supported, just return
            // the given namespace
            mappedNamespace = namespaceName;

        return mappedNamespace;
    }

    private string MapNewNamespace(string namespaceName)
    {
        if (_namespaceCallback is not null)
        {
            string mappedNamespace;

            // the callback returns whether the namespace is supported, and mappedNamespace is the
            // namespace subsuming the namespace passed in.
            var isSupported = _namespaceCallback(namespaceName, out mappedNamespace);

            if (isSupported)
            {
                AddKnownNamespace(namespaceName);

                if (string.IsNullOrEmpty(mappedNamespace) || namespaceName == mappedNamespace)
                {
                    _namespaceMap[namespaceName] = namespaceName;
                }
                else
                {
                    // subsume namespace with mappedNamespace.
                    string tempNamespace;

                    if (!_namespaceMap.TryGetValue(mappedNamespace, out tempNamespace))
                    {
                        // If the namespace is known, but doesn't have a map, that means we're
                        // already in the process of calling MapNewNamespace on it, i.e. we have
                        // a cycle
                        if (IsNamespaceKnown(mappedNamespace)) Error(SR.XCRCompatCycle, mappedNamespace);

                        // mappedNamespace has not been mapped, so map it
                        tempNamespace = MapNewNamespace(mappedNamespace);
                    }

                    DeclareNamespaceCompatibility(tempNamespace, namespaceName);
                    namespaceName = tempNamespace;
                }
            }
            else
            {
                // if the namespace is not supported, we enter null into the namespaceMap as a placeholder
                // so that we do not call the callback again on this namespace.
                _namespaceMap[namespaceName] = null;
            }
        }

        return namespaceName;
    }

    private bool IsSubsumingNamespace(string namespaceName)
    {
        return _subsumingNamespaces is null ? false : _subsumingNamespaces.ContainsKey(namespaceName);
    }

    private void AddSubsumingNamespace(string namespaceName)
    {
        if (_subsumingNamespaces is null)
            _subsumingNamespaces = new Dictionary<string, object>();
        _subsumingNamespaces[namespaceName] = null;
    }

    private bool IsNamespaceKnown(string namespaceName)
    {
        return _knownNamespaces is null ? false : _knownNamespaces.ContainsKey(namespaceName);
    }

    private void AddKnownNamespace(string namespaceName)
    {
        if (_knownNamespaces is null)
            _knownNamespaces = new Dictionary<string, object>();
        _knownNamespaces[namespaceName] = null;
    }

    private bool ShouldIgnoreNamespace(string namespaceName)
    {
        bool result;
        if (IsNamespaceKnown(namespaceName))
            result = ReferenceEquals(namespaceName, CompatibilityUri);
        else
            result = Scope.CanIgnore(namespaceName);

        return result;
    }

    private IEnumerable<NamespaceElementPair> ParseContentToNamespaceElementPair(string content, string callerContext)
    {
        foreach (var pair in content.Trim().Split(' '))
            // check each non-null, non-empty space-delineated namespace/element pair
            if (!string.IsNullOrEmpty(pair))
            {
                var colonIndex = pair.IndexOf(':');
                var length = pair.Length;

                if (colonIndex <= 0 || colonIndex >= length - 1 || colonIndex != pair.LastIndexOf(':'))
                    // if string does not have a ':', if the last character in the string is a ':'
                    // or if the string contains more than one ':', throw an exception
                    Error(SR.XCRInvalidFormat, callerContext);

                var prefix = pair.Substring(0, colonIndex);
                var elementName = pair.Substring(colonIndex + 1, length - 1 - colonIndex);
                var namespaceName = LookupNamespace(prefix);

                if (namespaceName is null)
                    // if a prefix does not map to a namespace, throw an exception
                    Error(SR.XCRUndefinedPrefix, prefix);
                else if (elementName != "*" && !IsName(elementName))
                    // if the element's name is not valid XML, throw an exception
                    Error(SR.XCRInvalidXMLName, pair);
                else
                    yield return new NamespaceElementPair(namespaceName, elementName);
            }
    }

    private IEnumerable<string> PrefixesToNamespaces(string prefixes)
    {
        foreach (var prefix in prefixes.Trim().Split(' '))
            // check each non-null, non-empty space-delineated prefix
            if (!string.IsNullOrEmpty(prefix))
            {
                var namespaceUri = LookupNamespace(prefix);

                if (namespaceUri is null)
                    // if a prefix does not map to a namespace, throw an exception
                    Error(SR.XCRUndefinedPrefix, prefix);
                else
                    yield return namespaceUri;
            }
    }

    private bool SkipToKnownAttribute()
    {
        var result = true;
        while (result && ShouldIgnoreNamespace(NamespaceURI)) result = Reader.MoveToNextAttribute();

        return result;
    }

    private void ScanForCompatibility(int elementDepth)
    {
        var onAttribute = Reader.MoveToFirstAttribute();

        _ignoredAttributeCount = 0;

        if (onAttribute)
        {
            _attributePosition = 0; // we count the attribute index in case we see Ignorable

            do
            {
                var namespaceName = NamespaceURI;

                if (ShouldIgnoreNamespace(namespaceName))
                {
                    // check each attribute's namespace to see if it should be ignored
                    if (ReferenceEquals(namespaceName, CompatibilityUri))
                    {
                        // if the attribute is in the markup-compatibility namespace
                        // find and call the appropriate attribute handler callback.
                        var attributeName = Reader.LocalName;
                        HandleAttributeCallback attributeCB;
                        if (!_attributeHandler.TryGetValue(attributeName, out attributeCB))
                            Error(SR.XCRUnknownCompatAttrib, attributeName);

                        attributeCB(elementDepth);
                    }

                    _ignoredAttributeCount++;
                }

                onAttribute = Reader.MoveToNextAttribute();
                _attributePosition++; // we count the attribute index in case we see Ignorable
            } while (onAttribute);

            if (Scope.Depth == elementDepth)
                // if this element pushed a scope, then we need to do a sanity check
                Scope.Verify();

            // move the reader back to the element for the client
            Reader.MoveToElement();
        }
    }

    private void ScanForEndCompatibility(int elementDepth)
    {
        if (elementDepth == Scope.Depth)
            // if the current element's depth equals the depth of the top-level scope, then pop
            PopScope();
    }

    private void PushScope(int elementDepth)
    {
        if (Scope.Depth < elementDepth)
            // if the current element has already pushed a scope, then don't push another one
            Scope = new CompatibilityScope(Scope, elementDepth, this);
    }

    private void PopScope()
    {
        Scope = Scope.Previous;
    }

    private void HandleAlternateContent(int elementDepth, ref bool more)
    {
        if (Scope.InAlternateContent)
            // the only valid tags within <AlternateContent> ... </> are
            // Choice and Fallback
            Error(SR.Format(SR.XCRInvalidACChild, Reader.Name));

        if (Reader.IsEmptyElement)
            // AlternateContent blocks must have a Choice, so they can't be empty
            Error(SR.XCRChoiceNotFound);

        // check for markup-compatibility attributes, then push an AlternateContent scope
        ScanForCompatibility(elementDepth);
        PushScope(elementDepth);

        Scope.InAlternateContent = true;
        _depthOffset++;
        more = Reader.Read();
    }

    private void HandleChoice(int elementDepth, ref bool more)
    {
        if (!Scope.InAlternateContent)
            // Choice must be the child of AlternateContent
            Error(SR.XCRChoiceOnlyInAC);

        if (Scope.FallbackSeen)
            // Choice cannot occur after Fallback
            Error(SR.XCRChoiceAfterFallback);

        var requiresValue = Reader.GetAttribute(Requires);

        if (requiresValue is null)
            // Choice must have a requires attribute
            Error(SR.XCRRequiresAttribNotFound);

        if (string.IsNullOrEmpty(requiresValue))
            // Requires attribute may not be empty
            Error(SR.XCRInvalidRequiresAttribute);

        var scope = Scope;

        // check for markup-compatibility attributes
        ScanForCompatibility(elementDepth);

        if (AttributeCount != 1)
        {
            // Choice may not have any attribute that should not be ignored other than Requires
            // get first non-markup-compatibility, non-Requires attribute
            MoveToFirstAttribute();
            if (Reader.LocalName == Requires) MoveToNextAttribute();

            var attributeName = Reader.LocalName;
            MoveToElement();

            Error(SR.XCRInvalidAttribInElement, attributeName, Choice);
        }

        if (scope.ChoiceTaken)
        {
            // a previous choice was valid, so pop any scope pushed and
            // skip to next attribute after </mc:Choice>
            ScanForEndCompatibility(elementDepth);
            Reader.Skip();
        }
        else
        {
            // mark AlternateContent as having seen a choice
            scope.ChoiceSeen = true;

            var allKnown = true;
            var somethingSeen = false;

            foreach (var namespaceUri in PrefixesToNamespaces(requiresValue))
            {
                somethingSeen = true;
                if (!IsNamespaceKnown(namespaceUri))
                {
                    // if any attribute in the Requires value is unknown, then do not take this choice
                    allKnown = false;
                    break;
                }
            }

            if (!somethingSeen)
                // if the Requires value does not contain a valid prefix/namespace, throw an exception
                Error(SR.XCRInvalidRequiresAttribute);

            if (allKnown)
            {
                // if all namespace in the Requires value are known, then this is the Choice taken.
                // Mark AlternateContent scope as having taken a choice
                scope.ChoiceTaken = true;

                // we push a scope here as a place holder, because AlternateContent
                // scopes do not allow child elements other than Choice and Fallback
                PushScope(elementDepth);
                _depthOffset++;
                more = Reader.Read();
            }
            else
            {
                // this is not the choice taken, so pop any scope pushed and
                // skip to next attribute after </mc:Choice>
                ScanForEndCompatibility(elementDepth);
                Reader.Skip();
            }
        }
    }

    private void HandleFallback(int elementDepth, ref bool more)
    {
        if (!Scope.InAlternateContent)
            // Fallback must be the child of AlternateContent
            Error(SR.XCRFallbackOnlyInAC);

        if (!Scope.ChoiceSeen)
            // AlternateContent block must contain a Choice element
            Error(SR.XCRChoiceNotFound);

        if (Scope.FallbackSeen)
            // AlternateContent block may only contain one Fallback child
            Error(SR.XCRMultipleFallbackFound);

        // mark scope as having a fallback
        Scope.FallbackSeen = true;
        var choiceTaken = Scope.ChoiceTaken;

        // check for markup-compatibility attributes
        ScanForCompatibility(elementDepth);

        if (AttributeCount != 0)
        {
            // Fallback may not have any attribute that should not be ignored
            // get first non-markup-compatibility attribute
            MoveToFirstAttribute();
            var attributeName = Reader.LocalName;
            MoveToElement();

            Error(SR.XCRInvalidAttribInElement, attributeName, Fallback);
        }

        if (choiceTaken)
        {
            // a choice was valid, so ignore contents
            ScanForEndCompatibility(elementDepth);
            Reader.Skip();
        }
        else
        {
            // this is the content that will be used, so push a scope
            if (!Reader.IsEmptyElement)
            {
                // we push a scope here as a place holder, because AlternateContent
                // scopes do not allow child elements other than Choice and Fallback
                PushScope(elementDepth);
                _depthOffset++;
            }

            more = Reader.Read();
        }
    }

    private void HandleIgnorable(int elementDepth)
    {
        PushScope(elementDepth);

        foreach (var namespaceUri in PrefixesToNamespaces(Reader.Value)) Scope.Ignorable(namespaceUri);

        // Just in case one of the namespaces that preceded the Ignorable declaration
        // was an ignorable namespace, we have to recompute _ignoredAttributeCount.
        // No need to check if we haven't yet had any non-ignored attributes.
        if (_ignoredAttributeCount < _attributePosition)
        {
            _ignoredAttributeCount = 0;
            Reader.MoveToFirstAttribute();

            for (var i = 0; i < _attributePosition; i++)
            {
                if (ShouldIgnoreNamespace(Reader.NamespaceURI)) _ignoredAttributeCount++;

                Reader.MoveToNextAttribute();
            }
        }
    }

    private void HandleMustUnderstand(int elementDepth)
    {
        foreach (var namespaceUri in PrefixesToNamespaces(Reader.Value))
            if (!IsNamespaceKnown(namespaceUri))
                Error(SR.XCRMustUnderstandFailed, namespaceUri);
    }

    private void HandleProcessContent(int elementDepth)
    {
        PushScope(elementDepth);

        foreach (var pair in ParseContentToNamespaceElementPair(Reader.Value, _processContent))
            Scope.ProcessContent(pair.namespaceName, pair.itemName);
    }

    private void HandlePreserveElements(int elementDepth)
    {
        PushScope(elementDepth);

        foreach (var pair in ParseContentToNamespaceElementPair(Reader.Value, _preserveElements))
            Scope.PreserveElement(pair.namespaceName, pair.itemName);
    }

    private void HandlePreserveAttributes(int elementDepth)
    {
        PushScope(elementDepth);

        foreach (var pair in ParseContentToNamespaceElementPair(Reader.Value, _preserveAttributes))
            Scope.PreserveAttribute(pair.namespaceName, pair.itemName);
    }

    private void Error(string message, params object[] args)
    {
        var info = Reader as IXmlLineInfo;
        throw new XmlException(string.Format(CultureInfo.InvariantCulture, message, args), null,
            info is null ? 1 : info.LineNumber,
            info is null ? 1 : info.LinePosition);
    }

    private struct NamespaceElementPair
    {
        public readonly string namespaceName;
        public readonly string itemName;

        public NamespaceElementPair(string namespaceName, string itemName)
        {
            this.namespaceName = namespaceName;
            this.itemName = itemName;
        }
    }

    private class CompatibilityScope
    {
        private readonly XmlCompatibilityReader _reader;
        private bool _choiceSeen;
        private bool _choiceTaken;
        private bool _fallbackSeen;
        private Dictionary<string, object> _ignorables;
        private bool _inAlternateContent;
        private bool _inProcessContent;
        private Dictionary<string, PreserveItemSet> _preserveAttributes;
        private Dictionary<string, PreserveItemSet> _preserveElements;
        private Dictionary<string, ProcessContentSet> _processContents;

        public CompatibilityScope(CompatibilityScope previous, int depth, XmlCompatibilityReader reader)
        {
            Previous = previous;
            Depth = depth;
            _reader = reader;
        }

        public CompatibilityScope Previous { get; }

        public int Depth { get; }

        public bool FallbackSeen
        {
            get
            {
                bool result;
                if (_inProcessContent && Previous is not null)
                    result = Previous.FallbackSeen;
                else
                    result = _fallbackSeen;

                return result;
            }
            set
            {
                if (_inProcessContent && Previous is not null)
                    Previous.FallbackSeen = value;
                else
                    _fallbackSeen = value;
            }
        }

        public bool InAlternateContent
        {
            get
            {
                bool result;
                if (_inProcessContent && Previous is not null)
                    result = Previous.InAlternateContent;
                else
                    result = _inAlternateContent;

                return result;
            }
            set => _inAlternateContent = value;
        }

        public bool InProcessContent
        {
            set => _inProcessContent = value;
        }

        public bool ChoiceTaken
        {
            get
            {
                bool result;
                if (_inProcessContent && Previous is not null)
                    result = Previous.ChoiceTaken;
                else
                    result = _choiceTaken;

                return result;
            }
            set
            {
                if (_inProcessContent && Previous is not null)
                    Previous.ChoiceTaken = value;
                else
                    _choiceTaken = value;
            }
        }

        public bool ChoiceSeen
        {
            get
            {
                bool result;
                if (_inProcessContent && Previous is not null)
                    result = Previous.ChoiceSeen;
                else
                    result = _choiceSeen;

                return result;
            }
            set
            {
                if (_inProcessContent && Previous is not null)
                    Previous.ChoiceSeen = value;
                else
                    _choiceSeen = value;
            }
        }

        public bool CanIgnore(string namespaceName)
        {
            var result = IsIgnorableAtCurrentScope(namespaceName);

            if (!result && Previous is not null) result = Previous.CanIgnore(namespaceName);

            return result;
        }

        public bool IsIgnorableAtCurrentScope(string namespaceName)
        {
            return _ignorables is not null && _ignorables.ContainsKey(namespaceName);
        }

        public bool ShouldProcessContent(string namespaceName, string elementName)
        {
            var result = false;
            ProcessContentSet set;
            if (_processContents is not null && _processContents.TryGetValue(namespaceName, out set))
                result = set.ShouldProcessContent(elementName);
            else if (Previous is not null) result = Previous.ShouldProcessContent(namespaceName, elementName);

            return result;
        }

        public void Ignorable(string namespaceName)
        {
            if (_ignorables is null) _ignorables = new Dictionary<string, object>();

            _ignorables[namespaceName] = null; // we don't care about value, just key
        }

        public void ProcessContent(string namespaceName, string elementName)
        {
            if (_processContents is null) _processContents = new Dictionary<string, ProcessContentSet>();

            ProcessContentSet processContentSet;
            if (!_processContents.TryGetValue(namespaceName, out processContentSet))
            {
                processContentSet = new ProcessContentSet(namespaceName, _reader);
                _processContents.Add(namespaceName, processContentSet);
            }

            processContentSet.Add(elementName);
        }

        public void PreserveElement(string namespaceName, string elementName)
        {
            if (_preserveElements is null) _preserveElements = new Dictionary<string, PreserveItemSet>();

            PreserveItemSet preserveElementSet;
            if (!_preserveElements.TryGetValue(namespaceName, out preserveElementSet))
            {
                preserveElementSet = new PreserveItemSet(namespaceName, _reader);
                _preserveElements.Add(namespaceName, preserveElementSet);
            }

            preserveElementSet.Add(elementName);
        }

        public void PreserveAttribute(string namespaceName, string attributeName)
        {
            if (_preserveAttributes is null) _preserveAttributes = new Dictionary<string, PreserveItemSet>();

            PreserveItemSet preserveAttributeSet;
            if (!_preserveAttributes.TryGetValue(namespaceName, out preserveAttributeSet))
            {
                preserveAttributeSet = new PreserveItemSet(namespaceName, _reader);
                _preserveAttributes.Add(namespaceName, preserveAttributeSet);
            }

            preserveAttributeSet.Add(attributeName);
        }

        /*public bool ShouldPreserveElement(string namespaceName, string elementName)
        {
            bool result = _preserveItems != null && _preserveItems.ShouldPreserveElement(namespaceName, elementName);
            if (!result && _previous != null)
                result = _previous.ShouldPreserveElement(namespaceName, elementName);
            return result;
        }

        public bool ShouldPreserveAttribute(string namespaceName, string attributeName)
        {
            bool result = _preserveItems != null && _preserveItems.ShouldPreserveAttribute(namespaceName, attributeName);
            if (!result && _previous != null)
                result = _previous.ShouldPreserveAttribute(namespaceName, attributeName);
            return result;
        }*/

        public void Verify()
        {
            // Check process content
            if (_processContents is not null)
                foreach (var key in _processContents.Keys)
                    if (!IsIgnorableAtCurrentScope(key))
                        _reader.Error(SR.XCRNSProcessContentNotIgnorable, key);

            // Check preserve elements
            if (_preserveElements is not null)
                foreach (var key in _preserveElements.Keys)
                    if (!IsIgnorableAtCurrentScope(key))
                        _reader.Error(SR.XCRNSPreserveNotIgnorable, key);

            // Check preserve attributes
            if (_preserveAttributes is not null)
                foreach (var key in _preserveAttributes.Keys)
                    if (!IsIgnorableAtCurrentScope(key))
                        _reader.Error(SR.XCRNSPreserveNotIgnorable, key);
        }
    }

    private class ProcessContentSet
    {
        private readonly string _namespaceName;
        private readonly XmlCompatibilityReader _reader;
        private bool _all;
        private HashSet<string> _names;

        public ProcessContentSet(string namespaceName, XmlCompatibilityReader reader)
        {
            _namespaceName = namespaceName;
            _reader = reader;
        }

        public bool ShouldProcessContent(string elementName)
        {
            return _all || (_names is not null && _names.Contains(elementName));
        }

        public void Add(string elementName)
        {
            if (ShouldProcessContent(elementName))
            {
                if (elementName == "*")
                    _reader.Error(SR.XCRDuplicateWildcardProcessContent, _namespaceName);
                else
                    _reader.Error(SR.XCRDuplicateProcessContent, _namespaceName, elementName);
            }

            if (elementName == "*")
            {
                if (_names is not null)
                    _reader.Error(SR.XCRInvalidProcessContent, _namespaceName);
                else
                    _all = true;
            }
            else
            {
                if (_names is null) _names = new HashSet<string>();

                _names.Add(elementName);
            }
        }
    }

    private class PreserveItemSet
    {
        private readonly string _namespaceName;
        private readonly XmlCompatibilityReader _reader;
        private bool _all;
        private Dictionary<string, string> _names;

        public PreserveItemSet(string namespaceName, XmlCompatibilityReader reader)
        {
            _namespaceName = namespaceName;
            _reader = reader;
        }

        public bool ShouldPreserveItem(string itemName)
        {
            return _all || (_names is not null && _names.ContainsKey(itemName));
        }

        public void Add(string itemName)
        {
            if (ShouldPreserveItem(itemName))
            {
                if (itemName == "*")
                    _reader.Error(SR.XCRDuplicateWildcardPreserve, _namespaceName);
                else
                    _reader.Error(SR.XCRDuplicatePreserve, itemName, _namespaceName);
            }

            if (itemName == "*")
            {
                if (_names is not null)
                    _reader.Error(SR.XCRInvalidPreserve, _namespaceName);
                else
                    _all = true;
            }
            else
            {
                if (_names is null) _names = new Dictionary<string, string>();

                _names.Add(itemName, itemName);
            }
        }
    }
}
}