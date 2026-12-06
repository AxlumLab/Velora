// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;

namespace MS.Internal.IO.Packaging;

internal class TrackingMemoryStreamFactory : ITrackingMemoryStreamFactory
{
    internal long CurrentMemoryConsumption { get; private set; }

    public MemoryStream Create()
    {
        return new TrackingMemoryStream(this);
    }

    public MemoryStream Create(int capacity)
    {
        return new TrackingMemoryStream(this, capacity);
    }

    public void ReportMemoryUsageDelta(int delta)
    {
        checked
        {
            CurrentMemoryConsumption += delta;
        }

        Debug.Assert(CurrentMemoryConsumption >= 0, "we end up having buffers of negative size");
    }
}