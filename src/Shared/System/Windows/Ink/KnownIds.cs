// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Reflection;
using MS.Internal.Ink.InkSerializedFormat;

namespace System.Windows.Ink;

public static class DrawingAttributeIds
{
    public static readonly Guid Color = KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.ColorRef];

    public static readonly Guid StylusTip = new(0x3526c731, 0xee79, 0x4988, 0xb9, 0x3e, 0x70, 0xd9, 0x2f, 0x89, 0x7,
        0xed);

    public static readonly Guid StylusTipTransform =
        new(0x4b63bc16, 0x7bc4, 0x4fd2, 0x95, 0xda, 0xac, 0xff, 0x47, 0x75, 0x73, 0x2d);

    public static readonly Guid StylusHeight =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.StylusHeight];

    public static readonly Guid StylusWidth =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.StylusWidth];

    public static readonly Guid DrawingFlags =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.DrawingFlags];

    public static readonly Guid IsHighlighter =
        new(0xce305e1a, 0xe08, 0x45e3, 0x8c, 0xdc, 0xe4, 0xb, 0xb4, 0x50, 0x6f, 0x21);
}

internal static class KnownIds
{
    internal static readonly Guid X = KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.X];
    internal static readonly Guid Y = KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.Y];
    internal static readonly Guid Z = KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.Z];

    internal static readonly Guid PacketStatus =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.PacketStatus];

    internal static readonly Guid TimerTick =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.TimerTick];

    internal static readonly Guid SerialNumber =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.SerialNumber];

    internal static readonly Guid NormalPressure =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.NormalPressure];

    internal static readonly Guid TangentPressure =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.TangentPressure];

    internal static readonly Guid ButtonPressure =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.ButtonPressure];

    internal static readonly Guid XTiltOrientation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.XTiltOrientation];

    internal static readonly Guid YTiltOrientation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.YTiltOrientation];

    internal static readonly Guid AzimuthOrientation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.AzimuthOrientation];

    internal static readonly Guid AltitudeOrientation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.AltitudeOrientation];

    internal static readonly Guid TwistOrientation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.TwistOrientation];

    internal static readonly Guid PitchRotation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.PitchRotation];

    internal static readonly Guid RollRotation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.RollRotation];

    internal static readonly Guid YawRotation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.YawRotation];

    internal static readonly Guid
        Color = KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.ColorRef];

    internal static readonly Guid DrawingFlags =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.DrawingFlags];

    internal static readonly Guid CursorId =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.CursorId];

    internal static readonly Guid WordAlternates =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.WordAlternates];

    internal static readonly Guid CharacterAlternates =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.CharAlternates];

    internal static readonly Guid InkMetrics =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.InkMetrics];

    internal static readonly Guid GuideStructure =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.GuideStructure];

    internal static readonly Guid Timestamp =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.Timestamp];

    internal static readonly Guid Language =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.Language];

    internal static readonly Guid Transparency =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.Transparency];

    internal static readonly Guid CurveFittingError =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.CurveFittingError];

    internal static readonly Guid RecognizedLattice =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.RecoLattice];

    internal static readonly Guid CursorDown =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.CursorDown];

    internal static readonly Guid SecondaryTipSwitch =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.SecondaryTipSwitch];

    internal static readonly Guid TabletPick =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.TabletPick];

    internal static readonly Guid BarrelDown =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.BarrelDown];

    internal static readonly Guid RasterOperation =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.RasterOperation];

    internal static readonly Guid StylusHeight =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.StylusHeight];

    internal static readonly Guid StylusWidth =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.StylusWidth];

    internal static readonly Guid Highlighter =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.Highlighter];

    internal static readonly Guid InkProperties =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.InkProperties];

    internal static readonly Guid InkStyleBold =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.InkStyleBold];

    internal static readonly Guid InkStyleItalics =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.InkStyleItalics];

    internal static readonly Guid StrokeTimestamp =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.StrokeTimestamp];

    internal static readonly Guid StrokeTimeId =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.StrokeTimeId];

    internal static readonly Guid StylusTip = new(0x3526c731, 0xee79, 0x4988, 0xb9, 0x3e, 0x70, 0xd9, 0x2f, 0x89, 0x7,
        0xed);

    internal static readonly Guid StylusTipTransform =
        new(0x4b63bc16, 0x7bc4, 0x4fd2, 0x95, 0xda, 0xac, 0xff, 0x47, 0x75, 0x73, 0x2d);


    internal static readonly Guid IsHighlighter =
        new(0xce305e1a, 0xe08, 0x45e3, 0x8c, 0xdc, 0xe4, 0xb, 0xb4, 0x50, 0x6f, 0x21);

    //        /// <summary>
    //        /// Guid used for identifying the fill-brush for rendering a stroke.
    //        /// </summary>
    //        public static readonly Guid FillBrush              = new Guid(0x9a547c5c, 0x1fff, 0x4987, 0x8a, 0xb6, 0xbe, 0xed, 0x75, 0xde, 0xa, 0x1d);
    //
    //        /// <summary>
    //        /// Guid used for identifying the pen used for rendering a stroke's outline.
    //        /// </summary>
    //        public static readonly Guid OutlinePen             = new Guid(0x9967aea6, 0x3980, 0x4337, 0xb7, 0xc6, 0x34, 0xa, 0x33, 0x98, 0x8e, 0x6b);
    //
    //        /// <summary>
    //        /// Guid used for identifying the blend mode used for rendering a stroke (similar to ROP in v1).
    //        /// </summary>
    //        public static readonly Guid BlendMode              = new Guid(0xd6993943, 0x7a84, 0x4a80, 0x84, 0x68, 0xa8, 0x3c, 0xca, 0x65, 0xb0, 0x5);
    //
    //        /// <summary>
    //        /// Guid used for identifying StylusShape object
    //        /// </summary>
    //        public static readonly Guid StylusShape = new Guid(0xf998e7f8, 0x7cdb, 0x4c0e, 0xb2, 0xe2, 0x63, 0x2b, 0xca, 0x21, 0x2a, 0x7b);


    internal static readonly Guid PenStyle =
        KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.PenStyle];

    internal static readonly Guid PenTip = KnownIdCache.OriginalISFIdTable[(int)KnownIdCache.OriginalISFIdIndex.PenTip];

    internal static readonly Guid InkCustomStrokes =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.InkCustomStrokes];

    internal static readonly Guid InkStrokeLattice =
        KnownIdCache.TabletInternalIdTable[(int)KnownIdCache.TabletInternalIdIndex.InkStrokeLattice];

#if UNDO_ENABLED
    internal static readonly Guid UndoEventArgsHandled =
 new Guid(0x53bf717, 0xdbe7, 0x4e52, 0x80, 0x5e, 0x64, 0x90, 0x61, 0x38, 0xfa, 0xad);
#endif

    private static MemberInfo[] PublicMemberInfo;

    internal static string ConvertToString(Guid id)
    {
        if (null == PublicMemberInfo)
            PublicMemberInfo = typeof(KnownIds).FindMembers(MemberTypes.Field,
                BindingFlags.Static |
                BindingFlags.GetField |
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.Default,
                null, null);
        foreach (var info in PublicMemberInfo)
            if (id == (Guid)typeof(KnownIds).InvokeMember(info.Name,
                    BindingFlags.Static |
                    BindingFlags.GetField |
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.Default,
                    null, null, [],
                    CultureInfo.InvariantCulture))
                return info.Name;

        return id.ToString();
    }
}