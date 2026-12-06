// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

namespace System.Windows.Interop;

public interface IKeyboardInputSite
{
    IKeyboardInputSink Sink { get; }
    void Unregister();

    bool OnNoMoreTabStops(TraversalRequest request);
}