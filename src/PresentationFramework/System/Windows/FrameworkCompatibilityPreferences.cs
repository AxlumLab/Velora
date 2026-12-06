// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Configuration;
// NameValueCollection

// ConfigurationManager

namespace System.Windows;

public static class FrameworkCompatibilityPreferences
{
    static FrameworkCompatibilityPreferences()
    {
#if NETFX && !NETCOREAPP
        _targetsDesktop_V4_0 = BinaryCompatibility.AppWasBuiltForFramework == TargetFrameworkId.NetFramework
            && !BinaryCompatibility.TargetsAtLeast_Desktop_V4_5;
#elif NETCOREAPP
        // When building for NETCOREAPP, set this to false
        // to indicate that quirks should be treated as if they are running on 
        // .NET 4.5+
        TargetsDesktop_V4_0 = false;
#else
        _targetsDesktop_V4_0 = false;
#endif

        // user can use config file to set preferences
        NameValueCollection appSettings = null;
        try
        {
            appSettings = ConfigurationManager.AppSettings;
        }
        catch (ConfigurationErrorsException)
        {
        }

        if (appSettings != null)
        {
            SetUseSetWindowPosForTopmostWindowsFromAppSettings(appSettings);
            SetVSP45CompatFromAppSettings(appSettings);
            SetScrollingTraceFromAppSettings(appSettings);
            SetShouldThrowOnCopyOrCutFailuresFromAppSettings(appSettings);
            SetIMECompositionTraceFromAppSettings(appSettings);
        }
    }


    // CLR's BinaryCompatibility class doesn't expose a convenient way to determine
    // if the app targets 4.0 exactly.  We use that a lot, so encapsulate it here

    internal static bool TargetsDesktop_V4_0 { get; }


#if NETFX && !NETCOREAPP
    private static bool _areInactiveSelectionHighlightBrushKeysSupported =
 BinaryCompatibility.TargetsAtLeast_Desktop_V4_5 ? true : false;
#elif NETCOREAPP
    private static bool _areInactiveSelectionHighlightBrushKeysSupported = true;
#else
    private static bool _areInactiveSelectionHighlightBrushKeysSupported = true;
#endif

    public static bool AreInactiveSelectionHighlightBrushKeysSupported
    {
        get => _areInactiveSelectionHighlightBrushKeysSupported;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "AreInactiveSelectionHighlightBrushKeysSupported", "FrameworkCompatibilityPreferences"));

                _areInactiveSelectionHighlightBrushKeysSupported = value;
            }
        }
    }

    internal static bool GetAreInactiveSelectionHighlightBrushKeysSupported()
    {
        Seal();

        return AreInactiveSelectionHighlightBrushKeysSupported;
    }


#if NETFX && !NETCOREAPP
    private static bool _keepTextBoxDisplaySynchronizedWithTextProperty =
 BinaryCompatibility.TargetsAtLeast_Desktop_V4_5 ? true : false;
#elif NETCOREAPP
    private static bool _keepTextBoxDisplaySynchronizedWithTextProperty = true;
#else
    private static bool _keepTextBoxDisplaySynchronizedWithTextProperty = true;
