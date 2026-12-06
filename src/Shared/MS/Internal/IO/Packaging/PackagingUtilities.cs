// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//
//
//
//

using System.IO;
using System.IO.IsolatedStorage;
using System.Text;
using System.Xml;

namespace MS.Internal.IO.Packaging;

internal static class PackagingUtilities
{
    internal const string ContainerFileExtension = "xps";
    internal const string XamlFileExtension = "xaml";
    private const string XmlNamespace = "xmlns";
    private const string _encodingAttribute = "encoding";

    private const string _profileListKeyName = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList";
    private const string _fullProfileListKeyName = @"HKEY_LOCAL_MACHINE\" + _profileListKeyName;

    internal static readonly string RelationshipNamespaceUri =
        "http://schemas.openxmlformats.org/package/2006/relationships";

    internal static readonly ContentType RelationshipPartContentType
        = new("application/vnd.openxmlformats-package.relationships+xml");

    private static ReliableIsolatedStorageFileFolder _defaultFile;
    private static readonly string _webNameUTF8 = Encoding.UTF8.WebName.ToUpperInvariant();
    private static readonly string _webNameUnicode = Encoding.Unicode.WebName.ToUpperInvariant();

    internal static object IsoStoreSyncRoot { get; } = new();

    internal static object IsolatedStorageFileLock { get; } = new();


    internal static void PerformInitailReadAndVerifyEncoding(XmlTextReader reader)
    {
        Invariant.Assert(reader != null && reader.ReadState == ReadState.Initial);

        //If the first node is XmlDeclaration we check to see if the encoding attribute is present
        if (reader.Read() && reader.NodeType == XmlNodeType.XmlDeclaration && reader.Depth == 0)
        {
            string encoding;
            encoding = reader.GetAttribute(_encodingAttribute);

            if (encoding != null && encoding.Length > 0)
            {
                encoding = encoding.ToUpperInvariant();

                //If a non-empty encoding attribute is present [for example - <?xml version="1.0" encoding="utf-8" ?>]
                //we check to see if the value is either "utf-8" or utf-16. Only these two values are supported
                //Note: For Byte order markings that require additional information to be specified in
                //the encoding attribute in XmlDeclaration have already been ruled out by this check as we allow for
                //only two valid values.
                if (string.Equals(encoding, _webNameUTF8, StringComparison.Ordinal)
                    || string.Equals(encoding, _webNameUnicode, StringComparison.Ordinal))
                    return;
                //if the encoding attribute has any other value we throw an exception
                throw new FileFormatException(SR.EncodingNotSupported);
            }
        }

        //if the XmlDeclaration is not present, or encoding attribute is not present, we
        //base our decision on byte order marking. reader.Encoding will take that into account
        //and return the correct value.
        //Note: For Byte order markings that require additional information to be specified in
        //the encoding attribute in XmlDeclaration have already been ruled out by the check above.
        //Note: If not encoding attribute is present or no byte order marking is present the
        //encoding default to UTF8
        if (reader.Encoding is not (UnicodeEncoding or UTF8Encoding))
            throw new FileFormatException(SR.EncodingNotSupported);
    }

