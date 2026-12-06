// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Internal;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

public class CryptoProvider : IDisposable
{
    private readonly List<RightNameExpirationInfoPair> _boundRightsInfoList;
    private readonly ContentUser _owner;


    private int _blockSize;

    private ReadOnlyCollection<ContentGrant> _boundGrantReadOnlyCollection;

    // if this is Invalid, we are disposed
    private List<SafeRightsManagementHandle> _boundLicenseHandleList;

    private SafeRightsManagementHandle _boundLicenseOwnerViewRightsHandle = SafeRightsManagementHandle.InvalidHandle;
    private bool _boundLicenseOwnerViewRightsHandleCalculated;

    private SafeRightsManagementHandle _decryptorHandle = SafeRightsManagementHandle.InvalidHandle;
    private bool _decryptorHandleCalculated;

    private bool _disposed;

    private SafeRightsManagementHandle _encryptorHandle = SafeRightsManagementHandle.InvalidHandle;
    private bool _encryptorHandleCalculated;


    internal CryptoProvider(List<SafeRightsManagementHandle> boundLicenseHandleList,
        List<RightNameExpirationInfoPair> rightsInfoList,
        ContentUser owner)
    {
        Invariant.Assert(boundLicenseHandleList != null);
        Invariant.Assert(boundLicenseHandleList.Count > 0);

        Invariant.Assert(rightsInfoList != null);
        Invariant.Assert(rightsInfoList.Count > 0);

        // we expect a match between lists of the Right Information and the bound license handles 
        // we will be mapping those lists based on indexes 
        Invariant.Assert(rightsInfoList.Count == boundLicenseHandleList.Count);

        Invariant.Assert(owner != null);

        _boundLicenseHandleList = boundLicenseHandleList;
        _boundRightsInfoList = rightsInfoList;

        _owner = owner;
    }


    public int BlockSize
    {
        get
        {
            CheckDisposed();

            if (_blockSize == 0) _blockSize = QueryBlockSize();
            return _blockSize;
        }
    }

    public bool CanMergeBlocks
    {
        get
        {
            CheckDisposed();

            // convention is to return 1 for stream ciphers
            // Stream ciphers (although currently not used) return 1.
            // Block ciphers return size of the block that is always greater than 1.
            // Comparing block size to 1 is a conventional way to differentiate stream and 
            // block ciphers. Block Ciphers can accept data chunks (for both encryption and decryption) 
            // that fall on the block boundary and are a multiple of the block cipher block size. 
            return BlockSize > 1;
        }
    }

    public ReadOnlyCollection<ContentGrant> BoundGrants
    {
        get
        {
            CheckDisposed();

            if (_boundGrantReadOnlyCollection == null)
            {
                // we need to enumerate all the rights and keep the ones that we can translate into enum
                // we ignore the rights that we can not translate for forward compatibility reasons 
                List<ContentGrant> grantList = new(_boundRightsInfoList.Count);

                foreach (var rightsInfo in _boundRightsInfoList)
                {
                    var contentRight = ClientSession.GetRightFromString(rightsInfo.RightName);

                    if (contentRight != null)
                        grantList.Add(new ContentGrant(_owner, contentRight.Value, rightsInfo.ValidFrom,
                            rightsInfo.ValidUntil));
                }

                _boundGrantReadOnlyCollection = new ReadOnlyCollection<ContentGrant>(grantList);
            }

            return _boundGrantReadOnlyCollection;
        }
    }


    public bool CanEncrypt
    {
        get
        {
            CheckDisposed();

            return !EncryptorHandle.IsInvalid;
        }
    }

    public bool CanDecrypt
    {
        get
        {
            CheckDisposed();

            return !DecryptorHandle.IsInvalid;
        }
    }


