// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 

namespace System.Windows.Input;

public delegate void ExecutedRoutedEventHandler(object sender, ExecutedRoutedEventArgs e);

public sealed class ExecutedRoutedEventArgs : RoutedEventArgs
{
    internal ExecutedRoutedEventArgs(ICommand command, object parameter)
    {
        ArgumentNullException.ThrowIfNull(command);

        Command = command;
        Parameter = parameter;
    }


    public ICommand Command { get; }

    public object Parameter { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object target)
    {
        var handler = (ExecutedRoutedEventHandler)genericHandler;
        handler(target as DependencyObject, this);
    }
}