// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

internal class InteropAutomationProvider : IRawElementProviderFragmentRoot
{
    private readonly AutomationPeer _parent;


    private readonly HostedWindowWrapper _wrapper;

    internal InteropAutomationProvider(HostedWindowWrapper wrapper, AutomationPeer parent)
    {
        ArgumentNullException.ThrowIfNull(wrapper);
        ArgumentNullException.ThrowIfNull(parent);

        _wrapper = wrapper;
        _parent = parent;
    }


    ProviderOptions IRawElementProviderSimple.ProviderOptions =>
        ProviderOptions.ServerSideProvider | ProviderOptions.OverrideProvider;

    object IRawElementProviderSimple.GetPatternProvider(int patternId)
    {
        return null;
    }

    object IRawElementProviderSimple.GetPropertyValue(int propertyId)
    {
        return null;
    }

    IRawElementProviderSimple IRawElementProviderSimple.HostRawElementProvider =>
        AutomationInteropProvider.HostProviderFromHandle(_wrapper.Handle);


    IRawElementProviderFragment IRawElementProviderFragment.Navigate(NavigateDirection direction)
    {
        if (direction == NavigateDirection.Parent)
            return (IRawElementProviderFragment)_parent.ProviderFromPeer(_parent);

        return null;
    }

    int[] IRawElementProviderFragment.GetRuntimeId()
    {
        return null;
    }

    Rect IRawElementProviderFragment.BoundingRectangle => Rect.Empty;

    IRawElementProviderSimple[] IRawElementProviderFragment.GetEmbeddedFragmentRoots()
    {
        return null;
    }

    void IRawElementProviderFragment.SetFocus()
    {
        throw new NotSupportedException();
    }

    IRawElementProviderFragmentRoot IRawElementProviderFragment.FragmentRoot => null;


    IRawElementProviderFragment IRawElementProviderFragmentRoot.ElementProviderFromPoint(double x, double y)
    {
        return null;
    }

    IRawElementProviderFragment IRawElementProviderFragmentRoot.GetFocus()
    {
        return null;
    }
}