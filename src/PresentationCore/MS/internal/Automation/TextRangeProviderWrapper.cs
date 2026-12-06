// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: TextRange provider wrapper for WCP

using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace MS.Internal.Automation;

// see comment on InvokeProviderWrapper class for explanation of purpose and organization of these wrapper classes.
internal class TextRangeProviderWrapper : MarshalByRefObject, ITextRangeProvider
{
    private readonly ITextRangeProvider _iface;


    private readonly AutomationPeer _peer;


    internal TextRangeProviderWrapper(AutomationPeer peer, ITextRangeProvider iface)
    {
        _peer = peer;
        _iface = iface;
    }


    public ITextRangeProvider Clone()
    {
        return (ITextRangeProvider)ElementUtil.Invoke(_peer, Clone, null);
    }

    public bool Compare(ITextRangeProvider range)
    {
        if (range is not TextRangeProviderWrapper)
            throw new ArgumentException(SR.Format(SR.TextRangeProvider_InvalidRangeProvider, "range"));

        return (bool)ElementUtil.Invoke(_peer, Compare, range);
    }

    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange,
        TextPatternRangeEndpoint targetEndpoint)
    {
        if (targetRange is not TextRangeProviderWrapper)
            throw new ArgumentException(SR.Format(SR.TextRangeProvider_InvalidRangeProvider, "targetRange"));

        object[] args = [endpoint, targetRange, targetEndpoint];
        return (int)ElementUtil.Invoke(_peer, CompareEndpoints, args);
    }

    public void ExpandToEnclosingUnit(TextUnit unit)
    {
        object[] args = [unit];
        ElementUtil.Invoke(_peer, ExpandToEnclosingUnit, args);
    }

    public ITextRangeProvider FindAttribute(int attribute, object val, bool backward)
    {
        object[] args = [attribute, val, backward];
        return (ITextRangeProvider)ElementUtil.Invoke(_peer, FindAttribute, args);
    }

    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
    {
        object[] args = [text, backward, ignoreCase];
        return (ITextRangeProvider)ElementUtil.Invoke(_peer, FindText, args);
    }

    public object GetAttributeValue(int attribute)
    {
        object[] args = [attribute];
        return ElementUtil.Invoke(_peer, GetAttributeValue, args);
    }

    public double[] GetBoundingRectangles()
    {
        return (double[])ElementUtil.Invoke(_peer, GetBoundingRectangles, null);
    }

    public IRawElementProviderSimple GetEnclosingElement()
    {
        return (IRawElementProviderSimple)ElementUtil.Invoke(_peer, GetEnclosingElement, null);
    }

    public string GetText(int maxLength)
    {
        object[] args = [maxLength];
        return (string)ElementUtil.Invoke(_peer, GetText, args);
    }

    public int Move(TextUnit unit, int count)
    {
        object[] args = [unit, count];
        return (int)ElementUtil.Invoke(_peer, Move, args);
    }

    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        object[] args = [endpoint, unit, count];
        return (int)ElementUtil.Invoke(_peer, MoveEndpointByUnit, args);
    }

    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange,
        TextPatternRangeEndpoint targetEndpoint)
    {
        if (targetRange is not TextRangeProviderWrapper)
            throw new ArgumentException(SR.Format(SR.TextRangeProvider_InvalidRangeProvider, "targetRange"));

        object[] args = [endpoint, targetRange, targetEndpoint];
        ElementUtil.Invoke(_peer, MoveEndpointByRange, args);
    }

    public void Select()
    {
        ElementUtil.Invoke(_peer, Select, null);
    }

    public void AddToSelection()
    {
        ElementUtil.Invoke(_peer, AddToSelection, null);
    }

    public void RemoveFromSelection()
    {
        ElementUtil.Invoke(_peer, RemoveFromSelection, null);
    }

    public void ScrollIntoView(bool alignToTop)
    {
        ElementUtil.Invoke(_peer, ScrollIntoView, alignToTop);
    }

    public IRawElementProviderSimple[] GetChildren()
    {
        return (IRawElementProviderSimple[])ElementUtil.Invoke(_peer, GetChildren, null);
    }


    // Wrap arguments that are being returned, assuming they're not null or already wrapped.
    internal static ITextRangeProvider WrapArgument(ITextRangeProvider argument, AutomationPeer peer)
    {
        if (argument == null)
            return null;

        if (argument is TextRangeProviderWrapper)
            return argument;

        return new TextRangeProviderWrapper(peer, argument);
    }

    internal static ITextRangeProvider[] WrapArgument(ITextRangeProvider[] argument, AutomationPeer peer)
    {
        if (argument == null)
            return null;

        if (argument is TextRangeProviderWrapper[])
            return argument;

        var outArray = new ITextRangeProvider[argument.Length];
        for (var i = 0; i < argument.Length; i++) outArray[i] = WrapArgument(argument[i], peer);
        return outArray;
    }

    // Remove the wrapper from the argument if a wrapper exists
    internal static ITextRangeProvider UnwrapArgument(ITextRangeProvider argument)
    {
        if (argument is TextRangeProviderWrapper) return ((TextRangeProviderWrapper)argument)._iface;

        return argument;
    }


    private object Clone(object unused)
    {
        return WrapArgument(_iface.Clone(), _peer);
    }

    private object Compare(object arg)
    {
        var range = (ITextRangeProvider)arg;
        return _iface.Compare(UnwrapArgument(range));
    }

    private object CompareEndpoints(object arg)
    {
        var args = (object[])arg;
        var endpoint = (TextPatternRangeEndpoint)args[0];
        var targetRange = (ITextRangeProvider)args[1];
        var targetEndpoint = (TextPatternRangeEndpoint)args[2];
        return _iface.CompareEndpoints(endpoint, UnwrapArgument(targetRange), targetEndpoint);
    }

    private object ExpandToEnclosingUnit(object arg)
    {
        var args = (object[])arg;
        var unit = (TextUnit)args[0];
        _iface.ExpandToEnclosingUnit(unit);
        return null;
    }

    private object FindAttribute(object arg)
    {
        var args = (object[])arg;
        var attribute = (int)args[0];
        var val = args[1];
        var backward = (bool)args[2];
        return WrapArgument(_iface.FindAttribute(attribute, val, backward), _peer);
    }

    private object FindText(object arg)
    {
        var args = (object[])arg;
        var text = (string)args[0];
        var backward = (bool)args[1];
        var ignoreCase = (bool)args[2];
        return WrapArgument(_iface.FindText(text, backward, ignoreCase), _peer);
    }

    private object GetAttributeValue(object arg)
    {
        var args = (object[])arg;
        var attribute = (int)args[0];
        return _iface.GetAttributeValue(attribute);
        // note: if an attribute value is ever a range then we'll need to wrap/unwrap it appropriately here.
    }

    private object GetBoundingRectangles(object unused)
    {
        return _iface.GetBoundingRectangles();
    }

    private object GetEnclosingElement(object unused)
    {
        return _iface.GetEnclosingElement();
    }

    private object GetText(object arg)
    {
        var args = (object[])arg;
        var maxLength = (int)args[0];
        return _iface.GetText(maxLength);
    }

    private object Move(object arg)
    {
        var args = (object[])arg;
        var unit = (TextUnit)args[0];
        var count = (int)args[1];
        return _iface.Move(unit, count);
    }

    private object MoveEndpointByUnit(object arg)
    {
        var args = (object[])arg;
        var endpoint = (TextPatternRangeEndpoint)args[0];
        var unit = (TextUnit)args[1];
        var count = (int)args[2];
        return _iface.MoveEndpointByUnit(endpoint, unit, count);
    }

    private object MoveEndpointByRange(object arg)
    {
        var args = (object[])arg;
        var endpoint = (TextPatternRangeEndpoint)args[0];
        var targetRange = (ITextRangeProvider)args[1];
        var targetEndpoint = (TextPatternRangeEndpoint)args[2];
        _iface.MoveEndpointByRange(endpoint, UnwrapArgument(targetRange), targetEndpoint);
        return null;
    }

    private object Select(object unused)
    {
        _iface.Select();
        return null;
    }

    private object AddToSelection(object unused)
    {
        _iface.AddToSelection();
        return null;
    }

    private object RemoveFromSelection(object unused)
    {
        _iface.RemoveFromSelection();
        return null;
    }

    private object ScrollIntoView(object arg)
    {
        var alignTop = (bool)arg;
        _iface.ScrollIntoView(alignTop);
        return null;
    }

    private object GetChildren(object unused)
    {
        return _iface.GetChildren();
    }
}