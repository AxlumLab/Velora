// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;
using System.Windows.Input;

namespace MS.Internal.Commands;

internal static class CommandHelpers
{
    // Lots of specialized registration methods to avoid new'ing up more common stuff (like InputGesture's) at the callsite, as that's frequently
    // repeated and increases code size.  Do it once, here.  

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, null);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        InputGesture inputGesture)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, null, inputGesture);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        Key key)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, null, new KeyGesture(key));
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        InputGesture inputGesture, InputGesture inputGesture2)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, null, inputGesture,
            inputGesture2);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler, InputGesture inputGesture)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler,
            inputGesture);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler, Key key)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler,
            new KeyGesture(key));
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler, InputGesture inputGesture,
        InputGesture inputGesture2)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler,
            inputGesture, inputGesture2);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler,
        InputGesture inputGesture, InputGesture inputGesture2, InputGesture inputGesture3, InputGesture inputGesture4)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler,
            inputGesture, inputGesture2, inputGesture3, inputGesture4);
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command, Key key,
        ModifierKeys modifierKeys,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler,
            new KeyGesture(key, modifierKeys));
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        string srid1, string srid2)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, null,
            KeyGesture.CreateFromResourceStrings(SR.GetResourceString(srid1), SR.GetResourceString(srid2)));
    }

    internal static void RegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler, string srid1, string srid2)
    {
        PrivateRegisterCommandHandler(controlType, command, executedRoutedEventHandler, canExecuteRoutedEventHandler,
            KeyGesture.CreateFromResourceStrings(SR.GetResourceString(srid1), SR.GetResourceString(srid2)));
    }

    // 'params' based method is private.  Call sites that use this bloat unwittingly due to implicit construction of the params array that goes into IL.
    private static void PrivateRegisterCommandHandler(Type controlType, RoutedCommand command,
        ExecutedRoutedEventHandler executedRoutedEventHandler,
        CanExecuteRoutedEventHandler canExecuteRoutedEventHandler, params ReadOnlySpan<InputGesture> inputGestures)
    {
        // Validate parameters
        Debug.Assert(controlType != null);
        Debug.Assert(command != null);
        Debug.Assert(executedRoutedEventHandler != null);
        // All other parameters may be null

        // Create command link for this command
        CommandManager.RegisterClassCommandBinding(controlType,
            new CommandBinding(command, executedRoutedEventHandler, canExecuteRoutedEventHandler));

        // Create additional input binding for this command
        for (var i = 0; i < inputGestures.Length; i++)
            CommandManager.RegisterClassInputBinding(controlType, new InputBinding(command, inputGestures[i]));
    }

    internal static bool CanExecuteCommandSource(ICommandSource commandSource)
    {
        var command = commandSource.Command;
        if (command != null)
        {
            var parameter = commandSource.CommandParameter;
            var target = commandSource.CommandTarget;

            if (command is RoutedCommand routed)
            {
                target ??= commandSource as IInputElement;
                return routed.CanExecute(parameter, target);
            }

            return command.CanExecute(parameter);
        }

        return false;
    }

    internal static void ExecuteCommandSource(ICommandSource commandSource)
    {
        CriticalExecuteCommandSource(commandSource, false);
    }

    internal static void CriticalExecuteCommandSource(ICommandSource commandSource, bool userInitiated)
    {
        var command = commandSource.Command;
        if (command != null)
        {
            var parameter = commandSource.CommandParameter;
            var target = commandSource.CommandTarget;

            if (command is RoutedCommand routed)
            {
                target ??= commandSource as IInputElement;
                if (routed.CanExecute(parameter, target)) routed.ExecuteCore(parameter, target, userInitiated);
            }
            else if (command.CanExecute(parameter))
            {
                command.Execute(parameter);
            }
        }
    }

    // This allows a caller to override its ICommandSource values (used by Button and ScrollBar)
    internal static void ExecuteCommand(ICommand command, object parameter, IInputElement target)
    {
        if (command is RoutedCommand routed)
        {
            if (routed.CanExecute(parameter, target)) routed.Execute(parameter, target);
        }
        else if (command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }
    }
}