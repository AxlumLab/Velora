// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

internal abstract class InputReport
{
    protected InputReport(PresentationSource inputSource, InputType type, InputMode mode, int timestamp)
    {
        ArgumentNullException.ThrowIfNull(inputSource);

        Validate_InputType(type);
        Validate_InputMode(mode);
        InputSource = inputSource;
        Type = type;
        Mode = mode;
        Timestamp = timestamp;
    }

    public PresentationSource InputSource { get; }

    public InputType Type { get; }

    public InputMode Mode { get; }

    public int Timestamp { get; }

    private void Validate_InputMode(InputMode mode)
    {
        switch (mode)
        {
            case InputMode.Foreground:
            case InputMode.Sink:
                break;
            default:
                throw new InvalidEnumArgumentException("mode", (int)mode, typeof(InputMode));
        }
    }

    private void Validate_InputType(InputType type)
    {
        switch (type)
        {
            case InputType.Keyboard:
            case InputType.Mouse:
            case InputType.Stylus:
            case InputType.Hid:
            case InputType.Text:
            case InputType.Command:
                break;
            default:
                throw new InvalidEnumArgumentException("type", (int)type, typeof(InputType));
        }
    }
}