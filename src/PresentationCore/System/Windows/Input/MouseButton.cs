// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

public enum MouseButton
{
    Left,

    Middle,

    Right,

    XButton1,

    XButton2
}

internal sealed class MouseButtonUtilities
{
    private MouseButtonUtilities()
    {
    }

    internal static void Validate(MouseButton button)
    {
        switch (button)
        {
            case MouseButton.Left:
            case MouseButton.Middle:
            case MouseButton.Right:
            case MouseButton.XButton1:
            case MouseButton.XButton2:
                break;
            default:
                throw new InvalidEnumArgumentException("button", (int)button, typeof(MouseButton));
        }
    }
}