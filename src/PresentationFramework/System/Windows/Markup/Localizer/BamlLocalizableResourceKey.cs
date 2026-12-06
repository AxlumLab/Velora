// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: BamlLocalizableResourceKey class
//

namespace System.Windows.Markup.Localizer;

public class BamlLocalizableResourceKey
{
    internal BamlLocalizableResourceKey(
        string uid,
        string className,
        string propertyName,
        string assemblyName
    )
    {
        ArgumentNullException.ThrowIfNull(uid);
        ArgumentNullException.ThrowIfNull(className);
        ArgumentNullException.ThrowIfNull(propertyName);

        Uid = uid;
        ClassName = className;
        PropertyName = propertyName;
        AssemblyName = assemblyName;
    }

    public BamlLocalizableResourceKey(
        string uid,
        string className,
        string propertyName
    ) : this(uid, className, propertyName, null)
    {
    }


    public string Uid { get; }

    public string ClassName { get; }

    public string PropertyName { get; }

    public string AssemblyName { get; }

    public bool Equals(BamlLocalizableResourceKey other)
    {
        if (other == null) return false;

        return Uid == other.Uid
               && ClassName == other.ClassName
               && PropertyName == other.PropertyName;
    }

    public override bool Equals(object other)
    {
        return Equals(other as BamlLocalizableResourceKey);
    }

    public override int GetHashCode()
    {
        return Uid.GetHashCode()
               ^ ClassName.GetHashCode()
               ^ PropertyName.GetHashCode();
    }
}