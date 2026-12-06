// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using MS.Internal;
using MS.Internal.IO.Packaging.CompoundFile;

namespace System.IO.Packaging;

internal class StorageRoot : StorageInfo
{
    /***********************************************************************/
    // Default values to use for the StorageRoot.Open shortcuts
    private const FileMode defaultFileMode = FileMode.OpenOrCreate;
    private const FileAccess defaultFileAccess = FileAccess.ReadWrite;
    private const FileShare defaultFileShare = FileShare.None;
    private const int defaultSectorSize = 512;
    private const int stgFormatDocFile = 5; // STGFMT_DOCFILE

    private readonly bool containerIsReadOnly;

    private DataSpaceManager dataSpaceManager;

    private bool dataSpaceManagerInitializationInProgress;

    /***********************************************************************/
    // Instance values

    private IStorage rootIStorage;

    /***********************************************************************/
    private StorageRoot(IStorage root, bool readOnly)
        : base(root)
    {
        rootIStorage = root;
        containerIsReadOnly = readOnly;
        dataSpaceManagerInitializationInProgress = false;
    }

    internal FileAccess OpenAccess
    {
        get
        {
            CheckRootDisposedStatus();
            if (containerIsReadOnly) return FileAccess.Read;

            return FileAccess.ReadWrite;
        }
    }

    // Check whether this StorageRoot class still has its underlying storage.
    internal bool RootDisposed => null == rootIStorage;

    internal static StorageRoot CreateOnStream(Stream baseStream)
    {
        ArgumentNullException.ThrowIfNull(baseStream);

        if (0 == baseStream.Length) return CreateOnStream(baseStream, FileMode.Create);

        return CreateOnStream(baseStream, FileMode.Open);
    }

    internal static StorageRoot CreateOnStream(Stream baseStream, FileMode mode)
    {
        ArgumentNullException.ThrowIfNull(baseStream);

        IStorage storageOnStream;
        int returnValue;
        var openFlags = SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE;

        if (baseStream.CanRead)
        {
            if (baseStream.CanWrite)
            {
                openFlags |= SafeNativeCompoundFileConstants.STGM_READWRITE;
            }
            else
            {
                openFlags |= SafeNativeCompoundFileConstants.STGM_READ;

                if (FileMode.Create == mode)
                    throw new ArgumentException(
                        SR.CanNotCreateContainerOnReadOnlyStream);
            }
        }
        else
        {
            throw new ArgumentException(
                SR.CanNotCreateStorageRootOnNonReadableStream);
        }

        if (FileMode.Create == mode)
            returnValue = SafeNativeCompoundFileMethods.SafeStgCreateDocfileOnStream(
                baseStream,
                openFlags | SafeNativeCompoundFileConstants.STGM_CREATE,
                out storageOnStream);
        else if (FileMode.Open == mode)
            returnValue = SafeNativeCompoundFileMethods.SafeStgOpenStorageOnStream(
                baseStream,
                openFlags,
                out storageOnStream);
        else
            throw new ArgumentException(
                SR.CreateModeMustBeCreateOrOpen);

        return (uint)returnValue switch
        {
            SafeNativeCompoundFileConstants.S_OK => CreateOnIStorage(
                storageOnStream),
            _ => throw new IOException(
                SR.UnableToCreateOnStream,
                new COMException(
                    SR.CFAPIFailure,
                    returnValue))
        };
    }

    internal static StorageRoot Open(
        string path)
    {
        return Open(path, defaultFileMode, defaultFileAccess, defaultFileShare, defaultSectorSize);
    }

    internal static StorageRoot Open(
        string path,
        FileMode mode)
    {
        return Open(path, mode, defaultFileAccess, defaultFileShare, defaultSectorSize);
    }

    internal static StorageRoot Open(
        string path,
        FileMode mode,
        FileAccess access)
    {
        return Open(path, mode, access, defaultFileShare, defaultSectorSize);
    }

    internal static StorageRoot Open(
        string path,
        FileMode mode,
        FileAccess access,
        FileShare share)
    {
        return Open(path, mode, access, share, defaultSectorSize);
    }

