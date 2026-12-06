// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.StylusPlugIns;

internal class RawStylusInputCustomData
{
    public RawStylusInputCustomData(StylusPlugIn owner, object data)
    {
        Data = data;
        Owner = owner;
    }

    public object Data { get; }

    public StylusPlugIn Owner { get; }
}