// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.IO;

namespace MS.Internal.Shaping;

internal struct LayoutOffset
{
    public LayoutOffset(int dx, int dy)
    {
        this.dx = dx;
        this.dy = dy;
    }

    public int dx;
    public int dy;
}

internal enum OpenTypeTags : uint
{
    Null = 0x00000000,

    GSUB = 0x47535542,
    GPOS = 0x47504F53,
    GDEF = 0x47444546,
    BASE = 0x42415345,
    name = 0x6e616D65,
    post = 0x706F7374,
    dflt = 0x64666c74,
    head = 0x68656164,

    //GSUB feature tags
    locl = 0x6c6f636c,
    ccmp = 0x63636d70,
    rlig = 0x726c6967,
    liga = 0x6c696761,
    clig = 0x636c6967,
    pwid = 0x70776964,
    init = 0x696e6974,
    medi = 0x6d656469,
    fina = 0x66696e61,
    isol = 0x69736f6c,
    calt = 0x63616c74,

    //Indic subst
    nukt = 0x6e756b74,
    akhn = 0x616b686e,
    rphf = 0x72706866,
    blwf = 0x626c7766,
    half = 0x68616c66,
    vatu = 0x76617475,
    pres = 0x70726573,
    abvs = 0x61627673,
    blws = 0x626c7773,
    psts = 0x70737473,
    haln = 0x68616c6e,

    //GPOS feature tags
    kern = 0x6b65726e,
    mark = 0x6d61726b,
    mkmk = 0x6d6b6d6b,
    curs = 0x63757273,

    //Indic pos
    abvm = 0x6162766d,
    blwm = 0x626c776d,
    dist = 0x64697374,

    //script tags
    latn = 0x6c61746e
}

[Flags]
internal enum TagInfoFlags : uint
{
    Substitution = 0x01, // does glyph substitution
    Positioning = 0x02, // does glyph positioning
    Both = 0x03, // does both substitution and positioning
    None = 0x00 // neither of them
}

/* Used by commented code below
    internal struct TagInfo
    {
        public uint          Tag;
        public TagInfoFlags  TagFlags;

        public static bool IsNewTag(TagInfo[] Tags, uint Tag)
        {
            for(int i=0; i<Tags.Length; i++)
            {
                if (Tags[i].Tag==Tag) return false;
            }
            return true;
        }

        public static int GetTagIndex(TagInfo[] Tags, uint Tag)
        {
            for(ushort i=0; i<Tags.Length; i++)
            {
                if (Tags[i].Tag==Tag) return i;
            }
            return ushort.MaxValue;
        }
    }
*/

internal class FontTable
{
    public const int InvalidOffset = int.MaxValue;
    public const int NullOffset = 0;

    private readonly byte[] m_data;

    private readonly uint m_length;

    public FontTable(byte[] data)
    {
        m_data = data;
        if (data != null)
            m_length = (uint)data.Length;
        else
            m_length = 0;
    }

    public bool IsPresent => m_data != null;

    public ushort GetUShort(int offset)
    {
        Invariant.Assert(m_data != null);

        if (offset + 1 >= m_length) throw new FileFormatException();
        return (ushort)((m_data[offset] << 8) + m_data[offset + 1]);
    }

    public short GetShort(int offset)
    {
        Invariant.Assert(m_data != null);

        if (offset + 1 >= m_length) throw new FileFormatException();
        return (short)((m_data[offset] << 8) + m_data[offset + 1]);
    }

    public uint GetUInt(int offset)
    {
        Invariant.Assert(m_data != null);

        if (offset + 3 >= m_length) throw new FileFormatException();
        return (uint)((m_data[offset] << 24) + (m_data[offset + 1] << 16) + (m_data[offset + 2] << 8) +
                      m_data[offset + 3]);
    }

    public ushort GetOffset(int offset)
    {
        Invariant.Assert(m_data != null);

        if (offset + 1 >= m_length) throw new FileFormatException();
        return (ushort)((m_data[offset] << 8) + m_data[offset + 1]);
    }
}

internal interface IOpenTypeFont
{
    FontTable GetFontTable(OpenTypeTags TableTag);

    LayoutOffset GetGlyphPointCoord(ushort Glyph, ushort PointIndex);

    byte[] GetTableCache(OpenTypeTags tableTag);

    byte[] AllocateTableCache(OpenTypeTags tableTag, int size);
}

internal enum TextFlowDirection : ushort
{
    LTR,
    RTL,
    TTB,
    BTT
}

