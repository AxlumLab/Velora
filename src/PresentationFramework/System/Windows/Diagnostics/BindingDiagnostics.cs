// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//  Binding diagnostics API
//

namespace System.Windows.Diagnostics;

public static class BindingDiagnostics
{
    private const int MaxPendingEvents = 2000;
    private static List<BindingFailedEventArgs> s_pendingEvents;
    private static readonly object s_pendingEventsLock;

    static BindingDiagnostics()
    {
        IsEnabled = VisualDiagnostics.IsEnabled &&
                    VisualDiagnostics.IsEnvironmentVariableSet(null,
                        XamlSourceInfoHelper.XamlSourceInfoEnvironmentVariable);

        if (IsEnabled)
        {
            // Listeners may miss the initial set of binding failures, so cache events until the first listener attaches.
            // Normally there will only be one listener added soon after the process starts,
            // and it will want to know about any binding failures that already happened.

            s_pendingEvents = new List<BindingFailedEventArgs>();
            s_pendingEventsLock = new object();
        }
    }

    internal static bool IsEnabled { get; }

    private static event EventHandler<BindingFailedEventArgs> s_bindingFailed;

    public static event EventHandler<BindingFailedEventArgs> BindingFailed
    {
        add
        {
            if (IsEnabled)
            {
                s_bindingFailed += value;
                FlushPendingBindingFailedEvents();
            }
        }

        remove => s_bindingFailed -= value;
    }

    private static void FlushPendingBindingFailedEvents()
    {
        if (s_pendingEvents != null)
        {
            List<BindingFailedEventArgs> pendingEvents = null;

            lock (s_pendingEventsLock)
            {
                pendingEvents = s_pendingEvents;

                // Don't allow any more event caching
                s_pendingEvents = null;
            }

            if (pendingEvents != null)
                foreach (var args in pendingEvents)
                    s_bindingFailed?.Invoke(null, args);
        }
    }

    internal static void NotifyBindingFailed(BindingFailedEventArgs args)
    {
        if (!IsEnabled) return;

        if (s_pendingEvents != null)
            lock (s_pendingEventsLock)
            {
                if (s_pendingEvents != null)
                {
                    // Limit the pending event count so that memory doesn't grow unbounded if no event handler is ever added
                    if (s_pendingEvents.Count < MaxPendingEvents) s_pendingEvents.Add(args);

                    return;
                }
            }

        s_bindingFailed?.Invoke(null, args);
    }
}