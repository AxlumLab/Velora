// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
using Wpf.Platform.Input;
#endif

// VK translation.

namespace System.Windows.Input;

internal sealed class Win32KeyboardDevice : KeyboardDevice
{
    internal Win32KeyboardDevice(InputManager inputManager)
        : base(inputManager)
    {
    }

    protected override KeyStates GetKeyStatesFromSystem(Key key)
    {
        var keyStates = KeyStates.None;

#if WPF_XPLAT
        if (_xplatDownKeys.Contains(key))
            keyStates |= KeyStates.Down;
        else if ((_xplatModifiers & KeyModifiers.Shift) != 0 && (key == Key.LeftShift || key == Key.RightShift))
            keyStates |= KeyStates.Down;
        else if ((_xplatModifiers & KeyModifiers.Control) != 0 && (key == Key.LeftCtrl || key == Key.RightCtrl))
            keyStates |= KeyStates.Down;
        else if ((_xplatModifiers & KeyModifiers.Alt) != 0 && (key == Key.LeftAlt || key == Key.RightAlt))
            keyStates |= KeyStates.Down;
        else if ((_xplatModifiers & KeyModifiers.Super) != 0 && (key == Key.LWin || key == Key.RWin))
            keyStates |= KeyStates.Down;
#else
        int virtualKeyCode = KeyInterop.VirtualKeyFromKey(key);
        int nativeKeyState = UnsafeNativeMethods.GetKeyState(virtualKeyCode);

        if ((nativeKeyState & 0x00008000) == 0x00008000)
            keyStates |= KeyStates.Down;

        if ((nativeKeyState & 0x00000001) == 0x00000001)
            keyStates |= KeyStates.Toggled;
#endif

        return keyStates;
    }
#if WPF_XPLAT
    private readonly HashSet<Key> _xplatDownKeys = new();
    private KeyModifiers _xplatModifiers;

    internal void UpdateVeloraModifiers(KeyModifiers modifiers)
    {
        _xplatModifiers = modifiers;
    }

    internal void UpdateVeloraKey(Key key, bool isDown)
    {
        if (key == Key.None) return;

        if (isDown)
            _xplatDownKeys.Add(key);
        else
            _xplatDownKeys.Remove(key);
    }

    internal void ClearVeloraKeyState()
    {
        _xplatDownKeys.Clear();
        _xplatModifiers = KeyModifiers.None;
    }
#endif
}