internal struct LayoutMetrics
{
    public TextFlowDirection Direction;

    //if DesignEmHeight==0, result requested in design units
    public ushort DesignEmHeight; // font design units per Em

    public ushort PixelsEmWidth; // Em width in pixels
    public ushort PixelsEmHeight; // Em height in pixels

    public LayoutMetrics(TextFlowDirection Direction,
        ushort DesignEmHeight,
        ushort PixelsEmWidth,
        ushort PixelsEmHeight)
    {
        this.Direction = Direction;
        this.DesignEmHeight = DesignEmHeight;
        this.PixelsEmWidth = PixelsEmWidth;
        this.PixelsEmHeight = PixelsEmHeight;
    }
}

internal class Feature
{
    public Feature(
        ushort startIndex,
        ushort length,
        uint tag,
        uint parameter //0 if disabled
    )
    {
        StartIndex = startIndex;
        Length = length;
        Tag = tag;
        Parameter = parameter;
    }

    public uint Tag { get; set; }

    public uint Parameter { get; set; }

    public ushort StartIndex { get; set; }

    public ushort Length { get; set; }
}

internal static unsafe class OpenTypeLayout
{
    internal static TagInfoFlags FindScript(
        IOpenTypeFont Font, // In: Font access interface
        uint ScriptTag // In
    )
    {
        var flags = TagInfoFlags.None;

        try
        {
            var gsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
            if (gsubTable.IsPresent)
            {
                GSUBHeader gsubHeader = new(0);
                if (!gsubHeader.GetScriptList(gsubTable).FindScript(gsubTable, ScriptTag).IsNull)
                    flags |= TagInfoFlags.Substitution;
            }
        }
        catch (FileFormatException)
        {
            return TagInfoFlags.None;
        }

        try
        {
            var gposTable = Font.GetFontTable(OpenTypeTags.GPOS);
            if (gposTable.IsPresent)
            {
                GPOSHeader gposHeader = new(0);
                if (!gposHeader.GetScriptList(gposTable).FindScript(gposTable, ScriptTag).IsNull)
                    flags |= TagInfoFlags.Positioning;
            }
        }
        catch (FileFormatException)
        {
            return TagInfoFlags.None;
        }

        return flags;
    }

    internal static TagInfoFlags FindLangSys(
        IOpenTypeFont Font,
        uint ScriptTag,
        uint LangSysTag
    )
    {
        var flags = TagInfoFlags.None;

        try
        {
            var gsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
            if (gsubTable.IsPresent)
            {
                GSUBHeader gsubHeader = new(0);
                var gsubScript = gsubHeader.GetScriptList(gsubTable).FindScript(gsubTable, ScriptTag);
                if (!gsubScript.IsNull && !gsubScript.FindLangSys(gsubTable, LangSysTag).IsNull)
                    flags |= TagInfoFlags.Substitution;
            }
        }
        catch (FileFormatException)
        {
            return TagInfoFlags.None;
        }

        try
        {
            var gposTable = Font.GetFontTable(OpenTypeTags.GPOS);
            if (gposTable.IsPresent)
            {
                GPOSHeader gposHeader = new(0);
                var gposScript = gposHeader.GetScriptList(gposTable).FindScript(gposTable, ScriptTag);
                if (!gposScript.IsNull && !gposScript.FindLangSys(gposTable, LangSysTag).IsNull)
                    flags |= TagInfoFlags.Positioning;
            }
        }
        catch (FileFormatException)
        {
            return TagInfoFlags.None;
        }

        return flags;
    }

