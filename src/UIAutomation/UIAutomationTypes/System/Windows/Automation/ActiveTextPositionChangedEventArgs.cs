// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: ActiveTextPositionChangedEventArgs event args class

using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal sealed class ActiveTextPositionChangedEventArgs  : AutomationEventArgs
#else
public sealed class ActiveTextPositionChangedEventArgs : AutomationEventArgs
#endif
{
    public ActiveTextPositionChangedEventArgs(ITextRangeProvider textRange)
        : base(AutomationElementIdentifiers.ActiveTextPositionChangedEvent)
    {
        TextRange = textRange;
    }


    public ITextRangeProvider TextRange { get; private set; }
}