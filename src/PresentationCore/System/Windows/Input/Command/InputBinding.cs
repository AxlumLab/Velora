// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using MS.Internal.PresentationCore;
using MS.Internal;

namespace System.Windows.Input;

public class InputBinding : Freezable, ICommandSource
{
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register("Command", typeof(ICommand), typeof(InputBinding),
            new UIPropertyMetadata(null, OnCommandPropertyChanged));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register("CommandParameter", typeof(object), typeof(InputBinding));

    public static readonly DependencyProperty CommandTargetProperty =
        DependencyProperty.Register("CommandTarget", typeof(IInputElement), typeof(InputBinding));

    internal static object _dataLock = new();


    private InputGesture _gesture;
    private bool _hasMultipleInheritanceContexts;

    // Fields to implement DO's inheritance context
    private DependencyObject _inheritanceContext;

    protected InputBinding()
    {
    }

    public InputBinding(ICommand command, InputGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(command);

        ArgumentNullException.ThrowIfNull(gesture);

        Command = command;
        _gesture = gesture;
    }

    public virtual InputGesture Gesture
    {
        // We would like to make this getter non-virtual but that's not legal
        // in C#.  Luckily there is no security issue with leaving it virtual.
        get
        {
            ReadPreamble();
            return _gesture;
        }

        set
        {
            WritePreamble();
            ArgumentNullException.ThrowIfNull(value);

            lock (_dataLock)
            {
                _gesture = value;
            }

            WritePostscript();
        }
    }


    internal override DependencyObject InheritanceContext => _inheritanceContext;

    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    [TypeConverter("System.Windows.Input.CommandConverter, PresentationFramework, Version=" + BuildInfo.WCP_VERSION +
                   ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN + ", Custom=null")]
    [Localizability(LocalizationCategory.NeverLocalize)] // cannot be localized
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

    private static void OnCommandPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new InputBinding();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable).Gesture;
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable).Gesture;
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable).Gesture;
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable).Gesture;
    }

    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        InheritanceContextHelper.AddInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref _inheritanceContext);
    }

    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        InheritanceContextHelper.RemoveInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref _inheritanceContext);
    }
}