    internal static StorageRoot Open(
        string path,
        FileMode mode,
        FileAccess access,
        FileShare share,
        int sectorSize)
    {
        var grfMode = 0;
        var returnValue = 0;

        // Simple path validation
        ContainerUtilities.CheckStringAgainstNullAndEmpty(path, "Path");

        Guid IID_IStorage = new(0x0000000B, 0x0000, 0x0000, 0xC0, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x46);

        IStorage newRootStorage;

        // Generate STGM from FileMode
        switch (mode)
        {
            case FileMode.Append:
                throw new ArgumentException(
                    SR.FileModeUnsupported);
            case FileMode.Create:
                grfMode |= SafeNativeCompoundFileConstants.STGM_CREATE;
                break;
            case FileMode.CreateNew:
            {
                FileInfo existTest = new(path);
                if (existTest.Exists)
                    throw new IOException(
                        SR.FileAlreadyExists);
            }
                goto case FileMode.Create;
            case FileMode.Open:
                break;
            case FileMode.OpenOrCreate:
            {
                FileInfo existTest = new(path);
                if (existTest.Exists)
                    // File exists, use open code path
                    goto case FileMode.Open;

                // File does not exist, use create code path
                goto case FileMode.Create;
            }
            case FileMode.Truncate:
                throw new ArgumentException(
                    SR.FileModeUnsupported);
            default:
                throw new ArgumentException(
                    SR.FileModeInvalid);
        }

        // Generate the access flags from the access parameter
        SafeNativeCompoundFileMethods.UpdateModeFlagFromFileAccess(access, ref grfMode);

        // Generate STGM from FileShare

        // Note: the .NET SDK does not specify the proper behavior in reaction to
        //  incompatible flags being sent in together.  Should ArgumentException be
        //  thrown?  Or do some values "trump" others?
        if (0 != (share & FileShare.Inheritable))
            throw new ArgumentException(
                SR.FileShareUnsupported);

        if (share == FileShare.None) // FileShare.None is zero, using "&" to check causes unreachable code error
            grfMode |= SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE;
        else if (share == FileShare.Read)
            grfMode |= SafeNativeCompoundFileConstants.STGM_SHARE_DENY_WRITE;
        else if (share == FileShare.Write)
            grfMode |= SafeNativeCompoundFileConstants
                .STGM_SHARE_DENY_READ; // Note that this makes little sense when we don't support combination of flags
        else if (share == FileShare.ReadWrite)
            grfMode |= SafeNativeCompoundFileConstants.STGM_SHARE_DENY_NONE;
        else
            throw new ArgumentException(
                SR.FileShareInvalid);

        if (0 != (grfMode & SafeNativeCompoundFileConstants.STGM_CREATE))
            // STGM_CREATE set, call StgCreateStorageEx.
            returnValue = SafeNativeCompoundFileMethods.SafeStgCreateStorageEx(
                path,
                grfMode,
                stgFormatDocFile,
                0,
                IntPtr.Zero,
                IntPtr.Zero,
                ref IID_IStorage,
                out newRootStorage);
        else
            // STGM_CREATE not set, call StgOpenStorageEx.
            returnValue = SafeNativeCompoundFileMethods.SafeStgOpenStorageEx(
                path,
                grfMode,
                stgFormatDocFile,
                0,
                IntPtr.Zero,
                IntPtr.Zero,
                ref IID_IStorage,
                out newRootStorage);

        return returnValue switch
        {
            SafeNativeCompoundFileConstants.S_OK => CreateOnIStorage(
                newRootStorage),
            SafeNativeCompoundFileConstants.STG_E_FILENOTFOUND => throw new FileNotFoundException(
                SR.ContainerNotFound),
            SafeNativeCompoundFileConstants.STG_E_INVALIDFLAG => throw new ArgumentException(
                SR.StorageFlagsUnsupported,
                new COMException(
                    SR.CFAPIFailure,
                    returnValue)),
            _ => throw new IOException(
                SR.ContainerCanNotOpen,
                new COMException(
                    SR.CFAPIFailure,
                    returnValue))
        };
    }

    internal void Close()
    {
        if (null == rootIStorage)
            return; // Extraneous calls to Close() are ignored

        // Tell data space manager to flush all information as necessary
        dataSpaceManager?.Dispose();
        dataSpaceManager = null;

        try
        {
            // Shut down the underlying storage
            if (!containerIsReadOnly)
                rootIStorage.Commit(0);
        }
        finally
        {
            // We need these clean up steps to run even if there's a problem 
            //  with the commit above.
            RecursiveStorageInfoCoreRelease(core);

            rootIStorage = null;
        }
    }

    internal void Flush()
    {
        CheckRootDisposedStatus();

        // Shut down the underlying storage
        if (!containerIsReadOnly)
            rootIStorage.Commit(0);
    }

    internal DataSpaceManager GetDataSpaceManager()
    {
        CheckRootDisposedStatus();
        if (null == dataSpaceManager)
        {
            if (dataSpaceManagerInitializationInProgress)
                return null; // initialization in progress - abort

            // Create new instance of data space manager
            dataSpaceManagerInitializationInProgress = true;
            dataSpaceManager = new DataSpaceManager(this);
            dataSpaceManagerInitializationInProgress = false;
        }

        return dataSpaceManager;
    }

    internal IStorage GetRootIStorage()
    {
        return rootIStorage;
    }

    // Check whether this StorageRoot class still has its underlying storage.
    //  If not, throw an object disposed exception.  This should be checked from
    //  every non-static container external API.
    internal void CheckRootDisposedStatus()
    {
        if (RootDisposed)
            throw new ObjectDisposedException(null, SR.StorageRootDisposed);
    }

    private static StorageRoot CreateOnIStorage(IStorage root)
    {
        // The root is created by calling unmanaged CompoundFile APIs. The return value from the call is always
        //  checked to see if is S_OK. If it is S_OK, the root should never be null. However, just to make sure
        //  call Invariant.Assert
        Invariant.Assert(root != null);

        bool readOnly;

        root.Stat(out var rootSTAT, SafeNativeCompoundFileConstants.STATFLAG_NONAME);

        readOnly = SafeNativeCompoundFileConstants.STGM_WRITE !=
                   (rootSTAT.grfMode & SafeNativeCompoundFileConstants.STGM_WRITE) &&
                   SafeNativeCompoundFileConstants.STGM_READWRITE !=
                   (rootSTAT.grfMode & SafeNativeCompoundFileConstants.STGM_READWRITE);

        return new StorageRoot(root, readOnly);
    }
}