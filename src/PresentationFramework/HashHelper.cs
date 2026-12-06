// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Ink;
using System.Windows.Markup.Localizer;
using System.Windows.Media;

namespace MS.Internal.Hashing.PresentationFramework;

internal static class HashHelper
{
    private static readonly Type[] s_unreliableTypes =
    [
        // The first four are from PresentationCore
        typeof(CharacterMetrics), // bug 1612093
        typeof(ExtendedProperty), // bug 1612101
        typeof(FamilyTypeface), // bug 1612103
        typeof(NumberSubstitution), // bug 1612105

        // Next two are PresentationFramework
        typeof(BamlLocalizableResource), // bug 1612118
        typeof(ComponentResourceKey) // bug 1612119
    ];

    internal static bool HasReliableHashCode(object item)
    {
        return item is not null && !s_unreliableTypes.Contains(item.GetType());
    }
}