// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The KeyBinding class is used by the developer to create Keyboard Input Bindings 
//
//                  See spec at : http://avalon/coreui/Specs/Commanding(new).mht 
// 
//* KeyBinding class serves the purpose of Input Bindings for Keyboard Device.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

public class KeyBinding : InputBinding
{
    public static readonly DependencyProperty ModifiersProperty =
        DependencyProperty.Register("Modifiers", typeof(ModifierKeys), typeof(KeyBinding),
            new UIPropertyMetadata(ModifierKeys.None, OnModifiersPropertyChanged));

    public static readonly DependencyProperty KeyProperty =
        DependencyProperty.Register("Key", typeof(Key), typeof(KeyBinding),
            new UIPropertyMetadata(Key.None, OnKeyPropertyChanged));


    private bool _settingGesture;

    public KeyBinding()
    {
    }

    public KeyBinding(ICommand command, KeyGesture gesture) : base(command, gesture)
    {
        SynchronizePropertiesFromGesture(gesture);
    }

    public KeyBinding(ICommand command, Key key, ModifierKeys modifiers) :
        this(command, new KeyGesture(key, modifiers))
    {
    }

    [TypeConverter(typeof(KeyGestureConverter))]
    [ValueSerializer(typeof(KeyGestureValueSerializer))]
    public override InputGesture Gesture
    {
        get => base.Gesture as KeyGesture;
        set
        {
            if (value is KeyGesture keyGesture)
            {
                base.Gesture = value;
                SynchronizePropertiesFromGesture(keyGesture);
            }
            else
            {
                throw new ArgumentException(SR.Format(SR.InputBinding_ExpectedInputGesture, typeof(KeyGesture)));
            }
        }
    }

    public ModifierKeys Modifiers
    {
        get => (ModifierKeys)GetValue(ModifiersProperty);
        set => SetValue(ModifiersProperty, value);
    }

    public Key Key
    {
        get => (Key)GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    private static void OnModifiersPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var keyBinding = (KeyBinding)d;
        keyBinding.SynchronizeGestureFromProperties(keyBinding.Key, (ModifierKeys)e.NewValue);
    }

    private static void OnKeyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var keyBinding = (KeyBinding)d;
        keyBinding.SynchronizeGestureFromProperties((Key)e.NewValue, keyBinding.Modifiers);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new KeyBinding();
    }


    private void SynchronizePropertiesFromGesture(KeyGesture keyGesture)
    {
        if (!_settingGesture)
        {
            _settingGesture = true;
            try
            {
                Key = keyGesture.Key;
                Modifiers = keyGesture.Modifiers;
            }
            finally
            {
                _settingGesture = false;
            }
        }
    }

    private void SynchronizeGestureFromProperties(Key key, ModifierKeys modifiers)
    {
        if (!_settingGesture)
        {
            _settingGesture = true;
            try
            {
                Gesture = new KeyGesture(key, modifiers, false);
            }
            finally
            {
                _settingGesture = false;
            }
        }
    }
}