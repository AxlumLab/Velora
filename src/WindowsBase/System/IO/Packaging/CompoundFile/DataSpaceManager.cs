// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;
using System.Text;
using MS.Internal.IO.Packaging;
using MS.Internal.IO.Packaging.CompoundFile;
using CU = MS.Internal.IO.Packaging.CompoundFile.ContainerUtilities;

namespace System.IO.Packaging;

internal class DataSpaceManager
{
    /***********************************************************************/
    // Constants

    // The header bytes that this version understands and supports
    private const int KnownBytesInMapTableHeader = 8; // Two Int32s == 8 bytes
    private const int KnownBytesInDataSpaceDefinitionHeader = 8;
    private const int KnownBytesInTransformDefinitionHeader = 8;
    private const int AllowedExtraDataMaximumSize = 8192; // 8K

    // Names for streams and storages within the container
    private const string DataSpaceStorageName = "\x0006DataSpaces";
    private const string DataSpaceVersionName = "Version";
    private const string DataSpaceMapTableName = "DataSpaceMap";
    private const string DataSpaceDefinitionsStorageName = "DataSpaceInfo";
    private const string TransformDefinitions = "TransformInfo";
    private const string TransformPrimaryInfo = "\x0006Primary";

    internal const int TransformIdentifierTypes_PredefinedTransformName = 1;

    // The string used in FormatVersion
    private static readonly string DataSpaceVersionIdentifier = "Microsoft.Container.DataSpaces";

    // Version Writer - 1.0, Reader - 1.0, Updater - 1.0
    private static readonly VersionPair DataSpaceCurrentWriterVersion = new(1, 0);
    private static readonly VersionPair DataSpaceCurrentReaderVersion = new(1, 0);
    private static readonly VersionPair DataSpaceCurrentUpdaterVersion = new(1, 0);

    private static readonly Hashtable _transformLookupTable;

    /***********************************************************************/
    // Data space manager instance values

    private readonly StorageRoot _associatedStorage;

    private readonly ArrayList _transformedStreams;

    private Hashtable _dataSpaceDefinitions;

    private SortedList _dataSpaceMap;

    private bool _dirtyFlag;

    // The version information we read from the file
    private FormatVersion _fileFormatVersion;

    private byte[] _mapTableHeaderPreservation;


    private Hashtable _transformDefinitions;

    /***********************************************************************/
    // Constructors

    static DataSpaceManager()
    {
        // Transform Identifier: we preserve casing, but do case-insensitive comparison
        _transformLookupTable = new Hashtable(StringComparer.OrdinalIgnoreCase);

        _transformLookupTable[RightsManagementEncryptionTransform.ClassTransformIdentifier]
            = "System.IO.Packaging.RightsManagementEncryptionTransform";
        _transformLookupTable[CompressionTransform.ClassTransformIdentifier]
            = "System.IO.Packaging.CompressionTransform";
    }

    internal DataSpaceManager(StorageRoot containerInstance)
    {
        _associatedStorage = containerInstance;

        // Storage under which all data space information is stored.
        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);

        // Initialize internal data structures.
        _dataSpaceMap = new SortedList();
        _mapTableHeaderPreservation = [];
        _dataSpaceDefinitions = new Hashtable(StringComparer.OrdinalIgnoreCase);
        _transformDefinitions = new Hashtable(StringComparer.OrdinalIgnoreCase);
        _transformedStreams = new ArrayList();

