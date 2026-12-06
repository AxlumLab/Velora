// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//  Implementation of the FormatVersion class, which describes the versioning
//  of an individual "format feature" within a compound file.
//

using System.IO;
using System.Text;
#if PBTCOMPILER
using MS.Utility;     // For SR.cs
#else
#endif

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class FormatVersion
{
#if !PBTCOMPILER
    private FormatVersion()
    {
    }
#endif

    public FormatVersion(string featureId, VersionPair version)
        : this(featureId, version, version, version)
    {
    }

    public FormatVersion(string featureId,
        VersionPair writerVersion,
        VersionPair readerVersion,
        VersionPair updaterVersion)
    {
        if (featureId == null)
            throw new ArgumentNullException(nameof(featureId));
        if (writerVersion == null)
            throw new ArgumentNullException(nameof(writerVersion));
        if (readerVersion == null)
            throw new ArgumentNullException(nameof(readerVersion));
        if (updaterVersion == null)
            throw new ArgumentNullException(nameof(updaterVersion));

        if (featureId.Length == 0) throw new ArgumentException(SR.ZeroLengthFeatureID);

        FeatureIdentifier = featureId;
        _reader = readerVersion;
        _updater = updaterVersion;
        _writer = writerVersion;
    }


#if !PBTCOMPILER
    public VersionPair ReaderVersion
    {
        get => _reader;

        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));

            _reader = value;
        }
    }

    public VersionPair WriterVersion
    {
        get => _writer;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));

            _writer = value;
        }
    }

    public VersionPair UpdaterVersion
    {
        get => _updater;

        set
        {
            if (value == null) throw new ArgumentNullException(nameof(value));

            _updater = value;
        }
    }

    public string FeatureIdentifier { get; private set; }
#endif


#if false
    public static bool operator ==(FormatVersion v1, FormatVersion v2)
    {
        // We have to cast v1 and v2 to Object
        //  to ensure that the == operator on Ojbect class is used not the == operator on FormatVersion
        if ((Object) v1 == null || (Object) v2 == null)
        {
            return ((Object) v1 == null && (Object) v2 == null);
        }

        // Do comparison only if both v1 and v2 are not null
        return v1.Equals(v2);
    }

    public static bool operator !=(FormatVersion v1, FormatVersion v2)
    {
        return !(v1 == v2);
    }

    public override bool Equals(Object obj)
    {
        if (obj == null)
        {
            return false;
        }

        if (obj.GetType() != typeof(FormatVersion))
        {
            return false;
        }

        FormatVersion v = (FormatVersion) obj;

        if (!string.Equals(_featureIdentifier, v.FeatureIdentifier, StringComparison.OrdinalIgnoreCase)
            || _reader != v.ReaderVersion
            || _writer != v.WriterVersion
            || _updater != v.UpdaterVersion)
        {
            return false;
        }

        return true;
    }

    public override int GetHashCode()
    {

        int hash = _reader.Major & HashMask;

        hash <<= 5;
        hash |= (_reader.Minor & HashMask);
        hash <<= 5;
        hash |= (_updater.Major & HashMask);
        hash <<= 5;
        hash |= (_updater.Minor & HashMask);
        hash <<= 5;
        hash |= (_writer.Major & HashMask);
        hash <<= 5;
        hash |= (_writer.Minor & HashMask);

        return hash;
    }
#endif


#if !PBTCOMPILER
    public static FormatVersion LoadFromStream(Stream stream)
    {
        return LoadFromStream(stream, out var bytesRead);
    }
#endif

    public int SaveToStream(Stream stream)
    {
        checked
        {
            // Suppress 56518 Local IDisposable object not disposed: 
            // Reason: The stream is not owned by the BlockManager, therefore we can 
            // close the BinaryWriter as it will Close the stream underneath.        
            var len = 0;
            BinaryWriter binarywriter = null;

            if (stream != null) binarywriter = new BinaryWriter(stream, Encoding.Unicode);


            len += ContainerUtilities.WriteByteLengthPrefixedDWordPaddedUnicodeString(binarywriter, FeatureIdentifier);


            if (stream != null)
            {
                binarywriter.Write(_reader.Major); // Major number
                binarywriter.Write(_reader.Minor); // Minor number
            }

            len += ContainerUtilities.Int16Size;
            len += ContainerUtilities.Int16Size;


            if (stream != null)
            {
                binarywriter.Write(_updater.Major); // Major number
                binarywriter.Write(_updater.Minor); // Minor number
            }

            len += ContainerUtilities.Int16Size;
            len += ContainerUtilities.Int16Size;


            if (stream != null)
            {
                binarywriter.Write(_writer.Major); // Major number
                binarywriter.Write(_writer.Minor); // Minor number
            }

            len += ContainerUtilities.Int16Size;
            len += ContainerUtilities.Int16Size;

            return len;
        }
    }

#if !PBTCOMPILER
    public bool IsReadableBy(VersionPair version)
    {
        if (version == null) throw new ArgumentNullException(nameof(version));

        return _reader <= version;
    }

    public bool IsUpdatableBy(VersionPair version)
    {
        if (version == null) throw new ArgumentNullException(nameof(version));

        return _updater <= version;
    }
#endif


    // None
    // None       
    // None       
#if !PBTCOMPILER
    private static FormatVersion LoadFromBinaryReader(BinaryReader reader, out int bytesRead)
    {
        checked
        {
            if (reader == null) throw new ArgumentNullException(nameof(reader));

            FormatVersion ver = new();

            bytesRead = 0; // Initialize the number of bytes read


            ver.FeatureIdentifier =
                ContainerUtilities.ReadByteLengthPrefixedDWordPaddedUnicodeString(reader, out var strBytes);
            bytesRead += strBytes;

            short major;
            short minor;


            major = reader.ReadInt16(); // Major number
            bytesRead += ContainerUtilities.Int16Size;
            minor = reader.ReadInt16(); // Minor number
            bytesRead += ContainerUtilities.Int16Size;

            ver.ReaderVersion = new VersionPair(major, minor);


            major = reader.ReadInt16(); // Major number
            bytesRead += ContainerUtilities.Int16Size;
            minor = reader.ReadInt16(); // Minor number
            bytesRead += ContainerUtilities.Int16Size;

            ver.UpdaterVersion = new VersionPair(major, minor);


            major = reader.ReadInt16(); // Major number
            bytesRead += ContainerUtilities.Int16Size;
            minor = reader.ReadInt16(); // Minor number
            bytesRead += ContainerUtilities.Int16Size;

            ver.WriterVersion = new VersionPair(major, minor);

            return ver;
        }
    }

    internal static FormatVersion LoadFromStream(Stream stream, out int bytesRead)
    {
        if (stream == null) throw new ArgumentNullException(nameof(stream));
        // Suppress 56518 Local IDisposable object not disposed: 
        // Reason: The stream is not owned by the BlockManager, therefore we can 
        // close the BinaryWriter as it will Close the stream underneath.
        BinaryReader streamReader = new(stream, Encoding.Unicode);

        return LoadFromBinaryReader(streamReader, out bytesRead);
    }
#endif

    // None
    // None


    private VersionPair _reader;
    private VersionPair _updater;
    private VersionPair _writer;

#if false
    static private readonly int HashMask = 0x1f;
#endif
}