// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public class DispatcherFrame : DispatcherObject
{
    private readonly bool _exitWhenRequested;
    private bool _continue;

    static DispatcherFrame()
    {
    }

    public DispatcherFrame() : this(true)
    {
    }

    public DispatcherFrame(bool exitWhenRequested)
    {
        _exitWhenRequested = exitWhenRequested;
        _continue = true;
    }

    public bool Continue
    {
        get
        {
            // This method is free-threaded.

            // First check if this frame wants to continue.
            var shouldContinue = _continue;
            if (shouldContinue)
                // This frame wants to continue, so next check if it will
                // respect the "exit requests" from the dispatcher.
                if (_exitWhenRequested)
                {
                    var dispatcher = Dispatcher;

                    // This frame is willing to respect the "exit requests" of
                    // the dispatcher, so check them.
                    if (dispatcher._exitAllFrames || dispatcher._hasShutdownStarted) shouldContinue = false;
                }

            return shouldContinue;
        }

        set
        {
            // This method is free-threaded.

            _continue = value;

            // Post a message so that the message pump will wake up and
            // check our continue state.
            Dispatcher.BeginInvoke(DispatcherPriority.Send, (DispatcherOperationCallback)delegate { return null; },
                null);
        }
    }
}