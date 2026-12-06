// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using MS.Internal;
using MS.Internal.IO.Packaging.CompoundFile;
using CU = MS.Internal.IO.Packaging.CompoundFile.ContainerUtilities;

namespace System.IO.Packaging;

internal class StorageInfoCore
{
    internal Hashtable elementInfoCores;

    internal IStorage safeIStorage;

    internal string storageName;

    internal Hashtable validEnumerators;

    internal StorageInfoCore(
        string nameStorage
    ) : this(nameStorage, null)
    {
        ;
    }

    internal StorageInfoCore(
        string nameStorage,
        IStorage storage)
    {
        storageName = nameStorage;
        safeIStorage = storage;
        validEnumerators = new Hashtable();
        // Storage and Stream names: we preserve casing, but do case-insensitive comparison (Native CompoundFile API behavior)
        elementInfoCores = new Hashtable(StringComparer.OrdinalIgnoreCase);
    }
}

public class StorageInfo
{
    // Instance name for the compression transform
    private static readonly string sc_compressionTransformName = "CompressionTransform";

    //Dataspace label definitions for compression and encryption combinations while creating a stream
    private static readonly string sc_dataspaceLabelNoEncryptionNormalCompression = "NoEncryptionNormalCompression";
    private static readonly string sc_dataspaceLabelRMEncryptionNormalCompression = "RMEncryptionNormalCompression";

    internal StorageInfoCore core;
    /***********************************************************************/
    // Instance values

    private StorageInfo parentStorage;

    private StorageRoot rootStorage;

    /***********************************************************************/
    // Constructors

    internal StorageInfo(IStorage safeIStorage)
    {
        core = new StorageInfoCore(null, safeIStorage);
    }

    internal StorageInfo(StorageInfo parent, string fileName)
    {
        CU.CheckAgainstNull(parent, "parent");
        CU.CheckAgainstNull(fileName, "fileName");

        BuildStorageInfoRelativeToStorage(parent, fileName);
    }

    /***********************************************************************/
    // public Properties

    public string Name
    {
        get
        {
            CheckDisposedStatus();
            return core.storageName;
        }
    }

    /***********************************************************************/
    // Internal/Private functionality

    internal string FullNameInternal
    {
        get
        {
            CheckDisposedStatus();
            return CU.ConvertStringArrayPathToBackSlashPath(BuildFullNameInternalFromParentNameInternal());
        }
    }

    internal StorageRoot Root
    {
        get
        {
            CheckDisposedStatus();
            if (null == rootStorage)
                return (StorageRoot)this;
            return rootStorage;
        }
    }

    internal bool Exists
    {
        get
        {
            CheckDisposedStatus();
            return InternalExists();
        }
    }

    internal IStorage SafeIStorage
    {
        get
        {
            VerifyExists();
            return core.safeIStorage;
        }
    }

    // Check whether this StorageInfo is still valid.
    internal bool StorageDisposed
    {
        get
        {
            // null == parentStorage means we're root.
            if (null != parentStorage)
            {
                // Check our core reference to see if we're valid
                if (null == core.storageName) // Null name in core signifies the core object is disposed
                    // We have been deleted
                    return true;

                // We're not the root storage - check parent.
                return parentStorage.StorageDisposed;
            }

            if (this is StorageRoot) return ((StorageRoot)this).RootDisposed;

            Debug.Assert(rootStorage != null, "Root storage cannot be null if StorageInfo and empty parentStorage");
            return rootStorage.RootDisposed;
        }
    }

    private void BuildStorageInfoRelativeToStorage(StorageInfo parent, string fileName)
    {
        parentStorage = parent;
        core = parent.CoreForChildStorage(fileName);
        rootStorage = parent.Root;
    }

