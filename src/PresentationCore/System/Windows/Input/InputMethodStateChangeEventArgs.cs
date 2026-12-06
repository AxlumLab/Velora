// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: Manage Input Method.
//
//

namespace System.Windows.Input;

public class InputMethodStateChangedEventArgs : EventArgs
{
    private readonly InputMethodStateType _statetype;

    internal InputMethodStateChangedEventArgs(InputMethodStateType statetype)
    {
        _statetype = statetype;
    }


    public bool IsImeStateChanged => _statetype == InputMethodStateType.ImeState;

    public bool IsMicrophoneStateChanged => _statetype == InputMethodStateType.MicrophoneState;

    public bool IsHandwritingStateChanged => _statetype == InputMethodStateType.HandwritingState;

    public bool IsSpeechModeChanged => _statetype == InputMethodStateType.SpeechMode;

    public bool IsImeConversionModeChanged => _statetype == InputMethodStateType.ImeConversionModeValues;

    public bool IsImeSentenceModeChanged => _statetype == InputMethodStateType.ImeSentenceModeValues;
}