        // Check to see if we have any data space information to read
        if (dataSpaceStorage.Exists)
        {
            // Read any existing data space mapping information from the container
            ReadDataSpaceMap();
            ReadDataSpaceDefinitions();
            ReadTransformDefinitions();
        }
    }

    internal int Count
    {
        get
        {
            CheckDisposedStatus();
            return _dataSpaceMap.Count;
        }
    }

    private bool DirtyFlag
    {
        get
        {
            if (_dirtyFlag) // It is already dirty don't need to check further
                return true;

            foreach (string transformDef in _transformDefinitions.Keys)
            {
                var transformInstance = GetTransformInstanceOf(transformDef);
                if (((DirtyStateTrackingStream)transformInstance.transformPrimaryStream).DirtyFlag) return true;
            }

            return false;
        }
    }

    public void Dispose()
    {
        CheckDisposedStatus();

        // Flush any outstanding data in the transformed streams
        foreach (StreamWithDictionary dataStream in _transformedStreams)
            if (!dataStream.Disposed)
                dataStream.Flush();
        _transformedStreams.Clear();

        // Now that all data have been flushed, shut down the transform
        //  objects.
        foreach (var o in _transformDefinitions.Values)
        {
            var idt = ((TransformInstance)o).transformReference;

            if (null != idt &&
                null != idt as IDisposable)
                ((IDisposable)idt).Dispose();
        }

        // Now write the tables out.
        //  Future idea: Write to temporary storages/streams at first so we can cleanly abort without leaving the file in an inconsistent state

        if (FileAccess.Read != _associatedStorage.OpenAccess && DirtyFlag)
        {
            WriteDataSpaceMap();
            WriteDataSpaceDefinitions();
            WriteTransformDefinitions();
        }

        _dataSpaceMap = null;
        _dataSpaceDefinitions = null;
        _transformDefinitions = null;
    }

    internal void RemoveContainerFromDataSpaceMap(CompoundFileReference target)
    {
        CheckDisposedStatus();
        if (_dataSpaceMap.Contains(target))
        {
            _dataSpaceMap.Remove(target);
            _dirtyFlag = true;
        }
    }

    // Check to see if the dispose method has been called.  If so, throw an
    //  ObjectDisposedException.
    internal void CheckDisposedStatus()
    {
        // First check root
        _associatedStorage.CheckRootDisposedStatus();

        // Check if we've been disposed
        if (null == _dataSpaceMap)
        {
            Debug.Assert(null == _dataSpaceDefinitions,
                "Having a null data space map and a non-null data space definitions map is an inconsistent state");
            Debug.Assert(null == _transformDefinitions,
                "Having a null data space map and a non-null transform definition map is an inconsistent state");

            throw new ObjectDisposedException(null, SR.DataSpaceManagerDisposed);
        }
    }

    internal void DefineDataSpace(string[] transformStack, string newDataSpaceLabel)
    {
        CheckDisposedStatus();
        // Data space must have at least one transform
        if (null == transformStack ||
            0 == transformStack.Length)
            throw new ArgumentException(
                SR.TransformStackValid);

        // Given label must be a non-empty string
        CU.CheckStringAgainstNullAndEmpty(newDataSpaceLabel, "newDataSpaceLabel");

        // Given label must not be a reserved string
        CU.CheckStringAgainstReservedName(newDataSpaceLabel, "newDataSpaceLabel");

        // Given label must not already be in use
        if (DataSpaceIsDefined(newDataSpaceLabel))
            throw new ArgumentException(
                SR.DataSpaceLabelInUse);

        // Given transform array must include labels that have already been defined
        foreach (var transformLabel in transformStack)
        {
            CU.CheckStringAgainstNullAndEmpty(transformLabel, "Transform label");

            if (!TransformLabelIsDefined(transformLabel))
                throw new ArgumentException(
                    SR.TransformLabelUndefined);
        }

        // Passes all inspection, data space definition successful.
        SetDataSpaceDefinition(newDataSpaceLabel, new DataSpaceDefinition(new ArrayList(transformStack), null));
        _dirtyFlag = true;
    }

    internal bool DataSpaceIsDefined(string dataSpaceLabel)
    {
        CU.CheckStringAgainstNullAndEmpty(dataSpaceLabel, "dataSpaceLabel");

        return _dataSpaceDefinitions.Contains(dataSpaceLabel);
    }

    private void SetDataSpaceDefinition(string dataSpaceLabel, DataSpaceDefinition definition)
    {
        _dataSpaceDefinitions[dataSpaceLabel] = definition;
    }

    private DataSpaceDefinition GetDataSpaceDefinition(string dataSpaceLabel)
    {
        return (DataSpaceDefinition)_dataSpaceDefinitions[dataSpaceLabel];
    }

    internal string DataSpaceOf(CompoundFileReference target)
    {
        // Can't simply return _dataSpaceMap[target] because I need to cast it
        //  into a string, and if it's null the cast `blows up.
        if (_dataSpaceMap.Contains(target)) return (string)_dataSpaceMap[target];

        return null;
    }

    internal List<IDataTransform> GetTransformsForStreamInfo(StreamInfo streamInfo)
    {
        var dataSpaces = DataSpaceOf(streamInfo.StreamReference);

        if (dataSpaces == null) // No datas pace is associated with the stream
            return new List<IDataTransform>(0); // return an empty list

        var transformsList = GetDataSpaceDefinition(dataSpaces).TransformStack;
        List<IDataTransform> dataTransforms = new(transformsList.Count);

        for (var i = 0; i < transformsList.Count; i++)
            dataTransforms.Add(GetTransformFromName(transformsList[i] as string));

        return dataTransforms;
    }

    internal string DefineDataSpace(string[] transformStack)
    {
        CheckDisposedStatus();
        var timeSeed = DateTime.Now.ToFileTime();
        var generatedName = timeSeed.ToString(CultureInfo.InvariantCulture);

        // If there is a name collision, just keep incrementing the number
        while (DataSpaceIsDefined(generatedName))
        {
            timeSeed++;
            generatedName = timeSeed.ToString(CultureInfo.InvariantCulture);
        }

        // Submit the definition
        DefineDataSpace(transformStack, generatedName);

        return generatedName;
    }

    private IDataTransform InstantiateDataTransformObject(int transformClassType, string transformClassName,
        TransformEnvironment transformEnvironment)
    {
        object transformInstance = null;

        if (transformClassType != TransformIdentifierTypes_PredefinedTransformName)
            throw new NotSupportedException(SR.TransformTypeUnsupported);

        // Transform Identifier: we preserve casing, but do case-insensitive comparison
        if (string.Equals(transformClassName, RightsManagementEncryptionTransform.ClassTransformIdentifier,
                StringComparison.OrdinalIgnoreCase))
            transformInstance = new RightsManagementEncryptionTransform(transformEnvironment);
        else if (string.Equals(transformClassName, CompressionTransform.ClassTransformIdentifier,
                     StringComparison.OrdinalIgnoreCase))
            transformInstance = new CompressionTransform(transformEnvironment);
        else
            //this transform class is not supported. Need to change this to appropriate error.
            throw new ArgumentException(
                SR.TransformLabelUndefined);

        if (null != transformInstance)
        {
            if (transformInstance is not IDataTransform)
                throw new ArgumentException(
                    SR.TransformObjectImplementIDataTransform);
            return (IDataTransform)transformInstance;
        }

        return null;
    }

    internal bool TransformLabelIsDefined(string transformLabel)
    {
        // Idea: When we start reading transform definitions on-demand,
        //  be able to check this without hitting the disk.

        return _transformDefinitions.Contains(transformLabel);
    }

    private void SetTransformDefinition(string transformLabel, TransformInstance definition)
    {
        _transformDefinitions[transformLabel] = definition;
    }

    private TransformInstance GetTransformInstanceOf(string transformLabel)
    {
        Debug.Assert(TransformLabelIsDefined(transformLabel),
            "Data space manager caller failed to verify transform exists before retrieving instance");

        // Idea: When we start reading transform definitions on-demand,
        //  here is where we find if it's been read in and if not,
        //  hit the disk.

        return _transformDefinitions[transformLabel] as TransformInstance;
    }

    internal Stream GetPrimaryInstanceStreamOf(string transformLabel)
    {
        var targetInstance = GetTransformInstanceOf(transformLabel);

        if (null == targetInstance.transformPrimaryStream)
        {
            //build memory stream on the byte[0] , and allow writes only if
            // FileAccess is Write or ReadWrite
            if (_associatedStorage.OpenAccess == FileAccess.Read)
                targetInstance.transformPrimaryStream =
                    new DirtyStateTrackingStream(new MemoryStream
                    ([],
                        false));
            else
                targetInstance.transformPrimaryStream = new DirtyStateTrackingStream(new MemoryStream());
        }

        return targetInstance.transformPrimaryStream;
    }

    internal StorageInfo GetInstanceDataStorageOf(string transformLabel)
    {
        var targetInstance = GetTransformInstanceOf(transformLabel);

        if (null == targetInstance.transformStorage)
        {
            //string name = DataSpaceStorageName + '\\' + TransformDefinitions + '\\' + transformLabel;

            //targetInstance.transformStorage  = new StorageInfo(_associatedStorage,name);

            StorageInfo dataSpaceStorage = new(_associatedStorage, DataSpaceStorageName);
            if (!dataSpaceStorage.Exists) dataSpaceStorage.Create();
            StorageInfo transformDefinition = new(dataSpaceStorage, TransformDefinitions);
            if (!transformDefinition.Exists) transformDefinition.Create();
            targetInstance.transformStorage = new StorageInfo(transformDefinition, transformLabel);
        }

        return targetInstance.transformStorage;
    }

    internal IDataTransform GetTransformFromName(string transformLabel)
    {
        if (_transformDefinitions[transformLabel] is not TransformInstance transformInstance)
            //
            // There is no transform instance with the specified name.
            //
            return null;

        var transformObject = transformInstance.transformReference;
        if (transformObject == null)
        {
            //
            // There is a transform instance with the specified name, but its transform
            // object has not yet been created. Create it now. This code is modeled on the
            // code in DefineTransform.
            //
            TransformEnvironment transformEnvironment = new(this, transformLabel);

            // Create the transform object.
            transformObject = InstantiateDataTransformObject(
                transformInstance.ClassType,
                transformInstance.typeName,
                transformEnvironment);
            transformInstance.transformReference = transformObject;
        }

        return transformObject;
    }

    internal void DefineTransform(string transformClassName, string newTransformLabel)
    {
        CheckDisposedStatus();

        // Check to see if transform name is obviously invalid
        CU.CheckStringAgainstNullAndEmpty(transformClassName, "Transform identifier name");

        // Check to see if transform name is valid
        CU.CheckStringAgainstNullAndEmpty(newTransformLabel, "Transform label");

        // Given transform name must not be a reserved string
        CU.CheckStringAgainstReservedName(newTransformLabel, "Transform label");

        // Can't re-use an existing transform name
        if (TransformLabelIsDefined(newTransformLabel))
            throw new ArgumentException(
                SR.TransformLabelInUse);

        // Create class the transform object will use to communicate to us
        TransformEnvironment transformEnvironment = new(this, newTransformLabel);

        // Create a TransformInstance object to represent this transform instance.
        TransformInstance newTransform = new(
            TransformIdentifierTypes_PredefinedTransformName,
            transformClassName,
            null,
            transformEnvironment);

        SetTransformDefinition(newTransformLabel, newTransform);

        // Create the transform object
        var transformObject = InstantiateDataTransformObject(
            TransformIdentifierTypes_PredefinedTransformName,
            transformClassName,
            transformEnvironment);
        newTransform.transformReference = transformObject;

        // If transform is not ready out-of-the-box, do an initialization run.
        //  Note: Transform is not required to be "ready" after this.  This is
        //  done for those transforms that need initialization work up-front.
        if (!transformObject.IsReady)
            CallTransformInitializers(
                new TransformInitializationEventArgs(
                    transformObject,
                    null,
                    null,
                    newTransformLabel)
            );

        _dirtyFlag = true;
    }

    internal string DefineTransform(string transformClassName)
    {
        CheckDisposedStatus();
        var timeSeed = DateTime.Now.ToFileTime();
        var generatedName = timeSeed.ToString(CultureInfo.InvariantCulture);

        // If there is a name collision, just keep incrementing the number
        while (TransformLabelIsDefined(generatedName))
        {
            timeSeed++;
            generatedName = timeSeed.ToString(CultureInfo.InvariantCulture);
        }

        // Submit the definition
        DefineTransform(transformClassName, generatedName);

        return generatedName;
    }

    internal event TransformInitializeEventHandler OnTransformInitialization;

    internal void CallTransformInitializers(TransformInitializationEventArgs initArguments)
    {
        if (null != OnTransformInitialization)
            OnTransformInitialization(this, initArguments);
    }

    private void ReadDataSpaceMap()
    {
        // See if there's even a data spaces storage
        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);
        StreamInfo dataSpaceMapStreamInfo =
            new(dataSpaceStorage, DataSpaceMapTableName);

        if (dataSpaceStorage.StreamExists(DataSpaceMapTableName))
        {
            // There is an existing data space mapping table to read.

            // Read the versioning information
            ReadDataSpaceVersionInformation(dataSpaceStorage);

            // Check if its the correct version for reading
            ThrowIfIncorrectReaderVersion();

            // Read the data space mapping table
            using var dataSpaceMapStream = dataSpaceMapStreamInfo.GetStream(FileMode.Open);
            using BinaryReader dataSpaceMapReader =
                new(dataSpaceMapStream, Encoding.Unicode);
            var headerLength = dataSpaceMapReader.ReadInt32();
            var entryCount = dataSpaceMapReader.ReadInt32();

            if (headerLength < KnownBytesInMapTableHeader || entryCount < 0)
                throw new FileFormatException(SR.CorruptedData);

            var extraDataSize = headerLength - KnownBytesInMapTableHeader;

            if (0 < extraDataSize)
            {
                if (extraDataSize > AllowedExtraDataMaximumSize)
                    throw new FileFormatException(SR.CorruptedData);

                _mapTableHeaderPreservation = dataSpaceMapReader.ReadBytes(extraDataSize);

                if (_mapTableHeaderPreservation.Length != extraDataSize)
                    throw new FileFormatException(SR.CorruptedData);
            }

            _dataSpaceMap.Capacity = entryCount;

            int entryLength;
            int totalBytesRead;

            for (var i = 0; i < entryCount; i++)
            {
                entryLength = dataSpaceMapReader.ReadInt32();

                if (entryLength < 0)
                    throw new FileFormatException(SR.CorruptedData);

                totalBytesRead = 4; // entryLength
                // Read the container reference entry
                var entryRef =
                    CompoundFileReference.Load(dataSpaceMapReader, out var bytesRead);
                checked
                {
                    totalBytesRead += bytesRead;
                }

                // Read data space string and add to data space mapping table
                var label = CU.ReadByteLengthPrefixedDWordPaddedUnicodeString(dataSpaceMapReader, out bytesRead);
                checked
                {
                    totalBytesRead += bytesRead;
                }

                _dataSpaceMap[entryRef] = label;

                // Verify entryLength against what was actually read:
                if (entryLength != totalBytesRead) throw new IOException(SR.DataSpaceMapEntryInvalid);
            }
        }
    }

    private void WriteDataSpaceMap()
    {
        ThrowIfIncorrectUpdaterVersion();

        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);
        StreamInfo dataSpaceMapStreamInfo =
            new(dataSpaceStorage, DataSpaceMapTableName);

        if (0 < _dataSpaceMap.Count)
        {
            // Write versioning information
            StreamInfo versionStreamInfo = null;
            if (dataSpaceStorage.StreamExists(DataSpaceVersionName))
                versionStreamInfo = dataSpaceStorage.GetStreamInfo(DataSpaceVersionName);
            else
                versionStreamInfo = dataSpaceStorage.CreateStream(DataSpaceVersionName);
            var versionStream = versionStreamInfo.GetStream();
            _fileFormatVersion.SaveToStream(versionStream);
            versionStream.Close();

            // Create stream for write, overwrite any existing
            using var dataSpaceMapStream = dataSpaceMapStreamInfo.GetStream(FileMode.Create);
            using BinaryWriter dataSpaceMapWriter =
                new(dataSpaceMapStream, Encoding.Unicode);
            // Write header

            // header length = our known size + preserved array size
            dataSpaceMapWriter.Write(
                checked(KnownBytesInMapTableHeader + _mapTableHeaderPreservation.Length));
            // number of entries
            dataSpaceMapWriter.Write(
                _dataSpaceMap.Count);
            // anything else we've preserved
            dataSpaceMapWriter.Write(
                _mapTableHeaderPreservation);

            // Loop to write entries
            foreach (CompoundFileReference o in _dataSpaceMap.Keys)
            {
                // determine the entry length
                var label = (string)_dataSpaceMap[o];
                var entryLength = CompoundFileReference.Save(o, null);

                checked
                {
                    entryLength += CU.WriteByteLengthPrefixedDWordPaddedUnicodeString(null, label);
                }

                // length of entryLength itself
                checked
                {
                    entryLength += 4;
                }

                // write out the entry length
                dataSpaceMapWriter.Write(entryLength);

                // Write out reference
                CompoundFileReference.Save(o, dataSpaceMapWriter);

                // Write out dataspace label
                CU.WriteByteLengthPrefixedDWordPaddedUnicodeString(
                    dataSpaceMapWriter, label);
            }
        }
        else
        {
            // data space map is empty, remove existing stream if there.
            if (dataSpaceStorage.StreamExists(DataSpaceMapTableName))
                dataSpaceStorage.DeleteStream(DataSpaceMapTableName);
        }
    }

    private void ReadDataSpaceDefinitions()
    {
        ThrowIfIncorrectReaderVersion();

        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);
        StorageInfo dataSpaceDefinitionsStorage =
            new(dataSpaceStorage, DataSpaceDefinitionsStorageName);

        if (dataSpaceDefinitionsStorage.Exists)
            // Fill in the Data Space Definitions hash table
            foreach (var definitionStreamInfo in dataSpaceDefinitionsStorage.GetStreams())
            {
                // Open up the stream for this data space definition
                using var definitionStream = definitionStreamInfo.GetStream(FileMode.Open);
                using BinaryReader definitionReader = new(definitionStream, Encoding.Unicode);
                // Read data space definition stream
                var headerLength = definitionReader.ReadInt32();
                var transformCount = definitionReader.ReadInt32();

                if (headerLength < KnownBytesInDataSpaceDefinitionHeader || transformCount < 0)
                    throw new FileFormatException(SR.CorruptedData);

                ArrayList transformLabels = new(transformCount);
                byte[] extraData = null;
                var extraDataSize = headerLength - KnownBytesInDataSpaceDefinitionHeader;

                if (extraDataSize > AllowedExtraDataMaximumSize)
                    throw new FileFormatException(SR.CorruptedData);

                if (extraDataSize > 0)
                {
                    extraData = definitionReader.ReadBytes(extraDataSize);

                    if (extraData.Length != extraDataSize)
                        throw new FileFormatException(SR.CorruptedData);
                }

                // Read the array of strings that make up the transform stack
                for (var i = 0; i < transformCount; i++)
                    transformLabels.Add(
                        CU.ReadByteLengthPrefixedDWordPaddedUnicodeString(definitionReader));

                // Add data space definition to table
                SetDataSpaceDefinition(definitionStreamInfo.Name, new DataSpaceDefinition(transformLabels, extraData));
            }
    }

    // Idea: Optimize and write only those dataspaces that have changed.
    private void WriteDataSpaceDefinitions()
    {
        ThrowIfIncorrectUpdaterVersion();

        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);

        // BUGBUG: Any data spaces that have been undefined would still stick
        //  around in the underlying file.  Not yet a problem since data spaces
        //  can't yet be undefined.

        // Write out data space definitions
        if (0 < _dataSpaceDefinitions.Count)
        {
            StorageInfo dataSpaceDefinitionsStorage =
                new(dataSpaceStorage, DataSpaceDefinitionsStorageName);
            dataSpaceDefinitionsStorage.Create();

            foreach (string name in _dataSpaceDefinitions.Keys)
            {
                StreamInfo singleDefinitionInfo =
                    new(dataSpaceDefinitionsStorage, name);

                using var singleDefinition = singleDefinitionInfo.GetStream();
                using BinaryWriter definitionWriter = new(singleDefinition, Encoding.Unicode);
                var definition = (DataSpaceDefinition)_dataSpaceDefinitions[name];

                var headerSize = KnownBytesInDataSpaceDefinitionHeader;

                if (definition.ExtraData != null)
                    checked
                    {
                        headerSize += definition.ExtraData.Length;
                    }

                definitionWriter.Write(headerSize);
                definitionWriter.Write(definition.TransformStack.Count);
                if (definition.ExtraData != null) definitionWriter.Write(definition.ExtraData);

                foreach (var transformLabel in definition.TransformStack)
                    CU.WriteByteLengthPrefixedDWordPaddedUnicodeString(
                        definitionWriter, (string)transformLabel);
            }
        }
    }

    // Idea: Replace with on-demand transform definition reading system

    private void ReadTransformDefinitions()
    {
        ThrowIfIncorrectReaderVersion();

        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);
        StorageInfo transformDefinitionsStorage =
            new(dataSpaceStorage, TransformDefinitions);

        if (transformDefinitionsStorage.Exists)
            // Read transform definitions from file
            foreach (var transformStorage in transformDefinitionsStorage.GetSubStorages())
            {
                // Read from primary stream
                StreamInfo transformPrimary = new(
                    transformStorage, TransformPrimaryInfo);

                using var transformDefinition = transformPrimary.GetStream(FileMode.Open);
                using BinaryReader definitionReader = new(transformDefinition, Encoding.Unicode);
                var headerLength =
                    definitionReader.ReadInt32(); // We don't actually do anything with HeaderLen at the moment
                var transformType = definitionReader.ReadInt32();

                if (headerLength < 0)
                    throw new FileFormatException(SR.CorruptedData);

                // Create a TransformInstance class using name from file
                TransformInstance transformInstance =
                    new(transformType, CU.ReadByteLengthPrefixedDWordPaddedUnicodeString(definitionReader));


                var extraDataSize = checked((int)(headerLength - transformDefinition.Position));

                if (extraDataSize < 0)
                    throw new FileFormatException(SR.CorruptedData);

                if (extraDataSize > 0)
                {
                    if (extraDataSize > AllowedExtraDataMaximumSize)
                        throw new FileFormatException(SR.CorruptedData);

                    // Preserve the fields we don't know about.
                    var extraData = definitionReader.ReadBytes(extraDataSize);

                    if (extraData.Length != extraDataSize)
                        throw new FileFormatException(SR.CorruptedData);

                    transformInstance.ExtraData = extraData;
                }

                if (transformDefinition.Length > transformDefinition.Position)
                {
                    // We have additional data in the primary instance data stream
                    var instanceDataSize = checked((int)(transformDefinition.Length - transformDefinition.Position));
                    var instanceData = new byte[instanceDataSize];
                    PackagingUtilities.ReliableRead(transformDefinition, instanceData, 0, instanceDataSize);

                    //build memory stream on the byte[] , and allow writes only if
                    // FileAccess is Write or ReadWrite
                    MemoryStream instanceDataStream;
                    if (_associatedStorage.OpenAccess == FileAccess.Read)
                    {
                        //  NOTE: Building MemoryStream directly on top of
                        //  instanceData byte array because we want it to be
                        //  NOT resizable and NOT writable.
                        instanceDataStream = new MemoryStream(instanceData, false);
                    }
                    else
                    {
                        // Copy additional data into a memory stream
                        //  NOTE: Not building MemoryStream directly on top of
                        //  instanceData byte array because we want it to be
                        //  resizable.
                        instanceDataStream = new MemoryStream();
                        instanceDataStream.Write(instanceData, 0, instanceDataSize);
                    }

                    instanceDataStream.Seek(0, SeekOrigin.Begin);

                    // Dirty state should be tracked after the original data is read in from the disk into the memory stream
                    transformInstance.transformPrimaryStream = new DirtyStateTrackingStream(instanceDataStream);
                }

                transformInstance.transformStorage = transformStorage;

                SetTransformDefinition(transformStorage.Name, transformInstance);
            }
    }

    // Idea: Replace with system that writes only "dirty" transform definitions

    private void WriteTransformDefinitions()
    {
        ThrowIfIncorrectUpdaterVersion();

        StorageInfo dataSpaceStorage =
            new(_associatedStorage, DataSpaceStorageName);
        StorageInfo transformDefinitionsStorage =
            new(dataSpaceStorage, TransformDefinitions);

        // BUGBUG: Any transforms that have been undefined would still stick
        //  around in the underlying file, not yet a problem because transform
        //  un-definition is not yet implemented.

        if (0 < _transformDefinitions.Count)
        {
            foreach (string transformDef in _transformDefinitions.Keys)
            {
                // 'transformDef' is the normalized label.  We need to dig a
                //  bit to retrieve the original transform label.
                string transformLabel = null;
                var transformInstance = GetTransformInstanceOf(transformDef);
                Debug.Assert(transformInstance != null,
                    "A transform instance should be available if its name is in the transformDefinitions hashtable");

                if (transformInstance.transformEnvironment != null)
                    // We have a transform environment object - it has the transform label.
                    transformLabel = transformInstance.transformEnvironment.TransformLabel;
                else
                    // We don't have a transform environment object - we'll need to do a
                    //  more expensive reverse-lookup with the name manager.
                    transformLabel = transformDef;

                // Now use transformLabel to create the storage.
                StorageInfo singleTransformStorage =
                    new(transformDefinitionsStorage, transformLabel);
                StreamInfo transformPrimaryInfo =
                    new(singleTransformStorage, TransformPrimaryInfo);

                using var transformPrimary = transformPrimaryInfo.GetStream();
                using BinaryWriter transformWriter = new(transformPrimary, Encoding.Unicode);
                // Header length size = Known (the number itself + identifier) +
                //  to be calculated (length of type name)
                var headerLength = checked(KnownBytesInTransformDefinitionHeader +
                                           CU.WriteByteLengthPrefixedDWordPaddedUnicodeString(null,
                                               transformInstance.typeName));

                if (transformInstance.ExtraData != null)
                {
                    Debug.Assert(transformInstance.ExtraData.Length > 0);

                    checked
                    {
                        headerLength += transformInstance.ExtraData.Length;
                    }
                }

                transformWriter.Write(headerLength);

                transformWriter.Write(TransformIdentifierTypes_PredefinedTransformName);
                CU.WriteByteLengthPrefixedDWordPaddedUnicodeString(
                    transformWriter, transformInstance.typeName);

                // Write out the preserved unknown data if there are some
                if (transformInstance.ExtraData != null) transformWriter.Write(transformInstance.ExtraData);

                if (null != transformInstance.transformPrimaryStream)
                {
                    var memoryBuffer =
                        ((MemoryStream)((DirtyStateTrackingStream)transformInstance.transformPrimaryStream).BaseStream)
                        .GetBuffer();
                    transformPrimary.Write(memoryBuffer, 0, memoryBuffer.Length);
                }
            }
        }
        else // No transform definitions
        {
            if (transformDefinitionsStorage.Exists) dataSpaceStorage.Delete(true, TransformDefinitions);
            //transformDefinitionStorage.Delete(true);
        }
    }

    internal void CreateDataSpaceMapping(CompoundFileReference containerReference, string label)
    {
        Debug.Assert(DataSpaceIsDefined(label),
            "Internal method illegally defining a data space reference on a data space that has not yet been defined");
        _dataSpaceMap[containerReference] = label;
        _dirtyFlag = true;
    }

    internal Stream CreateDataSpaceStream(CompoundFileStreamReference containerReference, Stream rawStream)
    {
        var outputStream = rawStream;
        // RightsManagementEncryptionTransform and CompressionTransform do not use transformContext
        IDictionary transformContext = new Hashtable(); // Transform context object

        // See which data space we're creating this stream in
        var dataSpaceLabel = _dataSpaceMap[containerReference] as string;
        Debug.Assert(null != dataSpaceLabel,
            "Internal caller has asked to create a data space stream but the reference is not associated with a data space");

        // Retrieve the transform object stack
        var transformStack = GetDataSpaceDefinition(dataSpaceLabel).TransformStack;
        Debug.Assert(null != transformStack,
            "Internal inconsistency - data space name does not have a transform stack definition");

        // Iterate the initialization process for each transform on the stack
        foreach (string transformLabel in transformStack)
        {
            // Get information on this layer of the transform stack
            var transformLayer = GetTransformInstanceOf(transformLabel);
            Debug.Assert(null != transformLayer, "Data space definition included an undefined transform");

            // If we haven't gotten around to creating the transform object, go do it.
            if (null == transformLayer.transformReference)
            {
                transformLayer.transformEnvironment = new TransformEnvironment(this, transformLabel);

                transformLayer.transformReference = InstantiateDataTransformObject(
                    transformLayer.ClassType,
                    transformLayer.typeName,
                    transformLayer.transformEnvironment);
            }

            Debug.Assert(null != transformLayer.transformReference,
                "Failed to have a transform instance going in");
            var transformObject = transformLayer.transformReference;

            // If transform is not ready, call initializers to make it ready.
            if (!transformObject.IsReady)
            {
                CallTransformInitializers(
                    new TransformInitializationEventArgs(
                        transformObject,
                        dataSpaceLabel,
                        containerReference.FullName,
                        transformLabel)
                );

                if (!transformObject.IsReady) // If STILL not ready, nobody could make it "ready".
                    throw new InvalidOperationException(
                        SR.TransformObjectInitFailed);
            }

            // Everything is setup, get a transformed stream
            outputStream = transformObject.GetTransformedStream(outputStream, transformContext);
        }

        outputStream = new BufferedStream(outputStream); // Add buffering layer

        outputStream = new StreamWithDictionary(outputStream, transformContext);

        _transformedStreams.Add(outputStream); // Remember this for later use

        return outputStream;
    }


    private void ReadDataSpaceVersionInformation(StorageInfo dataSpaceStorage)
    {
        if (_fileFormatVersion == null)
            if (dataSpaceStorage.StreamExists(DataSpaceVersionName))
            {
                var versionStreamInfo = dataSpaceStorage.GetStreamInfo(DataSpaceVersionName);
                using var versionStream = versionStreamInfo.GetStream(FileMode.Open);
                _fileFormatVersion = FormatVersion.LoadFromStream(versionStream);

                // Transform Identifier: we preserve casing, but do case-insensitive comparison
                //Case-insensitive comparison. As per recommendations, we convert both strings
                //to Upper case and then compare with StringComparison.Ordinal
                if (!string.Equals(_fileFormatVersion.FeatureIdentifier, DataSpaceVersionIdentifier,
                        StringComparison.OrdinalIgnoreCase))
                    throw new FileFormatException(
                        SR.Format(SR.InvalidTransformFeatureName,
                            _fileFormatVersion.FeatureIdentifier,
                            DataSpaceVersionIdentifier));

                // If we ever write this version number out again, we will want to record
                // the fact that it was done by the current version of the Dataspace software.
                _fileFormatVersion.WriterVersion = DataSpaceCurrentWriterVersion;
            }
    }

    private void EnsureDataSpaceVersionInformation()
    {
        _fileFormatVersion ??= new FormatVersion(
            DataSpaceVersionIdentifier,
            DataSpaceCurrentWriterVersion,
            DataSpaceCurrentReaderVersion,
            DataSpaceCurrentUpdaterVersion
        );
    }

    private void ThrowIfIncorrectReaderVersion()
    {
        EnsureDataSpaceVersionInformation();

        if (!_fileFormatVersion.IsReadableBy(DataSpaceCurrentReaderVersion))
            throw new FileFormatException(
                SR.Format(
                    SR.ReaderVersionError,
                    _fileFormatVersion.ReaderVersion,
                    DataSpaceCurrentReaderVersion
                )
            );
    }

    private void ThrowIfIncorrectUpdaterVersion()
    {
        EnsureDataSpaceVersionInformation();

        if (!_fileFormatVersion.IsUpdatableBy(DataSpaceCurrentUpdaterVersion))
            throw new FileFormatException(
                SR.Format(
                    SR.UpdaterVersionError,
                    _fileFormatVersion.UpdaterVersion,
                    DataSpaceCurrentUpdaterVersion
                )
            );
    }

    /***********************************************************************/
    // Private class for tracking individual transform instances

    private class TransformInstance
    {
        internal readonly string typeName;

        internal TransformEnvironment transformEnvironment;

        internal Stream transformPrimaryStream;

        internal IDataTransform transformReference;

        internal StorageInfo transformStorage;

        // When we only know the CLR type name
        internal TransformInstance(int classType, string name) : this(classType, name, null, null, null, null)
        {
            ;
        }

        // When we also have an actual object in memory and its associated
        //  environment object
        internal TransformInstance(
            int classType,
            string name,
            IDataTransform instance,
            TransformEnvironment environment) : this(classType, name, instance, environment, null, null)
        {
            ;
        }

        // When we know everything to put into a TransformInstance.
        internal TransformInstance(
            int classType,
            string name,
            IDataTransform instance,
            TransformEnvironment environment,
            Stream primaryStream,
            StorageInfo storage)
        {
            typeName = name;
            transformReference = instance;
            transformEnvironment = environment;
            transformPrimaryStream = primaryStream;
            transformStorage = storage;
            ClassType = classType;
        }

        internal byte[] ExtraData { get; set; }

        internal int ClassType { get; }
    }

    private class DirtyStateTrackingStream : Stream
    {
        private bool _dirty;

        // Internal Constructor
        internal DirtyStateTrackingStream(Stream baseStream)
        {
            Debug.Assert(baseStream != null);

            BaseStream = baseStream;
        }

        // Stream section
        public override bool CanRead => BaseStream != null && BaseStream.CanRead;

        public override bool CanSeek => BaseStream != null && BaseStream.CanSeek;

        public override bool CanWrite => BaseStream != null && BaseStream.CanWrite;

        public override long Length
        {
            get
            {
                CheckDisposed();

                return BaseStream.Length;
            }
        }

        public override long Position
        {
            get
            {
                CheckDisposed();

                return BaseStream.Position;
            }

            set
            {
                CheckDisposed();

                BaseStream.Position = value;
            }
        }

        internal bool DirtyFlag => BaseStream != null && _dirty;

        internal Stream BaseStream { get; private set; }

        public override void SetLength(long newLength)
        {
            CheckDisposed();

            if (newLength != BaseStream.Length) _dirty = true;

            BaseStream.SetLength(newLength);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            CheckDisposed();

            return BaseStream.Seek(offset, origin);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            CheckDisposed();

            return BaseStream.Read(buffer, offset, count);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            CheckDisposed();

            BaseStream.Write(buffer, offset, count);
            _dirty = true;
        }

        public override void Flush()
        {
            CheckDisposed();

            BaseStream.Flush();
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing) BaseStream?.Close();
            }
            finally
            {
                BaseStream = null;
                base.Dispose(disposing);
            }
        }

        // Private Methods

        private void CheckDisposed()
        {
            if (BaseStream == null) throw new ObjectDisposedException(null, SR.StreamObjectDisposed);
        }
    }

    private struct DataSpaceDefinition
    {
        internal DataSpaceDefinition(ArrayList transformStack, byte[] extraData)
        {
            TransformStack = transformStack;
            ExtraData = extraData;
        }

        internal ArrayList TransformStack { get; }

        internal byte[] ExtraData { get; }
    }

    //+----------------------------------------------------------------------
    //  Transform initialization event/delegate/etc.

    internal delegate void TransformInitializeEventHandler(
        object sender,
        TransformInitializationEventArgs e);
}

