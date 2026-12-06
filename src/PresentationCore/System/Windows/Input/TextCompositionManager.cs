// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Threading;
using MS.Win32;

namespace System.Windows.Input;

internal enum AltNumpadConversionMode
{
    DefaultCodePage,
    OEMCodePage,
    HexDefaultCodePage,
    HexUnicode
}

public sealed class TextCompositionManager : DispatcherObject
{
    public static readonly RoutedEvent PreviewTextInputStartEvent =
        EventManager.RegisterRoutedEvent("PreviewTextInputStart", RoutingStrategy.Tunnel,
            typeof(TextCompositionEventHandler), typeof(TextCompositionManager));

    public static void AddPreviewTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.AddHandler(element, PreviewTextInputStartEvent, handler);
    }

    public static void RemovePreviewTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.RemoveHandler(element, PreviewTextInputStartEvent, handler);
    }

    public static readonly RoutedEvent TextInputStartEvent = EventManager.RegisterRoutedEvent("TextInputStart",
        RoutingStrategy.Bubble, typeof(TextCompositionEventHandler), typeof(TextCompositionManager));

    public static void AddTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.AddHandler(element, TextInputStartEvent, handler);
    }

    public static void RemoveTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.RemoveHandler(element, TextInputStartEvent, handler);
    }

    public static readonly RoutedEvent PreviewTextInputUpdateEvent =
        EventManager.RegisterRoutedEvent("PreviewTextInputUpdate", RoutingStrategy.Tunnel,
            typeof(TextCompositionEventHandler), typeof(TextCompositionManager));

    public static void AddPreviewTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.AddHandler(element, PreviewTextInputUpdateEvent, handler);
    }

    public static void RemovePreviewTextInputUpdateHandler(DependencyObject element,
        TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.RemoveHandler(element, PreviewTextInputUpdateEvent, handler);
    }

    public static readonly RoutedEvent TextInputUpdateEvent = EventManager.RegisterRoutedEvent("TextInputUpdate",
        RoutingStrategy.Bubble, typeof(TextCompositionEventHandler), typeof(TextCompositionManager));

    public static void AddTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.AddHandler(element, TextInputUpdateEvent, handler);
    }

    public static void RemoveTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.RemoveHandler(element, TextInputUpdateEvent, handler);
    }

    public static readonly RoutedEvent PreviewTextInputEvent = EventManager.RegisterRoutedEvent("PreviewTextInput",
        RoutingStrategy.Tunnel, typeof(TextCompositionEventHandler), typeof(TextCompositionManager));

    public static void AddPreviewTextInputHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.AddHandler(element, PreviewTextInputEvent, handler);
    }

    public static void RemovePreviewTextInputHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.RemoveHandler(element, PreviewTextInputEvent, handler);
    }

    public static readonly RoutedEvent TextInputEvent = EventManager.RegisterRoutedEvent("TextInput",
        RoutingStrategy.Bubble, typeof(TextCompositionEventHandler), typeof(TextCompositionManager));

    public static void AddTextInputHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.AddHandler(element, TextInputEvent, handler);
    }

    public static void RemoveTextInputHandler(DependencyObject element, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        UIElement.RemoveHandler(element, TextInputEvent, handler);
    }


    internal TextCompositionManager(InputManager inputManager)
    {
        _inputManager = inputManager;
        _inputManager.PreProcessInput += PreProcessInput;
        _inputManager.PostProcessInput += PostProcessInput;
    }


    public static bool StartComposition(TextComposition composition)
    {
        return UnsafeStartComposition(composition);
    }

    public static bool UpdateComposition(TextComposition composition)
    {
        return UnsafeUpdateComposition(composition);
    }

    public static bool CompleteComposition(TextComposition composition)
    {
        return UnsafeCompleteComposition(composition);
    }


    private static bool UnsafeStartComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);

        if (composition._InputManager == null)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_NoInputManager, "composition"));

        if (composition.Stage != TextCompositionStage.None)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_TextCompositionHasStarted, "composition"));

        composition.Stage = TextCompositionStage.Started;
        TextCompositionEventArgs textargs = new(composition._InputDevice, composition)
        {
            RoutedEvent = PreviewTextInputStartEvent,
            Source = composition.Source
        };
        return composition._InputManager.ProcessInput(textargs);
    }

    private static bool UnsafeUpdateComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);

        if (composition._InputManager == null)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_NoInputManager, "composition"));

        if (composition.Stage == TextCompositionStage.None)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_TextCompositionNotStarted, "composition"));

        if (composition.Stage == TextCompositionStage.Done)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_TextCompositionHasDone, "composition"));

        TextCompositionEventArgs textargs = new(composition._InputDevice, composition)
        {
            RoutedEvent = PreviewTextInputUpdateEvent,
            Source = composition.Source
        };
        return composition._InputManager.ProcessInput(textargs);
    }

    private static bool UnsafeCompleteComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);

        if (composition._InputManager == null)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_NoInputManager, "composition"));

        if (composition.Stage == TextCompositionStage.None)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_TextCompositionNotStarted, "composition"));

        if (composition.Stage == TextCompositionStage.Done)
            throw new ArgumentException(SR.Format(SR.TextCompositionManager_TextCompositionHasDone, "composition"));

        composition.Stage = TextCompositionStage.Done;
        TextCompositionEventArgs textargs = new(composition._InputDevice, composition)
        {
            RoutedEvent = PreviewTextInputEvent,
            Source = composition.Source
        };
        return composition._InputManager.ProcessInput(textargs);
    }

    private static string GetCurrentOEMCPEncoding(int code)
    {
        int codePage = UnsafeNativeMethods.GetOEMCP();

        return CharacterEncoding(codePage, code);
    }

    private static unsafe string CharacterEncoding(int codePage, int code)
    {
        var multiByte = ConvertCodeToByteArray(code, stackalloc byte[2]);
        Span<char> outputChars = stackalloc char[EncodingBufferLen]; // 4

        int charsWritten;
        // Since we do not use [LibraryImport], Span<T> marshallers are not available by default
        fixed (byte* ptrMultiByte = multiByte)
        fixed (char* ptrOutputChars = outputChars)
        {
            // Win32K uses MB_PRECOMPOSED | MB_USEGLYPHCHARS.
            charsWritten = UnsafeNativeMethods.MultiByteToWideChar(codePage,
                UnsafeNativeMethods.MB_PRECOMPOSED | UnsafeNativeMethods.MB_USEGLYPHCHARS,
                ptrMultiByte, multiByte.Length, ptrOutputChars, outputChars.Length);
        }

        if (charsWritten == 0)
            throw new Win32Exception(); // Initializes with Marshal.GetLastPInvokeError()

        // Set the length as MultiByteToWideChar returns
        return new string(outputChars[..charsWritten]);
    }

    // PreProcessInput event handler
    private void PreProcessInput(object sender, PreProcessInputEventArgs e)
    {
        // KeyDown --> Alt Numpad
        //
        // We eat Alt-NumPat keys and handle them by ourselves. Avalon has its own acceralator handler
        // and it may have a corrision with Win32k's AltNumPad handling. As a result, the AltNumPad cache
        // in Win32k's ToUnicodeEx() could be broken.
        //
        if (e.StagingItem.Input.RoutedEvent == Keyboard.KeyDownEvent)
        {
            var keyArgs = (KeyEventArgs)e.StagingItem.Input;
            if (!keyArgs.Handled)
            {
                if (!_altNumpadEntryMode)
                {
                    EnterAltNumpadEntryMode(keyArgs.RealKey);
                }
                else
                {
                    if (HandleAltNumpadEntry(keyArgs.RealKey, keyArgs.ScanCode, keyArgs.IsExtendedKey))
                    {
                        if (_altNumpadcomposition == null)
                        {
                            _altNumpadcomposition = new TextComposition(_inputManager, (IInputElement)keyArgs.Source,
                                "", TextCompositionAutoComplete.Off, keyArgs.Device);
                            keyArgs.Handled = UnsafeStartComposition(_altNumpadcomposition);
                        }
                        else
                        {
                            _altNumpadcomposition.ClearTexts();
                            keyArgs.Handled = UnsafeUpdateComposition(_altNumpadcomposition);
                        }

                        // We ate this key for AltNumPad entry. None will be able to handle this.
                        e.Cancel();
                    }
                    else
                    {
                        // alt numpad entry was reset so composition needs to be finalized.
                        if (_altNumpadcomposition != null)
                        {
                            _altNumpadcomposition.ClearTexts();
                            _altNumpadcomposition.Complete();
                            ClearAltnumpadComposition();
                        }
                    }
                }
            }
        }

        if (e.StagingItem.Input.RoutedEvent == Keyboard.PreviewKeyDownEvent)
        {
            var keyArgs = (KeyEventArgs)e.StagingItem.Input;
            //This makes sure that deadChar's do not get handled in commands
            //As a result they are unhandled KeyDown events that are sent to translate input.
            //
            if (!keyArgs.Handled
                && _deadCharTextComposition != null
                && _deadCharTextComposition.Stage == TextCompositionStage.Started)
                keyArgs.MarkDeadCharProcessed();
        }
    }

    // PostProcessInput event handler
    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        // KeyUp
        if (e.StagingItem.Input.RoutedEvent == Keyboard.KeyUpEvent)
        {
            var keyArgs = (KeyEventArgs)e.StagingItem.Input;
            if (!keyArgs.Handled)
            {
                if (keyArgs.RealKey is Key.LeftAlt or Key.RightAlt)
                {
                    // Make sure both Alt keys are up.
                    var modifiers = keyArgs.KeyboardDevice.Modifiers;
                    if ((modifiers & ModifierKeys.Alt) == 0)
                        if (_altNumpadEntryMode)
                        {
                            _altNumpadEntryMode = false;

                            // Generate the Unicode equivalent if we
                            // actually entered a number via the numpad.
                            if (_altNumpadEntry != 0)
                            {
                                _altNumpadcomposition.ClearTexts();
                                if (_altNumpadConversionMode is AltNumpadConversionMode.OEMCodePage)
                                    _altNumpadcomposition.SetText(GetCurrentOEMCPEncoding(_altNumpadEntry));
                                else if (_altNumpadConversionMode is AltNumpadConversionMode.DefaultCodePage
                                         or AltNumpadConversionMode.HexDefaultCodePage)
                                    _altNumpadcomposition.SetText(CharacterEncoding(
                                        InputLanguageManager.Current.CurrentInputLanguage.TextInfo.ANSICodePage,
                                        _altNumpadEntry));
                                else if (_altNumpadConversionMode is AltNumpadConversionMode.HexUnicode)
                                    _altNumpadcomposition.SetText(((char)_altNumpadEntry).ToString());
                            }
                        }
                }
            }
            else
            {
                // Someone handled Alt key up event, we cancel Alt-Numpad handling.
                _altNumpadEntryMode = false;
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
            }
        }

        // PreviewTextInputBegin --> TextInputStart
        else if (e.StagingItem.Input.RoutedEvent == PreviewTextInputStartEvent)
        {
            var textArgs = (TextCompositionEventArgs)e.StagingItem.Input;
            if (!textArgs.Handled)
            {
                TextCompositionEventArgs text = new(textArgs.Device, textArgs.TextComposition)
                {
                    RoutedEvent = TextInputStartEvent,
                    Source = textArgs.TextComposition.Source
                };
                e.PushInput(text, e.StagingItem);
            }
        }

        // PreviewTextInputUpdate --> TextInputUpdate
        else if (e.StagingItem.Input.RoutedEvent == PreviewTextInputUpdateEvent)
        {
            var textArgs = (TextCompositionEventArgs)e.StagingItem.Input;
            if (!textArgs.Handled)
            {
                TextCompositionEventArgs text = new(textArgs.Device, textArgs.TextComposition)
                {
                    RoutedEvent = TextInputUpdateEvent,
                    Source = textArgs.TextComposition.Source
                };
                e.PushInput(text, e.StagingItem);
            }
        }

        // PreviewTextInput --> TextInput
        else if (e.StagingItem.Input.RoutedEvent == PreviewTextInputEvent)
        {
            var textArgs = (TextCompositionEventArgs)e.StagingItem.Input;
            if (!textArgs.Handled)
            {
                TextCompositionEventArgs text = new(textArgs.Device, textArgs.TextComposition)
                {
                    RoutedEvent = TextInputEvent,
                    Source = textArgs.TextComposition.Source
                };
                e.PushInput(text, e.StagingItem);
            }
        }

        // TextCompositioniBegin --> TextInput if this is AutomaticComplete.
        else if (e.StagingItem.Input.RoutedEvent == TextInputStartEvent)
        {
            var textArgs = (TextCompositionEventArgs)e.StagingItem.Input;
            if (!textArgs.Handled)
                if (textArgs.TextComposition.AutoComplete == TextCompositionAutoComplete.On)
                    textArgs.Handled = UnsafeCompleteComposition(textArgs.TextComposition);
        }

        // TextCompositionUpdate --> TextInput if this is AutomaticComplete.
        else if (e.StagingItem.Input.RoutedEvent == TextInputUpdateEvent)
        {
            var textArgs = (TextCompositionEventArgs)e.StagingItem.Input;
            if (!textArgs.Handled)
                if (textArgs.TextComposition == _deadCharTextComposition &&
                    _deadCharTextComposition.Composed)
                {
                    //Clear the _deadCharTextComposition to handle re-entrant cases.
                    var comp = _deadCharTextComposition;
                    _deadCharTextComposition = null;
                    textArgs.Handled = UnsafeCompleteComposition(comp);
                }
        }


        // Raw to StartComposition.
        if (e.StagingItem.Input is InputReportEventArgs input)
            if (input.Report.Type == InputType.Text && input.RoutedEvent == InputManager.InputReportEvent)
            {
                RawTextInputReport textInput;
                textInput = (RawTextInputReport)input.Report;


                // 
                // 
                string inputText = new(textInput.CharacterCode, 1);
                var fDoneAltNumpadComposition = false;

                if (_altNumpadcomposition != null)
                {
                    // Generate TextInput event from WM_CHAR handler.
                    if (inputText.Equals(_altNumpadcomposition.Text))
                        fDoneAltNumpadComposition = true;
                    else
                        // The generated text from InputReport does not matched with _altNumpadcomposition.
                        // Cancel this composition and process the char from InputReport.
                        _altNumpadcomposition.ClearTexts();

                    _altNumpadcomposition.Complete();
                    ClearAltnumpadComposition();
                }

                if (!fDoneAltNumpadComposition)
                {
                    if (textInput.IsDeadCharacter)
                    {
                        _deadCharTextComposition = new DeadCharTextComposition(_inputManager, null, inputText,
                            TextCompositionAutoComplete.Off, InputManager.Current.PrimaryKeyboardDevice);
                        if (textInput.IsSystemCharacter)
                            _deadCharTextComposition.MakeSystem();
                        else if (textInput.IsControlCharacter) _deadCharTextComposition.MakeControl();

                        input.Handled = UnsafeStartComposition(_deadCharTextComposition);
                    }
                    else
                    {
                        if (_deadCharTextComposition != null)
                        {
                            input.Handled = CompleteDeadCharComposition(inputText,
                                textInput.IsSystemCharacter,
                                textInput.IsControlCharacter);
                        }
                        else
                        {
                            TextComposition composition = new(_inputManager, (IInputElement)e.StagingItem.Input.Source,
                                inputText, TextCompositionAutoComplete.On, InputManager.Current.PrimaryKeyboardDevice);
                            if (textInput.IsSystemCharacter)
                                composition.MakeSystem();
                            else if (textInput.IsControlCharacter) composition.MakeControl();
                            input.Handled = UnsafeStartComposition(composition);
                        }
                    }
                }
            }
    }


    internal void CompleteDeadCharComposition()
    {
        CompleteDeadCharComposition(string.Empty, false, false);
    }

    private bool CompleteDeadCharComposition(string inputText,
        bool isSystemCharacter,
        bool isControlCharacter)
    {
        if (_deadCharTextComposition != null)
        {
            _deadCharTextComposition.ClearTexts();
            _deadCharTextComposition.SetText(inputText);
            _deadCharTextComposition.Composed = true;
            if (isSystemCharacter)
                _deadCharTextComposition.MakeSystem();
            else if (isControlCharacter) _deadCharTextComposition.MakeControl();

            return UnsafeUpdateComposition(_deadCharTextComposition);
        }

        return false;
    }

    // AltNumpad key handler
    private bool EnterAltNumpadEntryMode(Key key)
    {
        var handled = false;
        if (key is Key.LeftAlt or Key.RightAlt)
            if (!_altNumpadEntryMode)
            {
                _altNumpadEntryMode = true;
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
                handled = true;
            }

        return handled;
    }

    // AltNumpad key handler
    private bool HandleAltNumpadEntry(Key key, int scanCode, bool isExtendedKey)
    {
        var handled = false;
        Debug.Assert(_altNumpadEntryMode);

        // All Numpad keys (either numlock or not) are not an extended key. 
        // We're interested in only NumPad key so we can filter them first.
        if (isExtendedKey) return handled;

        // If Alt key is up, we will quit AltNumpadEntryMode.
        if (!Keyboard.IsKeyDown(Key.LeftAlt) && !Keyboard.IsKeyDown(Key.RightAlt)) return false;

        //
        // Windows has historically offered a back-door for entering
        // characters that are not available on the keyboard.  The
        // user can hold down one of the Alt keys, type in the numerical
        // value of the desried character using the num-pad keys, and
        // the release the Alt key.  The numeric value will be converted
        // into Unicode, and a text event will
        // be raised.
        //

        if (scanCode == NumpadScanCode.NumpadDot)
        {
            if (IsHexNumpadEnabled)
            {
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.HexDefaultCodePage;
                handled = true;
            }
            else
            {
                // reset alt numpad entry and mode.
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
                handled = false;
            }
        }
        else if (scanCode == NumpadScanCode.NumpadPlus)
        {
            if (IsHexNumpadEnabled)
            {
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.HexUnicode;
                handled = true;
            }
            else
            {
                // reset alt numpad entry and mode.
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
                handled = false;
            }
        }
        else
        {
            var newEntry = GetNewEntry(key, scanCode);
            if (newEntry == -1)
            {
                _altNumpadEntry = 0;
                _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;

                // we don't handle this case to cancel TextComposition.
                handled = false;
            }
            else
            {
                // If the first key is NumPad0, it is the default codepage.
                if (_altNumpadEntry == 0 && newEntry == 0)
                    _altNumpadConversionMode = AltNumpadConversionMode.DefaultCodePage;

                if (HexConversionMode)
                    _altNumpadEntry = _altNumpadEntry * 0x10 + newEntry;
                else
                    _altNumpadEntry = _altNumpadEntry * 10 + newEntry;

                handled = true;
            }
        }

        return handled;
    }

    // Convert Key and ScanCode to new entry number.
    private int GetNewEntry(Key key, int scanCode)
    {
        if (HexConversionMode)
            switch (key)
            {
                // We accept digit keys and A-F in HexConversionMode.
                case Key.D0: return 0x00;
                case Key.D1: return 0x01;
                case Key.D2: return 0x02;
                case Key.D3: return 0x03;
                case Key.D4: return 0x04;
                case Key.D5: return 0x05;
                case Key.D6: return 0x06;
                case Key.D7: return 0x07;
                case Key.D8: return 0x08;
                case Key.D9: return 0x09;
                case Key.A: return 0x0A;
                case Key.B: return 0x0B;
                case Key.C: return 0x0C;
                case Key.D: return 0x0D;
                case Key.E: return 0x0E;
                case Key.F: return 0x0F;
            }

        return NumpadScanCode.DigitFromScanCode(scanCode);
    }

    private static ReadOnlySpan<byte> ConvertCodeToByteArray(int codeEntry, Span<byte> destination)
    {
        Debug.Assert(destination.Length == 2, "Invalid buffer length");

        if (codeEntry > 0xFF)
        {
            destination[0] = (byte)(codeEntry >> 8);
            destination[1] = (byte)codeEntry;
        }
        else
        {
            destination = destination[..1];
            destination[0] = (byte)codeEntry;
        }

        return destination;
    }

    // clear the altnumpad composition object and reset entry.
    // the existence of the altnumpad composition object needs to be consistent with altnumpad entry.
    private void ClearAltnumpadComposition()
    {
        _altNumpadcomposition = null;
        _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
        _altNumpadEntry = 0;
    }


    // Return true if we're in hex conversion mode.
    private bool HexConversionMode =>
        _altNumpadConversionMode is AltNumpadConversionMode.HexDefaultCodePage or AltNumpadConversionMode.HexUnicode;

    private static bool IsHexNumpadEnabled
    {
        get
        {
#if WPF_XPLAT
            return false;
#else
            if (!_isHexNumpadRegistryChecked)
            {
                RegistryKey key = Registry.CurrentUser.OpenSubKey("Control Panel\\Input Method");
                if (key != null)
                {
                    object obj = key.GetValue("EnableHexNumpad");
                    if (obj is string value && value != "0")
                    {
                        _isHexNumpadEnabled = true;
                    }
                }

                _isHexNumpadRegistryChecked = true;
            }

            return _isHexNumpadEnabled;
#endif
        }
    }


    // InputManager for this TextCompositionManager

    private readonly InputManager _inputManager;

    // The current dead char composition.
    private DeadCharTextComposition _deadCharTextComposition;

    // The state of AltNumpad mode.
    private bool _altNumpadEntryMode;

    // The current value entered from NumPad.
    private int _altNumpadEntry;

    // The current AltNumpad conversion mode.
    private AltNumpadConversionMode _altNumpadConversionMode;

    // TextComposition for AltNumpad.
    private TextComposition _altNumpadcomposition;

