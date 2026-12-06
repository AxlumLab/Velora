// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class VisualStateChangedEventArgs : EventArgs
{
    internal VisualStateChangedEventArgs(VisualState oldState, VisualState newState, FrameworkElement control,
        FrameworkElement stateGroupsRoot)
    {
        OldState = oldState;
        NewState = newState;
        Control = control;
        StateGroupsRoot = stateGroupsRoot;
    }

    public VisualState OldState { get; }

    public VisualState NewState { get; }

    public FrameworkElement Control { get; }

    public FrameworkElement StateGroupsRoot { get; }
}