// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Security.RightsManagement;

public class LocalizedNameDescriptionPair
{
    public LocalizedNameDescriptionPair(string name, string description)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(description);

        Name = name;
        Description = description;
    }

    public string Name { get; }

    public string Description { get; }

    public override bool Equals(object obj)
    {
        if (obj == null || obj.GetType() != GetType()) return false;

        var localizedNameDescr = obj as LocalizedNameDescriptionPair;

        return string.Equals(localizedNameDescr.Name, Name, StringComparison.Ordinal)
               &&
               string.Equals(localizedNameDescr.Description, Description, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        return Name.GetHashCode() ^ Description.GetHashCode();
    }
}