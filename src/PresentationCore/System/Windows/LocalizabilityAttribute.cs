// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Localizability attributes
//

using System.ComponentModel;

namespace System.Windows;

[AttributeUsage(
    AttributeTargets.Class
    | AttributeTargets.Property
    | AttributeTargets.Field
    | AttributeTargets.Enum
    | AttributeTargets.Struct)
]
public sealed class LocalizabilityAttribute : Attribute
{
    private Modifiability _modifiability;
    private Readability _readability;

    public LocalizabilityAttribute(LocalizationCategory category)
    {
        if (category is < LocalizationCategory.None
            or > LocalizationCategory.NeverLocalize)
            throw new InvalidEnumArgumentException(
                "category",
                (int)category,
                typeof(LocalizationCategory)
            );

        Category = category;
        _readability = Readability.Readable;
        _modifiability = Modifiability.Modifiable;
    }


    public LocalizationCategory Category { get; }

    public Readability Readability
    {
        get => _readability;
        set
        {
            if (value is not Readability.Unreadable
                and not Readability.Readable
                and not Readability.Inherit)
                throw new InvalidEnumArgumentException("Readability", (int)value, typeof(Readability));

            _readability = value;
        }
    }

    public Modifiability Modifiability
    {
        get => _modifiability;
        set
        {
            if (value is not Modifiability.Unmodifiable
                and not Modifiability.Modifiable
                and not Modifiability.Inherit)
                throw new InvalidEnumArgumentException("Modifiability", (int)value, typeof(Modifiability));

            _modifiability = value;
        }
    }
}