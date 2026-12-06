// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  TargetType event setting class.
*
*
\***************************************************************************/

using System.ComponentModel;
using System.Windows.Markup;

// EditorBrowsableAttribute

namespace System.Windows;

public class EventSetter : SetterBase
{
    private RoutedEvent _event;
    private bool _handledEventsToo;
    private Delegate _handler;

    public EventSetter()
    {
    }

    public EventSetter(RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);

        _event = routedEvent;
        _handler = handler;
    }

    public RoutedEvent Event
    {
        get => _event;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            CheckSealed();
            _event = value;
        }
    }

    [TypeConverter(typeof(EventSetterHandlerConverter))]
    public Delegate Handler
    {
        get => _handler;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            CheckSealed();
            _handler = value;
        }
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool HandledEventsToo
    {
        get => _handledEventsToo;
        set
        {
            CheckSealed();
            _handledEventsToo = value;
        }
    }


    //
    //  Do the error checking that we can only do once all of the properties have been
    //  set, then call up to base.
    //

    internal override void Seal()
    {
        if (_event == null) throw new ArgumentException(SR.Format(SR.NullPropertyIllegal, "EventSetter.Event"));
        if (_handler == null) throw new ArgumentException(SR.Format(SR.NullPropertyIllegal, "EventSetter.Handler"));
        if (_handler.GetType() != _event.HandlerType) throw new ArgumentException(SR.HandlerTypeIllegal);

        base.Seal();
    }
}