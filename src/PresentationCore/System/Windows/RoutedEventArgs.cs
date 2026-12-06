// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using MS.Internal;

namespace System.Windows;

public class RoutedEventArgs : EventArgs
{
    private const int HandledIndex = 1;
    private const int UserInitiatedIndex = 2;
    private const int InvokingHandlerIndex = 4;

    private BitVector32 _flags;


    private RoutedEvent _routedEvent;
    private object _source;

    public RoutedEventArgs()
    {
    }

    public RoutedEventArgs(RoutedEvent routedEvent) : this(routedEvent, null)
    {
    }

    public RoutedEventArgs(RoutedEvent routedEvent, object source)
    {
        _routedEvent = routedEvent;
        _source = OriginalSource = source;
    }


    public RoutedEvent RoutedEvent
    {
        get => _routedEvent;
        set
        {
            if (UserInitiated && InvokingHandler)
                throw new InvalidOperationException(SR.RoutedEventCannotChangeWhileRouting);

            _routedEvent = value;
        }
    }

    public bool Handled
    {
        get => _flags[HandledIndex];

        set
        {
            if (_routedEvent == null) throw new InvalidOperationException(SR.RoutedEventArgsMustHaveRoutedEvent);


            if (TraceRoutedEvent.IsEnabled)
                TraceRoutedEvent.TraceActivityItem(
                    TraceRoutedEvent.HandleEvent,
                    value,
                    RoutedEvent.OwnerType.Name,
                    RoutedEvent.Name,
                    this);


            // Note: We need to allow the caller to change the handled value
            // from true to false.
            //
            // We are concerned about scenarios where a child element
            // listens to a high-level event (such as TextInput) while a
            // parent element listens tp a low-level event such as KeyDown.
            // In these scenarios, we want the parent to not respond to the
            // KeyDown event, in deference to the child.
            //
            // Internally we implement this by asking the parent to only
            // respond to KeyDown events if they have focus.  This works
            // around the problem and is an example of an unofficial
            // protocol coordinating the two elements.
            //
            // But we imagine that there will be some cases we miss or
            // that third parties introduce.  For these cases, we expect
            // that the application author may need to mark the KeyDown
            // as handled in the child, and then reset the event to
            // being unhandled after the parent, so that default processing
            // and promotion still occur.
            //
            // For more information see the following task:
            // 20284: Input promotion breaks down when lower level input is intercepted

            _flags[HandledIndex] = value;
        }
    }

    public object Source
    {
        get => _source;
        set
        {
            if (InvokingHandler && UserInitiated)
                throw new InvalidOperationException(SR.RoutedEventCannotChangeWhileRouting);

            if (_routedEvent == null) throw new InvalidOperationException(SR.RoutedEventArgsMustHaveRoutedEvent);


            var source = value;
            if (_source == null && OriginalSource == null)
            {
                // Gets here when it is the first time that the source is set.
                // This implies that this is also the original source of the event
                _source = OriginalSource = source;
                OnSetSource(source);
            }
            else if (_source != source)
            {
                // This is the actiaon taken at all other times when the
                // source is being set to a different value from what it was
                _source = source;
                OnSetSource(source);
            }
        }
    }

    public object OriginalSource { get; private set; }

    internal bool UserInitiated
    {
        get
        {
            if (_flags[UserInitiatedIndex]) return true;
            return false;
        }
    }

    private bool InvokingHandler
    {
        get => _flags[InvokingHandlerIndex];
        set => _flags[InvokingHandlerIndex] = value;
    }

    internal void OverrideRoutedEvent(RoutedEvent newRoutedEvent)
    {
        _routedEvent = newRoutedEvent;
    }

    internal void OverrideSource(object source)
    {
        _source = source;
    }

    protected virtual void OnSetSource(object source)
    {
    }

    protected virtual void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);

        ArgumentNullException.ThrowIfNull(genericTarget);

        if (_routedEvent == null) throw new InvalidOperationException(SR.RoutedEventArgsMustHaveRoutedEvent);

        InvokingHandler = true;
        try
        {
            if (genericHandler is RoutedEventHandler)
                ((RoutedEventHandler)genericHandler)(genericTarget, this);
            else
                // Restricted Action - reflection permission required
                genericHandler.DynamicInvoke(genericTarget, this);
        }
        finally
        {
            InvokingHandler = false;
        }
    }


    // Calls the InvokeEventHandler protected
    // virtual method
    //
    // This method is needed because
    // delegates are invoked from
    // RoutedEventHandler which is not a
    // sub-class of RoutedEventArgs
    // and hence cannot invoke protected
    // method RoutedEventArgs.FireEventHandler
    internal void InvokeHandler(Delegate handler, object target)
    {
        InvokingHandler = true;

        try
        {
            InvokeEventHandler(handler, target);
        }
        finally
        {
            InvokingHandler = false;
        }
    }

    internal void MarkAsUserInitiated()
    {
        _flags[UserInitiatedIndex] = true;
    }

    internal void ClearUserInitiated()
    {
        _flags[UserInitiatedIndex] = false;
    }
}

public delegate void RoutedEventHandler(object sender, RoutedEventArgs e);