// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using MS.Internal.IO.Packaging.CompoundFile;
using CU = MS.Internal.IO.Packaging.CompoundFile.ContainerUtilities;

namespace System.IO.Packaging;

internal class StreamInfoCore
{
    internal string dataSpaceLabel;

    internal object exposedStream;

    internal IStream safeIStream;

    internal string streamName;

    internal StreamInfoCore(
        string nameStream,
        string label) : this(nameStream, label, null)
    {
        ;
    }

    internal StreamInfoCore(
        string nameStream,
        string label,
        IStream s)
    {
        streamName = nameStream;
        dataSpaceLabel = label;
        safeIStream = s;
        exposedStream = null;
    }
}

public class StreamInfo
{
    /***********************************************************************/
    // Default values to use for shortcuts
    private const FileMode defaultFileOpenMode = FileMode.OpenOrCreate;
    private const FileMode defaultFileCreateMode = FileMode.Create;
    private const string defaultDataSpace = null; // Programmatic change-able?

    private CompressionOption _compressionOption;
    private EncryptionOption _encryptionOption;
    private bool _needToGetTransformInfo = true;

    private StreamInfoCore core;

    private FileAccess openFileAccess;

    /***********************************************************************/
    // Instance values

    private StorageInfo parentStorage;

    private StreamInfo(StorageRoot root, string streamPath) : this((StorageInfo)root, streamPath)
    {
    }

    internal StreamInfo(StorageInfo parent, string streamName) : this(parent, streamName,
        CompressionOption.NotCompressed, EncryptionOption.None)
    {
    }


    internal StreamInfo(StorageInfo parent, string streamName, CompressionOption compressionOption,
        EncryptionOption encryptionOption)
    {
        // Parameter validation
        CU.CheckAgainstNull(parent, "parent");
        CU.CheckStringAgainstNullAndEmpty(streamName, "streamName");

        // Parse path relative to given parent.
        BuildStreamInfoRelativeToStorage(parent,
            streamName);

        _compressionOption = compressionOption;
        _encryptionOption = encryptionOption;
        StreamReference = new CompoundFileStreamReference(parentStorage.FullNameInternal, core.streamName);
    }

    /***********************************************************************/
    // Properties

    public CompressionOption CompressionOption
    {
        get
        {
            if (StreamInfoDisposed) // Null name in core signifies the core object is disposed
                // The .Net Design Guidelines instruct us not to throw exceptions in property getters.
                return CompressionOption.NotCompressed;

            EnsureTransformInformation();

            return _compressionOption;
        }
    }

    public EncryptionOption EncryptionOption
    {
        get
        {
            if (StreamInfoDisposed) // Null name in core signifies the core object is disposed
                // The .Net Design Guidelines instruct us not to throw exceptions in property getters.
                return EncryptionOption.None;

            EnsureTransformInformation();

            return _encryptionOption;
        }
    }

    public string Name
    {
        get
        {
            if (StreamInfoDisposed) // Null name in core signifies the core object is disposed
                // The .Net Design Guidelines instruct us not to throw exceptions in property getters.
                return "";

            return core.streamName;
        }
    }

    // Check whether this StreamInfo object is still valid.  Return result.
    internal bool StreamInfoDisposed =>
        // Check to see if we're still valid.
        // Null name in core signifies the core object is disposed.
        // Also check the parent storage.
        null == core.streamName || parentStorage.StorageDisposed;

    internal CompoundFileStreamReference StreamReference { get; }

    /***********************************************************************/
    // Constructors

    private void BuildStreamInfoRelativeToStorage(StorageInfo parent, string path)
    {
        parentStorage = parent;
        core = parentStorage.CoreForChildStream(path);
    }

    /***********************************************************************/
    // Methods

    public Stream GetStream()
    {
        return GetStream(defaultFileOpenMode, parentStorage.Root.OpenAccess);
    }