internal interface IDataTransform
{
    bool IsReady { get; }

    bool FixedSettings { get; }

    object TransformIdentifier { get; }

    Stream GetTransformedStream(Stream encodedDataStream, IDictionary transformContext);
}

internal class TransformInitializationEventArgs : EventArgs
{
    internal TransformInitializationEventArgs(
        IDataTransform instance,
        string dataSpaceInstanceLabel,
        string transformedStreamPath,
        string transformInstanceLabel)
    {
        DataTransform = instance;
        DataSpaceLabel = dataSpaceInstanceLabel;
        Path = transformedStreamPath;
        TransformInstanceLabel = transformInstanceLabel;
    }

    internal IDataTransform DataTransform { get; }

    internal string DataSpaceLabel { get; }

    internal string Path { get; }

    internal string TransformInstanceLabel { get; }
}

internal class TransformEnvironment
{
    private readonly DataSpaceManager transformHost;

    internal TransformEnvironment(DataSpaceManager host, string instanceLabel)
    {
        transformHost = host;
        TransformLabel = instanceLabel;
    }

    internal bool RequireOtherInstanceData
    {
        get => false;
        set
        {
            transformHost.CheckDisposedStatus();
            throw new NotSupportedException(
                SR.NYIDefault);
        }
    }

    internal bool RequireInstanceDataUnaltered
    {
        get => false;
        set
        {
            transformHost.CheckDisposedStatus();
            throw new NotSupportedException(
                SR.NYIDefault);
        }
    }

    internal bool DefaultInstanceDataTransform
    {
        get => false;
        set
        {
            transformHost.CheckDisposedStatus();
            throw new NotSupportedException(
                SR.NYIDefault);
        }
    }

    internal string TransformLabel { get; }

    internal Stream GetPrimaryInstanceData()
    {
        transformHost.CheckDisposedStatus();
        return transformHost.GetPrimaryInstanceStreamOf(TransformLabel);
    }

    internal StorageInfo GetInstanceDataStorage()
    {
        transformHost.CheckDisposedStatus();

        var storageInfo = transformHost.GetInstanceDataStorageOf(TransformLabel);

        if (!storageInfo.Exists) storageInfo.Create();

        return storageInfo;
    }
}