    /* This is unused code, but will be used later so it is just commented out for now.

            internal static OpenTypeLayoutResult GetScriptList (
                IOpenTypeFont       Font,     // In: Font access interface
                out TagInfo[]       Scripts   // Out: Array of scripts supported
                )
            {
                ushort i;
                ushort GposNewTags;

                Scripts=null; // Assignment required, because of out attribute.
                              // This value should be owerwritten later.

                try
                {
                    FontTable GsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
                    FontTable GposTable = Font.GetFontTable(OpenTypeTags.GPOS);

                    GSUBHeader GsubHeader = new GSUBHeader(0);
                    GPOSHeader GposHeader = new GPOSHeader(0);

                    ScriptList GsubScriptList;
                    ScriptList GposScriptList;
                    ushort GsubScriptCount;
                    ushort GposScriptCount;

                    if (GsubTable.IsNotPresent && GposTable.IsNotPresent)
                    {
                        Scripts = Array.Empty<TagInfo>();
                        return OpenTypeLayoutResult.Success;
                    }

                    if (GsubTable.IsPresent)
                    {
                        GsubScriptList  = GsubHeader.GetScriptList(GsubTable);
                        GsubScriptCount = GsubScriptList.GetScriptCount(GsubTable);
                    }
                    else
                    {
                        GsubScriptList = new ScriptList(FontTable.InvalidOffset);
                        GsubScriptCount = 0;
                    }

                    if (GposTable.IsPresent)
                    {
                        GposScriptList  = GposHeader.GetScriptList(GposTable);
                        GposScriptCount = GposScriptList.GetScriptCount(GposTable);
                    }
                    else
                    {
                        GposScriptList = new ScriptList(FontTable.InvalidOffset);
                        GposScriptCount = 0;
                    }

                    //This is true in most cases that there is no new tags in GPOS.
                    //So, we allocate this array then check GPOS for new tags
                    Scripts = new TagInfo[GsubScriptCount];

                    for(i=0; i<GsubScriptCount; i++)
                    {
                        Scripts[i].Tag      = GsubScriptList.GetScriptTag(GsubTable,i);
                        Scripts[i].TagFlags = TagInfoFlags.Substitution;
                    }

                    //Check GPOS for tags that is not in GSUB
                    GposNewTags=0;

                    for(i=0;i<GposScriptCount;i++)
                    {
                        uint GposTag = GsubScriptList.GetScriptTag(GposTable,i);
                        if (TagInfo.IsNewTag(Scripts,GposTag)) GposNewTags++;
                    }

                    //append new tags to ScriptTags if any exists
                    if (GposNewTags>0)
                    {
                        int CurrentScriptIndex=GposScriptCount;

                        //Allocate new array to fit all tags
                        TagInfo[] tmp = Scripts;
                        Scripts = new TagInfo[GsubScriptCount+GposNewTags];
                        Array.Copy(tmp,0,Scripts,0,tmp.Length);

                        for(i=0;i<GposScriptCount;i++)
                        {
                            uint GposTag = GsubScriptList.GetScriptTag(GposTable,i);
                            if (TagInfo.IsNewTag(Scripts,GposTag))
                            {
                                Scripts[CurrentScriptIndex].Tag=GposTag;
                                Scripts[CurrentScriptIndex].TagFlags
                                    = TagInfoFlags.Positioning;
                                ++CurrentScriptIndex;
                            }
                            else
                            {
                                int ScriptIndex = TagInfo.GetTagIndex(Scripts,GposTag);
                                Scripts[ScriptIndex].TagFlags |= TagInfoFlags.Positioning;
                            }
                        }

                        Debug.Assert(CurrentScriptIndex==Scripts.Length);
                    }
                }
                catch (FileFormatException)
                {
                    return OpenTypeLayoutResult.BadFontTable;
                }

                return OpenTypeLayoutResult.Success;
            }


            internal static OpenTypeLayoutResult  GetLangSysList (
                IOpenTypeFont   Font,       // In: Font access interface
                uint            ScriptTag,  // In: Script tag
                out TagInfo[]   LangSystems // Out: Array of LangSystems for Script
                )
            {
                ushort i;
                ushort GposNewTags;

                LangSystems=null; // Assignment required, because of out attribute.
                                  // This value should be owerwritten later.

                try
                {
                    FontTable GsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
                    FontTable GposTable = Font.GetFontTable(OpenTypeTags.GPOS);

                    GSUBHeader GsubHeader = new GSUBHeader(0);
                    GPOSHeader GposHeader = new GPOSHeader(0);

                    ScriptList GsubScriptList;
                    ScriptList GposScriptList;
                    ScriptTable GsubScript;
                    ScriptTable GposScript;
                    ushort GsubLangSysCount;
                    ushort GposLangSysCount;

                    if (GsubTable.IsNotPresent && GposTable.IsNotPresent)
                    {
                        return OpenTypeLayoutResult.ScriptNotFound;
                    }

                    if (GsubTable.IsPresent)
                    {
                        GsubScriptList = GsubHeader.GetScriptList(GsubTable);
                        GsubScript = GsubScriptList.FindScript(GsubTable,ScriptTag);
                    }
                    else
                    {
                        GsubScript = new ScriptTable(FontTable.InvalidOffset);
                    }

                    if (GposTable.IsPresent)
                    {
                        GposScriptList  = GposHeader.GetScriptList(GposTable);
                        GposScript = GposScriptList.FindScript(GposTable,ScriptTag);
                    }
                    else
                    {
                        GposScript = new ScriptTable(FontTable.InvalidOffset);
                    }

                    if (GsubScript.IsNull && GposScript.IsNull)
                    {
                        return OpenTypeLayoutResult.ScriptNotFound;
                    }

                    if (!GsubScript.IsNull)
                    {
                        GsubLangSysCount = GsubScript.GetLangSysCount(GsubTable);
                    }
                    else
                    {
                        GsubLangSysCount = 0;
                    }

                    if (!GposScript.IsNull)
                    {
                        GposLangSysCount = GposScript.GetLangSysCount(GposTable);
                    }
                    else
                    {
                        GposLangSysCount = 0;
                    }

                    //This is true in most cases that there is no new tags in GPOS.
                    //So, we allocate this array then check GPOS for new tags
                    ushort CurrentLangSysIndex;

                    if (GsubScript.IsDefaultLangSysExists(GsubTable))
                    {
                        LangSystems = new TagInfo[GsubLangSysCount+1];
                        LangSystems[0].Tag      = (uint)OpenTypeTags.dflt;
                        LangSystems[0].TagFlags = TagInfoFlags.Substitution;
                        CurrentLangSysIndex = 1;
                    }
                    else
                    {
                        LangSystems = new TagInfo[GsubLangSysCount];
                        CurrentLangSysIndex = 0;
                    }

                    for(i=0; i<GsubLangSysCount; i++)
                    {
                        LangSystems[CurrentLangSysIndex].Tag = GsubScript.GetLangSysTag(GsubTable,i);
                        LangSystems[CurrentLangSysIndex].TagFlags = TagInfoFlags.Substitution;
                        ++CurrentLangSysIndex;
                    }

                    //Check GPOS for tags that is not in GSUB
                    GposNewTags=0;

                    if (!GposScript.IsNull)
                    {
                        if (GposScript.IsDefaultLangSysExists(GposTable) &&
                            TagInfo.IsNewTag(LangSystems,(uint)OpenTypeTags.dflt))
                        {
                            ++GposNewTags;
                        }

                        for(i=0;i<GposLangSysCount;i++)
                        {
                            uint GposTag = GsubScript.GetLangSysTag(GposTable,i);
                            if (TagInfo.IsNewTag(LangSystems,GposTag))
                            {
                                ++GposNewTags;
                            }
                        }
                    }

                    Debug.Assert(CurrentLangSysIndex==LangSystems.Length);

                    //append new tags to ScriptTags if any exists
                    if (GposNewTags>0)
                    {
                        //Allocate new array to fit all tags
                        TagInfo[] tmp = LangSystems;
                        LangSystems = new TagInfo[GsubLangSysCount+GposNewTags];
                        Array.Copy(tmp,0,LangSystems,0,tmp.Length);

                        if (GposScript.IsDefaultLangSysExists(GposTable))
                        {
                            if (TagInfo.IsNewTag(LangSystems,(uint)OpenTypeTags.dflt))
                            {
                                LangSystems[CurrentLangSysIndex].Tag = (uint)OpenTypeTags.dflt;
                                LangSystems[CurrentLangSysIndex].TagFlags = TagInfoFlags.Positioning;
                                ++CurrentLangSysIndex;
                            }
                            else
                            {
                                int LangSysIndex = TagInfo.GetTagIndex(LangSystems,(uint)OpenTypeTags.dflt);
                                LangSystems[LangSysIndex].TagFlags |= TagInfoFlags.Positioning;
                            }
                        }

                        for(i=0;i<GposLangSysCount;i++)
                        {
                            uint GposTag = GposScript.GetLangSysTag(GposTable,i);

                            if (TagInfo.IsNewTag(LangSystems,GposTag))
                            {
                                LangSystems[CurrentLangSysIndex].Tag = GposTag;
                                LangSystems[CurrentLangSysIndex].TagFlags = TagInfoFlags.Positioning;
                                ++CurrentLangSysIndex;
                            }
                            else
                            {
                                int LangSysIndex = TagInfo.GetTagIndex(LangSystems,GposTag);
                                LangSystems[LangSysIndex].TagFlags |= TagInfoFlags.Positioning;
                            }
                        }

                        Debug.Assert(CurrentLangSysIndex==LangSystems.Length);
                    }
                }
                catch (FileFormatException)
                {
                    return OpenTypeLayoutResult.BadFontTable;
                }

                return OpenTypeLayoutResult.Success;
            }


            internal static OpenTypeLayoutResult  GetFeatureList (
                IOpenTypeFont   Font,           // In: Font access interface
                uint            ScriptTag,      // In: Script tag
                uint            LangSysTag,     // In: LangSys tag
                out TagInfo[]   Features        // Out: Array of features
                )
            {
                ushort i;
                ushort GposNewTags;

                Features=null; // Assignment required, because of out attribute.
                               // This value should be owerwritten later.

                try
                {
                    FontTable GsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
                    FontTable GposTable = Font.GetFontTable(OpenTypeTags.GPOS);

                    GSUBHeader GsubHeader = new GSUBHeader(0);
                    GPOSHeader GposHeader = new GPOSHeader(0);

                    ScriptList GsubScriptList;
                    ScriptList GposScriptList;
                    ScriptTable GsubScript;
                    ScriptTable GposScript;
                    LangSysTable GsubLangSys;
                    LangSysTable GposLangSys;
                    ushort GsubFeatureCount;
                    ushort GposFeatureCount;
                    FeatureList GsubFeatureList;
                    FeatureList GposFeatureList;


                    if (GsubTable.IsNotPresent && GposTable.IsNotPresent)
                    {
                        return OpenTypeLayoutResult.ScriptNotFound;
                    }

                    if (GsubTable.IsPresent)
                    {
                        GsubScriptList  = GsubHeader.GetScriptList(GsubTable);
                        GsubScript      = GsubScriptList.FindScript(GsubTable,ScriptTag);
                        GsubLangSys     = GsubScript.FindLangSys(GsubTable,LangSysTag);
                        GsubFeatureList = GsubHeader.GetFeatureList(GsubTable);
                    }
                    else
                    {
                        GsubScript = new ScriptTable(FontTable.InvalidOffset);
                        GsubLangSys = new LangSysTable(FontTable.InvalidOffset);
                        GsubFeatureList = new FeatureList(FontTable.InvalidOffset);
                    }

                    if (GposTable.IsPresent)
                    {
                        GposScriptList  = GposHeader.GetScriptList(GposTable);
                        GposScript      = GposScriptList.FindScript(GposTable,ScriptTag);
                        GposLangSys     = GposScript.FindLangSys(GposTable,LangSysTag);
                        GposFeatureList = GposHeader.GetFeatureList(GposTable);
                    }
                    else
                    {
                        GposScript = new ScriptTable(FontTable.InvalidOffset);
                        GposLangSys = new LangSysTable(FontTable.InvalidOffset);
                        GposFeatureList = new FeatureList(FontTable.InvalidOffset);
                    }

                    if (GsubScript.IsNull && GposScript.IsNull)
                    {
                        return OpenTypeLayoutResult.ScriptNotFound;
                    }

                    if (GsubLangSys.IsNull && GposLangSys.IsNull)
                    {
                        return OpenTypeLayoutResult.LangSysNotFound;
                    }

                    if (!GsubLangSys.IsNull)
                    {
                        GsubFeatureCount = GsubLangSys.FeatureCount(GsubTable);
                    }
                    else
                    {
                        GsubFeatureCount = 0;
                    }

                    if (!GposLangSys.IsNull)
                    {
                        GposFeatureCount = GposLangSys.FeatureCount(GposTable);
                    }
                    else
                    {
                        GposFeatureCount = 0;
                    }

                    Features = new TagInfo[GsubFeatureCount];
                    int CurrentFeatureIndex = 0;

                    for(i=0; i<GsubFeatureCount; i++)
                    {
                        ushort FeatureIndex = GsubLangSys.GetFeatureIndex(GsubTable,i);
                        Features[CurrentFeatureIndex].Tag = GsubFeatureList.FeatureTag(GsubTable,FeatureIndex);
                        Features[CurrentFeatureIndex].TagFlags = TagInfoFlags.Substitution;
                        ++CurrentFeatureIndex;
                    }

                    Debug.Assert(CurrentFeatureIndex==Features.Length);

                    //Check GPOS for tags that is not in GSUB
                    GposNewTags=0;
                    if (!GposLangSys.IsNull)
                    {
                        for(i=0;i<GposFeatureCount;i++)
                        {
                            ushort FeatureIndex = GposLangSys.GetFeatureIndex(GposTable,i);
                            uint GposTag = GposFeatureList.FeatureTag(GposTable,FeatureIndex);
                            if (TagInfo.IsNewTag(Features,GposTag))
                            {
                                ++GposNewTags;
                            }
                        }
                    }

                    //append new tags to ScriptTags if any exists
                    if (GposNewTags>0)
                    {
                        //Allocate new array to fit all tags
                        TagInfo[] tmp = Features;
                        Features = new TagInfo[GsubFeatureCount+GposNewTags];
                        Array.Copy(tmp,0,Features,0,tmp.Length);

                        for(i=0;i<GposFeatureCount;i++)
                        {
                            ushort FeatureIndex = GposLangSys.GetFeatureIndex(GposTable,i);
                            uint GposTag = GposFeatureList.FeatureTag(GposTable,FeatureIndex);

                            if (TagInfo.IsNewTag(Features,GposTag))
                            {
                                Features[CurrentFeatureIndex].Tag = GposTag;
                                Features[CurrentFeatureIndex].TagFlags = TagInfoFlags.Positioning;
                                ++CurrentFeatureIndex;
                            }
                            else
                            {
                                int Index = TagInfo.GetTagIndex(Features,GposTag);
                                Features[Index].TagFlags |= TagInfoFlags.Positioning;
                            }
                        }

                        Debug.Assert(CurrentFeatureIndex==Features.Length);
                    }


                }
                catch (FileFormatException)
                {
                    return OpenTypeLayoutResult.BadFontTable;
                }

                return OpenTypeLayoutResult.Success;
            }
    */