    private StorageInfoCore CoreForChildStorage(string storageNname)
    {
        CheckDisposedStatus();

        var childElement = core.elementInfoCores[storageNname];

        if (null != childElement &&
            null == childElement as StorageInfoCore)
            // Name is already in use, but not as a StorageInfo
            throw new InvalidOperationException(
                SR.Format(SR.NameAlreadyInUse, storageNname));

        if (null == childElement)
        {
            // No such element with the name exist - create one.
            // 
            childElement = new StorageInfoCore(storageNname);
            core.elementInfoCores[storageNname] = childElement;
        }

        Debug.Assert(null != childElement as StorageInfoCore,
            "We should have already checked to make sure childElement is either StorageInfoCore, created as one, or thrown an exception if neither is possible");

        return childElement as StorageInfoCore;
    }

    internal StreamInfoCore CoreForChildStream(string streamName)
    {
        CheckDisposedStatus();

        var childElement = core.elementInfoCores[streamName];

        if (null != childElement &&
            null == childElement as StreamInfoCore)
            // Name is already in use, but not as a StreamInfo
            throw new InvalidOperationException(
                SR.Format(SR.NameAlreadyInUse, streamName));

        if (null == childElement)
        {
            // No such element with the name exist - create one.
            // 

            // Check to see if there is a data space mapping on this guy
            var manager = Root.GetDataSpaceManager();
            if (null != manager)
                // Have data space manager - retrieve data space label for 
                //  the child stream.  The data space manager will return 
                //  null if there isn't a data space associated with this
                //  stream.
                childElement = new StreamInfoCore(
                    streamName,
                    manager.DataSpaceOf(
                        new CompoundFileStreamReference(FullNameInternal, streamName)));
            else
                // Data space manager not yet initialized - correct behavior
                //  is that nothing transformed should be required at this
                //  point but in case of incorrect behavior we can not possibly
                //  recover.  User gets un-transformed data instead.
                childElement = new StreamInfoCore(streamName, null, null);
            core.elementInfoCores[streamName] = childElement;
        }

        Debug.Assert(null != childElement as StreamInfoCore,
            "We should have already checked to make sure childElement is either StreamInfoCore, created as one, or thrown an exception if neither is possible");

        return childElement as StreamInfoCore;
    }

    /***********************************************************************/
    // public Methods

