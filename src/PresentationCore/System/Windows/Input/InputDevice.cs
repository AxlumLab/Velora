// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Threading;

namespace System.Windows.Input;

public abstract class InputDevice : DispatcherObject
{
    public abstract IInputElement Target { get; }

    public abstract PresentationSource ActiveSource { get; }
}