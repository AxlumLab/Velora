// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: The FontSource class.
//
//

using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using MS.Internal.AppModel;
using MS.Internal.IO.Packaging;
using MS.Internal.Text.TextInterface;

namespace MS.Internal.FontCache;

internal class FontSourceFactory : IFontSourceFactory
{
    public IFontSource Create(string uriString)
    {
        return new FontSource(new Uri(uriString));
    }
}

internal class FontSource : IFontSource
{
    private const int MaximumCacheItems = 10;
    private const string ObfuscatedContentType = "application/vnd.ms-package.obfuscated-opentype";

    private static readonly SizeLimitedCache<Uri, byte[]> s_resourceCache = new(MaximumCacheItems);


    private bool _isInternalCompositeFont;

    // Captured at construction time so deferred font loads (e.g. during
    // rendering/printing) can still enforce same-package containment
    // after the ambient XpsLoadingContext has been restored.
    private Uri _xpsPackageOrigin;


    public FontSource(Uri fontUri)
    {
        Initialize(fontUri, false, false);
    }

    public FontSource(Uri fontUri, bool isComposite)
    {
        Initialize(fontUri, isComposite, false);
    }

    public FontSource(Uri fontUri, bool isComposite, bool isInternalCompositeFont)
    {
        Initialize(fontUri, isComposite, isInternalCompositeFont);
    }


    public bool IsFile => !_isInternalCompositeFont && Uri.IsFile;

    public bool IsAppSpecific => Util.IsAppSpecificUri(Uri);

    public bool IsComposite { get; private set; }


    public Uri Uri { get; private set; }

    public DateTime GetLastWriteTimeUtc()
    {
        if (IsFile) return Directory.GetLastWriteTimeUtc(Uri.LocalPath);

        // Any special value will do here.
        return DateTime.MaxValue;
    }

    public UnmanagedMemoryStream GetUnmanagedStream()
    {
        if (IsFile)
        {
            FileMapping fileMapping = new();

            fileMapping.OpenFile(Uri.LocalPath);
            return fileMapping;
        }

        byte[] bits;

        // Try our cache first.
        lock (s_resourceCache)
        {
            bits = s_resourceCache.Get(Uri);
        }

        if (bits == null)
        {
            Stream fontStream;

            if (_isInternalCompositeFont)
            {
                // We should read this font from our framework resources
                fontStream = GetCompositeFontResourceStream();
            }
            else
            {
                // Security: When loading XPS content, block font URIs that escape
                // the current package to prevent SSRF. Uses stored origin to
                // handle deferred loading after XPS parse context has ended.
                if (!Uri.IsFile && !XpsLoadingContext.IsUriAllowedAgainstPackage(_xpsPackageOrigin, Uri))
                    throw new FileFormatException(SR.Resource_XpsPackageBoundaryViolation);

                var response = WpfWebRequestHelper.CreateRequestAndGetResponse(Uri);
                fontStream = response.GetResponseStream();
                if (string.Equals(response.ContentType, ObfuscatedContentType, StringComparison.Ordinal))
                    // The third parameter makes sure the original stream is closed
                    // when the deobfuscating stream is disposed.
                    fontStream = new DeobfuscatingStream(fontStream, Uri, false);
            }

            // We don't want any memory leaks
            // TODO: Remove FinalizableUnmanagedStream once FontFileStream is migrated from C++/CLI.
            if (fontStream is UnmanagedMemoryStream unmanagedMemoryStream)
                return new FinalizableUnmanagedStream(unmanagedMemoryStream);

            // Convert the DeobfuscatingStream to byte[]; add it to our cache, dispose it
            bits = StreamToByteArray(fontStream);
            lock (s_resourceCache)
            {
                s_resourceCache.Add(Uri, bits, false);
            }

            fontStream.Close();
        }

        return ByteArrayToUnmanagedStream(bits);
    }

    public void TestFileOpenable()
    {
        if (IsFile)
        {
            FileMapping fileMapping = new();

            fileMapping.OpenFile(Uri.LocalPath);
            fileMapping.Close();
        }
    }

    private void Initialize(Uri fontUri, bool isComposite, bool isInternalCompositeFont)
    {
        Uri = fontUri;
        IsComposite = isComposite;
        _isInternalCompositeFont = isInternalCompositeFont;
        _xpsPackageOrigin = XpsLoadingContext.ActivePackageUri;
        Invariant.Assert(_isInternalCompositeFont || Uri.IsAbsoluteUri);
        Debug.Assert(_isInternalCompositeFont || string.IsNullOrEmpty(Uri.Fragment));
    }

    public string GetUriString()
    {
        return Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
    }

    public string ToStringUpperInvariant()
    {
        return GetUriString().ToUpperInvariant();
    }

    public override int GetHashCode()
    {
        return HashFn.HashString(ToStringUpperInvariant(), 0);
    }

    internal long SkipLastWriteTime()
    {
        // clients may choose to use this temporary method because GetLastWriteTime call
        // results in touching the file system
        // we need to resurrect this code when we come up with a complete solution
        // for updating fonts on the fly
        return -1; // any non-zero value will do here
    }

