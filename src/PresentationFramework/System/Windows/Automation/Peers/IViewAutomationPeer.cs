// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IViewAutomationPeer interface
//

using System.Collections.Specialized;

namespace System.Windows.Automation.Peers;

public interface IViewAutomationPeer
{
    AutomationControlType GetAutomationControlType();

    object GetPattern(PatternInterface patternInterface);

    List<AutomationPeer> GetChildren(List<AutomationPeer> children);

    ItemAutomationPeer CreateItemAutomationPeer(object item);

    //Note: The following two reasons explain why we need the ItemsChanged method
    //      1 View must know when Items has been changed in order to fire event when IGridProvider.RowCount is changed
    //      2 ItemsControl doesn't fire a ItemsChanged event, the only way to do this is to override the OnItemsChanged event
    void ItemsChanged(NotifyCollectionChangedEventArgs e);

    void ViewDetached();
}