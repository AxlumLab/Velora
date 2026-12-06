// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Interop;

internal class ComponentDispatcherThread
{
    private int _modalCount;
    public bool IsThreadModal => _modalCount > 0;

    public MSG CurrentKeyboardMessage { get; set; }

    public void PushModal()
    {
        _modalCount += 1;
        if (1 == _modalCount)
            if (null != _enterThreadModal)
                _enterThreadModal(null, EventArgs.Empty);
    }

    public void PopModal()
    {
        _modalCount -= 1;
        if (0 == _modalCount)
            if (null != _leaveThreadModal)
                _leaveThreadModal(null, EventArgs.Empty);
        if (_modalCount < 0)
            _modalCount = 0; // Throwing is also good
    }

    public void RaiseIdle()
    {
        if (null != _threadIdle)
            _threadIdle(null, EventArgs.Empty);
    }

    public bool RaiseThreadMessage(ref MSG msg)
    {
        var handled = false;

        if (null != _threadFilterMessage)
            _threadFilterMessage(ref msg, ref handled);

        if (handled)
            return handled;

        if (null != _threadPreprocessMessage)
            _threadPreprocessMessage(ref msg, ref handled);

        return handled;
    }

    public event EventHandler ThreadIdle
    {
        add => _threadIdle += value;
        remove => _threadIdle -= value;
    }

    private event EventHandler _threadIdle;


    public event ThreadMessageEventHandler ThreadFilterMessage
    {
        add => _threadFilterMessage += value;
        remove => _threadFilterMessage -= value;
    }

    private event ThreadMessageEventHandler _threadFilterMessage;

    public event ThreadMessageEventHandler ThreadPreprocessMessage
    {
        add => _threadPreprocessMessage += value;
        remove => _threadPreprocessMessage -= value;
    }

    public void AddThreadPreprocessMessageHandlerFirst(ThreadMessageEventHandler handler)
    {
        _threadPreprocessMessage = (ThreadMessageEventHandler)Delegate.Combine(handler, _threadPreprocessMessage);
    }

    public void RemoveThreadPreprocessMessageHandlerFirst(ThreadMessageEventHandler handler)
    {
        if (_threadPreprocessMessage != null)
        {
            ThreadMessageEventHandler newHandler = null;

            foreach (var testHandler in Delegate.EnumerateInvocationList(_threadPreprocessMessage))
                if (testHandler == handler)
                    // This is the handler to remove.  We should not check
                    // for any more occurrences.
                    handler = null;
                else
                    newHandler += testHandler;

            _threadPreprocessMessage = newHandler;
        }
    }

    private event ThreadMessageEventHandler _threadPreprocessMessage;

    public event EventHandler EnterThreadModal
    {
        add => _enterThreadModal += value;
        remove => _enterThreadModal -= value;
    }

    private event EventHandler _enterThreadModal;

    public event EventHandler LeaveThreadModal
    {
        add => _leaveThreadModal += value;
        remove => _leaveThreadModal -= value;
    }

    private event EventHandler _leaveThreadModal;
}