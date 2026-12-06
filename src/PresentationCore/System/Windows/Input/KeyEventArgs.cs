// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

public class KeyEventArgs : KeyboardEventArgs
{
    public KeyEventArgs(KeyboardDevice keyboard, PresentationSource inputSource, int timestamp, Key key) : base(
        keyboard, timestamp)
    {
        ArgumentNullException.ThrowIfNull(inputSource);

        if (!Keyboard.IsValidKey(key))
            throw new InvalidEnumArgumentException("key", (int)key, typeof(Key));

        UnsafeInputSource = inputSource;

        RealKey = key;
        IsRepeat = false;

        // Start out assuming that this is just a normal key.
        MarkNormal();
    }

    public PresentationSource InputSource => UnsafeInputSource;

    public Key Key { get; private set; }

    internal Key RealKey { get; }

    public Key ImeProcessedKey => Key == Key.ImeProcessed ? RealKey : Key.None;

    public Key SystemKey => Key == Key.System ? RealKey : Key.None;

    public Key DeadCharProcessedKey => Key == Key.DeadCharProcessed ? RealKey : Key.None;

    public KeyStates KeyStates => KeyboardDevice.GetKeyStates(RealKey);

    public bool IsRepeat { get; private set; }

    public bool IsDown => KeyboardDevice.IsKeyDown(RealKey);

    public bool IsUp => KeyboardDevice.IsKeyUp(RealKey);

    public bool IsToggled => KeyboardDevice.IsKeyToggled(RealKey);
    internal PresentationSource UnsafeInputSource { get; }

    internal int ScanCode { get; set; }

    internal bool IsExtendedKey { get; set; }

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyEventHandler)genericHandler;

        handler(genericTarget, this);
    }

    internal void SetRepeat(bool newRepeatState)
    {
        IsRepeat = newRepeatState;
    }

    internal void MarkNormal()
    {
        Key = RealKey;
    }

    internal void MarkSystem()
    {
        Key = Key.System;
    }

    internal void MarkImeProcessed()
    {
        Key = Key.ImeProcessed;
    }

    internal void MarkDeadCharProcessed()
    {
        Key = Key.DeadCharProcessed;
    }
}