    internal static OpenTypeLayoutResult SubstituteGlyphs(
        IOpenTypeFont Font, // In: Font access interface
        OpenTypeLayoutWorkspace workspace, // In: Workspace for layout engine
        uint ScriptTag, // In: Script tag
        uint LangSysTag, // In: LangSys tag
        Feature[] FeatureSet, // In: List of features to apply
        int featureCount, // In: Actual number of features in FeatureSet
        int featureSetOffset,
        int CharCount, // In: Characters count (i.e. Charmap.Length);
        UshortList Charmap, // In/out: Char to glyph mapping
        GlyphInfoList Glyphs // In/out: List of GlyphInfo structs
    )
    {
        try
        {
            var GsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
            if (!GsubTable.IsPresent) return OpenTypeLayoutResult.ScriptNotFound;

            GSUBHeader GsubHeader = new(0);
            var ScriptList = GsubHeader.GetScriptList(GsubTable);

            var Script = ScriptList.FindScript(GsubTable, ScriptTag);
            if (Script.IsNull) return OpenTypeLayoutResult.ScriptNotFound;

            var LangSys = Script.FindLangSys(GsubTable, LangSysTag);
            if (LangSys.IsNull) return OpenTypeLayoutResult.LangSysNotFound;

            var FeatureList = GsubHeader.GetFeatureList(GsubTable);
            var LookupList = GsubHeader.GetLookupList(GsubTable);

            LayoutEngine.ApplyFeatures(
                Font,
                workspace,
                OpenTypeTags.GSUB,
                GsubTable,
                new LayoutMetrics(), //it is not needed for substitution
                LangSys,
                FeatureList,
                LookupList,
                FeatureSet,
                featureCount,
                featureSetOffset,
                CharCount,
                Charmap,
                Glyphs,
                null,
                null
            );
        }
        catch (FileFormatException)
        {
            return OpenTypeLayoutResult.BadFontTable;
        }

        return OpenTypeLayoutResult.Success;
    }

