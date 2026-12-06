// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Security.RightsManagement;
using MS.Internal;
using MS.Internal.IO.Packaging;
using MS.Internal.IO.Packaging.CompoundFile;

namespace System.IO.Packaging;

public class EncryptedPackageEnvelope : IDisposable
{
    //
    // Instance name for the encryption transform. This is used in StorageInfo as well.
    //
    private const string _encryptionTransformName = "EncryptionTransform";

    //
    // Name of the stream containing the encrypted content. This is used in StorageInfo as well.
    //
    private const string _packageStreamName = "EncryptedPackage";

    //Name of the dataspace label. This is used in StorageInfo as well.      
    private const string _dataspaceLabelRMEncryptionNoCompression = "RMEncryptionNoCompression";

    private const int STG_E_FILEALREADYEXISTS = unchecked((int)0x80030050);

    private const FileMode _defaultFileModeForCreate = FileMode.Create;
    private const FileAccess _defaultFileAccess = FileAccess.ReadWrite;
    private const FileShare _defaultFileShare = FileShare.None;

    private const FileMode _defaultFileModeForOpen = FileMode.Open;

    private string _dataSpaceName;


    private bool _disposed;
    private bool _handedOutPackage;
    private bool _handedOutPackageStream;
    private Package _package;
    private StorageBasedPackageProperties _packageProperties;
    private Stream _packageStream;
    private RightsManagementInformation _rmi;

    // Resources managed by this class.
    private StorageRoot _root;


    internal
        EncryptedPackageEnvelope(
            string envelopeFileName,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        ArgumentNullException.ThrowIfNull(envelopeFileName);

        ThrowIfRMEncryptionInfoInvalid(publishLicense, cryptoProvider);


        _root = StorageRoot.Open(
            envelopeFileName,
            _defaultFileModeForCreate,
            _defaultFileAccess,
            _defaultFileShare
        );

        InitializeRMForCreate(publishLicense, cryptoProvider);
        EmbedPackage(null);
    }

    internal
        EncryptedPackageEnvelope(
            Stream envelopeStream,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        ArgumentNullException.ThrowIfNull(envelopeStream);

        ThrowIfRMEncryptionInfoInvalid(publishLicense, cryptoProvider);

        _root = StorageRoot.CreateOnStream(envelopeStream, _defaultFileModeForCreate);

        //
        // CreateOnStream opens the stream for read access if it's readable, and for
        // read/write access if it's writable. We're going to need it to be writable,
        // so check that it is.
        //
        if (_root.OpenAccess != FileAccess.ReadWrite) throw new NotSupportedException(SR.StreamNeedsReadWriteAccess);

        InitializeRMForCreate(publishLicense, cryptoProvider);
        EmbedPackage(null);
    }

    internal
        EncryptedPackageEnvelope(
            string envelopeFileName,
            Stream packageStream,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        ArgumentNullException.ThrowIfNull(envelopeFileName);
        ArgumentNullException.ThrowIfNull(packageStream);

        ThrowIfRMEncryptionInfoInvalid(publishLicense, cryptoProvider);

        _root = StorageRoot.Open(
            envelopeFileName,
            _defaultFileModeForCreate,
            _defaultFileAccess,
            _defaultFileShare
        );

        InitializeRMForCreate(publishLicense, cryptoProvider);
        EmbedPackage(packageStream);
    }

    internal
        EncryptedPackageEnvelope(
            Stream envelopeStream,
            Stream packageStream,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        ArgumentNullException.ThrowIfNull(envelopeStream);
        ArgumentNullException.ThrowIfNull(packageStream);

        ThrowIfRMEncryptionInfoInvalid(publishLicense, cryptoProvider);

        _root = StorageRoot.CreateOnStream(envelopeStream, _defaultFileModeForCreate);

        //
        // CreateOnStream opens the stream for read access if it's readable, and for
        // read/write access if it's writable. We're going to need it to be writable,
        // so check that it is.
        //
        if (_root.OpenAccess != FileAccess.ReadWrite) throw new NotSupportedException(SR.StreamNeedsReadWriteAccess);

        InitializeRMForCreate(publishLicense, cryptoProvider);
        EmbedPackage(packageStream);
    }

    internal
        EncryptedPackageEnvelope(
            string envelopeFileName,
            FileAccess access,
            FileShare sharing
        )
    {
        ArgumentNullException.ThrowIfNull(envelopeFileName);

        _root = StorageRoot.Open(
            envelopeFileName,
            _defaultFileModeForOpen,
            access,
            sharing
        );

        InitForOpen();
    }

    internal
        EncryptedPackageEnvelope(
            Stream envelopeStream
        )
    {
        ArgumentNullException.ThrowIfNull(envelopeStream);

        _root = StorageRoot.CreateOnStream(envelopeStream, _defaultFileModeForOpen);

        InitForOpen();
    }


