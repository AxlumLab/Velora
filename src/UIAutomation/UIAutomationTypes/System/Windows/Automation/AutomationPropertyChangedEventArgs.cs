// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: PropertyChanged event args class

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal delegate void AutomationPropertyChangedEventHandler( object sender, AutomationPropertyChangedEventArgs e );
#else
public delegate void AutomationPropertyChangedEventHandler(object sender, AutomationPropertyChangedEventArgs e);
#endif

#if INTERNAL_COMPILE
internal sealed class AutomationPropertyChangedEventArgs : AutomationEventArgs
#else
public sealed class AutomationPropertyChangedEventArgs : AutomationEventArgs
#endif
{
    public AutomationPropertyChangedEventArgs(AutomationProperty property, object oldValue, object newValue)
        : base(AutomationElementIdentifiers.AutomationPropertyChangedEvent)
    {
        OldValue = oldValue;
        NewValue = newValue;
        Property = property;
    }


    public AutomationProperty Property { get; }

    public object OldValue { get; }

    public object NewValue { get; }
}