// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace MS.Internal.FontCache;

internal static class FontCacheConstants
{
    // Cache sizes for shared and local cache:
    internal const int InitialSharedCacheSize = 1024 * 1024 * 4;
    internal const int MaximumSharedCacheSize = 1024 * 1024 * 64;

    internal const int InitialLocalCacheSize = 1024 * 1024 * 4;
    internal const int MaximumLocalCacheSize = 1024 * 1024 * 64;

    internal const int CacheGrowthFactor = 2;

    //Messages to send to the font cache server
    internal const int GetCacheNameMessage = 0; //Indicates a request to get the server cache name
    internal const int SendMissReportMessage = 1; //Indicates that a miss report is being sent
    internal const int ServerShutdownMessage = 2; //Indicates a request for the server to shutdown.
}