    public RightsManagementInformation RightsManagementInformation
    {
        get
        {
            CheckDisposed();
            return _rmi;
        }
    }

    public PackageProperties PackageProperties
    {
        get
        {
            CheckDisposed();
            _packageProperties ??= new StorageBasedPackageProperties(_root);
            return _packageProperties;
        }
    }

    public FileAccess FileOpenAccess
    {
        get
        {
            CheckDisposed();
            return _root.OpenAccess;
        }
    }

    public StorageInfo StorageInfo
    {
        get
        {
            CheckDisposed();
            return _root;
        }
    }


    //
    // Instance name for the encryption transform. This is used in StorageInfo as well.
    //
    internal static string EncryptionTransformName => _encryptionTransformName;

    //
    // Name of the stream containing the encrypted content. This is used in StorageInfo as well.
    //
    internal static string PackageStreamName => _packageStreamName;

    //Name of the dataspace label. This is used in StorageInfo as well.     
    internal static string DataspaceLabelRMEncryptionNoCompression => _dataspaceLabelRMEncryptionNoCompression;


    public void Dispose()
    {
        Dispose(true);

        GC.SuppressFinalize(this);
    }


    public static EncryptedPackageEnvelope
        Create(
            string envelopeFileName,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        return new EncryptedPackageEnvelope(envelopeFileName, publishLicense, cryptoProvider);
    }

    public static EncryptedPackageEnvelope
        Create(
            Stream envelopeStream,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        return new EncryptedPackageEnvelope(envelopeStream, publishLicense, cryptoProvider);
    }

    public static EncryptedPackageEnvelope
        CreateFromPackage(
            string envelopeFileName,
            Stream packageStream,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        return new EncryptedPackageEnvelope(
            envelopeFileName,
            packageStream,
            publishLicense,
            cryptoProvider
        );
    }

    public static EncryptedPackageEnvelope
        CreateFromPackage(
            Stream envelopeStream,
            Stream packageStream,
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        return new EncryptedPackageEnvelope(
            envelopeStream,
            packageStream,
            publishLicense,
            cryptoProvider
        );
    }

    public static EncryptedPackageEnvelope
        Open(
            string envelopeFileName
        )
    {
        return Open(envelopeFileName, _defaultFileAccess, _defaultFileShare);
    }

    public static EncryptedPackageEnvelope
        Open(
            string envelopeFileName,
            FileAccess access
        )
    {
        return Open(envelopeFileName, access, _defaultFileShare);
    }

    public static EncryptedPackageEnvelope
        Open(
            string envelopeFileName,
            FileAccess access,
            FileShare sharing
        )
    {
        return new EncryptedPackageEnvelope(envelopeFileName, access, sharing);
    }

    public static EncryptedPackageEnvelope
        Open(
            Stream envelopeStream
        )
    {
        return new EncryptedPackageEnvelope(envelopeStream);
    }


    public static bool
        IsEncryptedPackageEnvelope(
            string fileName
        )
    {
        var retval = false;

        ArgumentNullException.ThrowIfNull(fileName);

        StorageRoot root = null;

        try
        {
            //
            // When StorageRoot.Open is called on a file that is not a compound file,
            // it throws an IOException whose inner exception is a COMException whose
            // error code is 0x80030050, STG_E_FILEALREADYEXISTS. Check for that case
            // and return false because that means that this is not an RM-protected file.
            //
            // Any other exception is a real error. For example, StorageRoot.Open
            // throws FileNotFoundException if path does not exist, and we let that
            // flow through.
            //
            root = StorageRoot.Open(fileName, FileMode.Open, FileAccess.Read, FileShare.Read);

            //
            // It's a compound file. Does it contain an "EncryptedPackage" stream?
            //
            retval = ContainsEncryptedPackageStream(root);
        }
        catch (IOException ex)
        {
            if (ex.InnerException is COMException comException && comException.ErrorCode == STG_E_FILEALREADYEXISTS)
                return false;

            throw; // Any other kind of IOException is a real error.
        }
        finally
        {
            root?.Close();
        }

        return retval;
    }