    private SafeRightsManagementHandle DecryptorHandle
    {
        get
        {
            if (!_decryptorHandleCalculated)
            {
                for (var i = 0; i < _boundLicenseHandleList.Count; i++)
                {
                    var hr = SafeNativeMethods.DRMCreateEnablingBitsDecryptor(
                        _boundLicenseHandleList[i],
                        _boundRightsInfoList[i].RightName,
                        0,
                        null,
                        out var decryptorHandle);

                    if (hr == 0)
                    {
                        Debug.Assert(decryptorHandle != null);

                        _decryptorHandle = decryptorHandle;
                        _decryptorHandleCalculated = true;
                        return _decryptorHandle;
                    }
                }

                _decryptorHandleCalculated = true; // if we got here it means we couldn't find anything; regardless 
                // we should still mark this calculation as complete  
            }

            return _decryptorHandle;
        }
    }

    private SafeRightsManagementHandle EncryptorHandle
    {
        get
        {
            if (!_encryptorHandleCalculated)
            {
                for (var i = 0; i < _boundLicenseHandleList.Count; i++)
                {
                    var hr = SafeNativeMethods.DRMCreateEnablingBitsEncryptor(
                        _boundLicenseHandleList[i],
                        _boundRightsInfoList[i].RightName,
                        0,
                        null,
                        out var encryptorHandle);

                    if (hr == 0)
                    {
                        Debug.Assert(encryptorHandle != null);

                        _encryptorHandle = encryptorHandle;
                        _encryptorHandleCalculated = true;
                        return _encryptorHandle;
                    }
                }

                _encryptorHandleCalculated = true; // if we got here it means we couldn't find anything; regardless 
                // we should still mark this calculation as complete  
            }

            return _encryptorHandle;
        }
    }


