// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: TextCompositionEventArgs class
//
//

namespace System.Windows.Input;

public class TextCompositionEventArgs : InputEventArgs
{
    // The target TextComposition object of this event.

    public TextCompositionEventArgs(InputDevice inputDevice, TextComposition composition) : base(inputDevice,
        Environment.TickCount)
    {
        ArgumentNullException.ThrowIfNull(composition);

        TextComposition = composition;
    }

    public TextComposition TextComposition { get; }

    public string Text => TextComposition.Text;

    public string SystemText => TextComposition.SystemText;

    public string ControlText => TextComposition.ControlText;

    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (TextCompositionEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}