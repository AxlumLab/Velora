// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: This file contains the static class DashStyles.
//              DashStyles contains well known DashStyles implementations.
//
//

namespace System.Windows.Media;

public static class DashStyles
{
    private static DashStyle _solid;
    private static DashStyle _dash;
    private static DashStyle _dot;
    private static DashStyle _dashDot;
    private static DashStyle _dashDotDot;

    public static DashStyle Solid
    {
        get
        {
            if (_solid == null)
            {
                DashStyle solid = new();
                solid.Freeze();
                _solid = solid;
            }

            return _solid;
        }
    }

    public static DashStyle Dash
    {
        get
        {
            if (_dash == null)
            {
                DashStyle style = new(new double[] { 2, 2 }, 1);
                style.Freeze();
                _dash = style;
            }

            return _dash;
        }
    }

    public static DashStyle Dot
    {
        get
        {
            if (_dot == null)
            {
                DashStyle style = new(new double[] { 0, 2 }, 0);
                style.Freeze();
                _dot = style;
            }

            return _dot;
        }
    }

    public static DashStyle DashDot
    {
        get
        {
            if (_dashDot == null)
            {
                DashStyle style = new(new double[] { 2, 2, 0, 2 }, 1);
                style.Freeze();
                _dashDot = style;
            }

            return _dashDot;
        }
    }

    public static DashStyle DashDotDot
    {
        get
        {
            if (_dashDotDot == null)
            {
                DashStyle style = new(new double[] { 2, 2, 0, 2, 0, 2 }, 1);
                style.Freeze();
                _dashDotDot = style;
            }

            return _dashDotDot;
        }
    }
}