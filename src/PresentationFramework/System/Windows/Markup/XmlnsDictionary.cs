// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   A dictionary to control XML namespace mappings
// 

using System.Collections;
using System.Collections.Specialized;
using System.Xaml;
#if PBTCOMPILER
namespace MS.Internal.Markup
#else


namespace System.Windows.Markup;
#endif

#if PBTCOMPILER
internal class XmlnsDictionary : IDictionary
#else
public class XmlnsDictionary : IDictionary, IXamlNamespaceResolver
#endif
{
    private int _lastDecl;


    private NamespaceDeclaration[] _nsDeclarations;

    public XmlnsDictionary()
    {
        // Initializes the XmlnsDictionary NamespaceDeclarations array with default 8 items
        // and initializes the last Declaration marker to zero for first insertion.
        Initialize();
    }

#if !PBTCOMPILER
    public XmlnsDictionary(XmlnsDictionary xmlnsDictionary)
    {
        if (null == xmlnsDictionary) throw new ArgumentNullException(nameof(xmlnsDictionary));

        // Copy the Declarations if they exists 
        if (xmlnsDictionary != null && xmlnsDictionary.Count > 0)
        {
            _lastDecl = xmlnsDictionary._lastDecl;
            _nsDeclarations ??= new NamespaceDeclaration[_lastDecl + 1];

            // Initialize the count to Zero and start counting.
            Count = 0;

            for (var i = 0; i <= _lastDecl; i++)
            {
                // We copy the entire Dictionary, but update the count only for non-null uri/
                // The reason is, Count, doesn't make sense when we are implementing the 
                // storage in our own way. We don't remove the namespace declarations when 
                // asked to remove, instead we set their uri values to null.
                if (xmlnsDictionary._nsDeclarations[i].Uri != null) Count++;

                _nsDeclarations[i].Prefix = xmlnsDictionary._nsDeclarations[i].Prefix;
                _nsDeclarations[i].Uri = xmlnsDictionary._nsDeclarations[i].Uri;
                _nsDeclarations[i].ScopeCount = xmlnsDictionary._nsDeclarations[i].ScopeCount;
            }
        }
        else // create an empty array of Declarations. Default Size is 8. 
        {
            Initialize();
        }
    }
#endif

    public string this[string prefix]
    {
        get => LookupNamespace(prefix);
        set => AddNamespace(prefix, value);
    }

#if !PBTCOMPILER
    public bool Sealed { get; private set; }
#endif

    public void Add(object prefix, object xmlNamespace)
    {
        // Check for the parameters to be strings as this is IDictionary implementation with object type params.
        if (prefix is not string || xmlNamespace is not string) throw new ArgumentException(SR.ParserKeysAreStrings);
        // Add calls gets delegated to AddNamespace which adds a NamespaceDeclaration to the list of Declarations
        AddNamespace((string)prefix, (string)xmlNamespace);
    }

    public void Clear()
    {
        CheckSealed();
        _lastDecl = 0;
        Count = 0;
    }

    public bool Contains(object key)
    {
        return HasNamespace((string)key);
    }

    public void Remove(object prefix)
    {
        Remove((string)prefix);
    }


    IDictionaryEnumerator IDictionary.GetEnumerator()
    {
        HybridDictionary namespaceTable = new(_lastDecl);

        for (var thisDecl = 0; thisDecl < _lastDecl; thisDecl++)
            if (_nsDeclarations[thisDecl].Uri != null)
                namespaceTable[_nsDeclarations[thisDecl].Prefix] = _nsDeclarations[thisDecl].Uri;

        return namespaceTable.GetEnumerator();
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }


    public void CopyTo(Array array, int index)
    {
        if (GetNamespacesInScope(NamespaceScope.All) is IDictionary dict)
            dict.CopyTo(array, index);
    }


    public bool IsFixedSize => false;

    public bool IsReadOnly => Sealed;

    public object this[object prefix]
    {
        get
        {
            if (prefix is not string) throw new ArgumentException(SR.ParserKeysAreStrings);
            return LookupNamespace((string)prefix);
        }
        set
        {
            if (prefix is not string || value is not string) throw new ArgumentException(SR.ParserKeysAreStrings);
            AddNamespace((string)prefix, (string)value);
        }
    }

    public ICollection Keys
    {
        get
        {
            // Dynamically create the keys table and return it.
            // should be used mainly in foreach cases thru IEnumerator.
            // Indexer is provided, so this is seldom useful.
            ArrayList prefixes = new(_lastDecl + 1);
            for (var thisDecl = 0; thisDecl < _lastDecl; thisDecl++)
                // add all the Namespace Declarations whose Namespaces are not null
                if (_nsDeclarations[thisDecl].Uri != null)
                    if (!prefixes.Contains(_nsDeclarations[thisDecl].Prefix))
                        prefixes.Add(_nsDeclarations[thisDecl].Prefix);

            return prefixes;
        }
    }

    public ICollection Values
    {
        get
        {
            HybridDictionary namespaceTable = new(_lastDecl + 1);
            for (var thisDecl = 0; thisDecl < _lastDecl; thisDecl++)
                if (_nsDeclarations[thisDecl].Uri != null)
                    namespaceTable[_nsDeclarations[thisDecl].Prefix] = _nsDeclarations[thisDecl].Uri;

            return namespaceTable.Values;
        }
    }

    public int Count { get; private set; }

    public bool IsSynchronized => _nsDeclarations.IsSynchronized;

    public object SyncRoot => _nsDeclarations.SyncRoot;

#if !PBTCOMPILER
    public void Add(string prefix, string xmlNamespace)
    {
        // Add calls gets delegated to AddNamespace which adds a NamespaceDeclaration to the list of Declarations
        AddNamespace(prefix, xmlNamespace);
    }
#endif

    public void Remove(string prefix)
    {
        var xmlNamespace = LookupNamespace(prefix);
        RemoveNamespace(prefix, xmlNamespace);
    }

#if !PBTCOMPILER
    public void CopyTo(DictionaryEntry[] array, int index)
    {
        CopyTo((Array)array, index);
    }
#endif


#if !PBTCOMPILER
    protected IDictionaryEnumerator GetDictionaryEnumerator()
    {
        HybridDictionary namespaceTable = new(_lastDecl);

        for (var thisDecl = 0; thisDecl < _lastDecl; thisDecl++)
            if (_nsDeclarations[thisDecl].Uri != null)
                namespaceTable[_nsDeclarations[thisDecl].Prefix] = _nsDeclarations[thisDecl].Uri;

        return namespaceTable.GetEnumerator();
    }
#endif

    protected IEnumerator GetEnumerator()
    {
        return Keys.GetEnumerator();
    }

#if !PBTCOMPILER
    public void Seal()
    {
        Sealed = true;
    }
#endif

    public string LookupNamespace(string prefix)
    {
        if (prefix == null) throw new ArgumentNullException(nameof(prefix));

        if (_lastDecl > 0)
            for (var thisDecl = _lastDecl - 1; thisDecl >= 0; thisDecl--)
                if (_nsDeclarations[thisDecl].Prefix == prefix &&
                    !string.IsNullOrEmpty(_nsDeclarations[thisDecl].Uri))
                    return _nsDeclarations[thisDecl].Uri;

        return null;
    }

    public void PushScope()
    {
        CheckSealed();
        _nsDeclarations[_lastDecl].ScopeCount++;
    }

    public void PopScope()
    {
        CheckSealed();

        var lastScopeCount = _nsDeclarations[_lastDecl].ScopeCount;
        var decl = _lastDecl;

        while (decl > 0 && _nsDeclarations[decl - 1].ScopeCount == lastScopeCount) decl--;

        // If we are not the first entry, we reduce the ScopeCount of 
        // entry which we incremented in pushscope
        if (_nsDeclarations[decl].ScopeCount > 0)
        {
            _nsDeclarations[decl].ScopeCount--;
            _nsDeclarations[decl].Prefix = string.Empty;
            _nsDeclarations[decl].Uri = null;
        }

        _lastDecl = decl;
    }


#if !PBTCOMPILER
    // Unseal the dictionary internally
    internal void Unseal()
    {
        Sealed = false;
    }
#endif

    private void Initialize()
    {
        // We set the initial array to 8 and double from there when we run of the space. 
        // For the start case, we set the DefaultNamespaceuri to null. 
        _nsDeclarations = new NamespaceDeclaration[8];
        _nsDeclarations[0].Prefix = string.Empty;
        _nsDeclarations[0].Uri = null;
        _nsDeclarations[0].ScopeCount = 0;
        _lastDecl = 0;
        Count = 0;
    }

    private void CheckSealed()
    {
        if (IsReadOnly) throw new InvalidOperationException(SR.ParserDictionarySealed);
    }

    private void AddNamespace(string prefix, string xmlNamespace)
    {
        CheckSealed();

        if (xmlNamespace == null)
            throw new ArgumentNullException(nameof(xmlNamespace));

        if (prefix == null)
            throw new ArgumentNullException(nameof(prefix));

        var lastScopeCount = _nsDeclarations[_lastDecl].ScopeCount;

        if (_lastDecl > 0)
        {
            // Check the local scope for the given prefix
            for (var thisDecl = _lastDecl - 1;
                 thisDecl >= 0 && _nsDeclarations[thisDecl].ScopeCount == lastScopeCount;
                 thisDecl--)
                if (string.Equals(_nsDeclarations[thisDecl].Prefix, prefix))
                {
                    // Redefine an existing namespace
                    _nsDeclarations[thisDecl].Uri = xmlNamespace;
                    return;
                }

            // Running out of Array Capacity, allocate more and copy the contents.
            if (_lastDecl == _nsDeclarations.Length - 1)
            {
                var new_nsDeclarations = new NamespaceDeclaration[_nsDeclarations.Length * 2];

                Array.Copy(_nsDeclarations, 0, new_nsDeclarations, 0, _nsDeclarations.Length);
                _nsDeclarations = new_nsDeclarations;
            }
        }

        Count++;
        _nsDeclarations[_lastDecl].Prefix = prefix;
        _nsDeclarations[_lastDecl].Uri = xmlNamespace;
        _lastDecl++;
        _nsDeclarations[_lastDecl].ScopeCount = lastScopeCount;
    }

    // Removing the namespace given prefix and xmlNamespace.
    // We need prefix and xmlNamespace, inorder to remove the correct entry.
    // Walking from the LastDecl to first entry in the list to zero
    // and removing the right entry which matches both.
    private void RemoveNamespace(string prefix, string xmlNamespace)
    {
        CheckSealed();
        if (_lastDecl > 0)
        {
            if (xmlNamespace == null) throw new ArgumentNullException(nameof(xmlNamespace));

            if (prefix == null) throw new ArgumentNullException(nameof(prefix));

            var lastScopeCount = _nsDeclarations[_lastDecl - 1].ScopeCount;
            for (var thisDecl = _lastDecl - 1;
                 thisDecl >= 0 && _nsDeclarations[thisDecl].ScopeCount == lastScopeCount;
                 thisDecl--)
                if (_nsDeclarations[thisDecl].Prefix == prefix && _nsDeclarations[thisDecl].Uri == xmlNamespace)
                {
                    _nsDeclarations[thisDecl].Uri = null;
                    Count--;
                }
        }
    }

    // Get all namespaces in the local or scope from the last parent
    private IDictionary GetNamespacesInScope(NamespaceScope scope)
    {
        var i = 0;

        switch (scope)
        {
            case NamespaceScope.All:
                i = 0;
                break;

            case NamespaceScope.Local:
                i = _lastDecl;
                var lastScopeCount = _nsDeclarations[i].ScopeCount;
                while (_nsDeclarations[i].ScopeCount == lastScopeCount)
                    i--;
                i++;
                break;
        }

        HybridDictionary dict = new(_lastDecl - i + 1);

        for (; i < _lastDecl; i++)
        {
            var prefix = _nsDeclarations[i].Prefix;
            var xmlNamespace = _nsDeclarations[i].Uri;

            Debug.Assert(prefix != null);
            if (xmlNamespace.Length > 0 || prefix.Length > 0)
                dict[prefix] = xmlNamespace;
            else
                // default namespace redeclared to "" -> remove from list
                dict.Remove(prefix);
        }

        return dict;
    }

    // Utility method to find whether a prefix has namespace associated.
    private bool HasNamespace(string prefix)
    {
        if (_lastDecl > 0)
            for (var thisDecl = _lastDecl - 1;
                 thisDecl >= 0;
                 thisDecl--)
                if (_nsDeclarations[thisDecl].Prefix == prefix && _nsDeclarations[thisDecl].Uri != null)
                {
                    if (prefix.Length > 0 || _nsDeclarations[thisDecl].Uri.Length > 0) return true;
                    return false;
                }

        return false;
    }

    private struct NamespaceDeclaration
    {
        public string Prefix;

        public string Uri;

        public int ScopeCount;
    }

    private enum NamespaceScope
    {
        All,

        Local
    }


#if !PBTCOMPILER
    public string GetNamespace(string prefix)
    {
        return LookupNamespace(prefix);
    }

    public IEnumerable<Xaml.NamespaceDeclaration> GetNamespacePrefixes()
    {
        if (_lastDecl > 0)
            for (var i = _lastDecl - 1; i >= 0; i--)
                yield return new Xaml.NamespaceDeclaration(_nsDeclarations[i].Uri, _nsDeclarations[i].Prefix);
    }
#endif

#if !PBTCOMPILER
    public string LookupPrefix(string xmlNamespace)
    {
        if (xmlNamespace == null) throw new ArgumentNullException(nameof(xmlNamespace));

        if (_lastDecl > 0)
            for (var thisDecl = _lastDecl - 1; thisDecl >= 0; thisDecl--)
                if (_nsDeclarations[thisDecl].Uri == xmlNamespace)
                    return _nsDeclarations[thisDecl].Prefix;

        return null;
    }

    public string DefaultNamespace()
    {
        var defaultNs = LookupNamespace(string.Empty);
        return defaultNs ?? string.Empty;
    }
#endif
} //XmlNamespaceManager