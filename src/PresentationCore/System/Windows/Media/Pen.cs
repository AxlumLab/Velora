// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of Pen.
//              Pen is is the class which describes how to stroke a geometric
//              area.
//
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class Pen : Animatable, DUCE.IResource
{
    public Pen()
    {
    }

    public Pen(Brush brush,
        double thickness)
    {
        Brush = brush;
        Thickness = thickness;
    }

    internal Pen(
        Brush brush,
        double thickness,
        PenLineCap startLineCap,
        PenLineCap endLineCap,
        PenLineCap dashCap,
        PenLineJoin lineJoin,
        double miterLimit,
        DashStyle dashStyle)
    {
        Thickness = thickness;
        StartLineCap = startLineCap;
        EndLineCap = endLineCap;
        DashCap = dashCap;
        LineJoin = lineJoin;
        MiterLimit = miterLimit;

        Brush = brush;
        DashStyle = dashStyle;
    }

    internal bool DoesNotContainGaps
    {
        get
        {
            var style = DashStyle;

            if (style != null)
            {
                var dashes = style.Dashes;

                if (dashes != null && dashes.Count > 0) return false;
            }

            return true;
        }
    }


    private MIL_PEN_CAP GetInternalCapType(PenLineCap cap)
    {
        Debug.Assert((MIL_PEN_CAP)PenLineCap.Flat == MIL_PEN_CAP.MilPenCapFlat);
        Debug.Assert((MIL_PEN_CAP)PenLineCap.Square == MIL_PEN_CAP.MilPenCapSquare);
        Debug.Assert((MIL_PEN_CAP)PenLineCap.Round == MIL_PEN_CAP.MilPenCapRound);
        Debug.Assert((MIL_PEN_CAP)PenLineCap.Triangle == MIL_PEN_CAP.MilPenCapTriangle);

        return (MIL_PEN_CAP)cap;
    }

    private MIL_PEN_JOIN GetInternalJoinType(PenLineJoin join)
    {
        Debug.Assert((MIL_PEN_JOIN)PenLineJoin.Miter == MIL_PEN_JOIN.MilPenJoinMiter);
        Debug.Assert((MIL_PEN_JOIN)PenLineJoin.Bevel == MIL_PEN_JOIN.MilPenJoinBevel);
        Debug.Assert((MIL_PEN_JOIN)PenLineJoin.Round == MIL_PEN_JOIN.MilPenJoinRound);

        return (MIL_PEN_JOIN)join;
    }

    internal unsafe void GetBasicPenData(MIL_PEN_DATA* pData, out double[] dashArray)
    {
        dashArray = null;
        Invariant.Assert(pData != null);
        pData->Thickness = Thickness;
        pData->StartLineCap = GetInternalCapType(StartLineCap);
        pData->EndLineCap = GetInternalCapType(EndLineCap);
        pData->DashCap = GetInternalCapType(DashCap);
        pData->LineJoin = GetInternalJoinType(LineJoin);
        pData->MiterLimit = MiterLimit;

        DashStyle?.GetDashData(pData, out dashArray);
    }

    internal static bool ContributesToBounds(
        Pen pen)
    {
        return pen != null && pen.Brush != null;
    }
}