// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

namespace System.Windows.Interop;

internal class HwndSourceKeyboardInputSite : IKeyboardInputSite
{
    private readonly UIElement _sinkElement;
    private IKeyboardInputSink _sink;


    private HwndSource _source;

    public HwndSourceKeyboardInputSite(HwndSource source, IKeyboardInputSink sink)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sink);
        if (sink is not UIElement) throw new ArgumentException(SR.KeyboardSinkMustBeAnElement, nameof(sink));

        _source = source;

        _sink = sink;
        _sink.KeyboardInputSite = this;

        _sinkElement = sink as UIElement;
    }

    void IKeyboardInputSite.Unregister()
    {
        CriticalUnregister();
    }

    IKeyboardInputSink IKeyboardInputSite.Sink => _sink;

    bool IKeyboardInputSite.OnNoMoreTabStops(TraversalRequest request)
    {
        var traversed = false;

        if (_sinkElement != null) traversed = _sinkElement.MoveFocus(request);

        return traversed;
    }

    internal void CriticalUnregister()
    {
        if (_source != null && _sink != null)
        {
            _source.CriticalUnregisterKeyboardInputSink(this);
            _sink.KeyboardInputSite = null;
        }

        _source = null;
        _sink = null;
    }
}