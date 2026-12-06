// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of XmlNamespaceMappingCollection object.
//
// Specs:       XmlDataSource.mht
//              WCP DataSources.mht
//

using System.Collections;
using System.Windows.Markup;
using System.Xml;
// IEnumerator

namespace System.Windows.Data;

[Localizability(LocalizationCategory.NeverLocalize)]
public class XmlNamespaceMappingCollection : XmlNamespaceManager, ICollection<XmlNamespaceMapping>, IAddChildInternal
{
    public XmlNamespaceMappingCollection() : base(new NameTable())
    {
    }

    // The iterator above cannot access base.GetEnumerator directly - this
    // causes build warning 1911, and makes MoveNext throw a security
    // exception under partial trust (bug 1785518).  Accessing it indirectly
    // through this property fixes the problem.
    private IEnumerator BaseEnumerator => base.GetEnumerator();


    void IAddChild.AddChild(object value)
    {
        AddChild(value);
    }

    void IAddChild.AddText(string text)
    {
        AddText(text);
    }


    public void Add(XmlNamespaceMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        if (mapping.Uri == null)
            throw new ArgumentException(SR.RequiresXmlNamespaceMappingUri, nameof(mapping));

        // BUG 983685: change this to take Uri when AddNamespace is fixed to use Uri instead of String.
        // SECURITY: this workaround (passing the original string) defeats the security benefits of using Uri.
        AddNamespace(mapping.Prefix, mapping.Uri.OriginalString);
    }

    public void Clear()
    {
        var count = Count;
        var array = new XmlNamespaceMapping[count];
        CopyTo(array, 0);
        for (var i = 0; i < count; ++i) Remove(array[i]);
    }

    public bool Contains(XmlNamespaceMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        if (mapping.Uri == null)
            throw new ArgumentException(SR.RequiresXmlNamespaceMappingUri, nameof(mapping));

        return LookupNamespace(mapping.Prefix) == mapping.Uri.OriginalString;
    }

    public void CopyTo(XmlNamespaceMapping[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);

        var i = arrayIndex;
        var maxLength = array.Length;
        foreach (XmlNamespaceMapping mapping in this)
        {
            if (i >= maxLength)
                throw new ArgumentException(SR.Format(SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                    nameof(arrayIndex), nameof(array)));
            array[i] = mapping;
            ++i;
        }
    }

    public bool Remove(XmlNamespaceMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        if (mapping.Uri == null)
            throw new ArgumentException(SR.RequiresXmlNamespaceMappingUri, nameof(mapping));

        if (Contains(mapping))
        {
            RemoveNamespace(mapping.Prefix, mapping.Uri.OriginalString);
            return true;
        }

        return false;
    }

    public int Count
    {
        get
        {
            var count = 0;
            foreach (XmlNamespaceMapping mapping in this) ++count;
            return count;
        }
    }

    public bool IsReadOnly => false;

    public override IEnumerator GetEnumerator()
    {
        return ProtectedGetEnumerator();
    }

    IEnumerator<XmlNamespaceMapping> IEnumerable<XmlNamespaceMapping>.GetEnumerator()
    {
        return ProtectedGetEnumerator();
    }

    protected virtual void AddChild(object value)
    {
        var mapping = value as XmlNamespaceMapping;
        if (mapping == null)
            throw new ArgumentException(SR.Format(SR.RequiresXmlNamespaceMapping, value.GetType().FullName),
                nameof(value));

        Add(mapping);
    }

    protected virtual void AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    protected IEnumerator<XmlNamespaceMapping> ProtectedGetEnumerator()
    {
        var enumerator = BaseEnumerator;

        while (enumerator.MoveNext())
        {
            var prefix = (string)enumerator.Current;
            // ignore the default namespaces added automatically in the XmlNamespaceManager
            if (prefix is "xmlns" or "xml")
                continue;
            var ns = LookupNamespace(prefix);
            // ignore the empty prefix if the namespace has not been reassigned
            if (prefix == string.Empty && ns == string.Empty)
                continue;

            Uri uri = new(ns, UriKind.RelativeOrAbsolute);
            XmlNamespaceMapping xnm = new(prefix, uri);

            yield return xnm;
        }
    }
}