// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Range Value pattern provider interface

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("36dc7aef-33e6-4691-afe1-2be7274b3d33")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IRangeValueProvider
#else
public interface IRangeValueProvider
#endif
{
    void SetValue(double value);

    double Value { get; }

    bool IsReadOnly
    {
        [return: MarshalAs(UnmanagedType.Bool)] //  Without this, only lower SHORT of BOOL*pRetVal param is updated.
        get;
    }

    double Maximum { get; }

    double Minimum { get; }

    double LargeChange { get; }

    double SmallChange { get; }
}