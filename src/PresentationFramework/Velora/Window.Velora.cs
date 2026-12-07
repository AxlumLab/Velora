// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.ComponentModel;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Internal;
using MS.Win32;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;

namespace System.Windows;

public partial class Window
{
    private bool _xplatClosingFromSource;

    internal VeloraPresentationSource? VeloraSource { get; private set; }

    private void VeloraCreateSourceWindow(bool duringShow)
    {
        VerifyContextAndObjectState();
        VerifyCanShow();
        VerifyNotClosing();
        VerifyConsistencyWithAllowsTransparency();

        if (!duringShow) VerifyApiSupported();

        var requestedWidth = double.IsNaN(Width) ? 800.0 : Math.Max(1.0, Width);
        var requestedHeight = double.IsNaN(Height) ? 600.0 : Math.Max(1.0, Height);

        var options = new WindowCreateOptions(
            Title ?? string.Empty,
            (int)Math.Round(requestedWidth),
            (int)Math.Round(requestedHeight),
            ResizeMode != ResizeMode.NoResize,
            AllowsTransparency,
            WindowStyle != WindowStyle.None);

        VeloraSource = new VeloraPresentationSource(options);
        if (Background is SolidColorBrush scb)
        {
            var c = scb.Color;
            VeloraSource.ClearColor = new ColorF(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f);
        }

        VeloraSource.CloseRequested += OnVeloraCloseRequested;

        _actualLeft = 0;
        _actualTop = 0;

        SetIWindowService();
        VeloraSource.RootVisual = this;

        OnSourceInitialized(EventArgs.Empty);
    }

    private object? VeloraShowHelper(object booleanBox)
    {
        if (IsDisposed) return null;

        var value = (bool)booleanBox;
        _isClosing = false;

        if (_isVisible == value) return null;

        if (value)
        {
            if (Application.IsShuttingDown) return null;

            SetShowKeyboardCueState();

            if (VeloraSource == null || VeloraSource.IsDisposed) CreateSourceWindowDuringShow();

            _isVisible = true;
            VeloraSource?.Show();
            HandleActivate(true);
            PostContentRendered();
        }
        else
        {
            ClearShowKeyboardCueState();
            _isVisible = false;
            HandleActivate(false);
            VeloraSource?.Hide();
        }

        return null;
    }

    private void VeloraInternalClose(bool shutdown, bool ignoreCancel)
    {
        VerifyNotClosing();

        if (IsDisposed) return;

        _appShuttingDown = shutdown;
        _ignoreCancel = ignoreCancel;

        _isClosing = true;
        var e = new CancelEventArgs(false);
        try
        {
            OnClosing(e);
        }
        catch
        {
            VeloraCompleteClose();
            throw;
        }

        if (ShouldCloseWindow(e.Cancel))
        {
            VeloraCompleteClose();
        }
        else
        {
            _isClosing = false;
            _dialogResult = null;
        }
    }

    private void OnVeloraCloseRequested(object? sender, EventArgs args)
    {
        if (IsDisposed || _xplatClosingFromSource) return;

        _xplatClosingFromSource = true;
        try
        {
            _isClosing = true;
            var e = new CancelEventArgs(false);
            try
            {
                OnClosing(e);
            }
            catch
            {
                VeloraCompleteClose();
                throw;
            }

            VeloraCompleteClose();
        }
        finally
        {
            _xplatClosingFromSource = false;
        }
    }

    private void VeloraCompleteClose()
    {
        if (IsShowingAsDialog)
        {
            _dispatcherFrame?.Continue = false;
            _dispatcherFrame = null;
            _dialogResult ??= false;
            IsShowingAsDialog = false;
        }

        ClearRootVisual();
        InternalDispose();
        OnClosed(EventArgs.Empty);
    }

    private void VeloraClearRootVisual()
    {
        if (VeloraSource != null && !VeloraSource.IsDisposed) VeloraSource.RootVisual = null;
    }

    private void VeloraClearSourceWindow()
    {
        var source = VeloraSource;
        VeloraSource = null;

        if (source != null)
        {
            source.CloseRequested -= OnVeloraCloseRequested;
            if (!source.IsDisposed) source.Dispose();
        }
    }

    private void VeloraUpdateTitle(string? title)
    {
        if (VeloraSource != null && !VeloraSource.IsDisposed) VeloraSource.SetTitle(title ?? string.Empty);
    }

    private void VeloraUpdateSize(double widthLogicalUnits, double heightLogicalUnits)
    {
        if (VeloraSource != null && !VeloraSource.IsDisposed)
        {
            var w = Math.Max(1, DoubleUtil.DoubleToInt(widthLogicalUnits));
            var h = Math.Max(1, DoubleUtil.DoubleToInt(heightLogicalUnits));
            VeloraSource.SetSize(w, h);
            VeloraSource.UpdateRootLayout();
            VeloraSource.RequestRedraw();
        }
    }

    private NativeMethods.RECT VeloraGetWindowBounds()
    {
        var size = VeloraSource != null && !VeloraSource.IsDisposed
            ? VeloraSource.LogicalSize
            : new Size(double.IsNaN(Width) ? 800 : Width, double.IsNaN(Height) ? 600 : Height);

        return new NativeMethods.RECT
        {
            left = 0,
            top = 0,
            right = Math.Max(1, DoubleUtil.DoubleToInt(size.Width)),
            bottom = Math.Max(1, DoubleUtil.DoubleToInt(size.Height))
        };
    }

    private WindowMinMax VeloraGetWindowMinMax()
    {
        var mm = new WindowMinMax
        {
            minWidth = MinWidth,
            maxWidth = MinWidth > MaxWidth ? MinWidth : MaxWidth,
            minHeight = MinHeight,
            maxHeight = MinHeight > MaxHeight ? MinHeight : MaxHeight
        };
        return mm;
    }
}

#endif