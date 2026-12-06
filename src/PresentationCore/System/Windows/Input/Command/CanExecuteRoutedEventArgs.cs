// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public delegate void CanExecuteRoutedEventHandler(object sender, CanExecuteRoutedEventArgs e);

public sealed class CanExecuteRoutedEventArgs : RoutedEventArgs
{
    internal CanExecuteRoutedEventArgs(ICommand command, object parameter)
    {
        ArgumentNullException.ThrowIfNull(command);

        Command = command;
        Parameter = parameter;
    }


    public ICommand Command { get; }

    public object Parameter { get; }

    public bool CanExecute { get; set; }

    public bool ContinueRouting { get; set; }


    protected override void InvokeEventHandler(Delegate genericHandler, object target)
    {
        var handler = (CanExecuteRoutedEventHandler)genericHandler;
        handler(target as DependencyObject, this);
    }
}