// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;

namespace MS.Internal.Ink;

internal readonly struct StrokeNodeData
{
    private static readonly StrokeNodeData s_empty = new();


    internal static ref readonly StrokeNodeData Empty => ref s_empty;

    internal StrokeNodeData(Point position)
    {
        Position = position;
        PressureFactor = 1;
    }

    internal StrokeNodeData(Point position, float pressure)
    {
        Debug.Assert(DoubleUtil.GreaterThan(pressure, 0d));

        Position = position;
        PressureFactor = pressure;
    }

    internal bool IsEmpty
    {
        get
        {
            Debug.Assert(DoubleUtil.AreClose(0, s_empty.PressureFactor));
            return DoubleUtil.AreClose(PressureFactor, s_empty.PressureFactor);
        }
    }

    internal Point Position { get; }

    internal float PressureFactor { get; }
}