    public static bool
        IsEncryptedPackageEnvelope(
            Stream stream
        )
    {
        ArgumentNullException.ThrowIfNull(stream);

        var retval = false;
        StorageRoot root = null;

        try
        {
            //
            // When StorageRoot.CreateOnStream is called on a stream that is not
            // a storage object, it throws an IOException whose inner exception is
            // a COMException whose error code is 0x80030050, STG_E_FILEALREADYEXISTS.
            // Check for that case and return false because that means that this
            // stream is not an RM-protected file.
            //
            // Any other exception is a real error.
            //
            root = StorageRoot.CreateOnStream(stream, FileMode.Open);

            //
            // It's a compound file. Does it contain an "EncryptedPackage" stream?
            //
            retval = ContainsEncryptedPackageStream(root);
        }
        catch (IOException ex)
        {
            if (ex.InnerException is COMException comException && comException.ErrorCode == STG_E_FILEALREADYEXISTS)
                return false;

            throw; // Any other kind of IOException is a real error.
        }
        finally
        {
            root?.Close();
        }

        return retval;
    }

    public void Flush()
    {
        CheckDisposed();

        //
        // Since _package is only initialized when the client calls GetPackage, it might
        // not be set when the client calls Flush, so we have to check.
        //
        _package?.Flush();

        _packageStream?.Flush();

        Invariant.Assert(_root != null, "The envelope cannot be null");

        _root.Flush();
    }

    public void Close()
    {
        Dispose();
    }

    public Package GetPackage()
    {
        CheckDisposed();

        Invariant.Assert(!_handedOutPackageStream, "Copy of package stream has been already handed out");

        if (_package == null)
        {
            //
            // Open the package on the package stream, again with the same level
            // of access.
            // NOTE: The _packageStream must remain open as long as the _package
            // is open, that is to say, for the life of the EncryptedPackageEnvelope object.
            // Dispose takes care of flushing and closing the stream.
            //
            EnsurePackageStream();

            //We need to inspect the package stream's CanRead and CanWrite properties
            //to determine if we can open the package with the same access mode as 
            //that of the EncryptedPackage. 
            //We will try to open the package with the max possible permissions based
            //on the current EncryptedPackage access and the stream read/write properties.

            FileAccess fileAccessForPackage = 0;

            //Convert CanRead to FileAccess.Read
            if (_packageStream.CanRead)
                fileAccessForPackage |= FileAccess.Read;
            //Convert CanWrite to FileAccess.Write
            if (_packageStream.CanWrite)
                fileAccessForPackage |= FileAccess.Write;

            //check it against the mode of EncryptedPackage
            fileAccessForPackage &= FileOpenAccess;

            _package = Package.Open(
                _packageStream,
                FileMode.Open,
                fileAccessForPackage);
        }

        _handedOutPackage = true;

        return _package;
    }


    internal Stream GetPackageStream()
    {
        CheckDisposed();

        Invariant.Assert(!_handedOutPackage, "Copy of package has been already handed out");

        EnsurePackageStream();
        _handedOutPackageStream = true;

        if (_package != null)
            try
            {
                _package.Close();
            }
            finally
            {
                _package = null;
            }

        return _packageStream;
    }


    private void
        InitializeRMForCreate(
            PublishLicense publishLicense,
            CryptoProvider cryptoProvider
        )
    {
        //
        // Define a data space consisting of a single transform, namely the
        // RightsManagementEncryptionTransform.
        //
        var dsm = _root.GetDataSpaceManager();

        dsm.DefineTransform(
            RightsManagementEncryptionTransform.ClassTransformIdentifier,
            EncryptionTransformName
        );

        string[] transformStack = [EncryptionTransformName];
        _dataSpaceName = DataspaceLabelRMEncryptionNoCompression;
        dsm.DefineDataSpace(transformStack, _dataSpaceName);

        //
        // The call to DefineTransform created a RightsManagementEncryptionTransform
        // object. Obtain this object from the DataSpaceManager, and wrap it in a
        // RightsManagementInformation object. This makes the RM information in the
        // compound file available to the application (through the RightsManagementInformation
        // property), without exposing to the application the implementation detail
        // that there -is- such a thing as a "transform".
        //
        var rmet =
            dsm.GetTransformFromName(EncryptionTransformName) as RightsManagementEncryptionTransform;

        //
        // We just defined this transform, so it must exist.
        //
        Debug.Assert(
            rmet != null,
            "RightsManagementEncryptionTransform not found"
        );

        _rmi = new RightsManagementInformation(rmet);

        //
        // Prepare the transform object for use.
        //
        rmet.SavePublishLicense(publishLicense);
        rmet.CryptoProvider = cryptoProvider;

        //
        // The transform object is now ready for use. When the data space manager
        // queries the transform's IsReady property, it will return true. So there
        // is no need to sign up for the TransformInitializationEvent.
        //
    }

