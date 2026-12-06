// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections.Specialized;
using System.Windows.Threading;

namespace System.Windows.Input;

public sealed class CommandManager
{
    public static readonly RoutedEvent PreviewExecutedEvent =
        EventManager.RegisterRoutedEvent("PreviewExecuted",
            RoutingStrategy.Tunnel,
            typeof(ExecutedRoutedEventHandler),
            typeof(CommandManager));

    public static readonly RoutedEvent ExecutedEvent =
        EventManager.RegisterRoutedEvent("Executed",
            RoutingStrategy.Bubble,
            typeof(ExecutedRoutedEventHandler),
            typeof(CommandManager));

    public static readonly RoutedEvent PreviewCanExecuteEvent =
        EventManager.RegisterRoutedEvent("PreviewCanExecute",
            RoutingStrategy.Tunnel,
            typeof(CanExecuteRoutedEventHandler),
            typeof(CommandManager));

    public static readonly RoutedEvent CanExecuteEvent =
        EventManager.RegisterRoutedEvent("CanExecute",
            RoutingStrategy.Bubble,
            typeof(CanExecuteRoutedEventHandler),
            typeof(CommandManager));


    // The CommandManager associated with the current thread
    [ThreadStatic] private static CommandManager _commandManager;

    // This is a Hashtable of CommandBindingCollections keyed on OwnerType
    // Each ItemList holds the registered Class level CommandBindings for that OwnerType
    private static readonly HybridDictionary _classCommandBindings = new();

    // This is a Hashtable of InputBindingCollections keyed on OwnerType
    // Each Item holds the registered Class level CommandBindings for that OwnerType
    private static readonly HybridDictionary _classInputBindings = new();


    private DispatcherOperation _requerySuggestedOperation;


    private CommandManager()
    {
    }


    private static CommandManager Current
    {
        get
        {
            _commandManager ??= new CommandManager();

            return _commandManager;
        }
    }


    public static event EventHandler RequerySuggested
    {
        add => RequerySuggestedEventManager.AddHandler(null, value);
        remove => RequerySuggestedEventManager.RemoveHandler(null, value);
    }

