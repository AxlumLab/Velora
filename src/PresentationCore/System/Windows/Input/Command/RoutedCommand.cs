// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal.PresentationCore;
using System.Windows.Markup;

namespace System.Windows.Input;

[TypeConverter("System.Windows.Input.CommandConverter, PresentationFramework, Version=" + BuildInfo.WCP_VERSION +
               ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN + ", Custom=null")]
[ValueSerializer("System.Windows.Input.CommandValueSerializer, PresentationFramework, Version=" +
                 BuildInfo.WCP_VERSION + ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN +
                 ", Custom=null")]
public class RoutedCommand : ICommand
{
    private PrivateFlags _flags;
    private InputGestureCollection _inputGestureCollection;

    public RoutedCommand()
    {
        Name = string.Empty;
        OwnerType = null;
        _inputGestureCollection = null;
    }

    public RoutedCommand(string name, Type ownerType) : this(name, ownerType, null)
    {
    }

    public RoutedCommand(string name, Type ownerType, InputGestureCollection inputGestures)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0) throw new ArgumentException(SR.StringEmpty, nameof(name));

        ArgumentNullException.ThrowIfNull(ownerType);

        Name = name;
        OwnerType = ownerType;
        _inputGestureCollection = inputGestures;
    }

    internal RoutedCommand(string name, Type ownerType, byte commandId) : this(name, ownerType, null)
    {
        CommandId = commandId;
    }


    public string Name { get; }

    public Type OwnerType { get; }

    internal byte CommandId { get; }

    public InputGestureCollection InputGestures
    {
        get
        {
            if (InputGesturesInternal == null) _inputGestureCollection = new InputGestureCollection();
            return _inputGestureCollection;
        }
    }

    internal InputGestureCollection InputGesturesInternal
    {
        get
        {
            if (_inputGestureCollection == null && AreInputGesturesDelayLoaded)
            {
                _inputGestureCollection = GetInputGestures();
                AreInputGesturesDelayLoaded = false;
            }

            return _inputGestureCollection;
        }
    }

    internal bool IsBlockedByRM
    {
        get => ReadPrivateFlag(PrivateFlags.IsBlockedByRM);

        set => WritePrivateFlag(PrivateFlags.IsBlockedByRM, value);
    }

    internal bool AreInputGesturesDelayLoaded
    {
        get => ReadPrivateFlag(PrivateFlags.AreInputGesturesDelayLoaded);


        set => WritePrivateFlag(PrivateFlags.AreInputGesturesDelayLoaded, value);
    }


    void ICommand.Execute(object parameter)
    {
        Execute(parameter, FilterInputElement(Keyboard.FocusedElement));
    }

    bool ICommand.CanExecute(object parameter)
    {
        return CanExecuteImpl(parameter, FilterInputElement(Keyboard.FocusedElement), false, out var unused);
    }

    public event EventHandler CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }


    public void Execute(object parameter, IInputElement target)
    {
        // We only support UIElement, ContentElement and UIElement3D
        if (target != null && !InputElement.IsValid(target))
            throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, target.GetType()));

        target ??= FilterInputElement(Keyboard.FocusedElement);

        ExecuteImpl(parameter, target, false);
    }

    public bool CanExecute(object parameter, IInputElement target)
    {
        return CriticalCanExecute(parameter, target, false, out var unused);
    }

    internal bool CriticalCanExecute(object parameter, IInputElement target, bool trusted, out bool continueRouting)
    {
        // We only support UIElement, ContentElement and UIElement3D
        if (target != null && !InputElement.IsValid(target))
            throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, target.GetType()));

        target ??= FilterInputElement(Keyboard.FocusedElement);

        return CanExecuteImpl(parameter, target, trusted, out continueRouting);
    }

    private InputGestureCollection GetInputGestures()
    {
        if (OwnerType == typeof(ApplicationCommands))
            return ApplicationCommands.LoadDefaultGestureFromResource(CommandId);

        if (OwnerType == typeof(NavigationCommands))
            return NavigationCommands.LoadDefaultGestureFromResource(CommandId);

        if (OwnerType == typeof(MediaCommands)) return MediaCommands.LoadDefaultGestureFromResource(CommandId);

        if (OwnerType == typeof(ComponentCommands)) return ComponentCommands.LoadDefaultGestureFromResource(CommandId);
        return new InputGestureCollection();
    }


    private static IInputElement FilterInputElement(IInputElement elem)
    {
        // We only support UIElement, ContentElement, and UIElement3D
        if (elem != null && InputElement.IsValid(elem)) return elem;

        return null;
    }

    private bool CanExecuteImpl(object parameter, IInputElement target, bool trusted, out bool continueRouting)
    {
        // If blocked by rights-management fall through and return false
        if (target != null && !IsBlockedByRM)
        {
            // Raise the Preview Event, check the Handled value, and raise the regular event.
            CanExecuteRoutedEventArgs args = new(this, parameter)
            {
                RoutedEvent = CommandManager.PreviewCanExecuteEvent
            };
            CriticalCanExecuteWrapper(parameter, target, trusted, args);
            if (!args.Handled)
            {
                args.RoutedEvent = CommandManager.CanExecuteEvent;
                CriticalCanExecuteWrapper(parameter, target, trusted, args);
            }

            continueRouting = args.ContinueRouting;
            return args.CanExecute;
        }

        continueRouting = false;
        return false;
    }

    private void CriticalCanExecuteWrapper(object parameter, IInputElement target, bool trusted,
        CanExecuteRoutedEventArgs args)
    {
        // This cast is ok since we are already testing for UIElement, ContentElement, or UIElement3D
        // both of which derive from DO
        var targetAsDO = (DependencyObject)target;

        if (targetAsDO is UIElement uie)
            uie.RaiseEvent(args, trusted);
        else if (targetAsDO is ContentElement ce)
            ce.RaiseEvent(args, trusted);
        else if (targetAsDO is UIElement3D uie3D) uie3D.RaiseEvent(args, trusted);
    }

    internal bool ExecuteCore(object parameter, IInputElement target, bool userInitiated)
    {
        target ??= FilterInputElement(Keyboard.FocusedElement);

        return ExecuteImpl(parameter, target, userInitiated);
    }

    private bool ExecuteImpl(object parameter, IInputElement target, bool userInitiated)
    {
        // If blocked by rights-management fall through and return false
        if (target != null && !IsBlockedByRM)
        {
            var targetUIElement = target as UIElement;
            ContentElement targetAsContentElement = null;
            UIElement3D targetAsUIElement3D = null;

            // Raise the Preview Event and check for Handled value, and
            // Raise the regular ExecuteEvent.
            ExecutedRoutedEventArgs args = new(this, parameter)
            {
                RoutedEvent = CommandManager.PreviewExecutedEvent
            };

            if (targetUIElement != null)
            {
                targetUIElement.RaiseEvent(args, userInitiated);
            }
            else
            {
                targetAsContentElement = target as ContentElement;
                if (targetAsContentElement != null)
                {
                    targetAsContentElement.RaiseEvent(args, userInitiated);
                }
                else
                {
                    targetAsUIElement3D = target as UIElement3D;
                    targetAsUIElement3D?.RaiseEvent(args, userInitiated);
                }
            }

            if (!args.Handled)
            {
                args.RoutedEvent = CommandManager.ExecutedEvent;
                if (targetUIElement != null)
                    targetUIElement.RaiseEvent(args, userInitiated);
                else if (targetAsContentElement != null)
                    targetAsContentElement.RaiseEvent(args, userInitiated);
                else
                    targetAsUIElement3D?.RaiseEvent(args, userInitiated);
            }

            return args.Handled;
        }

        return false;
    }


    private void WritePrivateFlag(PrivateFlags bit, bool value)
    {
        if (value)
            _flags |= bit;
        else
            _flags &= ~bit;
    }

    private bool ReadPrivateFlag(PrivateFlags bit)
    {
        return (_flags & bit) != 0;
    }

    private enum PrivateFlags : byte
    {
        IsBlockedByRM = 0x01,
        AreInputGesturesDelayLoaded = 0x02
    }
    //it represents one of the CommandID enums defined by each of the command types and will be cast to one of them when used.
}