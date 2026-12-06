// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//  Description: The CultureMapper class implements static methods for mapping
//               CultureInfo objects from WPF clients to CultureInfo objects
//               that can be used internally by text formatting code.
//
//

using System.Globalization;
using System.Windows.Markup;

namespace MS.Internal.TextFormatting;

internal static class CultureMapper
{
    private static CachedCultureMap _cachedCultureMap;

    public static CultureInfo GetSpecificCulture(CultureInfo runCulture)
    {
        // Assume default culture unless we can do better.
        var specificCulture = TypeConverterHelper.InvariantEnglishUS;

        if (runCulture != null)
        {
            // Assign _cachedCultureMap to a local variable for thread safety. The reference assignment
            // is atomic and the CachedCultureMap class is immutable.
            var cachedCultureMap = _cachedCultureMap;
            if (cachedCultureMap != null && ReferenceEquals(cachedCultureMap.OriginalCulture, runCulture))
                return cachedCultureMap.SpecificCulture;

            // Unfortunately we cannot use reference comparison here because, for example, new CultureInfo("") 
            // creates an invariant culture which (being a new object) is obviously not the same instance as 
            // CultureInfo.InvariantCulture.
            if (runCulture != CultureInfo.InvariantCulture)
            {
                if (!runCulture.IsNeutralCulture)
                {
                    // It's already a specific culture (neither neutral nor InvariantCulture)
                    specificCulture = runCulture;
                }
                else
                {
                    // Get the culture name. Note that the string expected by CreateSpecificCulture corresponds
                    // to the Name property, not IetfLanguageTag, so that's what we use.
                    var cultureName = runCulture.Name;
                    if (!string.IsNullOrEmpty(cultureName))
                        try
                        {
                            var culture = CultureInfo.CreateSpecificCulture(cultureName);
                            specificCulture = CultureInfo.GetCultureInfoByIetfLanguageTag(culture.IetfLanguageTag);
                        }
                        catch (ArgumentException)
                        {
                            // This exception occurs if the culture name is invalid or has no corresponding specific
                            // culture. we can safely ignore the exception and fall back to TypeConverterHelper.InvariantEnglishUS.
                            specificCulture = TypeConverterHelper.InvariantEnglishUS;
                        }
                }
            }

            // Save the mapping so the next call will be fast if we're given the same runCulture.
            // Again, the reference assignment is atomic so this is thread safe.
            _cachedCultureMap = new CachedCultureMap(runCulture, specificCulture);
        }

        return specificCulture;
    }

    private class CachedCultureMap
    {
        public CachedCultureMap(CultureInfo originalCulture, CultureInfo specificCulture)
        {
            OriginalCulture = originalCulture;
            SpecificCulture = specificCulture;
        }

        public CultureInfo OriginalCulture { get; }

        public CultureInfo SpecificCulture { get; }
    }
}