    public StreamInfo CreateStream(string name, CompressionOption compressionOption, EncryptionOption encryptionOption)
    {
        CheckDisposedStatus();

        //check the arguments
        ArgumentNullException.ThrowIfNull(name);

        // Stream names: we preserve casing, but do case-insensitive comparison (Native CompoundFile API behavior)
        if (string.Equals(name, EncryptedPackageEnvelope.PackageStreamName, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(SR.Format(SR.StreamNameNotValid, name));

        //create a new streaminfo object
        StreamInfo streamInfo = new(this, name, compressionOption, encryptionOption);
        if (streamInfo.InternalExists()) throw new IOException(SR.StreamAlreadyExist);

        //Define the compression and encryption options in the dataspacemanager
        var manager = Root.GetDataSpaceManager();
        string dataSpaceLabel = null;

        if (manager != null)
        {
            //case : Compression option is set. Stream need to be compressed. Define compression transform.
            //At this time, we only treat CompressionOption - Normal and None. The rest are treated as Normal
            if (compressionOption != CompressionOption.NotCompressed)
                //If it is not defined already, define it.
                if (!manager.TransformLabelIsDefined(sc_compressionTransformName))
                    manager.DefineTransform(CompressionTransform.ClassTransformIdentifier, sc_compressionTransformName);
            //case : Encryption option is set. Stream need to be encrypted. Define encryption transform.
            if (encryptionOption == EncryptionOption.RightsManagement)
                //If it not defined already, define it.
                if (!manager.TransformLabelIsDefined(EncryptedPackageEnvelope.EncryptionTransformName))
                    //We really cannot define RM transform completely here because the transform initialization cannot be done here without publishlicense and cryptoprovider.
                    //However it will always be defined because this method is accessed only through an EncryptedPackageEnvelope and RM transform is always defined in EncryptedPackageEnvelope.Create()
                    throw new SystemException(SR.RightsManagementEncryptionTransformNotFound);

            //Now find the dataspace label that we need to define these transforms in.
            //CASE: When both CompressionOption and EncryptionOption are set
            if (compressionOption != CompressionOption.NotCompressed &&
                encryptionOption == EncryptionOption.RightsManagement)
            {
                dataSpaceLabel = sc_dataspaceLabelRMEncryptionNormalCompression;
                if (!manager.DataSpaceIsDefined(dataSpaceLabel))
                {
                    string[] transformStack =
                    [
                        //compress the data first. then encrypt it. This ordering will cause the content to be compressed, then encrypted, then written to the stream.
                        EncryptedPackageEnvelope.EncryptionTransformName,
                        sc_compressionTransformName
                    ];
                    manager.DefineDataSpace(transformStack, dataSpaceLabel);
                }
            }
            //CASE : when CompressionOption alone is set
            else if (compressionOption != CompressionOption.NotCompressed && encryptionOption == EncryptionOption.None)
            {
                dataSpaceLabel = sc_dataspaceLabelNoEncryptionNormalCompression;
                if (!manager.DataSpaceIsDefined(dataSpaceLabel))
                {
                    string[] transformStack = [sc_compressionTransformName];
                    manager.DefineDataSpace(transformStack, dataSpaceLabel);
                }
            }
            //CASE : when EncryptionOption alone is set
            else if (encryptionOption == EncryptionOption.RightsManagement)
            {
                dataSpaceLabel = EncryptedPackageEnvelope.DataspaceLabelRMEncryptionNoCompression;
                if (!manager.DataSpaceIsDefined(dataSpaceLabel))
                {
                    string[] transformStack = [EncryptedPackageEnvelope.EncryptionTransformName];
                    manager.DefineDataSpace(transformStack, dataSpaceLabel);
                }
            }
            //All the other cases are not handled at this point.
        }

        //create the underlying stream
        if (null == dataSpaceLabel)
            streamInfo.Create(); //create the stream with default parameters
        else
            streamInfo.Create(dataSpaceLabel); //create the stream in the defined dataspace

        return streamInfo;
    }

    public StreamInfo CreateStream(string name)
    {
        //create the stream with out any compression or encryption options.
        return CreateStream(name, CompressionOption.NotCompressed, EncryptionOption.None);
    }

    public StreamInfo GetStreamInfo(string name)
    {
        CheckDisposedStatus();

        //check the arguments
        ArgumentNullException.ThrowIfNull(name);

        StreamInfo streamInfo = new(this, name);
        if (streamInfo.InternalExists()) return streamInfo;

        throw new IOException(SR.StreamNotExist);
    }

    public bool StreamExists(string name)
    {
        CheckDisposedStatus();

        var streamExists = false;

        StreamInfo streamInfo = new(this, name);
        streamExists = streamInfo.InternalExists();

        return streamExists;
    }

    public void DeleteStream(string name)
    {
        CheckDisposedStatus();

        //check the arguments
        ArgumentNullException.ThrowIfNull(name);

        StreamInfo streamInfo = new(this, name);
        if (streamInfo.InternalExists()) streamInfo.Delete();
    }

    public StorageInfo CreateSubStorage(string name)
    {
        CheckDisposedStatus();

        //check the arguments
        ArgumentNullException.ThrowIfNull(name);

        return CreateStorage(name);
    }

    public StorageInfo GetSubStorageInfo(string name)
    {
        //Find if this storage exists
        StorageInfo storageInfo = new(this, name);

        if (storageInfo.InternalExists(name)) return storageInfo;

        throw new IOException(SR.StorageNotExist);
    }

    public bool SubStorageExists(string name)
    {
        StorageInfo storageInfo = new(this, name);
        return storageInfo.InternalExists(name);
    }

    public void DeleteSubStorage(string name)
    {
        CheckDisposedStatus();

        //check the arguments
        ArgumentNullException.ThrowIfNull(name);

        StorageInfo storageInfo = new(this, name);
        if (storageInfo.InternalExists(name))
        {
            InvalidateEnumerators();
            // Go ahead and delete "this" storage
            DestroyElement(name);
        }
        //We will not throw exceptions if the storage does not exist. This is to be consistent with Package.DeletePart.
    }

    public StreamInfo[] GetStreams()
    {
        // Make sure 'this' storage is alive and well.
        CheckDisposedStatus();
        VerifyExists();

        // Build an array of StreamInfo objects
        EnsureArrayForEnumeration(EnumeratorTypes.OnlyStreams);

        // Because we're handing out a snapshot, we can't simply hand out a
        //  reference to the core.validEnumerators array.  We need to make a
        //  copy that has the references of the array.  This way the array
        //  we return will remain if we invalidate the arrays.
        // Fortunately ArrayList.ToArray makes a copy, perfect for our needs.
        var streamArray =
            (ArrayList)core.validEnumerators[EnumeratorTypes.OnlyStreams];

        Invariant.Assert(streamArray != null);

        return (StreamInfo[])streamArray.ToArray(typeof(StreamInfo));
    }

    public StorageInfo[] GetSubStorages()
    {
        // Make sure 'this' storage is alive and well.
        CheckDisposedStatus();
        VerifyExists();

        // See GetStreams counterpart for details.
        EnsureArrayForEnumeration(EnumeratorTypes.OnlyStorages);
        var storageArray =
            (ArrayList)core.validEnumerators[EnumeratorTypes.OnlyStorages];

        Invariant.Assert(storageArray != null);

        return (StorageInfo[])storageArray.ToArray(typeof(StorageInfo));
    }

    internal void Create()
    {
        CheckDisposedStatus();
        if (null != parentStorage) // Only root storage has null parentStorage
        {
            // Root storage always exists so we don't do any of this 
            //  if we're not the root.

            if (!parentStorage.Exists)
                // We need the parent to exist before we can exist.
                parentStorage.Create();

            if (!InternalExists())
                // If we don't exist, then ask parent to create us.
                parentStorage.CreateStorage(core.storageName);
            //else if we already exist, we're done here.
        }
    }

    private StorageInfo CreateStorage(string name)
    {
        // Create new StorageInfo
        StorageInfo newSubStorage = new(this, name);

        // Make it real
        if (!newSubStorage.InternalExists(name))
        {
            /* TBD
            if( !CU.IsValidCompoundFileName(name))
            {
                throw new IOException(
                        SR.UnableToCreateStorage,
                        new COMException(
                            SR.Format(SR.NamedAPIFailure, "IStorage.CreateStorage"),
                            nativeCallErrorCode ));
                }
                */
            // It doesn't already exist, please create.
            var newStorage = core.elementInfoCores[name] as StorageInfoCore;
            Invariant.Assert(null != newStorage);

            var nativeCallErrorCode = core.safeIStorage.CreateStorage(
                name,
                (GetStat().grfMode & SafeNativeCompoundFileConstants.STGM_READWRITE_Bits)
                | SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE,
                0,
                0,
                out newStorage.safeIStorage);
            if (SafeNativeCompoundFileConstants.S_OK != nativeCallErrorCode)
            {
                if (nativeCallErrorCode == SafeNativeCompoundFileConstants.STG_E_ACCESSDENIED)
                    throw new UnauthorizedAccessException(
                        SR.CanNotCreateAccessDenied,
                        new COMException(
                            SR.Format(SR.NamedAPIFailure, "IStorage.CreateStorage"),
                            nativeCallErrorCode));

                throw new IOException(
                    SR.UnableToCreateStorage,
                    new COMException(
                        SR.Format(SR.NamedAPIFailure, "IStorage.CreateStorage"),
                        nativeCallErrorCode));
            }

            // Invalidate enumerators
            InvalidateEnumerators();
        }
        else
        {
            throw new IOException(SR.StorageAlreadyExist);
        }

        // Return a reference
        return newSubStorage;
    }

    internal bool Delete(bool recursive, string name)
    {
        var storageDeleted = false;
        CheckDisposedStatus();
        if (null == parentStorage)
            // We are the root storage, you can't "delete" the root storage!
            throw new InvalidOperationException(
                SR.CanNotDeleteRoot);

        if (InternalExists(name))
        {
            if (!recursive && !StorageIsEmpty())
                throw new IOException(
                    SR.CanNotDeleteNonEmptyStorage);

            InvalidateEnumerators();
            // Go ahead and delete "this" storage
            parentStorage.DestroyElement(name);
            storageDeleted = true;
        }
        //We will not throw exceptions if the storage does not exist. This is to be consistent with Package.DeletePart.

        return storageDeleted;
    }

    internal void RemoveSubStorageEntryFromDataSpaceMap(StorageInfo storageInfo)
    {
        var subStorages = storageInfo.GetSubStorages();
        foreach (var storage in subStorages)
            //If this is a storage, call recursively till we encounter a stream. Then we can use that container (storage,stream) reference to remove from the
            // dataspace manager's data space map.
            RemoveSubStorageEntryFromDataSpaceMap(storage); //recursive call

        //Now we have StorageInfo. Find if there is a stream underneath so a container can be used as reference in data space map of data spacemanager.
        var streams = storageInfo.GetStreams();
        var manager = Root.GetDataSpaceManager();
        foreach (var stream in streams)
            manager.RemoveContainerFromDataSpaceMap(new CompoundFileStreamReference(storageInfo.FullNameInternal,
                stream.Name));
    }

    internal void DestroyElement(string elementNameInternal)
    {
        var deadElementWalking = core.elementInfoCores[elementNameInternal];
        // It's an internal error if we try to call this without first
        //  verifying that it is indeed there.
        Debug.Assert(null != deadElementWalking,
            "Caller should have already verified that there's something to delete.");

        // Can't delete if we're in read-only mode.  This catches some but not
        //  all invalid delete scenarios - anything else would come back as a
        //  COMException of some kind that will be caught and wrapped in an
        //  IOException in the try/catch below.
        if (FileAccess.Read == Root.OpenAccess)
            throw new UnauthorizedAccessException(
                SR.CanNotDeleteInReadOnly);

        //Clean out the entry in dataspacemanager for stream transforms
        var manager = Root.GetDataSpaceManager();
        if (null != manager)
        {
            if (deadElementWalking is StorageInfoCore)
            {
                //if the element getting deleted is a storage, make sure to delete all its children's references.
                var name = ((StorageInfoCore)deadElementWalking).storageName;
                StorageInfo stInfo = new(this, name);
                RemoveSubStorageEntryFromDataSpaceMap(stInfo);
            }
            else if (deadElementWalking is StreamInfoCore)
            {
                //if the element getting deleted is a stream, the container reference should be removed from dataspacemap of dataspace manager.
                manager.RemoveContainerFromDataSpaceMap(
                    new CompoundFileStreamReference(FullNameInternal, elementNameInternal));
            }
        }

        // Make the call to the underlying OLE mechanism to remove the element.            
        try
        {
            core.safeIStorage.DestroyElement(elementNameInternal);
        }
        catch (COMException e)
        {
            if (e.ErrorCode == SafeNativeCompoundFileConstants.STG_E_ACCESSDENIED)
                throw new UnauthorizedAccessException(
                    SR.CanNotDeleteAccessDenied,
                    e);

            throw new IOException(
                SR.CanNotDelete,
                e);
        }

        // Invalidate enumerators
        InvalidateEnumerators();

        // Remove the now-meaningless name, which also signifies disposed status.
        if (deadElementWalking is StorageInfoCore deadStorageInfoCore)
        {
            // Erase this storage's existence
            deadStorageInfoCore.storageName = null;
            if (null != deadStorageInfoCore.safeIStorage)
            {
                ((IDisposable)deadStorageInfoCore.safeIStorage).Dispose();
                deadStorageInfoCore.safeIStorage = null;
            }
        }
        else if (deadElementWalking is StreamInfoCore deadStreamInfoCore)
        {
            // Erase this stream's existence
            deadStreamInfoCore.streamName = null;

            try
            {
                if (null != deadStreamInfoCore.exposedStream) ((Stream)deadStreamInfoCore.exposedStream).Close();
            }
            catch (Exception e)
            {
                if (CriticalExceptions.IsCriticalException(e)) throw;
                // We don't care if there are any issues - 
                //  the user wanted this stream gone anyway.
            }

            deadStreamInfoCore.exposedStream = null;

            if (null != deadStreamInfoCore.safeIStream)
            {
                ((IDisposable)deadStreamInfoCore.safeIStream).Dispose();
                deadStreamInfoCore.safeIStream = null;
            }
        }

        // Remove reference for destroyed element
        core.elementInfoCores.Remove(elementNameInternal);
    }

    internal bool FindStatStgOfName(string streamName, out STATSTG statStg)
    {
        var nameFound = false;

        // Set up IEnumSTATSTG 
        core.safeIStorage.EnumElements(
            0,
            IntPtr.Zero,
            0,
            out var safeIEnumSTATSTG);
        safeIEnumSTATSTG.Reset();
        safeIEnumSTATSTG.Next(1, out statStg, out var actual);

        // Loop and get everything
        while (0 < actual && !nameFound)
            // Stream names: we preserve casing, but do case-insensitive comparison (Native CompoundFile API behavior)
            if (string.Equals(streamName, statStg.pwcsName, StringComparison.OrdinalIgnoreCase))
                nameFound = true;
            else
                // Move on to the next element
                safeIEnumSTATSTG.Next(1, out statStg, out actual);

        // Release enumerator
        ((IDisposable)safeIEnumSTATSTG).Dispose();
        safeIEnumSTATSTG = null;

        return nameFound;
    }

    internal bool StorageIsEmpty()
    {
        // Is there a better way than to check if enumerator has nothing?

        // Set up IEnumSTATSTG 
        core.safeIStorage.EnumElements(
            0,
            IntPtr.Zero,
            0,
            out var safeIEnumSTATSTG);
        safeIEnumSTATSTG.Reset();
        safeIEnumSTATSTG.Next(1, out var dummySTATSTG, out var actual);

        // Release enumerator
        ((IDisposable)safeIEnumSTATSTG).Dispose();
        safeIEnumSTATSTG = null;

        // If the first "Next" call returns nothing, then there's nothing here.
        return 0 == actual;
    }

    internal void InvalidateEnumerators()
    {
        InvalidateEnumerators(core);
    }

    private static void InvalidateEnumerators(StorageInfoCore invalidateCore)
    {
        // It is not enough to simply clear the validEnumerators collection,
        //  we have to clear the individual elements to let them know the
        //  outstanding enumerator is no longer valid.
        foreach (var entry in invalidateCore.validEnumerators.Values) ((ArrayList)entry).Clear();
        invalidateCore.validEnumerators.Clear();
    }

    internal ArrayList BuildFullNameFromParentName()
    {
        if (null == parentStorage)
            // special case for root storage
            return new ArrayList();

        var parentArray = parentStorage.BuildFullNameFromParentName();
        parentArray.Add(core.storageName);
        return parentArray;
    }

    internal ArrayList BuildFullNameInternalFromParentNameInternal()
    {
        if (null == parentStorage)
            // special case for root storage
            return new ArrayList();

        var parentArray = parentStorage.BuildFullNameInternalFromParentNameInternal();
        parentArray.Add(core.storageName);
        return parentArray;
    }

    private bool InternalExists()
    {
        return InternalExists(core.storageName);
    }

    private bool InternalExists(string name)
    {
        // We can't have an IStorage unless we exist.
        if (null != core.safeIStorage) return true;

        // If we are the root storage, we always exist.
        if (null == parentStorage) return true;

        // If the parent storage does not exist, we can't possibly exist
        if (!parentStorage.Exists) return false;

        // Now things get more complicated... we know that:
        //  * We are not the root
        //  * We have a valid parent
        //  * We don't have an IStorage interface

        // The most obvious way to check is to try opening the storage and
        //  see what happens.  It's supposed to be fairly fast and easy 
        //  because it stays within the DocFile FAT, and that'll give
        //  us our IStorage cache pointer too.

        return parentStorage.CanOpenStorage(name);
    }

    private bool CanOpenStorage(string nameInternal)
    {
        var openSuccess = false;
        var childCore = core.elementInfoCores[nameInternal] as StorageInfoCore;

        Debug.Assert(null != childCore, "Expected a child with valid core object in cache");

        var nativeCallErrorCode = 0;

        nativeCallErrorCode = core.safeIStorage.OpenStorage(
            nameInternal,
            null,
            (GetStat().grfMode & SafeNativeCompoundFileConstants.STGM_READWRITE_Bits)
            | SafeNativeCompoundFileConstants.STGM_SHARE_EXCLUSIVE,
            IntPtr.Zero,
            0,
            out childCore.safeIStorage);

        if (SafeNativeCompoundFileConstants.S_OK == nativeCallErrorCode)
            openSuccess = true;
        else if (SafeNativeCompoundFileConstants.STG_E_FILENOTFOUND != nativeCallErrorCode)
            // Error is not STG_E_FILENOTFOUND, pass it on.
            throw new IOException(
                SR.CanNotOpenStorage,
                new COMException(
                    SR.Format(SR.NamedAPIFailure, "IStorage::OpenStorage"),
                    nativeCallErrorCode));
        // STG_E_NOTFOUND - return openSuccess as false 

        return openSuccess;
    }

    private void VerifyExists()
    {
        if (!InternalExists())
            throw new DirectoryNotFoundException(
                SR.CanNotOnNonExistStorage);
    }

    private STATSTG GetStat()
    {
        VerifyExists();

        core.safeIStorage.Stat(out var returnValue, 0);

        return returnValue;
    }

    private DateTime ConvertFILETIMEToDateTime(FILETIME time)
    {
        // We should let the user know when the time is not valid, rather than 
        //  return a bogus date of Dec 31. 1600.
        if (0 == time.dwHighDateTime &&
            0 == time.dwLowDateTime)
            throw new NotSupportedException(
                SR.TimeStampNotAvailable);

        // CLR 


        return DateTime.FromFileTime(
            ((long)time.dwHighDateTime << 32) +
            (uint)time.dwLowDateTime); // This second uint is very important!!
    }

    internal static void RecursiveStorageInfoCoreRelease(StorageInfoCore startCore)
    {
        // If the underlying IStorage pointer is null, we never did anything
        //  with this storage or anything under it.  We can halt our recursion
        //  here.
        if (startCore.safeIStorage == null)
            return;

        try
        {
            //
            //  Call clean-up code for things on the storage represented by startCore.

            //
            //  Call clean-up code for things *under* startCore.

            // See if we have child storages and streams, and if so, close them
            //  down.
            foreach (var o in startCore.elementInfoCores.Values)
                if (o is StorageInfoCore)
                    RecursiveStorageInfoCoreRelease((StorageInfoCore)o);
                else if (o is StreamInfoCore streamRelease)
                    try
                    {
                        if (null != streamRelease.exposedStream) ((Stream)streamRelease.exposedStream).Close();
                        streamRelease.exposedStream = null;
                    }
                    finally
                    {
                        // We need this release and null-out to happen even if we
                        //  ran into problems with the clean-up code above.
                        if (null != streamRelease.safeIStream)
                        {
                            ((IDisposable)streamRelease.safeIStream).Dispose();
                            streamRelease.safeIStream = null;
                        }

                        // Null name in core signifies the core object is disposed
                        ((StreamInfoCore)o).streamName = null;
                    }

            // All child objects freed, clear out the enumerators
            InvalidateEnumerators(startCore);
        }
        finally
        {
            //  We want to make sure this happens even if any of the cleanup
            //  above fails, so that's why it's in a "finally" block here.

            //
            //  Free unmanaged resources associated with the startCore storage

            if (null != startCore.safeIStorage)
            {
                ((IDisposable)startCore.safeIStorage).Dispose();
                startCore.safeIStorage = null;
            }

            // Null name in core signifies the core object is disposed
            startCore.storageName = null;
        }
    }

    // Check whether this StorageInfo is still valid.  Throw if disposed.
    internal void CheckDisposedStatus()
    {
        // null == parentStorage means we're root.
        if (StorageDisposed)
            throw new ObjectDisposedException(null, SR.StorageInfoDisposed);
    }

    // There is a hash table in the core object core.validEnumerators that
    //  caches the arrays used to hand out the enumerations of this storage 
    //  object.  A call to this method will ensure that the array exists.  If
    //  it already exists, this is a no-op.  If it doesn't yet exist, it is
    //  built before we return.
    // When this function exits, core.validEnumerators(desiredArrayType) will
    //  have an array of the appropriate type.
    private void EnsureArrayForEnumeration(EnumeratorTypes desiredArrayType)
    {
        Debug.Assert(
            desiredArrayType is EnumeratorTypes.Everything or
                EnumeratorTypes.OnlyStorages or
                EnumeratorTypes.OnlyStreams,
            "Invalid type enumeration value is being used to build enumerator array");
        Debug.Assert(InternalExists(),
            "It is the responsibility of the caller to ensure that storage exists (and is not disposed - which is harder to check at this point so it wasn't done.)");

        if (null == core.validEnumerators[desiredArrayType])
        {
            ArrayList storageElems = new();
            string externalName = null;

            // Set up IEnumSTATSTG 

            core.safeIStorage.EnumElements(
                0,
                IntPtr.Zero,
                0,
                out var safeIEnumSTATSTG);
            safeIEnumSTATSTG.Reset();
            safeIEnumSTATSTG.Next(1, out var enumElement, out var actual);

            // Loop and get everything
            while (0 < actual)
            {
                externalName = enumElement.pwcsName;

                // In an enumerator, we don't return anything within the reserved
                //  name range.  (First character is \x0001 - \x001F)
                if (CU.IsReservedName(externalName))
                {
                    ; // Do nothing for reserved names.
                }
                else if (SafeNativeCompoundFileConstants.STGTY_STORAGE == enumElement.type)
                {
                    if (desiredArrayType is EnumeratorTypes.Everything or
                        EnumeratorTypes.OnlyStorages)
                        // Add reference to a storage to enumerator array
                        storageElems.Add(new StorageInfo(this, externalName));
                }
                else if (SafeNativeCompoundFileConstants.STGTY_STREAM == enumElement.type)
                {
                    if (desiredArrayType is EnumeratorTypes.Everything or
                        EnumeratorTypes.OnlyStreams)
                        // Add reference to a stream to enumerator array
                        storageElems.Add(new StreamInfo(this, externalName));
                }
                else
                {
                    throw new NotSupportedException(
                        SR.UnsupportedTypeEncounteredWhenBuildingStgEnum);
                }

                // Move on to the next element
                safeIEnumSTATSTG.Next(1, out enumElement, out actual);
            }

            core.validEnumerators[desiredArrayType] = storageElems;

            // Release IEnumSTATSTG
            ((IDisposable)safeIEnumSTATSTG).Dispose();
            safeIEnumSTATSTG = null;
        }

        Debug.Assert(null != core.validEnumerators[desiredArrayType],
            "We failed to ensure the proper array for enumeration");
    }

    private enum EnumeratorTypes
    {
        Everything,
        OnlyStorages,
        OnlyStreams
    }
}