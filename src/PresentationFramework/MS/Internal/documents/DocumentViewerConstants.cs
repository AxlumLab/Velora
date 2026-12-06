// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines various constants used throughout DocumentViewer,
//              DocumentGrid and other related code.
//


namespace MS.Internal.Documents;

internal static class DocumentViewerConstants
{
    private const double _minimumZoom = 5.0;
    private const double _minimumThumbnailsZoom = 12.5;
    private const double _maximumZoom = 5000.0;
    private const int _maximumMaxPagesAcross = 32;

    public static double MinimumZoom => _minimumZoom;

    public static double MaximumZoom => _maximumZoom;

    public static double MinimumScale => _minimumZoom / 100.0;

    public static double MinimumThumbnailsScale => _minimumThumbnailsZoom / 100.0;

    public static double MaximumScale => _maximumZoom / 100.0;

    public static int MaximumMaxPagesAcross => _maximumMaxPagesAcross;
}