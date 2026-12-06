// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// This class provides a public interface to access TraceSources for
// enabling/disabling/filtering of trace messages by area.
//
// The other portion of this partial class is generated using
// genTraceSource.pl and AvTraceMessages.txt

using System.Windows;
using MS.Internal;

namespace System.Diagnostics;

public enum PresentationTraceLevel
{
    None,

    Low,

    Medium,

    High
}

public static partial class PresentationTraceSources
{
    public static readonly DependencyProperty TraceLevelProperty =
        DependencyProperty.RegisterAttached(
            "TraceLevel",
            typeof(PresentationTraceLevel),
            typeof(PresentationTraceSources));

    public static PresentationTraceLevel GetTraceLevel(object element)
    {
        return TraceLevelStore.GetTraceLevel(element);
    }

    public static void SetTraceLevel(object element, PresentationTraceLevel traceLevel)
    {
        TraceLevelStore.SetTraceLevel(element, traceLevel);
    }


    // Note: Better would be to separate enable from the Refresh method.
    public static void Refresh()
    {
        // Let AvTrace know that an explicit Refresh has been called.
        AvTrace.OnRefresh();

        // Re-read the .config files
        Trace.Refresh();

        // Initialize any traces classes if needed
        if (TraceRefresh != null) TraceRefresh();
    }

    internal static event TraceRefreshEventHandler TraceRefresh;

    private static TraceSource CreateTraceSource(string sourceName)
    {
        // Create the trace source.  Whether or not it will actually
        // trace anything is a decision of the trace source, e.g. it
        // depends on the app.config file settings.

        TraceSource source = new(sourceName);

        // If we're attached to the debugger, ensure that at least
        // warnings/errors are getting traced.

        if (source.Switch.Level == SourceLevels.Off
            &&
            AvTrace.IsDebuggerAttached())
            source.Switch.Level = SourceLevels.Warning;

        // returning source after reverting the assert to avoid
        // using exposed elements under the assert
        return source;
    }
}

internal delegate void TraceRefreshEventHandler();