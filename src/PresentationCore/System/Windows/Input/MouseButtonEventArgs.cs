// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public class MouseButtonEventArgs : MouseEventArgs
{
    public MouseButtonEventArgs(MouseDevice mouse,
        int timestamp,
        MouseButton button) : base(mouse, timestamp)
    {
        MouseButtonUtilities.Validate(button);

        ChangedButton = button;
        ClickCount = 1;
    }

    public MouseButtonEventArgs(MouseDevice mouse,
        int timestamp,
        MouseButton button,
        StylusDevice stylusDevice) : base(mouse, timestamp, stylusDevice)
    {
        MouseButtonUtilities.Validate(button);

        ChangedButton = button;
        ClickCount = 1;
    }

    public MouseButton ChangedButton { get; }

    public MouseButtonState ButtonState
    {
        get
        {
            var state = MouseButtonState.Released;

            switch (ChangedButton)
            {
                case MouseButton.Left:
                    state = MouseDevice.LeftButton;
                    break;

                case MouseButton.Right:
                    state = MouseDevice.RightButton;
                    break;

                case MouseButton.Middle:
                    state = MouseDevice.MiddleButton;
                    break;

                case MouseButton.XButton1:
                    state = MouseDevice.XButton1;
                    break;

                case MouseButton.XButton2:
                    state = MouseDevice.XButton2;
                    break;
            }

            return state;
        }
    }

    public int ClickCount { get; internal set; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (MouseButtonEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}