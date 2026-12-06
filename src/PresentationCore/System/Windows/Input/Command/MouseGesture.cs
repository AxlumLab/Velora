// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: The MouseGesture class is used by the developer to create Gestures for 
//                   Mouse Device 
//
//              See spec at : http://avalon/coreUI/Specs/Commanding%20--%20design.htm 
// 
//
//

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

[TypeConverter(typeof(MouseGestureConverter))]
[ValueSerializer(typeof(MouseGestureValueSerializer))]
public class MouseGesture : InputGesture
{
    private ModifierKeys _modifiers = ModifierKeys.None;


    private MouseAction _mouseAction = MouseAction.None;

    public MouseGesture() // Mouse action
    {
    }

    public MouseGesture(MouseAction mouseAction) : this(mouseAction, ModifierKeys.None)
    {
    }

    public MouseGesture(MouseAction mouseAction, ModifierKeys modifiers) // acclerator action
    {
        if (!IsDefinedMouseAction(mouseAction))
            throw new InvalidEnumArgumentException("mouseAction", (int)mouseAction, typeof(MouseAction));

        if (!ModifierKeysConverter.IsDefinedModifierKeys(modifiers))
            throw new InvalidEnumArgumentException("modifiers", (int)modifiers, typeof(ModifierKeys));

        _modifiers = modifiers;
        _mouseAction = mouseAction;

        //AttachClassListeners();
    }


    public MouseAction MouseAction
    {
        get => _mouseAction;
        set
        {
            if (!IsDefinedMouseAction(value))
                throw new InvalidEnumArgumentException("value", (int)value, typeof(MouseAction));
            if (_mouseAction != value)
            {
                _mouseAction = value;
                OnPropertyChanged(nameof(MouseAction));
            }
        }
    }

    public ModifierKeys Modifiers
    {
        get => _modifiers;
        set
        {
            if (!ModifierKeysConverter.IsDefinedModifierKeys(value))
                throw new InvalidEnumArgumentException("value", (int)value, typeof(ModifierKeys));

            if (_modifiers != value)
            {
                _modifiers = value;
                OnPropertyChanged(nameof(Modifiers));
            }
        }
    }

    public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
    {
        var mouseAction = GetMouseAction(inputEventArgs);
        if (mouseAction != MouseAction.None)
            return (int)MouseAction == (int)mouseAction && Modifiers == Keyboard.Modifiers;
        return false;
    }


    // Helper like Enum.IsDefined,  for MouseAction.
    internal static bool IsDefinedMouseAction(MouseAction mouseAction)
    {
        return mouseAction is >= MouseAction.None and <= MouseAction.MiddleDoubleClick;
    }


    internal event PropertyChangedEventHandler PropertyChanged;

    internal virtual void OnPropertyChanged(string propertyName)
    {
        if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
    }


    internal static MouseAction GetMouseAction(InputEventArgs inputArgs)
    {
        var mouseAction = MouseAction.None;

        if (inputArgs is MouseEventArgs mouseArgs)
        {
            if (inputArgs is MouseWheelEventArgs)
            {
                mouseAction = MouseAction.WheelClick;
            }
            else
            {
                var args = inputArgs as MouseButtonEventArgs;

                switch (args.ChangedButton)
                {
                    case MouseButton.Left:
                    {
                        if (args.ClickCount == 2)
                            mouseAction = MouseAction.LeftDoubleClick;
                        else if (args.ClickCount == 1)
                            mouseAction = MouseAction.LeftClick;
                    }
                        break;

                    case MouseButton.Right:
                    {
                        if (args.ClickCount == 2)
                            mouseAction = MouseAction.RightDoubleClick;
                        else if (args.ClickCount == 1)
                            mouseAction = MouseAction.RightClick;
                    }
                        break;

                    case MouseButton.Middle:
                    {
                        if (args.ClickCount == 2)
                            mouseAction = MouseAction.MiddleDoubleClick;
                        else if (args.ClickCount == 1)
                            mouseAction = MouseAction.MiddleClick;
                    }
                        break;
                }
            }
        }

        return mouseAction;
    }
    //       private static bool _classRegistered = false;
}