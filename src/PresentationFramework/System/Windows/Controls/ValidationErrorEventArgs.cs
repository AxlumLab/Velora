// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//      EventArgs for ValidationError event.
//
// See specs at Validation.mht
//

using MS.Internal;

namespace System.Windows.Controls;

public enum ValidationErrorEventAction
{
    Added,
    Removed
}

public class ValidationErrorEventArgs : RoutedEventArgs
{
    internal ValidationErrorEventArgs(ValidationError validationError, ValidationErrorEventAction action)
    {
        Invariant.Assert(validationError != null);

        RoutedEvent = Validation.ErrorEvent;
        Error = validationError;
        Action = action;
    }


    public ValidationError Error { get; }

    public ValidationErrorEventAction Action { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ValidationErrorEventArgs>)genericHandler;

        handler(genericTarget, this);
    }
}