    public Stream GetStream(FileMode mode)
    {
        return GetStream(mode, parentStorage.Root.OpenAccess);
    }

    public Stream GetStream(FileMode mode, FileAccess access)
    {
        CheckDisposedStatus();

        var grfMode = 0;
        IStream openedIStream = null;

        openFileAccess = access;
        // becasue of the stream caching mechanism we must adjust FileAccess parameter. 
        // We want to open stream with the widest access posible, in case Package was open in ReadWrite 
        // we need to open stream in ReadWrite even if user explicitly asked us to do ReadOnly/WriteOnly. 
        // There is a possibility of a next request coming in as as ReadWrite request, and we would like to
        // take advanatage of the cached stream by wrapping with appropriate access limitations.
        if (parentStorage.Root.OpenAccess == FileAccess.ReadWrite)
            // Generate the access flags from the access parameter
            access = FileAccess.ReadWrite;

        // Generate the access flags from the access parameter
        SafeNativeCompoundFileMethods.UpdateModeFlagFromFileAccess(access, ref grfMode);

        // Only SHARE_EXCLUSIVE for now, FileShare issue TBD
        grfMode |= SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE;

        CheckAccessMode(grfMode);

        // Act based on FileMode
        switch (mode)
        {
            case FileMode.Append:
                throw new ArgumentException(
                    SR.FileModeUnsupported);
            case FileMode.Create:
                // Check to make sure root container is not read-only, and that
                //  we're not pointlessly trying to create a read-only stream.
                CreateTimeReadOnlyCheck(openFileAccess);

                // Close down any existing streams floating out there
                if (null != core.exposedStream) ((Stream)core.exposedStream).Close();
                core.exposedStream = null;

                if (null != core.safeIStream)
                {
                    // Close out existing stream
                    ((IDisposable)core.safeIStream).Dispose();
                    core.safeIStream = null;
                }

                // Cleanup done, create new stream in its place
                grfMode |= SafeNativeCompoundFileConstants.STGM_CREATE;
                openedIStream = CreateStreamOnParentIStorage(
                    core.streamName,
                    grfMode);
                break;
            case FileMode.CreateNew:
                throw new ArgumentException(
                    SR.FileModeUnsupported);
            case FileMode.Open:
                // If we've got a stream, return a CFStream built from its clone
                if (null != core.safeIStream) return CFStreamOfClone(openFileAccess);

                // Need to call Open API with NULL open flags
                openedIStream = OpenStreamOnParentIStorage(
                    core.streamName,
                    grfMode);
                break;
            case FileMode.OpenOrCreate:
                // If we've got a stream, return a CFStream built from its clone
                if (null != core.safeIStream) return CFStreamOfClone(openFileAccess);

                // Skip creation attempt for read-only container or specifying
                //  read-only stream
                if (FileAccess.Read != parentStorage.Root.OpenAccess &&
                    FileAccess.Read != openFileAccess)
                {
                    // Try creating first.  If it already exists then do an open.  This
                    //  seems ugly but this method involves the fewest number of 
                    //  managed/unmanaged transitions.

                    if (!parentStorage.Exists) parentStorage.Create();
                    var nativeCallErrorCode =
                        parentStorage.SafeIStorage.CreateStream(
                            core.streamName,
                            grfMode,
                            0,
                            0,
                            out openedIStream);

                    if (nativeCallErrorCode is not SafeNativeCompoundFileConstants.S_OK and
                        not SafeNativeCompoundFileConstants.STG_E_FILEALREADYEXISTS)
                        throw new IOException(
                            SR.UnableToCreateStream,
                            new COMException(
                                SR.Format(SR.NamedAPIFailure, "IStorage.CreateStream"),
                                nativeCallErrorCode));

                    // Parent storage has changed - invalidate all standing enuemrators
                    parentStorage.InvalidateEnumerators();

                    // else - proceed with open
                }

                if (null == openedIStream)
                    // If we make it here, it means the create stream call failed
                    //  because of a STG_E_FILEALREADYEXISTS 
                    //  or container is read-only
                    openedIStream = OpenStreamOnParentIStorage(
                        core.streamName,
                        grfMode);
                break;
            case FileMode.Truncate:
                throw new ArgumentException(
                    SR.FileModeUnsupported);
            default:
                throw new ArgumentException(
                    SR.FileModeInvalid);
        }

        core.safeIStream = openedIStream;

        var returnStream =
            BuildStreamOnUnderlyingIStream(core.safeIStream, openFileAccess, this);

        core.exposedStream = returnStream;

        return returnStream;
    }

