// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

internal class SynchronizedInputAdaptor : ISynchronizedInputProvider
{
    private readonly DependencyObject _owner;

    internal SynchronizedInputAdaptor(DependencyObject owner)
    {
        Invariant.Assert(owner != null);
        _owner = owner;
    }

    void ISynchronizedInputProvider.StartListening(SynchronizedInputType inputType)
    {
        if (inputType is not SynchronizedInputType.KeyDown and
            not SynchronizedInputType.KeyUp and
            not SynchronizedInputType.MouseLeftButtonDown and
            not SynchronizedInputType.MouseLeftButtonUp and
            not SynchronizedInputType.MouseRightButtonDown and
            not SynchronizedInputType.MouseRightButtonUp)
            throw new ArgumentException(SR.Format(SR.Automation_InvalidSynchronizedInputType, inputType));

        if (_owner is UIElement e)
        {
            if (!e.StartListeningSynchronizedInput(inputType))
                throw new InvalidOperationException(SR.Automation_RecursivePublicCall);
        }
        else
        {
            if (_owner is ContentElement ce)
            {
                if (!ce.StartListeningSynchronizedInput(inputType))
                    throw new InvalidOperationException(SR.Automation_RecursivePublicCall);
            }
            else
            {
                var e3D = (UIElement3D)_owner;
                if (!e3D.StartListeningSynchronizedInput(inputType))
                    throw new InvalidOperationException(SR.Automation_RecursivePublicCall);
            }
        }
    }

    void ISynchronizedInputProvider.Cancel()
    {
        if (_owner is UIElement e)
        {
            e.CancelSynchronizedInput();
        }
        else
        {
            if (_owner is ContentElement ce)
            {
                ce.CancelSynchronizedInput();
            }
            else
            {
                var e3D = (UIElement3D)_owner;
                e3D.CancelSynchronizedInput();
            }
        }
    }
}