#endif

    public static bool KeepTextBoxDisplaySynchronizedWithTextProperty
    {
        get => _keepTextBoxDisplaySynchronizedWithTextProperty;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "AextBoxDisplaysText", "FrameworkCompatibilityPreferences"));

                _keepTextBoxDisplaySynchronizedWithTextProperty = value;
            }
        }
    }

    internal static bool GetKeepTextBoxDisplaySynchronizedWithTextProperty()
    {
        Seal();

        return KeepTextBoxDisplaySynchronizedWithTextProperty;
    }


    // There is a bug in the Windows desktop window manager which can cause
    // incorrect z-order for windows when several conditions are all met:
    // (a) windows are parented/owned across different threads or processes
    // (b) a parent/owner window is also owner of a topmost window (which needn't be visible)
    // (c) the child window on a different thread/process tries to show an owned topmost window
    //     (like a popup or tooltip) using ShowWindow().
    // To avoid this window manager bug, this option causes SetWindowPos() to be used instead of
    // ShowWindow() for topmost windows, avoiding condition (c).  Ideally the window manager bug
    // will be fixed, but the risk of making a change there is considered too great at this time.

    private static bool _useSetWindowPosForTopmostWindows; // use old behavior by default

    internal static bool UseSetWindowPosForTopmostWindows
    {
        get => _useSetWindowPosForTopmostWindows;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "UseSetWindowPosForTopmostWindows", "FrameworkCompatibilityPreferences"));

                _useSetWindowPosForTopmostWindows = value;
            }
        }
    }

    internal static bool GetUseSetWindowPosForTopmostWindows()
    {
        Seal();

        return UseSetWindowPosForTopmostWindows;
    }

    private static void SetUseSetWindowPosForTopmostWindowsFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to enable this behavior change
        var s = appSettings["UseSetWindowPosForTopmostWindows"];
        if (bool.TryParse(s, out var useSetWindowPos)) UseSetWindowPosForTopmostWindows = useSetWindowPos;
    }


    // VirtualizingStackPanel added support for virtualization-when-grouping in 4.5,
    // generalizing and subsuming the support for virtualizing a TreeView that existed in 4.0.
    // The 4.5 algorithm had many flaws, leading to infinite loops, scrolling
    // to the wrong place, and other bad symptoms.  DDCC is worried that fixing
    // these issues may introduce new compat problems, and asked for a way to opt out
    // of the fixes.  To opt out, add an entry to the <appSettings> section of the
    // app config file:
    //          <add key="IsVirtualizingStackPanel_45Compatible" value="true"/>

    private static bool _vsp45Compat;

    internal static bool VSP45Compat
    {
        get => _vsp45Compat;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "IsVirtualizingStackPanel_45Compatible", "FrameworkCompatibilityPreferences"));

                _vsp45Compat = value;
            }
        }
    }

    internal static bool GetVSP45Compat()
    {
        Seal();

        return VSP45Compat;
    }

    private static void SetVSP45CompatFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to opt out of VSP fixes
        var s = appSettings["IsVirtualizingStackPanel_45Compatible"];
        if (bool.TryParse(s, out var value)) VSP45Compat = value;
    }


    private static string _scrollingTraceTarget;

    internal static string GetScrollingTraceTarget()
    {
        Seal();
        return _scrollingTraceTarget;
    }

    private static string _scrollingTraceFile;

    internal static string GetScrollingTraceFile()
    {
        Seal();
        return _scrollingTraceFile;
    }

    private static void SetScrollingTraceFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to select a control (TreeView, DataGrid, etc.)
        // for in-flight tracing of scrolling behavior:
        //      <add key="ScrollingTraceTarget" value="NameOfControl"/>
        _scrollingTraceTarget = appSettings["ScrollingTraceTarget"];

        // user can direct scroll-tracing output to a file:
        //      <add key="ScrollingTraceFile" value="NameOfFile"/>
        // If the key is not present, or the filename is absent or "default",
        // the output goes to "ScrollTrace.stf".  If the filename is "none",
        // no file output is produced.
        //
        // User can also specify a parameter to control when output is flushed
        // to the file:
        //      <add key="ScrollingTraceFile" value="NameOfFile;nnn"/>
        // If not specified, the output is flushed after completing Measure or
        // Arrange of the top-level VirtualizingStackPanel below the trace
        // target.   In some scenarios it may be desirable to flush the output
        // more often - for example, an infinite loop that never measures the
        // top-level panel.   Use the optional nnn parameter to flush after
        // Measure or Arrange of any panel whose depth is nnn or less.  This flushes
        // more often, but is more likely to interfere with the timing of the app.
        _scrollingTraceFile = appSettings["ScrollingTraceFile"];

        // Alternatively, the user can control tracing from the VS debugger.
        // To enable tracing:
        //      1. Locate the desired control (TreeView, DataGrid, etc.) and
        //          make an Object ID for it.
        //      2. From the Immediate window, execute
        //          VirtualizingStackPanel.ScrollTracer.SetTarget(1#)
        //          (using the appropriate ID instead of 1#)
        // To control the file output
        //      1. From the Immediate window, execute
        //          VirtualizaingStackPanel.ScrollTracer.SetFileAndDepth("filename", n)
        //          to specify the file and the desired flushing depth.
        // To flush the current trace data to the file (useful if the app is
        // about to terminate - including force-termination from the debugger
        // or TaskManager - but you want to capture the latest trace data):
        //      1. From the Immediate window, execute
        //          VirtualizaingStackPanel.ScrollTracer.Flush()
    }


    private static bool _shouldThrowOnCopyOrCutFailure;

    public static bool ShouldThrowOnCopyOrCutFailure
    {
        get => _shouldThrowOnCopyOrCutFailure;

        set
        {
            if (_isSealed)
                throw new InvalidOperationException(
                    SR.Format(SR.CompatibilityPreferencesSealed,
                        nameof(ShouldThrowOnCopyOrCutFailure),
                        nameof(FrameworkCompatibilityPreferences)));

            _shouldThrowOnCopyOrCutFailure = value;
        }
    }

    internal static bool GetShouldThrowOnCopyOrCutFailure()
    {
        Seal();
        return ShouldThrowOnCopyOrCutFailure;
    }

    private static void SetShouldThrowOnCopyOrCutFailuresFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to enable this behavior change
        var s = appSettings[nameof(ShouldThrowOnCopyOrCutFailure)];

        if (bool.TryParse(s, out var shouldThrowOnCopyOrCutFailure))
            ShouldThrowOnCopyOrCutFailure = shouldThrowOnCopyOrCutFailure;
    }


    private static string _IMECompositionTraceTarget;

    internal static string GetIMECompositionTraceTarget()
    {
        Seal();
        return _IMECompositionTraceTarget;
    }

    private static string _IMECompositionTraceFile;

    internal static string GetIMECompositionTraceFile()
    {
        Seal();
        return _IMECompositionTraceFile;
    }

    private static void SetIMECompositionTraceFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to select a control (TextBox, RichTextBox, etc.)
        // for in-flight tracing of IME composition behavior:
        //      <add key="IMECompositionTraceTarget" value="NameOfControl"/>
        _IMECompositionTraceTarget = appSettings["IMECompositionTraceTarget"];

        // user can direct IMEComposition-tracing output to a file:
        //      <add key="IMECompositionTraceFile" value="NameOfFile"/>
        // If the key is not present, or the filename is absent or "default",
        // the output goes to "IMECompositionTrace.stf".  If the filename is "none",
        // no file output is produced.
        //
        // User can also specify a parameter to control when output is flushed
        // to the file:
        //      <add key="IMECompositionTraceFile" value="NameOfFile;nnn"/>
        // If not specified, the output is flushed after completing Measure or      TODO-rewrite
        // Arrange of the top-level VirtualizingStackPanel below the trace
        // target.   In some scenarios it may be desirable to flush the output
        // more often - for example, an infinite loop that never measures the
        // top-level panel.   Use the optional nnn parameter to flush after
        // Measure or Arrange of any panel whose depth is nnn or less.  This flushes
        // more often, but is more likely to interfere with the timing of the app.
        _IMECompositionTraceFile = appSettings["IMECompositionTraceFile"];

        // Alternatively, the user can control tracing from the VS debugger.
        // To enable tracing:
        //      1. Locate the desired control (TextBox, RichTextBox, etc.) and
        //          make an Object ID for it.
        //      2. From the Immediate window, execute
        //          TextStore.IMECompositionTracer.SetTarget(1#)
        //          (using the appropriate ID instead of 1#)
        // To flush the current trace data to the file (useful if the app is
        // about to terminate - including force-termination from the debugger
        // or TaskManager - but you want to capture the latest trace data):
        //      1. From the Immediate window, execute
        //          TextStore.IMECompositionTracer.Flush()
    }

    private static void Seal()
    {
        if (!_isSealed)
            lock (_lockObject)
            {
                _isSealed = true;
            }
    }

    private static bool _isSealed;
    private static readonly object _lockObject = new();
}