    /***********************************************************************/
    // Internal/Private functionality

    internal Stream Create()
    {
        return Create(defaultFileCreateMode, parentStorage.Root.OpenAccess, defaultDataSpace);
    }

    private Stream Create(FileMode mode)
    {
        return Create(mode, parentStorage.Root.OpenAccess, defaultDataSpace);
    }

    internal Stream Create(string dataSpaceLabel)
    {
        return Create(defaultFileCreateMode, parentStorage.Root.OpenAccess, dataSpaceLabel);
    }

    private Stream Create(FileMode mode, FileAccess access)
    {
        return Create(mode, access, defaultDataSpace);
    }

    internal Stream Create(FileMode mode, FileAccess access, string dataSpace)
    {
        CheckDisposedStatus();

        var grfMode = 0;
        IStream createdSafeIStream = null;
        DataSpaceManager dataSpaceManager = null;

        // Check to make sure root container is not read-only, and that
        //  we're not pointlessly trying to create a read-only stream.
        CreateTimeReadOnlyCheck(access);

        // Check to see if the data space label is valid
        if (null != dataSpace)
        {
            if (0 == dataSpace.Length)
                throw new ArgumentException(
                    SR.DataSpaceLabelInvalidEmpty);

            dataSpaceManager = parentStorage.Root.GetDataSpaceManager();
            if (!dataSpaceManager.DataSpaceIsDefined(dataSpace))
                throw new ArgumentException(
                    SR.DataSpaceLabelUndefined);
        }

        openFileAccess = access;
        // becasue of the stream caching mechanism we must adjust FileAccess parameter. 
        // We want to open stream with the widest access posible, in case Package was open in ReadWrite 
        // we need to open stream in ReadWrite even if user explicitly asked us to do ReadOnly/WriteOnly. 
        // There is a possibility of a next request coming in as as ReadWrite request, and we would like to
        // take advanatage of the cached stream by wrapping with appropriate access limitations.
        if (parentStorage.Root.OpenAccess == FileAccess.ReadWrite) access = FileAccess.ReadWrite;

        // Generate the access flags from the access parameter
        SafeNativeCompoundFileMethods.UpdateModeFlagFromFileAccess(access, ref grfMode);

        // Only SHARE_EXCLUSIVE for now, FileShare issue TBD
        grfMode |= SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE;

        CheckAccessMode(grfMode);

        // Act based on FileMode
        switch (mode)
        {
            case FileMode.Create:
                // Close down any existing streams floating out there
                if (null != core.exposedStream) ((Stream)core.exposedStream).Close();
                core.exposedStream = null;

                if (null != core.safeIStream)
                {
                    // Release reference
                    ((IDisposable)core.safeIStream).Dispose();
                    core.safeIStream = null;
                }

                // Cleanup done, create new stream in its place.
                grfMode |= SafeNativeCompoundFileConstants.STGM_CREATE;
                createdSafeIStream = CreateStreamOnParentIStorage(
                    core.streamName,
                    grfMode);
                break;
            case FileMode.CreateNew:
                // If we've created a CFStream, this fails because stream is already there.
                if (null != core.safeIStream)
                    throw new IOException(
                        SR.StreamAlreadyExist);

                // Need to call Create API with NULL create flags
                createdSafeIStream = CreateStreamOnParentIStorage(
                    core.streamName,
                    grfMode);
                break;
            case FileMode.Append: // None of these are valid in a Create
            case FileMode.Open:
            case FileMode.OpenOrCreate:
            case FileMode.Truncate:
            default:
                throw new ArgumentException(
                    SR.FileModeInvalid);
        }

        core.safeIStream = createdSafeIStream;
        // At this point we passed all previous checks and got the underlying IStream.
        //  Set our data space label to the given label, and the stream to the retrieved stream.
        core.dataSpaceLabel = dataSpace;
        if (null != dataSpace)
            dataSpaceManager.CreateDataSpaceMapping(
                new CompoundFileStreamReference(parentStorage.FullNameInternal, core.streamName),
                core.dataSpaceLabel);

        var returnStream =
            BuildStreamOnUnderlyingIStream(core.safeIStream, openFileAccess, this);

        _needToGetTransformInfo = false; // We created stream with the given dataspace setting
        //  so, there is no need to get the dataspace setting
        core.exposedStream = returnStream;

        return returnStream;
    }