    public static void AddPreviewExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.AddHandler(PreviewExecutedEvent, handler);
    }

    public static void RemovePreviewExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.RemoveHandler(PreviewExecutedEvent, handler);
    }

    public static void AddExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.AddHandler(ExecutedEvent, handler);
    }

    public static void RemoveExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.RemoveHandler(ExecutedEvent, handler);
    }

    public static void AddPreviewCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.AddHandler(PreviewCanExecuteEvent, handler);
    }

    public static void RemovePreviewCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.RemoveHandler(PreviewCanExecuteEvent, handler);
    }

    public static void AddCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.AddHandler(CanExecuteEvent, handler);
    }

    public static void RemoveCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);

        element.RemoveHandler(CanExecuteEvent, handler);
    }


    public static void RegisterClassInputBinding(Type type, InputBinding inputBinding)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(inputBinding);

        lock (_classInputBindings.SyncRoot)
        {
            if (_classInputBindings[type] is not InputBindingCollection inputBindings)
            {
                inputBindings = new InputBindingCollection();
                _classInputBindings[type] = inputBindings;
            }

            inputBindings.Add(inputBinding);

            if (!inputBinding.IsFrozen) inputBinding.Freeze();
        }
    }

    public static void RegisterClassCommandBinding(Type type, CommandBinding commandBinding)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(commandBinding);

        lock (_classCommandBindings.SyncRoot)
        {
            if (_classCommandBindings[type] is not CommandBindingCollection bindings)
            {
                bindings = new CommandBindingCollection();
                _classCommandBindings[type] = bindings;
            }

            bindings.Add(commandBinding);
        }
    }

    public static void InvalidateRequerySuggested()
    {
        Current.RaiseRequerySuggested();
    }

    internal static void TranslateInput(IInputElement targetElement, InputEventArgs inputEventArgs)
    {
        if (targetElement == null || inputEventArgs == null) return;

        ICommand command = null;
        IInputElement target = null;
        object parameter = null;

        // Determine UIElement/ContentElement/Neither type
        var targetElementAsDO = targetElement as DependencyObject;
        var isUIElement = targetElementAsDO is UIElement;
        var isContentElement = !isUIElement && targetElementAsDO is ContentElement;
        var isUIElement3D = !isUIElement && !isContentElement && targetElementAsDO is UIElement3D;

        // Step 1: Check local input bindings
        InputBindingCollection localInputBindings = null;
        if (isUIElement)
            localInputBindings = ((UIElement)targetElement).InputBindingsInternal;
        else if (isContentElement)
            localInputBindings = ((ContentElement)targetElement).InputBindingsInternal;
        else if (isUIElement3D) localInputBindings = ((UIElement3D)targetElement).InputBindingsInternal;

        if (localInputBindings != null)
        {
            var inputBinding = localInputBindings.FindMatch(targetElement, inputEventArgs);
            if (inputBinding != null)
            {
                command = inputBinding.Command;
                target = inputBinding.CommandTarget;
                parameter = inputBinding.CommandParameter;
            }
        }

        // Step 2: If no command, check class input bindings
        if (command == null)
            lock (_classInputBindings.SyncRoot)
            {
                var classType = targetElement.GetType();
                while (classType != null)
                {
                    if (_classInputBindings[classType] is InputBindingCollection classInputBindings)
                    {
                        var inputBinding = classInputBindings.FindMatch(targetElement, inputEventArgs);
                        if (inputBinding != null)
                        {
                            command = inputBinding.Command;
                            target = inputBinding.CommandTarget;
                            parameter = inputBinding.CommandParameter;
                            break;
                        }
                    }

                    classType = classType.BaseType;
                }
            }

        // Step 3: If no command, check local command bindings
        if (command == null)
        {
            // Check for the instance level ones Next
            CommandBindingCollection localCommandBindings = null;
            if (isUIElement)
                localCommandBindings = ((UIElement)targetElement).CommandBindingsInternal;
            else if (isContentElement)
                localCommandBindings = ((ContentElement)targetElement).CommandBindingsInternal;
            else if (isUIElement3D) localCommandBindings = ((UIElement3D)targetElement).CommandBindingsInternal;

            if (localCommandBindings != null) command = localCommandBindings.FindMatch(targetElement, inputEventArgs);
        }

        // Step 4: If no command, look at class command bindings
        if (command == null)
            lock (_classCommandBindings.SyncRoot)
            {
                var classType = targetElement.GetType();
                while (classType != null)
                {
                    if (_classCommandBindings[classType] is CommandBindingCollection classCommandBindings)
                    {
                        command = classCommandBindings.FindMatch(targetElement, inputEventArgs);
                        if (command != null) break;
                    }

                    classType = classType.BaseType;
                }
            }

        // Step 5: If found a command, then execute it (unless it is
        // the special "NotACommand" command, which we simply ignore without
        // setting Handled=true, so that the input bubbles up to the parent)
        if (command != null && command != ApplicationCommands.NotACommand)
        {
            // We currently do not support declaring the element with focus as the target
            // element by setting target == null.  Instead, we interpret a null target to indicate
            // the element that we are routing the event through, e.g. the targetElement parameter.
            target ??= targetElement;

            var continueRouting = false;

            if (command is RoutedCommand routedCommand)
            {
                if (routedCommand.CriticalCanExecute(parameter,
                        target,
                        inputEventArgs.UserInitiated,
                        out continueRouting))
                {
                    // If the command can be executed, we never continue to route the
                    // input event.
                    continueRouting = false;

                    ExecuteCommand(routedCommand, parameter, target, inputEventArgs);
                }
            }
            else
            {
                if (command.CanExecute(parameter)) command.Execute(parameter);
            }

            // If we mapped an input event to a command, we should always
            // handle the input event - regardless of whether the command
            // was executed or not.  Unless the CanExecute handler told us
            // to continue the route.
            inputEventArgs.Handled = !continueRouting;
        }
    }

    private static bool ExecuteCommand(RoutedCommand routedCommand, object parameter, IInputElement target,
        InputEventArgs inputEventArgs)
    {
        return routedCommand.ExecuteCore(parameter, target, inputEventArgs.UserInitiated);
    }

    internal static void OnCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        if (sender != null && e != null && e.Command != null)
        {
            FindCommandBinding(sender, e, e.Command, false);

            if (!e.Handled && e.RoutedEvent == CanExecuteEvent)
                if (sender is DependencyObject d)
                    if (FocusManager.GetIsFocusScope(d))
                    {
                        // This element is a focus scope.
                        // Try to transfer the event to its parent focus scope's focused element.
                        var focusedElement = GetParentScopeFocusedElement(d);
                        if (focusedElement != null) TransferEvent(focusedElement, e);
                    }
        }
    }

    private static bool CanExecuteCommandBinding(object sender, CanExecuteRoutedEventArgs e,
        CommandBinding commandBinding)
    {
        commandBinding.OnCanExecute(sender, e);
        return e.CanExecute || e.Handled;
    }

    internal static void OnExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender != null && e != null && e.Command != null)
        {
            FindCommandBinding(sender, e, e.Command, true);

            if (!e.Handled && e.RoutedEvent == ExecutedEvent)
                if (sender is DependencyObject d)
                    if (FocusManager.GetIsFocusScope(d))
                    {
                        // This element is a focus scope.
                        // Try to transfer the event to its parent focus scope's focused element.
                        var focusedElement = GetParentScopeFocusedElement(d);
                        if (focusedElement != null) TransferEvent(focusedElement, e);
                    }
        }
    }

    private static bool ExecuteCommandBinding(object sender, ExecutedRoutedEventArgs e, CommandBinding commandBinding)
    {
        commandBinding.OnExecuted(sender, e);
        return e.Handled;
    }

    internal static void OnCommandDevice(object sender, CommandDeviceEventArgs e)
    {
        if (sender != null && e != null && e.Command != null)
        {
            CanExecuteRoutedEventArgs canExecuteArgs = new(e.Command, null)
            {
                RoutedEvent = CanExecuteEvent,
                Source = sender
            };
            OnCanExecute(sender, canExecuteArgs);

            if (canExecuteArgs.CanExecute)
            {
                ExecutedRoutedEventArgs executedArgs = new(e.Command, null)
                {
                    RoutedEvent = ExecutedEvent,
                    Source = sender
                };
                OnExecuted(sender, executedArgs);

                if (executedArgs.Handled) e.Handled = true;
            }
        }
    }

    private static void FindCommandBinding(object sender, RoutedEventArgs e, ICommand command, bool execute)
    {
        // Check local command bindings
        var commandBindings = sender switch
        {
            UIElement uiElement => uiElement.CommandBindingsInternal,
            ContentElement contentElement => contentElement.CommandBindingsInternal,
            UIElement3D uiElement3d => uiElement3d.CommandBindingsInternal,
            _ => default
        };
        if (commandBindings is not null) FindCommandBinding(commandBindings, sender, e, command, execute);

        var senderType = sender.GetType();

        // If no command binding is found, check class command bindings
        // First find the relevant command bindings, under the lock.
        // Most of the time there are no such bindings;  most of the rest of
        // the time there is only one.   Lazy-allocate with this in mind.
        ValueTuple<Type, CommandBinding>? tuple = default; // zero or one binding
        List<ValueTuple<Type, CommandBinding>> list = default; // more than one

        lock (_classCommandBindings.SyncRoot)
        {
            // Check from the current type to all the base types
            var classType = senderType;
            while (classType is not null)
            {
                if (_classCommandBindings[classType] is CommandBindingCollection classCommandBindings)
                {
                    var index = 0;
                    while (true)
                    {
                        var commandBinding = classCommandBindings.FindMatch(command, ref index);
                        if (commandBinding is null) break;

                        if (tuple is null)
                        {
                            tuple = ValueTuple.Create(classType, commandBinding);
                        }
                        else
                        {
                            list ??= new List<ValueTuple<Type, CommandBinding>>(8)
                            {
                                // We know that tuple cannot be null here
                                tuple.Value
                            };
                            list.Add(new ValueTuple<Type, CommandBinding>(classType, commandBinding));
                        }
                    }
                }

                classType = classType.BaseType;
            }
        }

        // execute the bindings.  This can call into user code, so it must
        // be done outside the lock to avoid deadlock.
        if (list is not null)
        {
            // more than one binding
            var exArgs = execute ? (ExecutedRoutedEventArgs)e : default;
            var canExArgs = execute ? default : (CanExecuteRoutedEventArgs)e;
            for (var i = 0; i < list.Count; ++i)
            {
                // invoke the binding
                if ((!execute || !ExecuteCommandBinding(sender, exArgs, list[i].Item2)) &&
                    (execute || !CanExecuteCommandBinding(sender, canExArgs, list[i].Item2))) continue;
                // if it succeeds, advance past the remaining bindings for this type
                var classType = list[i].Item1;
                while (++i < list.Count && list[i].Item1 == classType)
                {
                    // no body needed
                }

                --i; // back up, so that the outer for-loop advances to the right place
            }
        }
        else if (tuple is var (_, commandBinding))
        {
            // only one binding
            if (execute)
                ExecuteCommandBinding(sender, (ExecutedRoutedEventArgs)e, commandBinding);
            else
                CanExecuteCommandBinding(sender, (CanExecuteRoutedEventArgs)e, commandBinding);
        }
    }

    private static void FindCommandBinding(CommandBindingCollection commandBindings, object sender, RoutedEventArgs e,
        ICommand command, bool execute)
    {
        var index = 0;
        while (true)
        {
            var commandBinding = commandBindings.FindMatch(command, ref index);
            if (HandleCommandBinding(sender, e, commandBinding, execute)) break;
        }
    }

    private static bool HandleCommandBinding(object sender, RoutedEventArgs e, CommandBinding commandBinding,
        bool execute)
    {
        return commandBinding is null ||
               (execute && ExecuteCommandBinding(sender, (ExecutedRoutedEventArgs)e, commandBinding)) ||
               (!execute && CanExecuteCommandBinding(sender, (CanExecuteRoutedEventArgs)e, commandBinding));
    }

    private static void TransferEvent(IInputElement newSource, CanExecuteRoutedEventArgs e)
    {
        if (e.Command is RoutedCommand command)
            try
            {
                e.CanExecute = command.CanExecute(e.Parameter, newSource);
            }
            finally
            {
                e.Handled = true;
            }
    }

    private static void TransferEvent(IInputElement newSource, ExecutedRoutedEventArgs e)
    {
        if (e.Command is RoutedCommand command)
            try
            {
                // SecurityCritical: Must not modify UserInitiated
                command.ExecuteCore(e.Parameter, newSource, e.UserInitiated);
            }
            finally
            {
                e.Handled = true;
            }
    }

    private static IInputElement GetParentScopeFocusedElement(DependencyObject childScope)
    {
        var parentScope = GetParentScope(childScope);
        if (parentScope != null)
        {
            var focusedElement = FocusManager.GetFocusedElement(parentScope);
            if (focusedElement != null && !ContainsElement(childScope, focusedElement as DependencyObject))
                // The focused element from the parent focus scope is not within the focus scope
                // of the current element.
                return focusedElement;
        }

        return null;
    }

    private static DependencyObject GetParentScope(DependencyObject childScope)
    {
        // Get the parent element of the childScope element
        DependencyObject parent = null;
        var element = childScope as UIElement;
        var contentElement = element == null ? childScope as ContentElement : null;
        var element3D = element == null && contentElement == null ? childScope as UIElement3D : null;

        if (element != null)
            parent = element.GetUIParent(true);
        else if (contentElement != null)
            parent = contentElement.GetUIParent(true);
        else if (element3D != null) parent = element3D.GetUIParent(true);

        if (parent != null)
            // Get the next focus scope above this one
            return FocusManager.GetFocusScope(parent);

        return null;
    }

    private static bool ContainsElement(DependencyObject scope, DependencyObject child)
    {
        if (child != null)
        {
            var parentScope = FocusManager.GetFocusScope(child);
            while (parentScope != null)
            {
                if (parentScope == scope)
                    // A parent scope matches the scope we are looking for
                    return true;
                parentScope = GetParentScope(parentScope);
            }
        }

        return false;
    }


    private void RaiseRequerySuggested()
    {
        if (_requerySuggestedOperation == null)
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            if (dispatcher != null && !dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished)
                _requerySuggestedOperation = dispatcher.BeginInvoke(DispatcherPriority.Background,
                    new DispatcherOperationCallback(RaiseRequerySuggested), null);
        }
    }

    private object RaiseRequerySuggested(object obj)
    {
        // Call the RequerySuggested handlers
        _requerySuggestedOperation = null;

        if (PrivateRequerySuggested != null)
            PrivateRequerySuggested(null, EventArgs.Empty);

        return null;
    }

    private event EventHandler PrivateRequerySuggested;

    private class RequerySuggestedEventManager : WeakEventManager
    {
        //
        //  Constructors
        //

        private RequerySuggestedEventManager()
        {
        }


        //
        //  Private Properties
        //

        // get the event manager for the current thread
        private static RequerySuggestedEventManager CurrentManager
        {
            get
            {
                var managerType = typeof(RequerySuggestedEventManager);
                var manager = (RequerySuggestedEventManager)GetCurrentManager(managerType);

                // at first use, create and register a new manager
                if (manager == null)
                {
                    manager = new RequerySuggestedEventManager();
                    SetCurrentManager(managerType, manager);
                }

                return manager;
            }
        }


        //
        //  Public Methods
        //

        public static void AddHandler(CommandManager source, EventHandler handler)
        {
            if (handler == null)
                return; // 4.0-compat;  should be:  throw new ArgumentNullException("handler");

            CurrentManager.ProtectedAddHandler(source, handler);
        }

        public static void RemoveHandler(CommandManager source, EventHandler handler)
        {
            if (handler == null)
                return; // 4.0-compat;  should be:  throw new ArgumentNullException("handler");

            CurrentManager.ProtectedRemoveHandler(source, handler);
        }


        //
        //  Protected Methods
        //

        protected override ListenerList NewListenerList()
        {
            return new ListenerList();
        }

        protected override void StartListening(object source)
        {
            var typedSource = Current;
            typedSource.PrivateRequerySuggested += OnRequerySuggested;
        }

        protected override void StopListening(object source)
        {
            var typedSource = Current;
            typedSource.PrivateRequerySuggested -= OnRequerySuggested;
        }


        //
        //  Private Methods
        //

        // event handler for CurrentChanged event
        private void OnRequerySuggested(object sender, EventArgs args)
        {
            DeliverEvent(sender, args);
        }
    }
}