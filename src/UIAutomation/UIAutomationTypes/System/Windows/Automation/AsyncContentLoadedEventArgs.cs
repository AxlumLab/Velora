// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: AsyncContentLoadedEventArgs event args class
//
//  
//
//
//

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal sealed class AsyncContentLoadedEventArgs  : AutomationEventArgs
#else
public sealed class AsyncContentLoadedEventArgs : AutomationEventArgs
#endif
{
    public AsyncContentLoadedEventArgs(AsyncContentLoadedState asyncContentState, double percentComplete)
        : base(AutomationElementIdentifiers.AsyncContentLoadedEvent)
    {
        AsyncContentLoadedState = asyncContentState;
        PercentComplete = percentComplete;
    }


    public AsyncContentLoadedState AsyncContentLoadedState { get; }

    public double PercentComplete { get; }
}