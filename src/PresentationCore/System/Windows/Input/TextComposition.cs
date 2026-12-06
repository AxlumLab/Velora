// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: TextComposition class is the object that contains
//              the input text. The text from keyboard input
//              is packed in this class when TextInput event is generated.
//              And this class also packs the state of the composition text when
//              the input text is being composed (for EA input, Speech).

using System.ComponentModel;
using System.Windows.Threading;

namespace System.Windows.Input;

public enum TextCompositionAutoComplete
{
    Off = 0,

    On = 1
}

internal enum TextCompositionStage
{
    None = 0,

    Started = 1,

    Done = 2
}

public class TextComposition : DispatcherObject
{
    // If this is true, TextComposition Manager will terminate the compositon automatically.

    // InputDevice for this TextComposition.


    // InputManager for this TextComposition.

    // source of this text composition.

    // The composition string.

    // The control string.

    // The finalized and result string.

    // TextComposition stage.

    // The system composition string.

    // The system string.


    public TextComposition(InputManager inputManager, IInputElement source, string resultText) : this(inputManager,
        source, resultText, TextCompositionAutoComplete.On)
    {
    }

    public TextComposition(InputManager inputManager, IInputElement source, string resultText,
        TextCompositionAutoComplete autoComplete) : this(inputManager, source, resultText, autoComplete,
        InputManager.Current.PrimaryKeyboardDevice)
    {
        // We should avoid using Enum.IsDefined for performance and correct versioning. 
        if (autoComplete is not TextCompositionAutoComplete.Off and
            not TextCompositionAutoComplete.On)
            throw new InvalidEnumArgumentException("autoComplete",
                (int)autoComplete,
                typeof(TextCompositionAutoComplete));
    }

    //
    // An internal constructore to specify InputDevice directly.
    //
    internal TextComposition(InputManager inputManager, IInputElement source, string resultText,
        TextCompositionAutoComplete autoComplete, InputDevice inputDevice)
    {
        _InputManager = inputManager;

        _InputDevice = inputDevice;

        if (resultText == null) throw new ArgumentException(SR.TextComposition_NullResultText);

        Text = resultText;
        CompositionText = "";
        SystemText = "";
        SystemCompositionText = "";
        ControlText = "";

        AutoComplete = autoComplete;

        Stage = TextCompositionStage.None;

        // source of this text composition.
        Source = source;
    }


    [CLSCompliant(false)] public string Text { get; protected set; }

    [CLSCompliant(false)] public string CompositionText { get; protected set; }

    [CLSCompliant(false)] public string SystemText { get; protected set; }

    [CLSCompliant(false)] public string ControlText { get; protected set; }

    [CLSCompliant(false)] public string SystemCompositionText { get; protected set; }

    public TextCompositionAutoComplete AutoComplete { get; }


    internal IInputElement Source { get; }

    // return the input device for this text composition.
    internal InputDevice _InputDevice { get; }

    // return the input manager for this text composition.

    internal InputManager _InputManager { get; }

    // the stage of this text composition
    internal TextCompositionStage Stage { get; set; }


    public virtual void Complete()
    {
        //             VerifyAccess();

        TextCompositionManager.CompleteComposition(this);
    }


    internal void SetText(string resultText)
    {
        Text = resultText;
    }

    internal void SetCompositionText(string compositionText)
    {
        CompositionText = compositionText;
    }


    internal void MakeSystem()
    {
        SystemText = Text;
        SystemCompositionText = CompositionText;

        Text = "";
        CompositionText = "";
        ControlText = "";
    }

    internal void MakeControl()
    {
        // Onlt control char should be in _controlText.
        Debug.Assert(Text.Length == 1 && char.IsControl(Text[0]));

        ControlText = Text;

        Text = "";
        SystemText = "";
        CompositionText = "";
        SystemCompositionText = "";
    }

    internal void ClearTexts()
    {
        Text = "";
        CompositionText = "";
        SystemText = "";
        SystemCompositionText = "";
        ControlText = "";
    }
}