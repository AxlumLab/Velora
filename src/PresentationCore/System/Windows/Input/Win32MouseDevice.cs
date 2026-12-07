// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// *NativeMethods

namespace System.Windows.Input;

internal sealed class Win32MouseDevice : MouseDevice
{
    internal Win32MouseDevice(InputManager inputManager)
        : base(inputManager)
    {
    }

    internal override MouseButtonState GetButtonStateFromSystem(MouseButton mouseButton)
    {
#if WPF_XPLAT
        return IsActive ? GetVeloraButtonState(mouseButton) : MouseButtonState.Released;
#else
        MouseButtonState mouseButtonState = MouseButtonState.Released;

        // Security Mitigation: do not give out input state if the device is not active.
        if(IsActive)
        {
            int virtualKeyCode = 0;

            switch( mouseButton )
            {
                case MouseButton.Left:
                    virtualKeyCode = NativeMethods.VK_LBUTTON;
                    break;
                case MouseButton.Right:
                    virtualKeyCode = NativeMethods.VK_RBUTTON;
                    break;
                case MouseButton.Middle:
                    virtualKeyCode = NativeMethods.VK_MBUTTON;
                    break;
                case MouseButton.XButton1:
                    virtualKeyCode = NativeMethods.VK_XBUTTON1;
                    break;
                case MouseButton.XButton2:
                    virtualKeyCode = NativeMethods.VK_XBUTTON2;
                    break;
            }

            mouseButtonState =
 ( UnsafeNativeMethods.GetKeyState(virtualKeyCode) & 0x8000 ) != 0 ? MouseButtonState.Pressed : MouseButtonState.Released;
        }

        return mouseButtonState;
#endif
    }
}