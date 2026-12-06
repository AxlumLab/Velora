// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal class InputProviderSite : IDisposable
{
    private IInputProvider _inputProvider;

    internal InputProviderSite(InputManager inputManager, IInputProvider inputProvider)
    {
        CriticalInputManager = inputManager;
        _inputProvider = inputProvider;
    }

    public InputManager InputManager => CriticalInputManager;

    internal InputManager CriticalInputManager { get; private set; }

    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        if (!IsDisposed)
        {
            IsDisposed = true;

            if (CriticalInputManager is not null && _inputProvider is not null)
                CriticalInputManager.UnregisterInputProvider(_inputProvider);

            CriticalInputManager = null;
            _inputProvider = null;
        }
    }

    public bool ReportInput(InputReport inputReport)
    {
        if (IsDisposed) throw new ObjectDisposedException(SR.InputProviderSiteDisposed);

        var handled = false;

        InputReportEventArgs input = new(null, inputReport)
        {
            RoutedEvent = InputManager.PreviewInputReportEvent
        };

        if (CriticalInputManager is not null) handled = CriticalInputManager.ProcessInput(input);

        return handled;
    }
}