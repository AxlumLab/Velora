// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: GlyphInfoList class

namespace MS.Internal.Shaping;

internal class GlyphInfoList
{
    internal GlyphInfoList(int capacity, int leap, bool justify)
    {
        Glyphs = new UshortList(capacity, leap);
        GlyphFlags = new UshortList(capacity, leap);
        FirstChars = new UshortList(capacity, leap);
        LigatureCounts = new UshortList(capacity, leap);
    }

    public int Length => Glyphs.Length;

    internal int Offset => Glyphs.Offset;

    public UshortList Glyphs { get; }

    public UshortList GlyphFlags { get; }

    public UshortList FirstChars { get; }

    public UshortList LigatureCounts { get; }

    [Conditional("DEBUG")]
    internal void ValidateLength(int cch)
    {
        Debug.Assert(Glyphs.Offset + Glyphs.Length == cch, "Invalid glyph length!");
    }

    public void SetRange(int index, int length)
    {
        Glyphs.SetRange(index, length);
        GlyphFlags.SetRange(index, length);
        FirstChars.SetRange(index, length);
        LigatureCounts.SetRange(index, length);
    }

    public void SetLength(int length)
    {
        Glyphs.Length = length;
        GlyphFlags.Length = length;
        FirstChars.Length = length;
        LigatureCounts.Length = length;
    }

    public void Insert(int index, int Count)
    {
        Glyphs.Insert(index, Count);
        GlyphFlags.Insert(index, Count);
        FirstChars.Insert(index, Count);
        LigatureCounts.Insert(index, Count);
    }

    public void Remove(int index, int Count)
    {
        Glyphs.Remove(index, Count);
        GlyphFlags.Remove(index, Count);
        FirstChars.Remove(index, Count);
        LigatureCounts.Remove(index, Count);
    }
}

[Flags]
internal enum GlyphFlags : ushort
{
    /**** [Bit 0-7 OpenType flags] ****/

    // Value 0-4 used. Value 5 - 15 Reserved
    Unassigned = 0x0000,
    Base = 0x0001,
    Ligature = 0x0002,
    Mark = 0x0003,
    Component = 0x0004,
    Unresolved = 0x0007,
    GlyphTypeMask = 0x0007,

    // Bit 4-5 used. Bit 7 Reserved
    Substituted = 0x0010,
    Positioned = 0x0020,
    NotChanged = 0x0000,

    // reserved for OTLS internal use
    // inside one call
    CursiveConnected = 0x0040,

    //bit 7 - reserved

    /**** [Bit 8-15 Avalon flags] ****/

    ClusterStart = 0x0100, // First glyph of cluster
    Diacritic = 0x0200, // Diacritic
    ZeroWidth = 0x0400, // Blank, ZWJ, ZWNJ etc, with no width
    Missing = 0x0800, // Missing glyph
    InvalidBase = 0x1000 // Glyph of U+25cc indicating invalid base glyph
}