    internal static void VerifyStreamReadArgs(Stream s, byte[] buffer, int offset, int count)
    {
        if (!s.CanRead)
            throw new NotSupportedException(SR.ReadNotSupported);

        ArgumentNullException.ThrowIfNull(buffer);

        if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), SR.OffsetNegative);

        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), SR.ReadCountNegative);

        checked // catch any integer overflows
        {
            if (offset + count > buffer.Length) throw new ArgumentException(SR.ReadBufferTooSmall, nameof(buffer));
        }
    }

    internal static void VerifyStreamWriteArgs(Stream s, byte[] buffer, int offset, int count)
    {
        if (!s.CanWrite)
            throw new NotSupportedException(SR.WriteNotSupported);

        ArgumentNullException.ThrowIfNull(buffer);

        if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), SR.OffsetNegative);

        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), SR.WriteCountNegative);

        checked
        {
            if (offset + count > buffer.Length)
                throw new ArgumentException(SR.WriteBufferTooSmall, nameof(buffer));
        }
    }

    internal static int ReliableRead(Stream stream, byte[] buffer, int offset, int count)
    {
        return ReliableRead(stream, buffer, offset, count, count);
    }

    internal static int ReliableRead(Stream stream, byte[] buffer, int offset, int requestedCount, int requiredCount)
    {
        Invariant.Assert(stream != null);
        Invariant.Assert(buffer != null);
        Invariant.Assert(buffer.Length > 0);
        Invariant.Assert(offset >= 0);
        Invariant.Assert(requestedCount >= 0);
        Invariant.Assert(requiredCount >= 0);
        Invariant.Assert(checked(offset + requestedCount <= buffer.Length));
        Invariant.Assert(requiredCount <= requestedCount);

        // let's read the whole block into our buffer
        var totalBytesRead = 0;
        while (totalBytesRead < requiredCount)
        {
            var bytesRead = stream.Read(buffer,
                offset + totalBytesRead,
                requestedCount - totalBytesRead);
            if (bytesRead == 0) break;
            totalBytesRead += bytesRead;
        }

        return totalBytesRead;
    }

    internal static int ReliableRead(BinaryReader reader, byte[] buffer, int offset, int count)
    {
        return ReliableRead(reader, buffer, offset, count, count);
    }

    internal static int ReliableRead(BinaryReader reader, byte[] buffer, int offset, int requestedCount,
        int requiredCount)
    {
        Invariant.Assert(reader != null);
        Invariant.Assert(buffer != null);
        Invariant.Assert(buffer.Length > 0);
        Invariant.Assert(offset >= 0);
        Invariant.Assert(requestedCount >= 0);
        Invariant.Assert(requiredCount >= 0);
        Invariant.Assert(checked(offset + requestedCount <= buffer.Length));
        Invariant.Assert(requiredCount <= requestedCount);

        // let's read the whole block into our buffer
        var totalBytesRead = 0;
        while (totalBytesRead < requiredCount)
        {
            var bytesRead = reader.Read(buffer,
                offset + totalBytesRead,
                requestedCount - totalBytesRead);
            if (bytesRead == 0) break;
            totalBytesRead += bytesRead;
        }

        return totalBytesRead;
    }

    internal static long CopyStream(Stream sourceStream, Stream targetStream, long bytesToCopy, int bufferSize)
    {
        Invariant.Assert(sourceStream != null);
        Invariant.Assert(targetStream != null);
        Invariant.Assert(bytesToCopy >= 0);
        Invariant.Assert(bufferSize > 0);

        var buffer = new byte[bufferSize];

        // let's read the whole block into our buffer
        var bytesLeftToCopy = bytesToCopy;
        while (bytesLeftToCopy > 0)
        {
            var bytesRead = sourceStream.Read(buffer, 0, (int)Math.Min(bytesLeftToCopy, bufferSize));
            if (bytesRead == 0)
            {
                targetStream.Flush();
                return bytesToCopy - bytesLeftToCopy;
            }

            targetStream.Write(buffer, 0, bytesRead);
            bytesLeftToCopy -= bytesRead;
        }

        // It must not be negative
        Debug.Assert(bytesLeftToCopy == 0);

        targetStream.Flush();
        return bytesToCopy;
    }


    internal static Stream CreateUserScopedIsolatedStorageFileStreamWithRandomName(int retryCount, out string fileName)
    {
        // negative is illegal and place an upper limit of 100
        ArgumentOutOfRangeException.ThrowIfNegative(retryCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(retryCount, 100);

        Stream s = null;
        fileName = null;

        // GetRandomFileName returns a very random name, but collisions are still possible so we
        // retry if we encounter one.
        while (true)
            try
            {
                // This function returns a highly-random name in 8.3 format.
                fileName = Path.GetRandomFileName();

                lock (IsoStoreSyncRoot)
                {
                    lock (IsolatedStorageFileLock)
                    {
                        s = GetDefaultIsolatedStorageFile().GetStream(fileName);
                    }
                }

                // if we get to here we have a success condition so we can safely exit
                break;
            }
            catch (IOException)
            {
                // assume it is a name collision and ignore if we have not exhausted our retry count
                if (--retryCount < 0)
                    throw;
            }

        return s;
    }

    internal static void CalculateOverlap(long block1Offset, long block1Size,
        long block2Offset, long block2Size,
        out long overlapBlockOffset, out long overlapBlockSize)
    {
        checked
        {
            overlapBlockOffset = Math.Max(block1Offset, block2Offset);
            overlapBlockSize = Math.Min(block1Offset + block1Size, block2Offset + block2Size) - overlapBlockOffset;

            if (overlapBlockSize <= 0) overlapBlockSize = 0;
        }
    }

    internal static int GetNonXmlnsAttributeCount(XmlReader reader)
    {
        Debug.Assert(reader != null, "xmlReader should not be null");
        Debug.Assert(reader.NodeType == XmlNodeType.Element, "XmlReader should be positioned at an Element");

        var readerCount = 0;

        //If true, reader moves to the attribute
        //If false, there are no more attributes (or none)
        //and in that case the position of the reader is unchanged.
        //First time through, since the reader will be positioned at an Element,
        //MoveToNextAttribute is the same as MoveToFirstAttribute.
        while (reader.MoveToNextAttribute())
            if (!string.Equals(reader.Name, XmlNamespace, StringComparison.Ordinal) &&
                !string.Equals(reader.Prefix, XmlNamespace, StringComparison.Ordinal))
                readerCount++;

        //re-position the reader to the element
        reader.MoveToElement();

        return readerCount;
    }


    private static void DeleteIsolatedStorageFile(string fileName)
    {
        lock (IsoStoreSyncRoot)
        {
            lock (IsolatedStorageFileLock)
            {
                try
                {
                    GetDefaultIsolatedStorageFile().IsoFile.DeleteFile(fileName);
                }
                catch (IsolatedStorageException)
                {
                    // if IsolatedStorage can't delete the file, just abandon it.
                    // This can happen when two different processes run the
                    // same app.
                }
            }
        }
    }


    private static ReliableIsolatedStorageFileFolder GetDefaultIsolatedStorageFile()
    {
        // Cache and re-use the same object for multiple requests - resurrect if disposed
        if (_defaultFile == null || _defaultFile.IsDisposed()) _defaultFile = new ReliableIsolatedStorageFileFolder();

        return _defaultFile;
    }


    private static bool UserHasProfile()
    {
#if WPF_XPLAT
        return true;
#else
        bool userHasProfile = false;
        RegistryKey userProfileKey = null;
        try
        {
            // inspect registry and look for user profile via SID
            string userSid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            userProfileKey = Registry.LocalMachine.OpenSubKey(_profileListKeyName + @"\" + userSid);
            userHasProfile = userProfileKey != null;
        }
        finally
        {
            userProfileKey?.Close();
        }

        return userHasProfile;
#endif
    }


    private class SafeIsolatedStorageFileStream : IsolatedStorageFileStream
    {
        private bool _disposed;
        private ReliableIsolatedStorageFileFolder _folder;

        private string _path;

        internal SafeIsolatedStorageFileStream(
            string path, FileMode mode, FileAccess access,
            FileShare share, ReliableIsolatedStorageFileFolder folder)
            : base(path, mode, access, share, folder.IsoFile)
        {
            ArgumentNullException.ThrowIfNull(path);

            _path = path;
            _folder = folder;
            _folder.AddRef();
        }

        protected override void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // Non-standard pattern - call base.Dispose() first.
                    // This is required because the base class is a stream and we cannot
                    // delete the underlying file storage before it has a chance to close
                    // and release it.
                    base.Dispose(disposing);

                    if (_path != null)
                    {
                        DeleteIsolatedStorageFile(_path);
                        _path = null;
                    }

                    //Decrement the count of files
                    _folder.DecRef();
                    _folder = null;
                    GC.SuppressFinalize(this);
                }

                _disposed = true;
            }
        }
    }


    private class ReliableIsolatedStorageFileFolder : IDisposable
    {
        private static IsolatedStorageFile _file;
        private static bool _userHasProfile;
        private bool _disposed;
        private int _refCount; // number of outstanding "streams"

        internal ReliableIsolatedStorageFileFolder()
        {
            _userHasProfile = UserHasProfile();
            _file = GetCurrentStore();
        }

        internal IsolatedStorageFile IsoFile
        {
            get
            {
                CheckDisposed();
                return _file;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }

        internal void AddRef()
        {
            lock (IsoStoreSyncRoot)
            {
                CheckDisposed();
                checked
                {
                    ++_refCount;
                }
            }
        }

        internal void DecRef()
        {
            lock (IsoStoreSyncRoot)
            {
                CheckDisposed();
                checked
                {
                    --_refCount;
                }

                if (_refCount <= 0) Dispose();
            }
        }

        internal bool IsDisposed()
        {
            return _disposed;
        }

        internal Stream GetStream(string fileName)
        {
            CheckDisposed();

            // This constructor uses a scope that isolates by AppDomain and User
            // We cannot include Assembly scope because it prevents sharing between Base and Core dll's
            return new SafeIsolatedStorageFileStream(
                fileName, FileMode.Create, FileAccess.ReadWrite, FileShare.None,
                this);
        }

        protected virtual void Dispose(bool disposing)
        {
            try
            {
                // only lock if we are disposing
                if (disposing)
                {
                    lock (IsoStoreSyncRoot)
                    {
                        // update state before calling ISF.Remove, in case it
                        // throws an exception
                        var file = _file;
                        _file = null;
                        GC.SuppressFinalize(this);

                        if (!_disposed)
                        {
                            _disposed = true;
                            using (file)
                            {
                                lock (IsolatedStorageFileLock)
                                {
                                    file.Remove();
                                }
                            }
                        }
                    }
                }
                else
                {
                    // We cannot rely on other managed objects in our finalizer
                    // so we allocate a fresh object to help us delete our temp folder.
                    using var file = GetCurrentStore();
                    file.Remove();
                }
            }
            catch (IsolatedStorageException)
            {
                // IsolatedStorageException can be thrown if the files that are being deleted, are
                // currently in use. These files will not get cleaned up.
            }
        }

        // Note:  For workaround, nothing is needed here;
        // Of the 6 convenience methods around ISF.GetStore, only
        // GetUserStoreForApplication uses the problematic locking.
        private IsolatedStorageFile GetCurrentStore()
        {
            if (_userHasProfile) return IsolatedStorageFile.GetUserStoreForDomain();

            return IsolatedStorageFile.GetMachineStoreForDomain();
        }

        ~ReliableIsolatedStorageFileFolder()
        {
            Dispose(false);
        }

        private void CheckDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, typeof(ReliableIsolatedStorageFileFolder));
        }
    }
}