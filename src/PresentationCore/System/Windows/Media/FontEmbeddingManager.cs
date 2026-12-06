// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media;

public class FontEmbeddingManager
{
    private static readonly UriComparer _uriComparer = new();


    private readonly Dictionary<Uri, Dictionary<ushort, bool>> _collectedGlyphTypefaces;


    public FontEmbeddingManager()
    {
        _collectedGlyphTypefaces = new Dictionary<Uri, Dictionary<ushort, bool>>(_uriComparer);
    }

    [CLSCompliant(false)] public ICollection<Uri> GlyphTypefaceUris => _collectedGlyphTypefaces.Keys;


    public void RecordUsage(GlyphRun glyphRun)
    {
        ArgumentNullException.ThrowIfNull(glyphRun);

        var glyphTypeface = glyphRun.GlyphTypeface.FontUri;

        Dictionary<ushort, bool> glyphSet;

        if (_collectedGlyphTypefaces.ContainsKey(glyphTypeface))
            glyphSet = _collectedGlyphTypefaces[glyphTypeface];
        else
            glyphSet = _collectedGlyphTypefaces[glyphTypeface] = new Dictionary<ushort, bool>();

        foreach (var glyphIndex in glyphRun.GlyphIndices) glyphSet[glyphIndex] = true;
    }

    [CLSCompliant(false)]
    public ICollection<ushort> GetUsedGlyphs(Uri glyphTypeface)
    {
        var glyphsUsed = _collectedGlyphTypefaces[glyphTypeface];
        if (glyphsUsed == null) throw new ArgumentException(SR.GlyphTypefaceNotRecorded, nameof(glyphTypeface));
        return glyphsUsed.Keys;
    }


    private class UriComparer : IEqualityComparer<Uri>
    {
        public bool Equals(Uri x, Uri y)
        {
            // We don't use Uri.Equals because it doesn't compare Fragment parts,
            // and we use Fragment part to store font face index.
            return string.Equals(x.ToString(), y.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(Uri obj)
        {
            return obj.GetHashCode();
        }
    }
}