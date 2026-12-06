// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 

namespace System.Windows.Input;

public class CommandBinding
{
    private ICommand _command;

    public CommandBinding()
    {
    }

    public CommandBinding(ICommand command)
        : this(command, null, null)
    {
    }

    public CommandBinding(ICommand command, ExecutedRoutedEventHandler executed)
        : this(command, executed, null)
    {
    }

    public CommandBinding(ICommand command, ExecutedRoutedEventHandler executed,
        CanExecuteRoutedEventHandler canExecute)
    {
        ArgumentNullException.ThrowIfNull(command);
        _command = command;

        if (executed is not null) Executed += executed;
        if (canExecute is not null) CanExecute += canExecute;
    }


    [Localizability(LocalizationCategory.NeverLocalize)] // cannot be localized        
    public ICommand Command
    {
        get => _command;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _command = value;
        }
    }


    public event ExecutedRoutedEventHandler PreviewExecuted;

    public event ExecutedRoutedEventHandler Executed;

    public event CanExecuteRoutedEventHandler PreviewCanExecute;

    public event CanExecuteRoutedEventHandler CanExecute;


    internal void OnCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        if (e.Handled) return;
        if (e.RoutedEvent == CommandManager.CanExecuteEvent)
        {
            if (CanExecute is null)
            {
                if (e.CanExecute) return;
                // If there is an Executed handler, then the command can be executed.
                if (Executed is null) return;
                e.CanExecute = true;
                e.Handled = true;
            }
            else
            {
                CanExecute(sender, e);
                if (e.CanExecute) e.Handled = true;
            }
        }
        else // e.RoutedEvent == CommandManager.PreviewCanExecuteEvent
        {
            if (PreviewCanExecute is null) return;
            PreviewCanExecute(sender, e);
            if (e.CanExecute) e.Handled = true;
        }
    }

    private bool CheckCanExecute(object sender, ExecutedRoutedEventArgs e)
    {
        CanExecuteRoutedEventArgs canExecuteArgs = new(e.Command, e.Parameter)
        {
            RoutedEvent = CommandManager.CanExecuteEvent,
            // Since we don't actually raise this event, we have to explicitly set the source.
            Source = e.OriginalSource
        };

        canExecuteArgs.OverrideSource(e.Source);

        OnCanExecute(sender, canExecuteArgs);

        return canExecuteArgs.CanExecute;
    }

    internal void OnExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (e.Handled) return;
        if (e.RoutedEvent == CommandManager.ExecutedEvent)
        {
            if (Executed is null) return;
            if (!CheckCanExecute(sender, e)) return;
            Debug.Assert(Executed != null, nameof(Executed) + " != null");
            Executed(sender, e);
            e.Handled = true;
        }
        else // e.RoutedEvent == CommandManager.PreviewExecutedEvent
        {
            if (PreviewExecuted is null) return;
            if (!CheckCanExecute(sender, e)) return;
            Debug.Assert(PreviewExecuted != null, nameof(PreviewExecuted) + " != null");
            PreviewExecuted(sender, e);
            e.Handled = true;
        }
    }
}