// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  This is an internal interface that enables the following channels of communications 
//          a) provides CompressStream and FileItemStream with an ability to construct TrackingMemoryStreams
//          b) it used by the TrackingMemoryStreams, to report their memory usage 
//          b) it used by the Mode Enforcing Streams to report end of operation (that might require an Auto Flush)

using System.IO;

namespace MS.Internal.IO.Packaging;

internal interface ITrackingMemoryStreamFactory
{
    MemoryStream Create();

    MemoryStream Create(int capacity);

    void ReportMemoryUsageDelta(int delta);
}