#if !WPF_XPLAT
    // True if EnableHexNumpad registry has been checked.
    private static bool _isHexNumpadRegistryChecked = false;

    // True if EnableHexNumpad registry is set.
    private static bool _isHexNumpadEnabled = false;
#endif

    // Character encoding length.
    private const int EncodingBufferLen = 4;

    // ScanCode of Numpad keys.
    internal static class NumpadScanCode
    {
        internal const int NumpadDot = 0x53;
        internal const int NumpadPlus = 0x4e;
        internal const int Numpad0 = 0x52;
        internal const int Numpad1 = 0x4f;
        internal const int Numpad2 = 0x50;
        internal const int Numpad3 = 0x51;
        internal const int Numpad4 = 0x4b;
        internal const int Numpad5 = 0x4c;
        internal const int Numpad6 = 0x4d;
        internal const int Numpad7 = 0x47;
        internal const int Numpad8 = 0x48;
        internal const int Numpad9 = 0x49;

        internal static int DigitFromScanCode(int scanCode)
        {
            return scanCode switch
            {
                Numpad0 => 0,
                Numpad1 => 1,
                Numpad2 => 2,
                Numpad3 => 3,
                Numpad4 => 4,
                Numpad5 => 5,
                Numpad6 => 6,
                Numpad7 => 7,
                Numpad8 => 8,
                Numpad9 => 9,
                _ => -1
            };
        }
    }
}