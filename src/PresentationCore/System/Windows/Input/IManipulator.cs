// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public interface IManipulator
{
    int Id { get; }

    Point GetPosition(IInputElement relativeTo);

    event EventHandler Updated;

    void ManipulationEnded(bool cancel);
}