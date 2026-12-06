// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Manage Input Methods (EA-IME, TextServicesFramework).

using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Input;

public enum InputMethodState
{
    Off = 0,

    On = 1,

    DoNotCare = 2
}

public enum SpeechMode
{
    Dictation,

    Command,

    Indeterminate
}

[Flags]
public enum ImeConversionModeValues
{
    Native = 0x00000001,
    Katakana = 0x00000002,
    FullShape = 0x00000004,
    Roman = 0x00000008,
    CharCode = 0x00000010,
    NoConversion = 0x00000020,
    Eudc = 0x00000040,
    Symbol = 0x00000080,
    Fixed = 0x00000100,
    Alphanumeric = 0x00000200,

    DoNotCare = unchecked((int)0x80000000)
}

[Flags]
public enum ImeSentenceModeValues
{
    None = 0x00000000,
    PluralClause = 0x00000001,
    SingleConversion = 0x00000002,
    Automatic = 0x00000004,
    PhrasePrediction = 0x00000008,
    Conversation = 0x00000010,

    DoNotCare = unchecked((int)0x80000000)
}

public class InputMethod : DispatcherObject
{
    public static readonly DependencyProperty IsInputMethodEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsInputMethodEnabled",
            typeof(bool),
            typeof(InputMethod),
            new PropertyMetadata(
                true,
                IsInputMethodEnabled_Changed));

    public static readonly DependencyProperty IsInputMethodSuspendedProperty =
        DependencyProperty.RegisterAttached(
            "IsInputMethodSuspended",
            typeof(bool),
            typeof(InputMethod),
            new PropertyMetadata(false));


    public static readonly DependencyProperty PreferredImeStateProperty =
        DependencyProperty.RegisterAttached(
            "PreferredImeState",
            typeof(InputMethodState),
            typeof(InputMethod),
            new PropertyMetadata(InputMethodState.DoNotCare));

    public static readonly DependencyProperty PreferredImeConversionModeProperty =
        DependencyProperty.RegisterAttached(
            "PreferredImeConversionMode",
            typeof(ImeConversionModeValues),
            typeof(InputMethod),
            new PropertyMetadata(ImeConversionModeValues.DoNotCare));

    public static readonly DependencyProperty PreferredImeSentenceModeProperty =
        DependencyProperty.RegisterAttached(
            "PreferredImeSentenceMode",
            typeof(ImeSentenceModeValues),
            typeof(InputMethod),
            new PropertyMetadata(ImeSentenceModeValues.DoNotCare));

    public static readonly DependencyProperty InputScopeProperty =
        DependencyProperty.RegisterAttached(
            "InputScope",
            typeof(InputScope),
            typeof(InputMethod),
            new PropertyMetadata((InputScope)null));

    // If the system is IMM enabled, this is true.
    private static readonly bool _immEnabled = SafeSystemMetrics.IsImmEnabled;

    // the default imc. The default imc is per thread and we cache it in ThreadStatic.
    [ThreadStatic] private static IntPtr _defaultImc;

    // Per Dispatcher Cache for DefaultTextStore

    // Per Dispatcher Cache for InputLanguageManager


    // This is a slot to keep the implementaion of ITfCompartmentEventSink.
    private TextServicesCompartmentEventSink _sink;

    // Per Dispatcher Cache for TextServicesCompartmentContext

    // Per Dispatcher Cache for TextServicesContext
    // The instance of TextServiesContext is per dispather thread.
    // But we put a reference here so that the current Dispatcher can access TextServicesContext.

    internal InputMethod()
    {
    }

    public static InputMethod Current
    {
        get
        {
            InputMethod inputMethod = null;

            // Do not auto-create the dispatcher.
            var dispatcher = Dispatcher.FromThread(Thread.CurrentThread);
            if (dispatcher != null)
            {
                inputMethod = dispatcher.InputMethod as InputMethod;

                if (inputMethod == null)
                {
                    inputMethod = new InputMethod();
                    dispatcher.InputMethod = inputMethod;
                }
            }

            return inputMethod;
        }
    }


    public InputMethodState ImeState
    {
        get
        {
            if (!IsImm32ImeCurrent())
            {
                //
                // If the current hkl is not the real IMM32-IME, we get the open status from Cicero.
                //
                TextServicesCompartment compartment;
                compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.ImeState);
                if (compartment != null)
                    return compartment.BooleanValue
                        ? InputMethodState.On
                        : InputMethodState.Off;
            }
            else
            {
                //
                // If the current hkl is the real IMM32-IME, we call IMM32 API to get the open status.
                //
                var hwnd = HwndFromInputElement(Keyboard.FocusedElement);
                if (hwnd != IntPtr.Zero)
                {
                    IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
                    bool fOpen = UnsafeNativeMethods.ImmGetOpenStatus(new HandleRef(this, himc));
                    UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));

                    return fOpen ? InputMethodState.On : InputMethodState.Off;
                }
            }

            return InputMethodState.Off;
        }

        set
        {
            Debug.Assert(value != InputMethodState.DoNotCare);

            //
            // Update Cicero's keyboard Open/Close status.
            //
            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.ImeState);
            if (compartment != null)
                // we don't have to set compartment unless the value is changed.
                if (compartment.BooleanValue != (value == InputMethodState.On))
                    compartment.BooleanValue = value == InputMethodState.On;

            //
            // Under IMM32 enabled system, we call IMM32 API to update open status as well as Cicero
            //
            if (_immEnabled)
            {
                var hwnd = IntPtr.Zero;
                hwnd = HwndFromInputElement(Keyboard.FocusedElement);

                if (hwnd != IntPtr.Zero)
                {
                    IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
                    bool fOpen = UnsafeNativeMethods.ImmGetOpenStatus(new HandleRef(this, himc));

                    // we don't have to call IMM unless the value is changed.
                    if (fOpen != (value == InputMethodState.On))
                        UnsafeNativeMethods.ImmSetOpenStatus(new HandleRef(this, himc), value == InputMethodState.On);

                    UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));
                }
            }
        }
    }

    public InputMethodState MicrophoneState
    {
        get
        {
            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.MicrophoneState);
            if (compartment != null)
                return compartment.BooleanValue
                    ? InputMethodState.On
                    : InputMethodState.Off;
            return InputMethodState.Off;
        }

        set
        {
            Debug.Assert(value != InputMethodState.DoNotCare);

            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.MicrophoneState);
            if (compartment != null)
                // we don't have to set compartment unless the value is changed.
                if (compartment.BooleanValue != (value == InputMethodState.On))
                    compartment.BooleanValue = value == InputMethodState.On;
        }
    }

    public InputMethodState HandwritingState
    {
        get
        {
            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.HandwritingState);
            if (compartment != null)
                return compartment.BooleanValue
                    ? InputMethodState.On
                    : InputMethodState.Off;
            return InputMethodState.Off;
        }

        set
        {
            Debug.Assert(value != InputMethodState.DoNotCare);

            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.HandwritingState);
            if (compartment != null)
                // we don't have to set compartment unless the value is changed.
                if (compartment.BooleanValue != (value == InputMethodState.On))
                    compartment.BooleanValue = value == InputMethodState.On;
        }
    }


    public SpeechMode SpeechMode
    {
        get
        {
            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.SpeechMode);

            if (compartment != null)
            {
                var nValue = compartment.IntValue;
                if ((nValue & UnsafeNativeMethods.TF_DICTATION_ON) != 0)
                    return SpeechMode.Dictation;
                if ((nValue & UnsafeNativeMethods.TF_COMMANDING_ON) != 0)
                    return SpeechMode.Command;
            }

            return SpeechMode.Indeterminate;
        }

        set
        {
            TextServicesCompartment compartment;
            compartment = TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.SpeechMode);

            if (compartment != null)
            {
                var nValue = compartment.IntValue;
                if (value == SpeechMode.Dictation)
                {
                    nValue &= ~UnsafeNativeMethods.TF_COMMANDING_ON;
                    nValue |= UnsafeNativeMethods.TF_DICTATION_ON;
                    // we don't have to set compartment unless the value is changed.
                    if (compartment.IntValue != nValue) compartment.IntValue = nValue;
                }
                else if (value == SpeechMode.Command)
                {
                    nValue &= ~UnsafeNativeMethods.TF_DICTATION_ON;
                    nValue |= UnsafeNativeMethods.TF_COMMANDING_ON;
                    // we don't have to set compartment unless the value is changed.
                    if (compartment.IntValue != nValue) compartment.IntValue = nValue;
                }
                else
                {
                    Debug.Fail("Unknown Speech Mode");
                }
            }
        }
    }

    public ImeConversionModeValues ImeConversionMode
    {
        get
        {
            if (!IsImm32ImeCurrent())
            {
                //
                // If the current hkl is not the real IMM32-IME, we get the conversion status from Cicero.
                //
                TextServicesCompartment compartment;
                compartment =
                    TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.ImeConversionModeValues);

                if (compartment != null)
                {
                    UnsafeNativeMethods.ConversionModeFlags convmode =
                        (UnsafeNativeMethods.ConversionModeFlags)compartment.IntValue;
                    ImeConversionModeValues ret = 0;
                    if ((convmode & (UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE |
                                     UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA)) == 0)
                        ret |= ImeConversionModeValues.Alphanumeric;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE) != 0)
                        ret |= ImeConversionModeValues.Native;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA) != 0)
                        ret |= ImeConversionModeValues.Katakana;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE) != 0)
                        ret |= ImeConversionModeValues.FullShape;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_ROMAN) != 0)
                        ret |= ImeConversionModeValues.Roman;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_CHARCODE) != 0)
                        ret |= ImeConversionModeValues.CharCode;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NOCONVERSION) != 0)
                        ret |= ImeConversionModeValues.NoConversion;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_EUDC) != 0)
                        ret |= ImeConversionModeValues.Eudc;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_SYMBOL) != 0)
                        ret |= ImeConversionModeValues.Symbol;
                    if ((convmode & UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FIXED) != 0)
                        ret |= ImeConversionModeValues.Fixed;

                    return ret;
                }
            }
            else
            {
                //
                // If the current hkl is the real IMM32-IME, we call IMM32 API to get the conversion status.
                //
                var hwnd = HwndFromInputElement(Keyboard.FocusedElement);
                if (hwnd != IntPtr.Zero)
                {
                    var convmode = 0;
                    var sentence = 0;
                    IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
                    UnsafeNativeMethods.ImmGetConversionStatus(new HandleRef(this, himc), ref convmode, ref sentence);
                    UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));


                    ImeConversionModeValues ret = 0;
                    if ((convmode & (NativeMethods.IME_CMODE_NATIVE | NativeMethods.IME_CMODE_KATAKANA)) == 0)
                        ret |= ImeConversionModeValues.Alphanumeric;
                    if ((convmode & NativeMethods.IME_CMODE_NATIVE) != 0)
                        ret |= ImeConversionModeValues.Native;
                    if ((convmode & NativeMethods.IME_CMODE_KATAKANA) != 0)
                        ret |= ImeConversionModeValues.Katakana;
                    if ((convmode & NativeMethods.IME_CMODE_FULLSHAPE) != 0)
                        ret |= ImeConversionModeValues.FullShape;
                    if ((convmode & NativeMethods.IME_CMODE_ROMAN) != 0)
                        ret |= ImeConversionModeValues.Roman;
                    if ((convmode & NativeMethods.IME_CMODE_CHARCODE) != 0)
                        ret |= ImeConversionModeValues.CharCode;
                    if ((convmode & NativeMethods.IME_CMODE_NOCONVERSION) != 0)
                        ret |= ImeConversionModeValues.NoConversion;
                    if ((convmode & NativeMethods.IME_CMODE_EUDC) != 0)
                        ret |= ImeConversionModeValues.Eudc;
                    if ((convmode & NativeMethods.IME_CMODE_SYMBOL) != 0)
                        ret |= ImeConversionModeValues.Symbol;
                    if ((convmode & NativeMethods.IME_CMODE_FIXED) != 0)
                        ret |= ImeConversionModeValues.Fixed;

                    return ret;
                }
            }

            return ImeConversionModeValues.Alphanumeric;
        }

        set
        {
            if (!IsValidConversionMode(value))
                throw new ArgumentException(SR.Format(SR.InputMethod_InvalidConversionMode, value));

            Debug.Assert((value & ImeConversionModeValues.DoNotCare) == 0);

            var hwnd = IntPtr.Zero;
            if (_immEnabled) hwnd = HwndFromInputElement(Keyboard.FocusedElement);


            //
            // Update Cicero's conversion mode.
            //
            TextServicesCompartment compartment;
            compartment =
                TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.ImeConversionModeValues);

            if (compartment != null)
            {
                UnsafeNativeMethods.ConversionModeFlags currentConvMode;
                if (_immEnabled)
                    currentConvMode = Imm32ConversionModeToTSFConversionMode(hwnd);
                else
                    currentConvMode = (UnsafeNativeMethods.ConversionModeFlags)compartment.IntValue;

                UnsafeNativeMethods.ConversionModeFlags convmode = 0;

                // TF_CONVERSIONMODE_ALPHANUMERIC is 0.
                // if ((value & ImeConversionModeValues.Alphanumeric) != 0)
                //     convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_ALPHANUMERIC;
                if ((value & ImeConversionModeValues.Native) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE;
                if ((value & ImeConversionModeValues.Katakana) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA;
                if ((value & ImeConversionModeValues.FullShape) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE;
                if ((value & ImeConversionModeValues.Roman) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_ROMAN;
                if ((value & ImeConversionModeValues.CharCode) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_CHARCODE;
                if ((value & ImeConversionModeValues.NoConversion) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NOCONVERSION;
                if ((value & ImeConversionModeValues.Eudc) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_EUDC;
                if ((value & ImeConversionModeValues.Symbol) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_SYMBOL;
                if ((value & ImeConversionModeValues.Fixed) != 0)
                    convmode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FIXED;

                // We don't have to set the value unless the value is changed.
                if (currentConvMode != convmode)
                {
                    UnsafeNativeMethods.ConversionModeFlags conversionModeClearBit = 0;

                    if (convmode == (UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE |
                                     UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE))
                        // Chinese, Hiragana or Korean so clear Katakana
                        conversionModeClearBit = UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA;
                    else if (convmode == (UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA |
                                          UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE))
                        // Katakana Half
                        conversionModeClearBit = UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE;
                    else if (convmode == UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE)
                        // Alpha Full
                        conversionModeClearBit = UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA |
                                                 UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE;
                    else if (convmode == UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_ALPHANUMERIC)
                        // Alpha Half
                        conversionModeClearBit = UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE |
                                                 UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA |
                                                 UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE;
                    else if (convmode == UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE)
                        // Hangul
                        conversionModeClearBit = UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE;

                    // Set the new conversion mode bit and apply the clear bit
                    convmode |= currentConvMode;
                    convmode &= ~conversionModeClearBit;

                    compartment.IntValue = (int)convmode;
                }
            }

            //
            // Under IMM32 enabled system, we call IMM32 API to update conversion status as well as Cicero
            //
            if (_immEnabled)
                if (hwnd != IntPtr.Zero)
                {
                    var convmode = 0;
                    var sentence = 0;
                    IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
                    UnsafeNativeMethods.ImmGetConversionStatus(new HandleRef(this, himc), ref convmode, ref sentence);

                    var convmodeNew = 0;
                    // IME_CMODE_ALPHANUMERIC is 0.
                    // if ((value & ImeConversionModeValues.Alphanumeric) != 0)
                    //     convmodeNew |= NativeMethods.IME_CMODE_ALPHANUMERIC;
                    if ((value & ImeConversionModeValues.Native) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_NATIVE;
                    if ((value & ImeConversionModeValues.Katakana) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_KATAKANA;
                    if ((value & ImeConversionModeValues.FullShape) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_FULLSHAPE;
                    if ((value & ImeConversionModeValues.Roman) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_ROMAN;
                    if ((value & ImeConversionModeValues.CharCode) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_CHARCODE;
                    if ((value & ImeConversionModeValues.NoConversion) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_NOCONVERSION;
                    if ((value & ImeConversionModeValues.Eudc) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_EUDC;
                    if ((value & ImeConversionModeValues.Symbol) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_SYMBOL;
                    if ((value & ImeConversionModeValues.Fixed) != 0)
                        convmodeNew |= NativeMethods.IME_CMODE_FIXED;

                    // We don't have to call IMM unless the value is changed.
                    if (convmode != convmodeNew)
                    {
                        var conversionModeClearBit = 0;

                        if (convmodeNew == (NativeMethods.IME_CMODE_NATIVE | NativeMethods.IME_CMODE_FULLSHAPE))
                            // Chinese, Hiragana or Korean so clear Katakana
                            conversionModeClearBit = NativeMethods.IME_CMODE_KATAKANA;
                        else if (convmodeNew == (NativeMethods.IME_CMODE_KATAKANA | NativeMethods.IME_CMODE_NATIVE))
                            // Katakana Half
                            conversionModeClearBit = NativeMethods.IME_CMODE_FULLSHAPE;
                        else if (convmodeNew == NativeMethods.IME_CMODE_FULLSHAPE)
                            // Alpha Full
                            conversionModeClearBit = NativeMethods.IME_CMODE_KATAKANA | NativeMethods.IME_CMODE_NATIVE;
                        else if (convmodeNew == NativeMethods.IME_CMODE_ALPHANUMERIC)
                            // Alpha Half
                            conversionModeClearBit = NativeMethods.IME_CMODE_FULLSHAPE |
                                                     NativeMethods.IME_CMODE_KATAKANA | NativeMethods.IME_CMODE_NATIVE;
                        else if (convmodeNew == NativeMethods.IME_CMODE_NATIVE)
                            // Hangul
                            conversionModeClearBit = NativeMethods.IME_CMODE_FULLSHAPE;

                        // Set the new conversion mode bit and apply the clear bit
                        convmodeNew |= convmode;
                        convmodeNew &= ~conversionModeClearBit;

                        UnsafeNativeMethods.ImmSetConversionStatus(new HandleRef(this, himc), convmodeNew, sentence);
                    }

                    UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));
                }
        }
    }

    public ImeSentenceModeValues ImeSentenceMode
    {
        get
        {
            if (!IsImm32ImeCurrent())
            {
                //
                // If the current hkl is not the real IMM32-IME, we get the sentence status from Cicero.
                //
                TextServicesCompartment compartment;
                compartment =
                    TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.ImeSentenceModeValues);

                if (compartment != null)
                {
                    UnsafeNativeMethods.SentenceModeFlags convmode =
                        (UnsafeNativeMethods.SentenceModeFlags)compartment.IntValue;
                    ImeSentenceModeValues ret = 0;

                    // TF_SENTENCEMODE_ALPHANUMERIC is 0. 
                    if (convmode == UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_NONE)
                        return ImeSentenceModeValues.None;

                    if ((convmode & UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_PLAURALCLAUSE) != 0)
                        ret |= ImeSentenceModeValues.PluralClause;
                    if ((convmode & UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_SINGLECONVERT) != 0)
                        ret |= ImeSentenceModeValues.SingleConversion;
                    if ((convmode & UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_AUTOMATIC) != 0)
                        ret |= ImeSentenceModeValues.Automatic;
                    if ((convmode & UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_PHRASEPREDICT) != 0)
                        ret |= ImeSentenceModeValues.PhrasePrediction;
                    if ((convmode & UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_CONVERSATION) != 0)
                        ret |= ImeSentenceModeValues.Conversation;

                    return ret;
                }
            }
            else
            {
                //
                // If the current hkl is the real IMM32-IME, we call IMM32 API to get the sentence status.
                //
                var hwnd = HwndFromInputElement(Keyboard.FocusedElement);
                if (hwnd != IntPtr.Zero)
                {
                    ImeSentenceModeValues ret = 0;
                    var convmode = 0;
                    var sentence = 0;
                    IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
                    UnsafeNativeMethods.ImmGetConversionStatus(new HandleRef(this, himc), ref convmode, ref sentence);
                    UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));


                    // TF_SENTENCEMODE_ALPHANUMERIC is 0. 
                    if (sentence == NativeMethods.IME_SMODE_NONE)
                        return ImeSentenceModeValues.None;

                    if ((sentence & NativeMethods.IME_SMODE_PLAURALCLAUSE) != 0)
                        ret |= ImeSentenceModeValues.PluralClause;
                    if ((sentence & NativeMethods.IME_SMODE_SINGLECONVERT) != 0)
                        ret |= ImeSentenceModeValues.SingleConversion;
                    if ((sentence & NativeMethods.IME_SMODE_AUTOMATIC) != 0)
                        ret |= ImeSentenceModeValues.Automatic;
                    if ((sentence & NativeMethods.IME_SMODE_PHRASEPREDICT) != 0)
                        ret |= ImeSentenceModeValues.PhrasePrediction;
                    if ((sentence & NativeMethods.IME_SMODE_CONVERSATION) != 0)
                        ret |= ImeSentenceModeValues.Conversation;

                    return ret;
                }
            }

            return ImeSentenceModeValues.None;
        }

        set
        {
            if (!IsValidSentenceMode(value))
                throw new ArgumentException(SR.Format(SR.InputMethod_InvalidSentenceMode, value));

            Debug.Assert((value & ImeSentenceModeValues.DoNotCare) == 0);

            //
            // Update Cicero's sentence mode.
            //
            TextServicesCompartment compartment;
            compartment =
                TextServicesCompartmentContext.Current.GetCompartment(InputMethodStateType.ImeSentenceModeValues);

            if (compartment != null)
            {
                UnsafeNativeMethods.SentenceModeFlags convmode = 0;

                if ((value & ImeSentenceModeValues.PluralClause) != 0)
                    convmode |= UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_PLAURALCLAUSE;
                if ((value & ImeSentenceModeValues.SingleConversion) != 0)
                    convmode |= UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_SINGLECONVERT;
                if ((value & ImeSentenceModeValues.Automatic) != 0)
                    convmode |= UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_AUTOMATIC;
                if ((value & ImeSentenceModeValues.PhrasePrediction) != 0)
                    convmode |= UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_PHRASEPREDICT;
                if ((value & ImeSentenceModeValues.Conversation) != 0)
                    convmode |= UnsafeNativeMethods.SentenceModeFlags.TF_SENTENCEMODE_CONVERSATION;

                // We don't have to set the value unless the value is changed.
                if (compartment.IntValue != (int)convmode) compartment.IntValue = (int)convmode;
            }

            //
            // Under IMM32 enabled system, we call IMM32 API to update sentence status as well as Cicero
            //
            if (_immEnabled)
            {
                var hwnd = HwndFromInputElement(Keyboard.FocusedElement);
                if (hwnd != IntPtr.Zero)
                {
                    var convmode = 0;
                    var sentence = 0;
                    IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
                    UnsafeNativeMethods.ImmGetConversionStatus(new HandleRef(this, himc), ref convmode, ref sentence);
                    var sentenceNew = 0;

                    if ((value & ImeSentenceModeValues.PluralClause) != 0)
                        sentenceNew |= NativeMethods.IME_SMODE_PLAURALCLAUSE;
                    if ((value & ImeSentenceModeValues.SingleConversion) != 0)
                        sentenceNew |= NativeMethods.IME_SMODE_SINGLECONVERT;
                    if ((value & ImeSentenceModeValues.Automatic) != 0)
                        sentenceNew |= NativeMethods.IME_SMODE_AUTOMATIC;
                    if ((value & ImeSentenceModeValues.PhrasePrediction) != 0)
                        sentenceNew |= NativeMethods.IME_SMODE_PHRASEPREDICT;
                    if ((value & ImeSentenceModeValues.Conversation) != 0)
                        sentenceNew |= NativeMethods.IME_SMODE_CONVERSATION;

                    // We don't have to call IMM unless the value is changed.
                    if (sentence != sentenceNew)
                        UnsafeNativeMethods.ImmSetConversionStatus(new HandleRef(this, himc), convmode, sentenceNew);

                    UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));
                }
            }
        }
    }

    public bool CanShowConfigurationUI => _ShowConfigureUI(null, false);

    public bool CanShowRegisterWordUI => _ShowRegisterWordUI(null, false, "");


    // Set and get the referrence of TextServicesCompartmentContext for
    // the Dispatcher's dispatcher thread.
    internal TextServicesContext TextServicesContext { get; set; }

    // Set and get the per Dispatcher cache of TextServicesCompartmentContext
    internal TextServicesCompartmentContext TextServicesCompartmentContext { get; set; }

    // Set and get the per Dispatcher cache of InputLanguageManager
    internal InputLanguageManager InputLanguageManager { get; set; }

    // Set and get the per Dispatcher cache of DefaultTextStore
    internal DefaultTextStore DefaultTextStore { get; set; }


    private IntPtr DefaultImc
    {
        get
        {
            if (_defaultImc == 0)
            {
                // 
                //  Get the default HIMC from default IME window.
                // 
                IntPtr hwnd = UnsafeNativeMethods.ImmGetDefaultIMEWnd(new HandleRef(this, IntPtr.Zero));
                IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));

                // Store the default imc to _defaultImc.
                _defaultImc = himc;

                UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));
            }

            return _defaultImc;
        }
    }

    public static void SetIsInputMethodEnabled(DependencyObject target, bool value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(IsInputMethodEnabledProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsInputMethodEnabled(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (bool)target.GetValue(IsInputMethodEnabledProperty);
    }

    public static void SetIsInputMethodSuspended(DependencyObject target, bool value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(IsInputMethodSuspendedProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetIsInputMethodSuspended(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (bool)target.GetValue(IsInputMethodSuspendedProperty);
    }

    public static void SetPreferredImeState(DependencyObject target, InputMethodState value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(PreferredImeStateProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static InputMethodState GetPreferredImeState(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (InputMethodState)target.GetValue(PreferredImeStateProperty);
    }

    public static void SetPreferredImeConversionMode(DependencyObject target, ImeConversionModeValues value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(PreferredImeConversionModeProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ImeConversionModeValues GetPreferredImeConversionMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (ImeConversionModeValues)target.GetValue(PreferredImeConversionModeProperty);
    }

    public static void SetPreferredImeSentenceMode(DependencyObject target, ImeSentenceModeValues value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(PreferredImeSentenceModeProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ImeSentenceModeValues GetPreferredImeSentenceMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (ImeSentenceModeValues)target.GetValue(PreferredImeSentenceModeProperty);
    }

    public static void SetInputScope(DependencyObject target, InputScope value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(InputScopeProperty, value);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static InputScope GetInputScope(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (InputScope)target.GetValue(InputScopeProperty);
    }


    public void ShowConfigureUI()
    {
        ShowConfigureUI(null);
    }

    public void ShowConfigureUI(UIElement element)
    {
        _ShowConfigureUI(element, true);
    }

    public void ShowRegisterWordUI()
    {
        ShowRegisterWordUI("");
    }

    public void ShowRegisterWordUI(string registeredText)
    {
        ShowRegisterWordUI(null, registeredText);
    }

    public void ShowRegisterWordUI(UIElement element, string registeredText)
    {
        _ShowRegisterWordUI(element, true, registeredText);
    }


    public event InputMethodStateChangedEventHandler StateChanged
    {
        add
        {
            ArgumentNullException.ThrowIfNull(value);

            // Advise compartment event sink to Win32 Cicero only when someone
            // has StateChanged event handler.
            if (_StateChanged == null && TextServicesLoader.ServicesInstalled) InitializeCompartmentEventSink();

            _StateChanged += value;
        }
        remove
        {
            ArgumentNullException.ThrowIfNull(value);

            _StateChanged -= value;
            if (_StateChanged == null && TextServicesLoader.ServicesInstalled)
                // Unadvise compartment event sink to Win32 Cicero if none has StateChanged event handler.
                UninitializeCompartmentEventSink();
        }
    }


    internal void GotKeyboardFocus(DependencyObject focus)
    {
        object value;

        if (focus == null)
            return;

        //
        // Check the InputLanguageProperty of the focus element.
        //
        value = focus.GetValue(PreferredImeStateProperty);
        if (value != null && (InputMethodState)value != InputMethodState.DoNotCare) ImeState = (InputMethodState)value;

        value = focus.GetValue(PreferredImeConversionModeProperty);
        if (value != null && ((ImeConversionModeValues)value & ImeConversionModeValues.DoNotCare) == 0)
            ImeConversionMode = (ImeConversionModeValues)value;

        value = focus.GetValue(PreferredImeSentenceModeProperty);
        if (value != null && ((ImeSentenceModeValues)value & ImeSentenceModeValues.DoNotCare) == 0)
            ImeSentenceMode = (ImeSentenceModeValues)value;
    }

    internal void OnChange(ref Guid rguid)
    {
        if (_StateChanged != null)
        {
            var imtype = InputMethodEventTypeInfo.ToType(ref rguid);

            // Stability Review: Task#32415
            //   - No state to be restored even exception happens while this callback.
            _StateChanged(this, new InputMethodStateChangedEventArgs(imtype));
        }
    }

    internal static bool IsImm32ImeCurrent()
    {
        if (!_immEnabled) return false;

        var hkl = SafeNativeMethods.GetKeyboardLayout(0);

        return IsImm32Ime(hkl);
    }

    internal static bool IsImm32Ime(IntPtr hkl)
    {
        if (hkl == IntPtr.Zero) return false;

        return (NativeMethods.IntPtrToInt32(hkl) & 0xf0000000) == 0xe0000000;
    }

    private static void IsInputMethodEnabled_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var inputElement = (IInputElement)d;
        if (inputElement == Keyboard.FocusedElement) Current.EnableOrDisableInputMethod((bool)e.NewValue);
    }

    internal void EnableOrDisableInputMethod(bool bEnabled)
    {
        // InputMethod enable/disabled status was changed on the current focus Element.
        if (TextServicesLoader.ServicesInstalled &&
            TextServicesContext.DispatcherCurrent != null)
        {
            if (bEnabled)
                // Enabled. SetFocus to the default text store.
                TextServicesContext.DispatcherCurrent.SetFocusOnDefaultTextStore();
            else
                // Disabled. SetFocus to the empty dim.
                TextServicesContext.DispatcherCurrent.SetFocusOnEmptyDim();
        }

        //
        // Under IMM32 enabled system, we associate default hIMC or null hIMC.
        //
        if (_immEnabled)
        {
            IntPtr hwnd;
            hwnd = HwndFromInputElement(Keyboard.FocusedElement);

            if (bEnabled)
            {
                //
                // Enabled. Use the default hIMC.
                //
                if (DefaultImc != IntPtr.Zero)
                    UnsafeNativeMethods.ImmAssociateContext(new HandleRef(this, hwnd),
                        new HandleRef(this, _defaultImc));
            }
            else
            {
                //
                // Disable. Use null hIMC.
                //
                UnsafeNativeMethods.ImmAssociateContext(new HandleRef(this, hwnd), new HandleRef(this, IntPtr.Zero));
            }
        }
    }


    private UnsafeNativeMethods.ConversionModeFlags Imm32ConversionModeToTSFConversionMode(IntPtr hwnd)
    {
        UnsafeNativeMethods.ConversionModeFlags convMode = 0;
        if (hwnd != IntPtr.Zero)
        {
            var immConvMode = 0;
            var sentence = 0;
            IntPtr himc = UnsafeNativeMethods.ImmGetContext(new HandleRef(this, hwnd));
            UnsafeNativeMethods.ImmGetConversionStatus(new HandleRef(this, himc), ref immConvMode, ref sentence);
            UnsafeNativeMethods.ImmReleaseContext(new HandleRef(this, hwnd), new HandleRef(this, himc));

            if ((immConvMode & NativeMethods.IME_CMODE_NATIVE) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NATIVE;
            if ((immConvMode & NativeMethods.IME_CMODE_KATAKANA) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_KATAKANA;
            if ((immConvMode & NativeMethods.IME_CMODE_FULLSHAPE) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FULLSHAPE;
            if ((immConvMode & NativeMethods.IME_CMODE_ROMAN) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_ROMAN;
            if ((immConvMode & NativeMethods.IME_CMODE_CHARCODE) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_CHARCODE;
            if ((immConvMode & NativeMethods.IME_CMODE_NOCONVERSION) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_NOCONVERSION;
            if ((immConvMode & NativeMethods.IME_CMODE_EUDC) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_EUDC;
            if ((immConvMode & NativeMethods.IME_CMODE_SYMBOL) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_SYMBOL;
            if ((immConvMode & NativeMethods.IME_CMODE_FIXED) != 0)
                convMode |= UnsafeNativeMethods.ConversionModeFlags.TF_CONVERSIONMODE_FIXED;
        }

        return convMode;
    }

    private void InitializeCompartmentEventSink()
    {
        for (var i = 0; i < InputMethodEventTypeInfo.InfoList.Length; i++)
        {
            var iminfo = InputMethodEventTypeInfo.InfoList[i];

            TextServicesCompartment compartment = null;
            if (iminfo.Scope == CompartmentScope.Thread)
                compartment = TextServicesCompartmentContext.Current.GetThreadCompartment(iminfo.Guid);
            else if (iminfo.Scope == CompartmentScope.Global)
                compartment = TextServicesCompartmentContext.Current.GetGlobalCompartment(iminfo.Guid);
            if (compartment != null)
            {
                _sink ??= new TextServicesCompartmentEventSink(this);
                compartment.AdviseNotifySink(_sink);
            }
        }
    }

    private void UninitializeCompartmentEventSink()
    {
        for (var i = 0; i < InputMethodEventTypeInfo.InfoList.Length; i++)
        {
            var iminfo = InputMethodEventTypeInfo.InfoList[i];
            TextServicesCompartment compartment = null;
            if (iminfo.Scope == CompartmentScope.Thread)
                compartment = TextServicesCompartmentContext.Current.GetThreadCompartment(iminfo.Guid);
            else if (iminfo.Scope == CompartmentScope.Global)
                compartment = TextServicesCompartmentContext.Current.GetGlobalCompartment(iminfo.Guid);
            compartment?.UnadviseNotifySink();
        }
    }

    private bool _ShowConfigureUI(UIElement element, bool fShow)
    {
        var bCanShown = false;
        var hkl = SafeNativeMethods.GetKeyboardLayout(0);

        if (!IsImm32Ime(hkl))
        {
            UnsafeNativeMethods.ITfFunctionProvider funcPrv =
                GetFunctionPrvForCurrentKeyboardTIP(out UnsafeNativeMethods.TF_LANGUAGEPROFILE tf_profile);
            if (funcPrv != null)
            {
                UnsafeNativeMethods.ITfFnConfigure fnConfigure;

                // Readonly fields can not be passed ref to the interface methods.
                // Create pads for them.
                Guid iidFn = UnsafeNativeMethods.IID_ITfFnConfigure;
                Guid guidNull = UnsafeNativeMethods.Guid_Null;

                funcPrv.GetFunction(ref guidNull, ref iidFn, out object obj);
                fnConfigure = obj as UnsafeNativeMethods.ITfFnConfigure;
                if (fnConfigure != null)
                {
                    // We could get ITfFnConfigure, we can say the configure UI can be shown.
                    bCanShown = true;
                    if (fShow)
                        fnConfigure.Show(HwndFromInputElement(element), tf_profile.langid, ref tf_profile.guidProfile);
#if !WPF_XPLAT
                    Marshal.ReleaseComObject(fnConfigure);
#endif
                }

#if !WPF_XPLAT
                Marshal.ReleaseComObject(funcPrv);
#endif
            }
        }
        else
        {
            // There is no API to test if IMM32-IME can show the configure UI. We assume they can do.
            bCanShown = true;
            if (fShow)
                UnsafeNativeMethods.ImmConfigureIME(new HandleRef(this, hkl),
                    new HandleRef(this, HwndFromInputElement(element)), NativeMethods.IME_CONFIG_GENERAL, IntPtr.Zero);
        }

        return bCanShown;
    }

    private bool _ShowRegisterWordUI(UIElement element, bool fShow, string strRegister)
    {
        var bCanShown = false;
        var hkl = SafeNativeMethods.GetKeyboardLayout(0);

        if (!IsImm32Ime(hkl))
        {
            UnsafeNativeMethods.ITfFunctionProvider funcPrv =
                GetFunctionPrvForCurrentKeyboardTIP(out UnsafeNativeMethods.TF_LANGUAGEPROFILE tf_profile);
            if (funcPrv != null)
            {
                UnsafeNativeMethods.ITfFnConfigureRegisterWord fnConfigure;

                // Readonly fields can not be passed ref to the interface methods.
                // Create pads for them.
                Guid iidFn = UnsafeNativeMethods.IID_ITfFnConfigureRegisterWord;
                Guid guidNull = UnsafeNativeMethods.Guid_Null;

                funcPrv.GetFunction(ref guidNull, ref iidFn, out object obj);
                fnConfigure = obj as UnsafeNativeMethods.ITfFnConfigureRegisterWord;
                if (fnConfigure != null)
                {
                    // We could get ITfFnConfigureRegisterWord, we can say the configure UI can be shown.
                    bCanShown = true;
                    if (fShow)
                        fnConfigure.Show(HwndFromInputElement(element), tf_profile.langid, ref tf_profile.guidProfile,
                            strRegister);
#if !WPF_XPLAT
                    Marshal.ReleaseComObject(fnConfigure);
#endif
                }

#if !WPF_XPLAT
                Marshal.ReleaseComObject(funcPrv);
#endif
            }
        }
        else
        {
            // There is no API to test if IMM32-IME can show the configure UI. We assume they can do.
            bCanShown = true;
            if (fShow)
            {
                NativeMethods.REGISTERWORD regWord = new()
                {
                    lpReading = null,
                    lpWord = strRegister
                };
                UnsafeNativeMethods.ImmConfigureIME(new HandleRef(this, hkl),
                    new HandleRef(this, HwndFromInputElement(element)), NativeMethods.IME_CONFIG_REGISTERWORD,
                    ref regWord);
            }
        }

        return bCanShown;
    }

    private static IntPtr HwndFromInputElement(IInputElement element)
    {
        var hwnd = (IntPtr)0;
        // We allow null element.
        if (element != null)
            if (element is DependencyObject o)
            {
                var containingVisual = InputElement.GetContainingVisual(o);
                if (containingVisual != null)
                {
                    IWin32Window win32Window = null;
                    var source = PresentationSource.CriticalFromVisual(containingVisual);
                    if (source != null)
                    {
                        win32Window = source as IWin32Window;
                        if (win32Window != null) hwnd = win32Window.Handle;
                    }
                }
            }

        return hwnd;
    }

    private UnsafeNativeMethods.ITfFunctionProvider GetFunctionPrvForCurrentKeyboardTIP(
        out UnsafeNativeMethods.TF_LANGUAGEPROFILE tf_profile)
    {
        // Get the profile info structre of the current active keyboard TIP.
        tf_profile = GetCurrentKeybordTipProfile();

        // Is tf_profile.clsid is Guid_Null, this is not Cicero TIP. No Function Provider.
        if (tf_profile.clsid.Equals(UnsafeNativeMethods.Guid_Null)) return null;


        // ThreadMgr Method call will be marshalled to the dispatcher thread since Ciecro is STA.
        // We release Dispatcher while sink call back.
        // This thread doesn't have to acceess UIContex until it returns.
        var textservicesContext = TextServicesContext.DispatcherCurrent;
        textservicesContext.ThreadManager.GetFunctionProvider(ref tf_profile.clsid,
            out UnsafeNativeMethods.ITfFunctionProvider functionPrv);

        return functionPrv;
    }

    private UnsafeNativeMethods.TF_LANGUAGEPROFILE GetCurrentKeybordTipProfile()
    {
        UnsafeNativeMethods.ITfInputProcessorProfiles ipp = InputProcessorProfilesLoader.Load();
        UnsafeNativeMethods.TF_LANGUAGEPROFILE tf_profile = new();

        if (ipp != null)
        {
            var inputLang = InputLanguageManager.Current.CurrentInputLanguage;
            ipp.EnumLanguageProfiles((short)inputLang.LCID, out UnsafeNativeMethods.IEnumTfLanguageProfiles enumIpp);
            UnsafeNativeMethods.TF_LANGUAGEPROFILE[] tf_profiles = new UnsafeNativeMethods.TF_LANGUAGEPROFILE[1];

            while (enumIpp.Next(1, tf_profiles, out int fetched) == NativeMethods.S_OK)
                // Check if this profile is active.
                if (tf_profiles[0].fActive)
                    // Check if this profile is keyboard category..
                    if (tf_profiles[0].catid.Equals(UnsafeNativeMethods.GUID_TFCAT_TIP_KEYBOARD))
                    {
                        tf_profile = tf_profiles[0];
                        break;
                    }

#if !WPF_XPLAT
            Marshal.ReleaseComObject(enumIpp);
#endif
        }

        return tf_profile;
    }

    // This validates the ImeConversionMode value.
    private bool IsValidConversionMode(ImeConversionModeValues mode)
    {
        var mask = (int)(ImeConversionModeValues.Alphanumeric |
                         ImeConversionModeValues.Native |
                         ImeConversionModeValues.Katakana |
                         ImeConversionModeValues.FullShape |
                         ImeConversionModeValues.Roman |
                         ImeConversionModeValues.CharCode |
                         ImeConversionModeValues.NoConversion |
                         ImeConversionModeValues.Eudc |
                         ImeConversionModeValues.Symbol |
                         ImeConversionModeValues.Fixed |
                         ImeConversionModeValues.DoNotCare);

        if (((int)mode & ~mask) != 0)
            return false;

        return true;
    }

    // This validates the ImeSentenceMode value.
    private bool IsValidSentenceMode(ImeSentenceModeValues mode)
    {
        var mask = (int)(ImeSentenceModeValues.None |
                         ImeSentenceModeValues.PluralClause |
                         ImeSentenceModeValues.SingleConversion |
                         ImeSentenceModeValues.Automatic |
                         ImeSentenceModeValues.PhrasePrediction |
                         ImeSentenceModeValues.Conversation |
                         ImeSentenceModeValues.DoNotCare);

        if (((int)mode & ~mask) != 0)
            return false;

        return true;
    }


    private event InputMethodStateChangedEventHandler _StateChanged;
}

public delegate void InputMethodStateChangedEventHandler(object sender, InputMethodStateChangedEventArgs e);