    public Stream GetStream()
    {
        if (IsFile)
        {
            FileMapping fileMapping = new();

            fileMapping.OpenFile(Uri.LocalPath);
            return fileMapping;
        }

        byte[] bits;

        // Try our cache first.
        lock (s_resourceCache)
        {
            bits = s_resourceCache.Get(Uri);
        }

        if (bits != null)
            return new MemoryStream(bits);

        Stream fontStream;

        if (_isInternalCompositeFont)
        {
            // We should read this font from our framework resources
            fontStream = GetCompositeFontResourceStream();
        }
        else
        {
            // Security: When loading XPS content, block font URIs that escape
            // the current package to prevent SSRF. Uses stored origin to
            // handle deferred loading after XPS parse context has ended.
            if (!XpsLoadingContext.IsUriAllowedAgainstPackage(_xpsPackageOrigin, Uri))
                throw new FileFormatException(SR.Resource_XpsPackageBoundaryViolation);

            var request = PackWebRequestFactory.CreateWebRequest(Uri);

            // Apply the same default-credentials zone policy that
            // WpfWebRequestHelper.CreateRequest enforces. This code path
            // uses PackWebRequestFactory (needed for pack:// URIs) and
            // therefore bypasses the central WpfWebRequestHelper chokepoint.
            // Without this gate, a font URI referencing an Internet-zone
            // host could cause default credentials to be sent
            // unintentionally.
            if (request is HttpWebRequest httpFontRequest
                && !CoreAppContextSwitches.DoNotApplyZoneCheckForDefaultCredentials)
                if (DefaultCredentialsZonePolicy.ShouldSendDefaultCredentials(Uri))
                    httpFontRequest.UseDefaultCredentials = true;

            // else: Internet/Untrusted zone — no default credentials attached.
            var response = request.GetResponse();

            fontStream = response.GetResponseStream();
            if (string.Equals(response.ContentType, ObfuscatedContentType, StringComparison.Ordinal))
                // The third parameter makes sure the original stream is closed
                // when the deobfuscating stream is disposed.
                fontStream = new DeobfuscatingStream(fontStream, Uri, false);
        }

        return fontStream;
    }


    private static UnmanagedMemoryStream ByteArrayToUnmanagedStream(byte[] bits)
    {
        return new PinnedByteArrayStream(bits);
    }

    private static byte[] StreamToByteArray(Stream fontStream)
    {
        byte[] memoryFont;

        if (fontStream.CanSeek)
        {
            checked
            {
                memoryFont = new byte[(int)fontStream.Length];
                PackagingUtilities.ReliableRead(fontStream, memoryFont, 0, (int)fontStream.Length);
            }
        }
        else
        {
            // this is inefficient, but works for now
            // we need to spend more time to implement a more performant
            // version of this code
            // ideally this should be a part of loader functionality

            // Initial file read buffer size is set to 1MB.
            var fileReadBufferSize = 1024 * 1024;
            var fileReadBuffer = new byte[fileReadBufferSize];

            // Actual number of bytes read from the file.
            var memoryFontSize = 0;

            for (;;)
            {
                var availableBytes = fileReadBufferSize - memoryFontSize;
                if (availableBytes < fileReadBufferSize / 3)
                {
                    // grow the fileReadBuffer
                    fileReadBufferSize *= 2;
                    var newBuffer = new byte[fileReadBufferSize];
                    Array.Copy(fileReadBuffer, newBuffer, memoryFontSize);
                    fileReadBuffer = newBuffer;
                    availableBytes = fileReadBufferSize - memoryFontSize;
                }

                var numberOfBytesRead = fontStream.Read(fileReadBuffer, memoryFontSize, availableBytes);
                if (numberOfBytesRead == 0)
                    break;

                memoryFontSize += numberOfBytesRead;
            }

            // Actual number of bytes read from the file is less or equal to the file read buffer size.
            Debug.Assert(memoryFontSize <= fileReadBufferSize);

            if (memoryFontSize == fileReadBufferSize)
            {
                memoryFont = fileReadBuffer;
            }
            else
            {
                // Trim the array if needed to that it contains the right length.
                memoryFont = new byte[memoryFontSize];
                Array.Copy(fileReadBuffer, memoryFont, memoryFontSize);
            }
        }

        return memoryFont;
    }

    private Stream GetCompositeFontResourceStream()
    {
        var fontFilename = Uri.OriginalString[(Uri.OriginalString.LastIndexOf('/') + 1)..].ToLowerInvariant();

        var fontResourceAssembly = Assembly.GetExecutingAssembly();
#if WPF_XPLAT
        var manifestStream = fontResourceAssembly.GetManifestResourceStream($"fonts/{fontFilename}");
        if (manifestStream != null) return manifestStream;
#endif
        ResourceManager rm = new($"{ReflectionUtils.GetAssemblyPartialName(fontResourceAssembly)}.g",
            fontResourceAssembly);

        return rm.GetStream($"fonts/{fontFilename}");
    }


    // TODO: Remove this once FontFileStream is migrated from C++/CLI.
    private sealed class FinalizableUnmanagedStream : UnmanagedMemoryStream
    {
        private readonly UnmanagedMemoryStream _unmanaged;

        internal unsafe FinalizableUnmanagedStream(UnmanagedMemoryStream unmanagedStream)
        {
            _unmanaged = unmanagedStream;
            Initialize(_unmanaged.PositionPointer, _unmanaged.Length, _unmanaged.Length, FileAccess.Read);
        }

        ~FinalizableUnmanagedStream()
        {
            _unmanaged.Dispose();
        }
    }

    private class PinnedByteArrayStream : UnmanagedMemoryStream
    {
        private GCHandle _memoryHandle;

        internal PinnedByteArrayStream(byte[] bits)
        {
            _memoryHandle = GCHandle.Alloc(bits, GCHandleType.Pinned);

            unsafe
            {
                Initialize(
                    (byte*)_memoryHandle.AddrOfPinnedObject(),
                    bits.Length,
                    bits.Length,
                    FileAccess.Read
                );
            }
        }

        ~PinnedByteArrayStream()
        {
            Dispose(false);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            Debug.Assert(_memoryHandle.IsAllocated);
            _memoryHandle.Free();
        }
    }
}