    internal static OpenTypeLayoutResult PositionGlyphs(
        IOpenTypeFont Font,
        OpenTypeLayoutWorkspace workspace,
        uint ScriptTag,
        uint LangSysTag,
        LayoutMetrics Metrics,
        Feature[] FeatureSet,
        int featureCount,
        int featureSetOffset,
        int CharCount,
        UshortList Charmap,
        GlyphInfoList Glyphs,
        int* Advances,
        LayoutOffset* Offsets
    )
    {
        try
        {
            var GposTable = Font.GetFontTable(OpenTypeTags.GPOS);
            if (!GposTable.IsPresent) return OpenTypeLayoutResult.ScriptNotFound;

            GPOSHeader GposHeader = new(0);
            var ScriptList = GposHeader.GetScriptList(GposTable);

            var Script = ScriptList.FindScript(GposTable, ScriptTag);
            if (Script.IsNull) return OpenTypeLayoutResult.ScriptNotFound;

            var LangSys = Script.FindLangSys(GposTable, LangSysTag);
            if (LangSys.IsNull) return OpenTypeLayoutResult.LangSysNotFound;

            var FeatureList = GposHeader.GetFeatureList(GposTable);
            var LookupList = GposHeader.GetLookupList(GposTable);

            LayoutEngine.ApplyFeatures(
                Font,
                workspace,
                OpenTypeTags.GPOS,
                GposTable,
                Metrics,
                LangSys,
                FeatureList,
                LookupList,
                FeatureSet,
                featureCount,
                featureSetOffset,
                CharCount,
                Charmap,
                Glyphs,
                Advances,
                Offsets
            );
        }
        catch (FileFormatException)
        {
            return OpenTypeLayoutResult.BadFontTable;
        }

        return OpenTypeLayoutResult.Success;
    }


