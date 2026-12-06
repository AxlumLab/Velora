// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of XmlNamespaceMapping object.
//
// Specs:       XmlDataSource.mht
//              WCP DataSources.mht
//

using System.ComponentModel;

// ISupportInitialize

namespace System.Windows.Data;

public class XmlNamespaceMapping : ISupportInitialize
{
    private bool _initializing;


    private string _prefix;
    private Uri _uri;

    public XmlNamespaceMapping()
    {
    }

    public XmlNamespaceMapping(string prefix, Uri uri)
    {
        _prefix = prefix;
        _uri = uri;
    }

    public string Prefix
    {
        get => _prefix;
        set
        {
            if (!_initializing)
                throw new InvalidOperationException(SR.Format(SR.PropertyIsInitializeOnly, "Prefix", GetType().Name));
            if (_prefix != null && _prefix != value)
                throw new InvalidOperationException(SR.Format(SR.PropertyIsImmutable, "Prefix", GetType().Name));

            _prefix = value;
        }
    }

    public Uri Uri
    {
        get => _uri;
        set
        {
            if (!_initializing)
                throw new InvalidOperationException(SR.Format(SR.PropertyIsInitializeOnly, "Uri", GetType().Name));
            if (_uri != null && _uri != value)
                throw new InvalidOperationException(SR.Format(SR.PropertyIsImmutable, "Uri", GetType().Name));

            _uri = value;
        }
    }


    void ISupportInitialize.BeginInit()
    {
        _initializing = true;
    }

    void ISupportInitialize.EndInit()
    {
        if (_prefix == null)
            throw new InvalidOperationException(SR.Format(SR.PropertyMustHaveValue, "Prefix", GetType().Name));
        if (_uri == null)
            throw new InvalidOperationException(SR.Format(SR.PropertyMustHaveValue, "Uri", GetType().Name));

        _initializing = false;
    }

    public override bool Equals(object obj)
    {
        return this == obj as XmlNamespaceMapping; // call the == operator override
    }

    public static bool operator ==(XmlNamespaceMapping mappingA, XmlNamespaceMapping mappingB)
    {
        // cannot just compare with (mappingX == null), it'll cause recursion and stack overflow!
        if (ReferenceEquals(mappingA, null))
            return ReferenceEquals(mappingB, null);
        if (ReferenceEquals(mappingB, null))
            return false;

        return mappingA.Prefix == mappingB.Prefix && mappingA.Uri == mappingB.Uri;
    }

    public static bool operator !=(XmlNamespaceMapping mappingA, XmlNamespaceMapping mappingB)
    {
        return !(mappingA == mappingB);
    }

    public override int GetHashCode()
    {
        // note that the hash code can change, but only during intialization
        // (_prefix and _uri can only be changed once, from null to
        // non-null, and only during [Begin/End]Init). Technically this is
        // still a violation of the "constant during lifetime" rule, however
        // in practice this is acceptable.   It is very unlikely that someone
        // will put an XmlNamespaceMapping into a hashtable before it is initialized.

        var hash = 0;
        if (_prefix != null)
            hash = _prefix.GetHashCode();
        if (_uri != null)
            return unchecked(hash + _uri.GetHashCode());
        return hash;
    }
}