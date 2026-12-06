// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Notes:
//  Persistence of specific classes is mostly hard-coded in this base class because
//  the persistence must follow a shared binary implementation with Office.  It is
//  also intentionally not polymorphic because we don't allow arbitrary subclasses
//  to participate.

using System.Collections.Specialized;
using System.IO;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal abstract class CompoundFileReference : IComparable
{
    public abstract string FullName { get; }


    int IComparable.CompareTo(object ob)
    {
        // this must be implemented by our inheritors
        Debug.Fail("subclasses must override this method");
        return 0;
    }

    public override bool Equals(object o)
    {
        // this must be implemented by our inheritors
        Debug.Fail("subclasses must override this method");
        return false;
    }

    public override int GetHashCode()
    {
        // this must be implemented by our inheritors
        Debug.Fail("subclasses must override this method");
        return 0;
    }


    internal static int Save(CompoundFileReference reference, BinaryWriter writer)
    {
        var bytes = 0;

        // NOTE: Our RefComponentType must be written by our caller
        var calcOnly = writer == null;

        // what are we dealing with here?
        var streamReference = reference as CompoundFileStreamReference;
        if (streamReference == null && reference is not CompoundFileStorageReference)
            throw new ArgumentException(SR.UnknownReferenceSerialize, nameof(reference));

        // first parse the path into strings
        var segments = ContainerUtilities.ConvertBackSlashPathToStringArrayPath(reference.FullName);
        var entries = segments.Length;

        // write the count
        if (!calcOnly)
            writer.Write(entries);

        bytes += ContainerUtilities.Int32Size;

        // write the segments - if we are dealing with a stream entry, don't write the last "segment"
        // because it is in fact a stream name
        for (var i = 0; i < segments.Length - (streamReference == null ? 0 : 1); i++)
        {
            if (!calcOnly) writer.Write((int)RefComponentType.Storage);
            bytes += ContainerUtilities.Int32Size;
            bytes += ContainerUtilities.WriteByteLengthPrefixedDWordPaddedUnicodeString(writer, segments[i]);
        }

        if (streamReference != null)
        {
            // we are responsible for the prefix
            if (!calcOnly) writer.Write((int)RefComponentType.Stream);
            bytes += ContainerUtilities.Int32Size;

            // write the stream name
            bytes += ContainerUtilities.WriteByteLengthPrefixedDWordPaddedUnicodeString(writer, segments[^1]);
        }

        return bytes;
    }

    internal static CompoundFileReference Load(BinaryReader reader, out int bytesRead)
    {
        ContainerUtilities.CheckAgainstNull(reader, "reader");

        bytesRead = 0; // running count of how much we've read - sanity check

        // create the TypeMap
        // reconstitute ourselves from the given BinaryReader

        // in this version, the next Int32 is the number of entries
        var entryCount = reader.ReadInt32();
        bytesRead += ContainerUtilities.Int32Size;
        // EntryCount of zero indicates the root storage.
        if (entryCount < 0)
            throw new FileFormatException(
                SR.CFRCorrupt);

        // need a temp collection because we don't know what we're dealing with until a non-storage component
        // type is encountered
        StringCollection storageList = null;
        string streamName = null;

        // loop through the entries - accumulating strings until we know what kind of object
        // we ultimately need
        int byteLength; // reusable
        while (entryCount > 0)
        {
            // first Int32 tells us what kind of component this entry represents
            var refType = (RefComponentType)reader.ReadInt32();
            bytesRead += ContainerUtilities.Int32Size;

            switch (refType)
            {
                case RefComponentType.Storage:
                {
                    if (streamName != null)
                        throw new FileFormatException(
                            SR.CFRCorruptStgFollowStm);

                    storageList ??= new StringCollection();

                    var str = ContainerUtilities.ReadByteLengthPrefixedDWordPaddedUnicodeString(reader, out byteLength);
                    bytesRead += byteLength;
                    storageList.Add(str);
                }
                    break;
                case RefComponentType.Stream:
                {
                    if (streamName != null)
                        throw new FileFormatException(
                            SR.CFRCorruptMultiStream);

                    streamName =
                        ContainerUtilities.ReadByteLengthPrefixedDWordPaddedUnicodeString(reader, out byteLength);
                    bytesRead += byteLength;
                }
                    break;

                // we don't handle these types yet
                default:
                    throw new FileFormatException(
                        SR.UnknownReferenceComponentType);
            }

            --entryCount;
        }

        CompoundFileReference newRef = null;

        // stream or storage?
        if (streamName == null)
            newRef = new CompoundFileStorageReference(
                ContainerUtilities.ConvertStringArrayPathToBackSlashPath(storageList));
        else
            newRef = new CompoundFileStreamReference(
                ContainerUtilities.ConvertStringArrayPathToBackSlashPath(storageList, streamName));

        return newRef;
    }

    private enum RefComponentType
    {
        Stream = 0,
        Storage = 1
    }
}