    internal static OpenTypeLayoutResult CreateLayoutCache(
        IOpenTypeFont font, // In: Font access interface
        int maxCacheSize // In: Maximum cache size allowed
    )
    {
        OpenTypeLayoutCache.CreateCache(font, maxCacheSize);

        return OpenTypeLayoutResult.Success;
    }

    internal static OpenTypeLayoutResult GetComplexLanguageList(
        IOpenTypeFont Font, //In: Font access interface
        uint[] featureList, //In: Feature to look in
        uint[] glyphBits,
        ushort minGlyphId,
        ushort maxGlyphId,
        out WritingSystem[] complexLanguages
        // Out: List of script/langauge pair
        //      that are not optimizable
    )
    {
        try
        {
            WritingSystem[] gsubComplexLanguages = null;
            WritingSystem[] gposComplexLanguages = null;
            var gsubComplexLanguagesCount = 0;
            var gposComplexLanguagesCount = 0;

            var GsubTable = Font.GetFontTable(OpenTypeTags.GSUB);
            var GposTable = Font.GetFontTable(OpenTypeTags.GPOS);

            if (GsubTable.IsPresent)
                LayoutEngine.GetComplexLanguageList(
                    OpenTypeTags.GSUB,
                    GsubTable,
                    featureList,
                    glyphBits,
                    minGlyphId,
                    maxGlyphId,
                    out gsubComplexLanguages,
                    out gsubComplexLanguagesCount
                );

            if (GposTable.IsPresent)
                LayoutEngine.GetComplexLanguageList(
                    OpenTypeTags.GPOS,
                    GposTable,
                    featureList,
                    glyphBits,
                    minGlyphId,
                    maxGlyphId,
                    out gposComplexLanguages,
                    out gposComplexLanguagesCount
                );

            if (gsubComplexLanguages == null && gposComplexLanguages == null)
            {
                complexLanguages = null;
                return OpenTypeLayoutResult.Success;
            }

            // Both tables have complex scrips, merge results

            // Count gpos unique Languages
            // and pack them at the same time
            // so we do not research them again.
            int gposNewLanguages = 0, i, j;

            for (i = 0; i < gposComplexLanguagesCount; i++)
            {
                var foundInGsub = false;

                for (j = 0; j < gsubComplexLanguagesCount; j++)
                {
                    if (gsubComplexLanguages[j].scriptTag == gposComplexLanguages[i].scriptTag &&
                        gsubComplexLanguages[j].langSysTag == gposComplexLanguages[i].langSysTag
                       )
                    {
                        foundInGsub = true;
                        break;
                    }

                    ;
                }

                if (!foundInGsub)
                {
                    if (gposNewLanguages < i) gposComplexLanguages[gposNewLanguages] = gposComplexLanguages[i];

                    gposNewLanguages++;
                }
            }

            //realloc array for merged results, merge both arrays
            complexLanguages = new WritingSystem[gsubComplexLanguagesCount + gposNewLanguages];

            for (i = 0; i < gsubComplexLanguagesCount; i++) complexLanguages[i] = gsubComplexLanguages[i];

            for (i = 0; i < gposNewLanguages; i++)
                complexLanguages[gsubComplexLanguagesCount + i] = gposComplexLanguages[i];

            return OpenTypeLayoutResult.Success;
        }
        catch (FileFormatException)
        {
            complexLanguages = null;
            return OpenTypeLayoutResult.BadFontTable;
        }
    }
}