    private void
        InitForOpen()
    {
        StreamInfo siPackage = new(_root, PackageStreamName);
        if (!siPackage.InternalExists()) throw new FileFormatException(SR.PackageNotFound);

        //If the StreamInfo exists we go on to check if correct transform has been
        //applied to the Stream

        var dsm = _root.GetDataSpaceManager();

        var transforms = dsm.GetTransformsForStreamInfo(siPackage);

        RightsManagementEncryptionTransform rmet = null;

        foreach (var dataTransform in transforms)
            if (dataTransform.TransformIdentifier is string id &&
                string.Equals(id, RightsManagementEncryptionTransform.ClassTransformIdentifier,
                    StringComparison.OrdinalIgnoreCase))
            {
                // Do not allow more than one RM Transform
                if (rmet != null) throw new FileFormatException(SR.MultipleRightsManagementEncryptionTransformFound);

                rmet = dataTransform as RightsManagementEncryptionTransform;
            }

        if (rmet == null) throw new FileFormatException(SR.RightsManagementEncryptionTransformNotFound);

        //
        //  There is no reason to further push initialization of the Rights Management 
        //  data (parsing publish / use license). It will add unnecessary costs to the 
        //  scenarios where RM license are not relevant, for example indexing and 
        //  working with document properties            
        //

        //
        // Make the rights management information stored in the compound file
        // available to the application through the RightsManagementInformation
        // property.
        //
        _rmi = new RightsManagementInformation(rmet);
    }

    private static bool
        ContainsEncryptedPackageStream(
            StorageRoot root
        )
    {
        return new StreamInfo(root, PackageStreamName).InternalExists();
    }

    private void EnsurePackageStream()
    {
        if (_packageStream == null)
        {
            StreamInfo siPackage = new(_root, PackageStreamName);
            if (siPackage.InternalExists())
                //
                // Open the existing package stream with the same level of access
                // that the compound file is open.
                //
                _packageStream = siPackage.GetStream(FileMode.Open, FileOpenAccess);
            else
                //Error. This package is created in InitForCreate while creating EncryptedPackageEnvelope.
                //If it does not exist, throw an error.
                throw new FileFormatException(SR.PackageNotFound);
        }
    }

    protected virtual void
        Dispose(
            bool disposing
        )
    {
        try
        {
            //
            // If disposing is true, dispose all managed and unmanaged
            // resources. This class has managed resources _package, _root,
            // and _packageProperties that need to be cleaned up.
            //
            if (disposing)
                try
                {
                    //
                    // Close the package, if we had it open. It might not be open because we
                    // might have opened the compound file just to look at the properties, and
                    // never even opened the package.
                    //
                    _package?.Close();
                }
                finally
                {
                    _package = null;

                    try
                    {
                        _packageStream?.Close();
                    }
                    finally
                    {
                        _packageStream = null;

                        try
                        {
                            _packageProperties?.Dispose();
                        }
                        finally
                        {
                            _packageProperties = null;

                            try
                            {
                                _root?.Close();
                            }
                            finally
                            {
                                _root = null;
                            }
                        }
                    }
                }

            //
            // If disposing is false, only clean up unmanaged resources.
            // This class has no unmanaged resources.
            //
        }
        finally
        {
            //
            // By setting _disposed = true, we ensure that all future accesses to
            // this object will fail (because all public methods and property accessors
            // call CheckDisposed). Note that we do -not- wrap the entire body of
            // Dispose(bool) (this method) in an "if (!_disposed)". This is safe
            // because we set each reference to null immediately after attempting
            // to release it, so we never attempt to release any reference more
            // than once.
            //
            _disposed = true;
        }
    }

    private void
        CheckDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(null, SR.EncryptedPackageEnvelopeDisposed);
    }

    private void
        EmbedPackage(Stream packageStream)
    {
        StreamInfo siPackage = new(_root, PackageStreamName);

        Debug.Assert(!siPackage.InternalExists());

        //
        // Create a stream to hold the document content. Create it in the
        // dataspace containing the RightsManagementEncryptionTransform. This
        // will cause the compound file code (specifically, the DataSpaceManager)
        // to create a RightsManagementEncryptionTransform object, and then
        // to trigger the TransformInitializationEvent, which will allow us to
        // retrieve the transform object.
        //
        _packageStream = siPackage.Create(
            FileMode.Create,
            _root.OpenAccess,
            _dataSpaceName
        );

        if (packageStream != null)
        {
            //copy the stream

            PackagingUtilities.CopyStream(packageStream, _packageStream,
                long.MaxValue,
                4096);
            _package = Package.Open(_packageStream, FileMode.Open, FileOpenAccess);
        }
        else
        {
            //
            // Create the package on the package stream
            //                   
            _package = Package.Open(_packageStream, FileMode.Create, FileAccess.ReadWrite);
            _package.Flush();
            _packageStream.Flush();
        }
    }

    private void ThrowIfRMEncryptionInfoInvalid(
        PublishLicense publishLicense,
        CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(publishLicense);
        ArgumentNullException.ThrowIfNull(cryptoProvider);
    }
}