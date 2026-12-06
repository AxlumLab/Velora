// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Navigation;

namespace System.Windows.Automation.Peers;

public class NavigationWindowAutomationPeer : WindowAutomationPeer
{
    public NavigationWindowAutomationPeer(NavigationWindow owner) : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return "NavigationWindow";
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void RaiseAsyncContentLoadedEvent(AutomationPeer peer, long bytesRead, long maxBytes)
    {
        var percentComplete = 0d;
        var asyncContentState = AsyncContentLoadedState.Beginning;

        if (bytesRead > 0)
        {
            if (bytesRead < maxBytes)
            {
                percentComplete = maxBytes > 0 ? bytesRead * 100d / maxBytes : 0;
                asyncContentState = AsyncContentLoadedState.Progress;
            }
            else
            {
                percentComplete = 100d;
                asyncContentState = AsyncContentLoadedState.Completed;
            }
        }

        peer.RaiseAsyncContentLoadedEvent(new AsyncContentLoadedEventArgs(asyncContentState, percentComplete));
    }
}