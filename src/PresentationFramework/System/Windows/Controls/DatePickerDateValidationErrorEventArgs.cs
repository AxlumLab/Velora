// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

public class DatePickerDateValidationErrorEventArgs : EventArgs
{
    public DatePickerDateValidationErrorEventArgs(Exception exception, string text)
    {
        Text = text;
        Exception = exception;
    }

    public Exception Exception { get; private set; }

    public string Text { get; private set; }

    public bool ThrowException { get; set; }
}