// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Client-side wrapper for text range.
//
//  
//

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Text;

// The TextPatternRange class comes after the following enums related to text patterns and ranges.

// NOTE: the values match those returned from ITextFont::GetAnimation.
[ComVisible(true)]
[Guid("B6C08F15-AA5E-4754-9E4C-AA279D3F36D4")]
#if INTERNAL_COMPILE
internal enum AnimationStyle
#else
public enum AnimationStyle
#endif
{
    None = 0,
    LasVegasLights = 1,
    BlinkingBackground = 2,
    SparkleText = 3,
    MarchingBlackAnts = 4,
    MarchingRedAnts = 5,
    Shimmer = 6,
    Other = -1
}

[ComVisible(true)]
[Guid("814FAC6C-F8DE-4682-AF5F-37C4F720990C")]
#if INTERNAL_COMPILE
internal enum BulletStyle
#else
public enum BulletStyle
#endif
{
    None = 0,
    HollowRoundBullet = 1,
    FilledRoundBullet = 2,
    HollowSquareBullet = 3,
    FilledSquareBullet = 4,
    DashBullet = 5,
    Other = -1
}

[ComVisible(true)]
[Guid("4E33C74B-7848-4f1e-B819-A0D866C2EA1F")]
#if INTERNAL_COMPILE
internal enum CapStyle
#else
public enum CapStyle
#endif
{
    None = 0,
    SmallCap = 1,
    AllCap = 2,
    AllPetiteCaps = 3,
    PetiteCaps = 4,
    Unicase = 5,
    Titling = 6,
    Other = -1
}

[Flags]
[ComVisible(true)]
[Guid("2E22CC6B-7C34-4002-91AA-E103A09D1027")]
#if INTERNAL_COMPILE
internal enum FlowDirections
#else
public enum FlowDirections
#endif
{
    Default = 0,
    RightToLeft = 1,
    BottomToTop = 2,
    Vertical = 4
}

// Note: the values match those returned from ITextPara::GetAlignment
[ComVisible(true)]
[Guid("1FBE7021-A1E4-4e9b-BE94-2C7DFA59D5DD")]
#if INTERNAL_COMPILE
internal enum HorizontalTextAlignment
#else
public enum HorizontalTextAlignment
#endif
{
    Left = 0,
    Centered = 1,
    Right = 2,
    Justified = 3
}

[Flags]
[ComVisible(true)]
[Guid("1F57B37D-CB59-43f4-95E0-7C9E40DB427E")]
#if INTERNAL_COMPILE
internal enum OutlineStyles
#else
public enum OutlineStyles
#endif
{
    None = 0,
    Outline = 1,
    Shadow = 2,
    Engraved = 4,
    Embossed = 8
}

[ComVisible(true)]
[Guid("62242CAC-9CD0-4364-813D-4F0A36DD842D")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum TextPatternRangeEndpoint
#else
public enum TextPatternRangeEndpoint
#endif
{
    Start = 0,
    End = 1
}

[ComVisible(true)]
[Guid("A044E5C8-FC20-4747-8CC8-1487F9CBB680")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum TextUnit
#else
public enum TextUnit
#endif
{
    // if you add a unit less than Character or greater than Document
    // then you need to update ValidateUnitArgument.

    Character = 0,
    Format = 1,
    Word = 2,
    Line = 3,
    Paragraph = 4,
    Page = 5,
    Document = 6
}

// Note: the values match those returned by ITextFont::GetUnderline
[ComVisible(true)]
[Guid("909D8633-2941-428e-A549-C752E2FC078C")]
#if INTERNAL_COMPILE
internal enum TextDecorationLineStyle
#else
public enum TextDecorationLineStyle
#endif
{
    None = 0,
    Single = 1,
    WordsOnly = 2,
    Double = 3,
    Dot = 4,
    Dash = 5,
    DashDot = 6,
    DashDotDot = 7,
    Wavy = 8,
    ThickSingle = 9,
    DoubleWavy = 11,
    ThickWavy = 12,
    LongDash = 13,
    ThickDash = 14,
    ThickDashDot = 15,
    ThickDashDotDot = 16,
    ThickDot = 17,
    ThickLongDash = 18,
    Other = -1
}