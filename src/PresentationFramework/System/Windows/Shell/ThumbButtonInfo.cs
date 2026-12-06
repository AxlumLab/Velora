// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Shell;

public sealed class ThumbButtonInfo : Freezable, ICommandSource
{
    public static readonly DependencyProperty VisibilityProperty = DependencyProperty.Register(
        "Visibility",
        typeof(Visibility),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(Visibility.Visible));

    public static readonly DependencyProperty DismissWhenClickedProperty = DependencyProperty.Register(
        "DismissWhenClicked",
        typeof(bool),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(false));

    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
        "ImageSource",
        typeof(ImageSource),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(null));

    public static readonly DependencyProperty IsBackgroundVisibleProperty = DependencyProperty.Register(
        "IsBackgroundVisible",
        typeof(bool),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(true));

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        "Description",
        typeof(string),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(
            string.Empty,
            null,
            CoerceDescription));

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        "IsEnabled",
        typeof(bool),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(
            true,
            null,
            (d, e) => ((ThumbButtonInfo)d).CoerceIsEnabledValue(e)));

    public static readonly DependencyProperty IsInteractiveProperty = DependencyProperty.Register(
        "IsInteractive",
        typeof(bool),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(true));

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        "Command",
        typeof(ICommand),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(
            null,
            (d, e) => ((ThumbButtonInfo)d).OnCommandChanged(e)));

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        "CommandParameter",
        typeof(object),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(
            null,
            (d, e) => ((ThumbButtonInfo)d).UpdateCanExecute()));

    // .Net property deferred to ICommandSource region.

    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
        "CommandTarget",
        typeof(IInputElement),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(
            null,
            (d, e) => ((ThumbButtonInfo)d).UpdateCanExecute()));

    // .Net property deferred to ICommandSource region.

    private static readonly DependencyProperty _CanExecuteProperty = DependencyProperty.Register(
        "_CanExecute",
        typeof(bool),
        typeof(ThumbButtonInfo),
        new PropertyMetadata(
            true,
            (d, e) => d.CoerceValue(IsEnabledProperty)));

    public Visibility Visibility
    {
        get => (Visibility)GetValue(VisibilityProperty);
        set => SetValue(VisibilityProperty, value);
    }

    public bool DismissWhenClicked
    {
        get => (bool)GetValue(DismissWhenClickedProperty);
        set => SetValue(DismissWhenClickedProperty, value);
    }

    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    public bool IsBackgroundVisible
    {
        get => (bool)GetValue(IsBackgroundVisibleProperty);
        set => SetValue(IsBackgroundVisibleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    private bool CanExecute
    {
        get => (bool)GetValue(_CanExecuteProperty);
        set => SetValue(_CanExecuteProperty, value);
    }


    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    protected override Freezable CreateInstanceCore()
    {
        return new ThumbButtonInfo();
    }

    // The THUMBBUTTON struct has a hard-coded length for this field of 260.
    private static object CoerceDescription(DependencyObject d, object value)
    {
        var text = (string)value;

        if (text != null && text.Length >= 260)
            // Account for the NULL in native LPWSTRs
            text = text[..259];

        return text;
    }

    private object CoerceIsEnabledValue(object value)
    {
        var enabled = (bool)value;
        return enabled && CanExecute;
    }

    private void OnCommandChanged(DependencyPropertyChangedEventArgs e)
    {
        var oldCommand = (ICommand)e.OldValue;
        var newCommand = (ICommand)e.NewValue;

        if (oldCommand == newCommand) return;

        if (oldCommand != null) UnhookCommand(oldCommand);
        if (newCommand != null) HookCommand(newCommand);
    }


    public event EventHandler Click;

    internal void InvokeClick()
    {
        var local = Click;
        if (local != null) local(this, EventArgs.Empty);

        _InvokeCommand();
    }

    private void _InvokeCommand()
    {
        var command = Command;
        if (command != null)
        {
            var parameter = CommandParameter;
            var target = CommandTarget;

            if (command is RoutedCommand routedCommand)
            {
                if (routedCommand.CanExecute(parameter, target)) routedCommand.Execute(parameter, target);
            }
            else if (command.CanExecute(parameter))
            {
                command.Execute(parameter);
            }
        }
    }

    private void UnhookCommand(ICommand command)
    {
        Debug.Assert(command != null);
        CanExecuteChangedEventManager.RemoveHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void HookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.AddHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void OnCanExecuteChanged(object sender, EventArgs e)
    {
        UpdateCanExecute();
    }

    private void UpdateCanExecute()
    {
        if (Command != null)
        {
            var parameter = CommandParameter;
            var target = CommandTarget;

            if (Command is RoutedCommand routed)
                CanExecute = routed.CanExecute(parameter, target);
            else
                CanExecute = Command.CanExecute(parameter);
        }
        else
        {
            CanExecute = true;
        }
    }
}