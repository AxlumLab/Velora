// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;

// IViewAutomationPeer


namespace System.Windows.Controls;

public abstract class ViewBase : DependencyObject
{
    // Fields to implement DO's inheritance context
    private DependencyObject _inheritanceContext;

    protected internal virtual object DefaultStyleKey => typeof(ListBox);

    protected internal virtual object ItemContainerDefaultStyleKey => typeof(ListBoxItem);


    internal override DependencyObject InheritanceContext => _inheritanceContext;

    // True, when view is assigned to a ListView.
    internal bool IsUsed { get; set; }

    protected internal virtual void PrepareItem(ListViewItem item)
    {
    }

    protected internal virtual void ClearItem(ListViewItem item)
    {
    }

    // Propagate theme changes to contained headers
    internal virtual void OnThemeChanged()
    {
    }

    // Receive a new inheritance context
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (_inheritanceContext != context)
        {
            // Pick up the new context
            _inheritanceContext = context;
            OnInheritanceContextChanged(EventArgs.Empty);
        }
    }

    // Remove an inheritance context
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (_inheritanceContext == context)
        {
            // clear the context
            _inheritanceContext = null;
            OnInheritanceContextChanged(EventArgs.Empty);
        }
    }


    protected internal virtual IViewAutomationPeer GetAutomationPeer(ListView parent)
    {
        return null;
    }
}