    private Stream BuildStreamOnUnderlyingIStream(
        IStream underlyingIStream,
        FileAccess access,
        StreamInfo parent)
    {
        Stream rawStream = new CFStream(underlyingIStream, access, parent);

        if (null == core.dataSpaceLabel)
            // The stream is not transformed in any data space, add buffering and return
            return new BufferedStream(rawStream);

        // Pass raw stream to data space manager to get real stream
        return parentStorage.Root.GetDataSpaceManager().CreateDataSpaceStream(
            StreamReference, rawStream);
    }

    private void CreateTimeReadOnlyCheck(FileAccess access)
    {
        // Can't create a stream if the root container is read-only
        if (FileAccess.Read == parentStorage.Root.OpenAccess)
            throw new IOException(
                SR.CanNotCreateInReadOnly);

        // Doesn't make sense to create a new stream just to make it read-only
        if (access == FileAccess.Read)
            throw new ArgumentException(
                SR.CanNotCreateAsReadOnly);
    }

    private IStream CreateStreamOnParentIStorage(
        string name,
        int mode)
    {
        var nativeCallErrorCode = 0;

        if (!parentStorage.Exists) parentStorage.Create();

        nativeCallErrorCode = parentStorage.SafeIStorage.CreateStream(
            name,
            mode,
            0,
            0,
            out var createdStream);

        if (SafeNativeCompoundFileConstants.STG_E_INVALIDFLAG == nativeCallErrorCode)
            throw new ArgumentException(
                SR.StorageFlagsUnsupported);

        if (SafeNativeCompoundFileConstants.S_OK != nativeCallErrorCode)
            throw new IOException(
                SR.UnableToCreateStream,
                new COMException(
                    SR.Format(SR.NamedAPIFailure, "IStorage.CreateStream"),
                    nativeCallErrorCode));

        // Parent storage has changed - invalidate all standing enuemrators
        parentStorage.InvalidateEnumerators();

        return createdStream;
    }

    private IStream OpenStreamOnParentIStorage(
        string name,
        int mode)
    {
        var nativeCallErrorCode = 0;

        nativeCallErrorCode = parentStorage.SafeIStorage.OpenStream(
            name,
            0,
            mode,
            0,
            out var openedStream);

        if (SafeNativeCompoundFileConstants.S_OK != nativeCallErrorCode)
            throw new IOException(
                SR.UnableToOpenStream,
                new COMException(
                    SR.Format(SR.NamedAPIFailure, "IStorage.OpenStream"),
                    nativeCallErrorCode));
        return openedStream;
    }

    internal void Delete()
    {
        CheckDisposedStatus();

        if (InternalExists())
        {
            if (null != core.safeIStream)
            {
                // Close out existing stream
                ((IDisposable)core.safeIStream).Dispose();
                core.safeIStream = null;
            }

            parentStorage.DestroyElement(core.streamName);

            // Parent storage has changed - invalidate all standing enuemrators
            parentStorage.InvalidateEnumerators();
        }
        // If a FileInfo is told to delete a file that does not
        //  exist, nothing happens.  We follow that example here.
    }

