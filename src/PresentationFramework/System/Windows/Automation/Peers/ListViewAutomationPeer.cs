// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows.Controls;
using MS.Internal;

namespace System.Windows.Automation.Peers;

public class ListViewAutomationPeer : ListBoxAutomationPeer
{
    private bool _refreshItemPeers;
    private IViewAutomationPeer _viewAutomationPeer;

    public ListViewAutomationPeer(ListView owner)
        : base(owner)
    {
        Invariant.Assert(owner != null);
    }

    protected internal IViewAutomationPeer ViewAutomationPeer
    {
        // Note: see bug 1555137 for details.
        // Never inline, as we don't want to unnecessarily link the 
        // automation DLL via the ISelectionProvider interface type initialization.
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => _viewAutomationPeer;
        [MethodImpl(MethodImplOptions.NoInlining)]
        set
        {
            if (_viewAutomationPeer != value) _refreshItemPeers = true;
            _viewAutomationPeer = value;
        }
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        if (_viewAutomationPeer != null) return _viewAutomationPeer.GetAutomationControlType();

        return base.GetAutomationControlTypeCore();
    }

    protected override string GetClassNameCore()
    {
        return "ListView";
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object ret = null;
        if (_viewAutomationPeer != null)
        {
            ret = _viewAutomationPeer.GetPattern(patternInterface);
            if (ret != null) return ret;
        }

        return base.GetPattern(patternInterface);
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        if (_refreshItemPeers)
        {
            _refreshItemPeers = false;
            ItemPeers.Clear();
        }

        var ret = base.GetChildrenCore();

        if (_viewAutomationPeer != null)
            //If a custom view doesn't want to implement GetChildren details
            //just return null, we'll use the base.GetChildren as the return value
            ret = _viewAutomationPeer.GetChildren(ret);

        return ret;
    }

    protected override ItemAutomationPeer CreateItemAutomationPeer(object item)
    {
        return _viewAutomationPeer == null
            ? base.CreateItemAutomationPeer(item)
            : _viewAutomationPeer.CreateItemAutomationPeer(item);
    }
}