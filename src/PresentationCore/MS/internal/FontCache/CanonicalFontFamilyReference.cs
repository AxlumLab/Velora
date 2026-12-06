// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//  Description: The CanonicalFontFamilyReference class is the internal representation of a font
//               family reference. "Canonical" in this case means it has a normalized form and
//               the location part (if any) has been resolved to an absolute URI.
//
//               See spec at References.doc
//
//

namespace MS.Internal.FontCache;

internal sealed class CanonicalFontFamilyReference
{
    private CanonicalFontFamilyReference(string escapedFileName, string familyName)
    {
        EscapedFileName = escapedFileName;
        FamilyName = familyName;
    }

    private CanonicalFontFamilyReference(Uri absoluteLocationUri, string familyName)
    {
        LocationUri = absoluteLocationUri;
        FamilyName = familyName;
    }

    public static CanonicalFontFamilyReference Unresolved { get; } = new((Uri)null, string.Empty);

    public string FamilyName { get; }

    public string EscapedFileName { get; }

    public Uri LocationUri { get; }

    public static CanonicalFontFamilyReference Create(Uri baseUri, string normalizedString)
    {
        if (SplitFontFamilyReference(normalizedString, out var locationString, out var escapedFamilyName))
        {
            Uri absoluteUri = null;
            string fileName = null;
            var resolved = false;

            if (locationString == null || Util.IsReferenceToWindowsFonts(locationString))
            {
                // No location (e.g., "#Arial") or file-name-only location (e.g., "arial.ttf#Arial")
                fileName = locationString;
                resolved = true;
            }
            else
            {
                if (Uri.TryCreate(locationString, UriKind.Absolute, out absoluteUri))
                    // Location is an absolute URI. Make sure it's a supported scheme.
                    resolved = Util.IsSupportedSchemeForAbsoluteFontFamilyUri(absoluteUri);
                else if (baseUri != null && Util.IsEnumerableFontUriScheme(baseUri))
                    // Location is relative to the base URI.
                    resolved = Uri.TryCreate(baseUri, locationString, out absoluteUri);
            }

            if (resolved)
            {
                var unescapeFamilyName = Uri.UnescapeDataString(escapedFamilyName);
                if (fileName != null) return new CanonicalFontFamilyReference(fileName, unescapeFamilyName);

                return new CanonicalFontFamilyReference(absoluteUri, unescapeFamilyName);
            }
        }

        return Unresolved;
    }

    public bool Equals(CanonicalFontFamilyReference other)
    {
        return other != null &&
               other.LocationUri == LocationUri &&
               other.EscapedFileName == EscapedFileName &&
               other.FamilyName == FamilyName;
    }

    public override bool Equals(object obj)
    {
        return Equals(obj as CanonicalFontFamilyReference);
    }

    public override int GetHashCode()
    {
        if (LocationUri == null && EscapedFileName == null)
            // Typical case where no location is specified
            return FamilyName.GetHashCode();

        // Either we have a URI or a file name, never both
        var hash = LocationUri != null ? LocationUri.GetHashCode() : EscapedFileName.GetHashCode();

        // Combine the location hash with the family name hash
        hash = HashFn.HashMultiply(hash) + FamilyName.GetHashCode();
        return HashFn.HashScramble(hash);
    }

    private static bool SplitFontFamilyReference(string normalizedString, out string locationString,
        out string escapedFamilyName)
    {
        int familyNameIndex;

        if (normalizedString[0] == '#')
        {
            locationString = null;
            familyNameIndex = 1;
        }
        else
        {
            var i = normalizedString.IndexOf('#');
            locationString = normalizedString[..i];
            familyNameIndex = i + 1;
        }

        if (familyNameIndex < normalizedString.Length)
        {
            escapedFamilyName = normalizedString[familyNameIndex..];
            return true;
        }

        escapedFamilyName = null;
        return false;
    }
}