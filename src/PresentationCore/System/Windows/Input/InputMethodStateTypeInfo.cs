// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: The information for the compartments.
//
//

using MS.Win32;

namespace System.Windows.Input;

internal enum InputMethodStateType
{
    Invalid,
    ImeState,
    MicrophoneState,
    HandwritingState,
    SpeechMode,
    ImeConversionModeValues,
    ImeSentenceModeValues
}

internal enum CompartmentScope
{
    Invalid,
    Thread,
    Global
}

internal class InputMethodEventTypeInfo
{
    private static readonly InputMethodEventTypeInfo _iminfoImeState =
        new(
            InputMethodStateType.ImeState,
            UnsafeNativeMethods.GUID_COMPARTMENT_KEYBOARD_OPENCLOSE,
            CompartmentScope.Thread);

    private static readonly InputMethodEventTypeInfo _iminfoHandwritingState =
        new(
            InputMethodStateType.HandwritingState,
            UnsafeNativeMethods.GUID_COMPARTMENT_HANDWRITING_OPENCLOSE,
            CompartmentScope.Thread);

    private static readonly InputMethodEventTypeInfo _iminfoMicrophoneState =
        new(
            InputMethodStateType.MicrophoneState,
            UnsafeNativeMethods.GUID_COMPARTMENT_SPEECH_OPENCLOSE,
            CompartmentScope.Global);

    private static readonly InputMethodEventTypeInfo _iminfoSpeechMode =
        new(
            InputMethodStateType.SpeechMode,
            UnsafeNativeMethods.GUID_COMPARTMENT_SPEECH_GLOBALSTATE,
            CompartmentScope.Global);

    private static readonly InputMethodEventTypeInfo _iminfoImeConversionMode =
        new(
            InputMethodStateType.ImeConversionModeValues,
            UnsafeNativeMethods.GUID_COMPARTMENT_KEYBOARD_INPUTMODE_CONVERSION,
            CompartmentScope.Thread);

    private static readonly InputMethodEventTypeInfo _iminfoImeSentenceMode =
        new(
            InputMethodStateType.ImeSentenceModeValues,
            UnsafeNativeMethods.GUID_COMPARTMENT_KEYBOARD_INPUTMODE_SENTENCE,
            CompartmentScope.Thread);

    internal InputMethodEventTypeInfo(
        InputMethodStateType type,
        Guid guid,
        CompartmentScope scope)
    {
        Type = type;
        Guid = guid;
        Scope = scope;
    }


    internal InputMethodStateType Type { get; }

    internal Guid Guid { get; }

    internal CompartmentScope Scope { get; }

    internal static InputMethodEventTypeInfo[] InfoList { get; } =
    [
        _iminfoImeState,
        _iminfoHandwritingState,
        _iminfoMicrophoneState,
        _iminfoSpeechMode,
        _iminfoImeConversionMode,
        _iminfoImeSentenceMode
    ];


    internal static InputMethodStateType ToType(ref Guid rguid)
    {
        for (var i = 0; i < InfoList.Length; i++)
        {
            var im = InfoList[i];

            if (rguid == im.Guid)
                return im.Type;
        }

        Debug.Fail("The guid does not match.");
        return InputMethodStateType.Invalid;
    }
}