internal struct WritingSystem
{
    internal uint scriptTag;
    internal uint langSysTag;
}

internal enum OpenTypeLayoutResult
{
    Success,
    InvalidParameter,
    TableNotFound,
    ScriptNotFound,
    LangSysNotFound,
    BadFontTable,
    UnderConstruction
}

internal class OpenTypeLayoutWorkspace
{
    //lookup usage flags access
    private const byte AggregatedFlagMask = 0x01;
    private const byte RequiredFeatureFlagMask = 0x02;
    private const int FeatureFlagsStartBit = 2;

    // Define cache which lookup is enabled by which feature.
    // Buffer grows with number of features applied
    private int _bytesPerLookup;

    // Array of cache pointers, per glyph
    private byte[] _lookupUsageFlags;

    // Pointer to the table cache

    internal OpenTypeLayoutWorkspace()
    {
        _bytesPerLookup = 0;
        _lookupUsageFlags = null;
        CachePointers = null;
    }

    public ushort[] CachePointers { get; private set; }

    public byte[] TableCacheData { get; set; }

    internal OpenTypeLayoutResult Init(
        IOpenTypeFont font,
        OpenTypeTags tableTag,
        uint scriptTag,
        uint langSysTag
    )
    {
        // Currently all buffers are per call,
        // no need to do anything.
        return OpenTypeLayoutResult.Success;
    }

