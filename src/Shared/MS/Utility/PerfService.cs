// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Implements the Service class for perf diagnostics

using MS.Win32.PresentationCore;
using SRCS = System.Runtime.CompilerServices;

namespace MS.Utility;

internal static class PerfService
{
    // Map of elements to IDs.  A couple of notes:
    // 1) Use a ConditionalWeakTable because it holds weak references to
    //     the keys and is self-cleaning.
    // 2) Use object, instead of long, for the values because
    //     ConditionalWeakTable requires the TValue parameter to be a
    //     reference type.
    private static readonly SRCS.ConditionalWeakTable<object, object> perfElementIds = new();

    internal static long GetPerfElementID2(object element, string extraData)
    {
        return (long)perfElementIds.GetValue(
            element,
            delegate(object key)
            {
                var eltId = SafeNativeMethods.GetNextPerfElementId();

                // If this is the first time we see this object emit some useful info about it.
                if (EventTrace.IsEnabled(EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Verbose))
                {
                    var type = key.GetType();
                    var asm = type.Assembly;

                    // Eventtracing below does a recursive call to GetPerfElementID2.
                    // Break the recustion by not tracing if key matches with asm.
                    if (!ReferenceEquals(key, asm))
                        EventTrace.EventProvider.TraceEvent(
                            EventTrace.Event.PerfElementIDAssignment,
                            EventTrace.Keyword.KeywordGeneral,
                            EventTrace.Level.Verbose,
                            eltId,
                            type.FullName,
                            extraData,
                            GetPerfElementID2(asm, asm.FullName));
                }

                return eltId;
            });
    }

    internal static long GetPerfElementID(object element)
    {
        return GetPerfElementID2(element, string.Empty);
    }
}