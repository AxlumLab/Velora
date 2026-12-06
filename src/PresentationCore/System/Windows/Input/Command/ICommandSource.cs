// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public interface ICommandSource
{
    ICommand Command { get; }

    object CommandParameter { get; }

    IInputElement CommandTarget { get; }
}