    private SafeRightsManagementHandle BoundLicenseOwnerViewRightsHandle
    {
        get
        {
            if (!_boundLicenseOwnerViewRightsHandleCalculated)
            {
                for (var i = 0; i < _boundLicenseHandleList.Count; i++)
                {
                    var right =
                        ClientSession.GetRightFromString(_boundRightsInfoList[i].RightName);

                    if (right != null
                        &&
                        (right.Value == ContentRight.Owner || right.Value == ContentRight.ViewRightsData))
                    {
                        _boundLicenseOwnerViewRightsHandle = _boundLicenseHandleList[i];
                        _boundLicenseOwnerViewRightsHandleCalculated = true;
                        return _boundLicenseOwnerViewRightsHandle;
                    }
                }

                _boundLicenseOwnerViewRightsHandleCalculated =
                    true; // if we got here it means we couldn't find anything; regardless 
                // we should still mark this calculation as complete  
            }

            return _boundLicenseOwnerViewRightsHandle;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    ~CryptoProvider()
    {
        Dispose(false);
    }

    public byte[] Encrypt(byte[] clearText)
    {
        CheckDisposed();

        ArgumentNullException.ThrowIfNull(clearText);

        // validation of the proper size of the clearText is done by the unmanaged libraries 

        if (!CanEncrypt) throw new RightsManagementException(RightsManagementFailureCode.EncryptionNotPermitted);

        // first get the size
        uint outputBufferSize = 0;
        byte[] outputBuffer = null;
        int hr;

#if DEBUG
        hr = SafeNativeMethods.DRMEncrypt(
            EncryptorHandle,
            0,
            (uint)clearText.Length,
            clearText,
            ref outputBufferSize,
            null);

        Errors.ThrowOnErrorCode(hr);

        // We do not expect Decryption to change the size of the buffer; otherwise it will break 
        // basic assumptions behind the encrypted compound file envelope format
        Invariant.Assert(outputBufferSize == clearText.Length);
#else
        outputBufferSize = (uint)clearText.Length;
#endif

        outputBuffer = new byte[outputBufferSize];

        // This will decrypt content
        hr = SafeNativeMethods.DRMEncrypt(
            EncryptorHandle,
            0,
            (uint)clearText.Length,
            clearText,
            ref outputBufferSize,
            outputBuffer);
        Errors.ThrowOnErrorCode(hr);

        return outputBuffer;
    }

    public byte[] Decrypt(byte[] cryptoText)
    {
        CheckDisposed();

        ArgumentNullException.ThrowIfNull(cryptoText);

        // validation of the proper size of the cryptoText is done by the unmanaged libraries 

        if (!CanDecrypt) throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);

        // first get the size
        uint outputBufferSize = 0;
        byte[] outputBuffer = null;
        int hr;

#if DEBUG
        hr = SafeNativeMethods.DRMDecrypt(
            DecryptorHandle,
            0,
            (uint)cryptoText.Length,
            cryptoText,
            ref outputBufferSize,
            null);
        Errors.ThrowOnErrorCode(hr);

        // We do not expect Decryption changing the size of the buffer; otherwise it will break 
        // basic assumptions behind the encrypted compound file envelope format
        Invariant.Assert(outputBufferSize == cryptoText.Length);
#else
        outputBufferSize = (uint)cryptoText.Length;
#endif

        outputBuffer = new byte[outputBufferSize];

        // THis will decrypt content
        hr = SafeNativeMethods.DRMDecrypt(
            DecryptorHandle,
            0,
            (uint)cryptoText.Length,
            cryptoText,
            ref outputBufferSize,
            outputBuffer);

        Errors.ThrowOnErrorCode(hr);
        return outputBuffer;
    }


    protected virtual void Dispose(bool disposing)
    {
        // close bound license handle which is a DRMHANDLE 
        // Encryptor and Decryptor handles as well
        try
        {
            if (disposing)
            {
                if (_decryptorHandle != null && !_decryptorHandle.IsInvalid)
                    _decryptorHandle.Close();

                if (_encryptorHandle != null && !_encryptorHandle.IsInvalid)
                    _encryptorHandle.Close();

                if (_boundLicenseOwnerViewRightsHandle != null && !_boundLicenseOwnerViewRightsHandle.IsInvalid)
                    _boundLicenseOwnerViewRightsHandle.Close();

                // dispose collection of the bound licenses that we have 
                if (_boundLicenseHandleList != null)
                    foreach (var boundLicenseHandle in _boundLicenseHandleList)
                        if (boundLicenseHandle != null && !boundLicenseHandle.IsInvalid)
                            boundLicenseHandle.Close();
            }
        }
        finally
        {
            _disposed = true;
            _boundLicenseHandleList = null;
            _boundLicenseOwnerViewRightsHandle = null;
            _decryptorHandle = null;
            _encryptorHandle = null;
        }
    }


    internal UnsignedPublishLicense DecryptPublishLicense(string serializedPublishLicense)
    {
        Invariant.Assert(serializedPublishLicense != null);

        if (BoundLicenseOwnerViewRightsHandle == null || BoundLicenseOwnerViewRightsHandle.IsInvalid)
            throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);

        return new UnsignedPublishLicense(BoundLicenseOwnerViewRightsHandle, serializedPublishLicense);
    }


    private void CheckDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(null, SR.CryptoProviderDisposed);
    }


    private int QueryBlockSize()
    {
        uint attributeSize = 0;
        byte[] dataBuffer = null;


        var hr = SafeNativeMethods.DRMGetInfo(DecryptorHandle,
            NativeConstants.QUERY_BLOCKSIZE,
            out var encodingType,
            ref attributeSize,
            null);
        Errors.ThrowOnErrorCode(hr);

        // it must return 4 bytes for block size 
        Invariant.Assert(attributeSize == 4);

        dataBuffer = new byte[(int)attributeSize]; // this cast is safe based on the Invariant.Assert above.

        hr = SafeNativeMethods.DRMGetInfo(DecryptorHandle,
            NativeConstants.QUERY_BLOCKSIZE,
            out encodingType,
            ref attributeSize,
            dataBuffer);
        Errors.ThrowOnErrorCode(hr);

        return BitConverter.ToInt32(dataBuffer, 0);
    }
}