// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Input;

[Serializable]
public class TraversalRequest
{
    private bool _wrapped;

    public TraversalRequest(FocusNavigationDirection focusNavigationDirection)
    {
        if (focusNavigationDirection is not FocusNavigationDirection.Next and
            not FocusNavigationDirection.Previous and
            not FocusNavigationDirection.First and
            not FocusNavigationDirection.Last and
            not FocusNavigationDirection.Left and
            not FocusNavigationDirection.Right and
            not FocusNavigationDirection.Up and
            not FocusNavigationDirection.Down)
            throw new InvalidEnumArgumentException("focusNavigationDirection", (int)focusNavigationDirection,
                typeof(FocusNavigationDirection));

        FocusNavigationDirection = focusNavigationDirection;
    }

    public bool Wrapped
    {
        get => _wrapped;
        set => _wrapped = value;
    }

    public FocusNavigationDirection FocusNavigationDirection { get; }
}

public enum FocusNavigationDirection
{
    Next,

    Previous,

    First,

    Last,

    Left,

    Right,

    Up,

    Down

    // If you add a new value you should also add a validation check to TraversalRequest constructor
}