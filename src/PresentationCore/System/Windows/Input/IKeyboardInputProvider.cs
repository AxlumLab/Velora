// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal interface IKeyboardInputProvider : IInputProvider
{
    bool AcquireFocus(bool checkOnly);
}