    public void InitLookupUsageFlags(int lookupCount, int featureCount)
    {
        _bytesPerLookup = (featureCount + FeatureFlagsStartBit + 7) >> 3;

        var requiredLookupUsageArraySize = lookupCount * _bytesPerLookup;

        if (_lookupUsageFlags == null ||
            _lookupUsageFlags.Length < requiredLookupUsageArraySize)
            _lookupUsageFlags = new byte[requiredLookupUsageArraySize];

        Array.Clear(_lookupUsageFlags, 0, requiredLookupUsageArraySize);
    }

    public bool IsAggregatedFlagSet(int lookupIndex)
    {
        return (_lookupUsageFlags[lookupIndex * _bytesPerLookup] & AggregatedFlagMask) != 0;
    }

    public bool IsFeatureFlagSet(int lookupIndex, int featureIndex)
    {
        var flagIndex = featureIndex + FeatureFlagsStartBit;
        var flagByte = lookupIndex * _bytesPerLookup + (flagIndex >> 3);
        var flagMask = (byte)(1 << (flagIndex % 8));

        return (_lookupUsageFlags[flagByte] & flagMask) != 0;
    }

    public bool IsRequiredFeatureFlagSet(int lookupIndex)
    {
        return (_lookupUsageFlags[lookupIndex * _bytesPerLookup] & RequiredFeatureFlagMask) != 0;
    }

    public void SetFeatureFlag(int lookupIndex, int featureIndex)
    {
        var startLookupByte = lookupIndex * _bytesPerLookup;
        var flagIndex = featureIndex + FeatureFlagsStartBit;
        var flagByte = startLookupByte + (flagIndex >> 3);
        var flagMask = (byte)(1 << (flagIndex % 8));

        if (flagByte >= _lookupUsageFlags.Length)
            //This should be invalid font. Lookup associated with the feature is not in lookup array.
            throw new FileFormatException();

        _lookupUsageFlags[flagByte] |= flagMask;

        // Also set agregated usage flag
        _lookupUsageFlags[startLookupByte] |= AggregatedFlagMask;
    }

    public void SetRequiredFeatureFlag(int lookupIndex)
    {
        var flagByte = lookupIndex * _bytesPerLookup;

        if (flagByte >= _lookupUsageFlags.Length)
            //This should be invalid font. Lookup associated with the feature is not in lookup array.
            throw new FileFormatException();

        //set RequiredFeature and aggregated flag at the same time
        _lookupUsageFlags[flagByte] |= AggregatedFlagMask | RequiredFeatureFlagMask;
    }


    public void AllocateCachePointers(int glyphRunLength)
    {
        if (CachePointers != null && CachePointers.Length >= glyphRunLength) return;

        CachePointers = new ushort[glyphRunLength];
    }

    public void UpdateCachePointers(
        int oldLength,
        int newLength,
        int firstGlyphChanged,
        int afterLastGlyphChanged
    )
    {
        if (oldLength != newLength)
        {
            var oldAfterLastGlyphChanged = afterLastGlyphChanged - (newLength - oldLength);

            if (CachePointers.Length < newLength)
            {
                var tmp = new ushort[newLength];

                Array.Copy(CachePointers, tmp, firstGlyphChanged);
                Array.Copy(CachePointers, oldAfterLastGlyphChanged, tmp, afterLastGlyphChanged,
                    oldLength - oldAfterLastGlyphChanged);

                CachePointers = tmp;
            }
            else
            {
                Array.Copy(CachePointers, oldAfterLastGlyphChanged, CachePointers, afterLastGlyphChanged,
                    oldLength - oldAfterLastGlyphChanged);
            }
        }
    }
}