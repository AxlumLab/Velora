// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The MouseBinding class is used by the developer to create Mouse Input Bindings 
//
//                  See spec at : http://avalon/coreui/Specs/Commanding(new).mht  
// 
//* MouseBinding class serves the purpose of Input Bindings for Mouse Device.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

public class MouseBinding : InputBinding
{
    public static readonly DependencyProperty MouseActionProperty =
        DependencyProperty.Register("MouseAction", typeof(MouseAction), typeof(MouseBinding),
            new UIPropertyMetadata(MouseAction.None, OnMouseActionPropertyChanged));


    private bool _settingGesture;


    public MouseBinding()
    {
    }

    internal MouseBinding(ICommand command, MouseAction mouseAction)
        : this(command, new MouseGesture(mouseAction))
    {
    }

    public MouseBinding(ICommand command, MouseGesture gesture) : base(command, gesture)
    {
        SynchronizePropertiesFromGesture(gesture);

        // Hooking the handler explicitly becuase base constructor uses _gesture
        // It cannot use Gesture property itself because it is a virtual
        gesture.PropertyChanged += OnMouseGesturePropertyChanged;
    }


    [TypeConverter(typeof(MouseGestureConverter))]
    [ValueSerializer(typeof(MouseGestureValueSerializer))]
    public override InputGesture Gesture
    {
        get => base.Gesture as MouseGesture;
        set
        {
            var oldMouseGesture = Gesture as MouseGesture;
            if (value is MouseGesture mouseGesture)
            {
                base.Gesture = mouseGesture;
                SynchronizePropertiesFromGesture(mouseGesture);
                if (oldMouseGesture != mouseGesture)
                {
                    oldMouseGesture?.PropertyChanged -= OnMouseGesturePropertyChanged;
                    mouseGesture.PropertyChanged += OnMouseGesturePropertyChanged;
                }
            }
            else
            {
                throw new ArgumentException(SR.Format(SR.InputBinding_ExpectedInputGesture, typeof(MouseGesture)));
            }
        }
    }

    public MouseAction MouseAction
    {
        get => (MouseAction)GetValue(MouseActionProperty);
        set => SetValue(MouseActionProperty, value);
    }

    private static void OnMouseActionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var mouseBinding = (MouseBinding)d;
        mouseBinding.SynchronizeGestureFromProperties((MouseAction)e.NewValue);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new MouseBinding();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CloneGesture();
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CloneGesture();
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CloneGesture();
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CloneGesture();
    }


    private void SynchronizePropertiesFromGesture(MouseGesture mouseGesture)
    {
        if (!_settingGesture)
        {
            _settingGesture = true;
            try
            {
                MouseAction = mouseGesture.MouseAction;
            }
            finally
            {
                _settingGesture = false;
            }
        }
    }

    private void SynchronizeGestureFromProperties(MouseAction mouseAction)
    {
        if (!_settingGesture)
        {
            _settingGesture = true;
            try
            {
                if (Gesture == null)
                    Gesture = new MouseGesture(mouseAction);
                else
                    ((MouseGesture)Gesture).MouseAction = mouseAction;
            }
            finally
            {
                _settingGesture = false;
            }
        }
    }

    private void OnMouseGesturePropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, "MouseAction", StringComparison.Ordinal))
            if (Gesture is MouseGesture mouseGesture)
                SynchronizePropertiesFromGesture(mouseGesture);
    }

    private void CloneGesture()
    {
        var mouseGesture = Gesture as MouseGesture;
        mouseGesture?.PropertyChanged += OnMouseGesturePropertyChanged;
    }
}