    internal bool InternalExists()
    {
        // If we have a stream, it's pretty obvious that we exist.
        if (null != core.safeIStream)
            return true;

        // If parent storage does not exist, we can't possibly exist either
        if (!parentStorage.Exists)
            return false;

        // At this point we know the parent storage exists, but we don't know
        //  if we do.  Try to open the stream.
        return SafeNativeCompoundFileConstants.S_OK == parentStorage.SafeIStorage.OpenStream(
            core.streamName,
            0,
            SafeNativeCompoundFileConstants.STGM_READ | SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE,
            0,
            out core.safeIStream);
    }

    private void VerifyExists()
    {
        if (!InternalExists())
            throw new IOException(
                SR.StreamNotExist);
    }

    private Stream CFStreamOfClone(FileAccess access)
    {
        core.safeIStream.Clone(out var cloneStream);
        cloneStream.Seek(0, SafeNativeCompoundFileConstants.STREAM_SEEK_SET, out var dummy);

        var returnStream =
            BuildStreamOnUnderlyingIStream(cloneStream, access, this);

        core.exposedStream = returnStream;

        return returnStream;
    }

    // Check whether this StreamInfo object is still valid.  If not, thrown an
    //  ObjectDisposedException.
    internal void CheckDisposedStatus()
    {
        // Check to see if we're still valid.
        if (StreamInfoDisposed) // Null name in core signifies the core object is disposed
            throw new ObjectDisposedException(null, SR.StreamInfoDisposed);
    }


    // If we opened the IStream but haven't publicly exposed any Streams yet (i.e. InternalExists),
    // check to make sure the access modes match.
    internal void CheckAccessMode(int grfMode)
    {
        // Do we have an IStream?
        if (null != core.safeIStream)
            // Have we exposed it publicly yet?
            if (null == core.exposedStream)
            {
                core.safeIStream.Stat(out var mySTATs, SafeNativeCompoundFileConstants.STATFLAG_NONAME);

                // Do the modes match?
                if (grfMode != mySTATs.grfMode)
                {
                    // Modes don't match, close out existing stream.
                    ((IDisposable)core.safeIStream).Dispose();
                    core.safeIStream = null;
                }
            }
    }

    // Inspect the transforms applied this stream and retreive the compression and
    //  RM encryption options
    private void EnsureTransformInformation()
    {
        if (_needToGetTransformInfo && InternalExists())
        {
            _encryptionOption = EncryptionOption.None;
            _compressionOption = CompressionOption.NotCompressed;

            //If the StreamInfo exists we go on to check if correct transform has been
            //applied to the Stream

            var dsm = parentStorage.Root.GetDataSpaceManager();

            var transforms = dsm.GetTransformsForStreamInfo(this);

            foreach (var dataTransform in transforms)
                if (dataTransform.TransformIdentifier is string id)
                {
                    if (string.Equals(id, RightsManagementEncryptionTransform.ClassTransformIdentifier,
                            StringComparison.OrdinalIgnoreCase)
                        &&
                        dataTransform as RightsManagementEncryptionTransform != null)
                        _encryptionOption = EncryptionOption.RightsManagement;
                    else if (string.Equals(id, CompressionTransform.ClassTransformIdentifier,
                                 StringComparison.OrdinalIgnoreCase)
                             &&
                             dataTransform as CompressionTransform != null)
                        // We don't persist the compression level used during compression process
                        // When we access the stream, all we can determine is whether it is compressed or not
                        // In all our scenarios, the level we use is Level 9 which is equivalent to Maximum
                        _compressionOption = CompressionOption.Maximum;
                }

            _needToGetTransformInfo = false;
        }
    }
}