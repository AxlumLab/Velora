// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal class RawTextInputReport : InputReport
{
    public RawTextInputReport(
        PresentationSource inputSource,
        InputMode mode,
        int timestamp,
        bool isDeadCharacter,
        bool isSystemCharacter,
        bool isControlCharacter,
        char characterCode) : base(inputSource, InputType.Text, mode, timestamp)
    {
        IsDeadCharacter = isDeadCharacter;
        IsSystemCharacter = isSystemCharacter;
        IsControlCharacter = isControlCharacter;

        CharacterCode = characterCode;
    }


    public bool IsDeadCharacter { get; }

    public bool IsSystemCharacter { get; }

    public bool IsControlCharacter { get; }

    public char CharacterCode { get; }
}