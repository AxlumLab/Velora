// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

namespace MS.Internal;

internal class NamedObject
{
    private string _name;

    public NamedObject(string name)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentNullException(name);

        _name = name;
    }

    public override string ToString()
    {
        if (_name[0] != '{')
            // lazily add {} around the name, to avoid allocating a string
            // until it's actually needed
            _name = string.Format(CultureInfo.InvariantCulture, "{{{0}}}", _name);

        return _name;
    }
}