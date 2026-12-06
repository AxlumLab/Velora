// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public class TouchPoint : IEquatable<TouchPoint>
{
    public TouchPoint(TouchDevice device, Point position, Rect bounds, TouchAction action)
    {
        ArgumentNullException.ThrowIfNull(device);

        TouchDevice = device;
        Position = position;
        Bounds = bounds;
        Action = action;
    }

    public TouchDevice TouchDevice { get; }

    public Point Position { get; }

    public Rect Bounds { get; }

    public Size Size => Bounds.Size;

    public TouchAction Action { get; }


    bool IEquatable<TouchPoint>.Equals(TouchPoint other)
    {
        if (other != null)
            return other.TouchDevice == TouchDevice &&
                   other.Position == Position &&
                   other.Bounds == Bounds &&
                   other.Action == Action;

        return false;
    }
}