// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.IO;
using System.IO.Packaging;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class CompressionTransform : IDataTransform
{
    private const long _lowWaterMark = 0x19000; // we definitely would like to keep everything under 100 KB in memory  
    private const long _highWaterMark = 0xA00000; // we would like to keep everything over 10 MB on disk
    private static readonly string _featureName = "Microsoft.Metadata.CompressionTransform";

    private static readonly VersionPair _currentFeatureVersion = new(1, 0);
    private static readonly VersionPair _minimumReaderVersion = new(1, 0);
    private static readonly VersionPair _minimumUpdaterVersion = new(1, 0);

    private readonly TransformEnvironment _transformEnvironment;
    private readonly VersionedStreamOwner _versionedStreamOwner; // our instance data stream wrapped

    public CompressionTransform(TransformEnvironment myEnvironment)
    {
        _transformEnvironment = myEnvironment;

        // Create a wrapper that manages persistence and comparison of FormatVersion
        // in our InstanceData stream.  We can read/write to this stream as needed (though CompressionTransform
        // does not because we don't house any non-FormatVersion data in the instance data stream).
        // We need to give out our current code version so it can compare with any file version as appropriate.
        _versionedStreamOwner = new VersionedStreamOwner(
            _transformEnvironment.GetPrimaryInstanceData(),
            new FormatVersion(_featureName, _minimumReaderVersion, _minimumUpdaterVersion, _currentFeatureVersion));
    }

    internal static string ClassTransformIdentifier => "{86DE7F2B-DDCE-486d-B016-405BBE82B8BC}";
    public bool IsReady => true;

    public bool FixedSettings => true;

    public object TransformIdentifier => ClassTransformIdentifier;


    Stream
        IDataTransform.GetTransformedStream(
            Stream encodedStream,
            IDictionary transformContext
        )
    {
        Stream tempStream = new SparseMemoryStream(_lowWaterMark, _highWaterMark);
        tempStream = new CompressEmulationStream(encodedStream, tempStream, 0, new CompoundFileDeflateTransform());

        // return a VersionedStream that works with the VersionedStreamOwner
        // to verify/update our FormatVersion info
        return new VersionedStream(tempStream, _versionedStreamOwner);
    }
}