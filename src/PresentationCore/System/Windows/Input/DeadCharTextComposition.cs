// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: the DeadCharTextComposition class
//
//

namespace System.Windows.Input;

internal sealed class DeadCharTextComposition : TextComposition
{
    // If this is true, the text has been composed with actual char.


    internal DeadCharTextComposition(InputManager inputManager, IInputElement source, string text,
        TextCompositionAutoComplete autoComplete, InputDevice inputDevice) : base(inputManager, source, text,
        autoComplete, inputDevice)
    {
    }


    internal bool Composed { get; set; }
}