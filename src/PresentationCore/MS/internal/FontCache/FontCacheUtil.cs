// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Miscellaneous utility functions for font handling code.
//

using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using System.Windows.Navigation;
using Microsoft.Win32.SafeHandles;
using MS.Win32;
// for XmlLanguage

namespace MS.Internal.FontCache;

internal unsafe struct CheckedPointer
{
    internal unsafe CheckedPointer(void* pointer, int size)
    {
        _pointer = pointer;
        Size = size;
    }

    internal CheckedPointer(UnmanagedMemoryStream stream)
    {
        Debug.Assert(stream.Position == 0);
        unsafe
        {
            _pointer = stream.PositionPointer;
        }

        var length = stream.Length;
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, int.MaxValue);

        Size = (int)length;
    }

    internal bool IsNull
    {
        get
        {
            unsafe
            {
                return _pointer == null;
            }
        }
    }

    internal int Size { get; private set; }

    internal byte[] ToArray()
    {
        var b = new byte[Size];
        unsafe
        {
            if (_pointer == null)
                throw new ArgumentOutOfRangeException();

            Marshal.Copy((IntPtr)_pointer, b, 0, Size);
        }

        return b;
    }

    internal void CopyTo(CheckedPointer dest)
    {
        unsafe
        {
            if (_pointer == null)
                throw new ArgumentOutOfRangeException();

            var s = (byte*)_pointer;
            var d = (byte*)dest.Probe(0, Size);
            for (var i = 0; i < Size; ++i) d[i] = s[i];
        }
    }

    // Returns the offset of the given pointer within this mapping,
    // with a bounds check.  The returned offset may be equal to the size,
    // but not greater. Throws ArgumentOutOfRangeException if pointer
    // is not within the bounds of the mapping.
    internal unsafe int OffsetOf(void* pointer)
    {
        var offset = (byte*)pointer - (byte*)_pointer;
        if (offset < 0 || offset > Size || _pointer == null || pointer == null)
            throw new ArgumentOutOfRangeException();
        return (int)offset; //no truncation possible since _size is an int
    }

    // Returns the offset of the given pointer within this mapping,
    // with a bounds check.  The returned offset may be equal to the size,
    // but not greater. Throws ArgumentOutOfRangeException if pointer
    // is not within the bounds of the mapping.
    internal int OffsetOf(CheckedPointer pointer)
    {
        unsafe
        {
            return OffsetOf(pointer._pointer);
        }
    }

    public static CheckedPointer operator +(CheckedPointer rhs, int offset)
    {
        // In future I'll just use checked context. That'll require modifying callers to expect integer overflow exceptions.
        unsafe
        {
            if (offset < 0 || offset > rhs.Size || rhs._pointer == null)
                throw new ArgumentOutOfRangeException();
            rhs._pointer = (byte*)rhs._pointer + offset;
        }

        rhs.Size -= offset;
        return rhs;
    }

    internal unsafe void* Probe(int offset, int length)
    {
        if (_pointer == null || offset < 0 || offset > Size || offset + length > Size || offset + length < 0)
            throw new ArgumentOutOfRangeException();
        return (byte*)_pointer + offset;
    }

    internal CheckedPointer CheckedProbe(int offset, int length)
    {
        unsafe
        {
            if (_pointer == null || offset < 0 || offset > Size || offset + length > Size || offset + length < 0)
                throw new ArgumentOutOfRangeException();

            return new CheckedPointer((byte*)_pointer + offset, length);
        }
    }

    internal void SetSize(int newSize)
    {
        Size = newSize;
    }

    internal bool PointerEquals(CheckedPointer pointer)
    {
        unsafe
        {
            return _pointer == pointer._pointer;
        }
    }

    internal void WriteBool(bool value)
    {
        unsafe
        {
            *(bool*)Probe(0, sizeof(bool)) = value;
        }
    }

    internal bool ReadBool()
    {
        unsafe
        {
            return *(bool*)Probe(0, sizeof(bool));
        }
    }

    private void* _pointer;
}

internal static class HashFn
{
    // Small prime number used as a multiplier in the supplied hash functions
    private const int HASH_MULTIPLIER = 101;

    internal static int HashMultiply(int hash)
    {
        return hash * HASH_MULTIPLIER;
    }

    internal static int HashScramble(int hash)
    {
        // Here are 10 primes slightly greater than 10^9
        //  1000000007, 1000000009, 1000000021, 1000000033, 1000000087,
        //  1000000093, 1000000097, 1000000103, 1000000123, 1000000181.

        // default value for "scrambling constant"
        const int RANDOM_CONSTANT = 314159269;
        // large prime number, also used for scrambling
        const uint RANDOM_PRIME = 1000000007;

        // we must cast to uint and back to int to correspond to current C++ behavior for operator%
        // since we have a matching hash function in native code
        var a = (uint)(RANDOM_CONSTANT * hash);
        var b = (int)(a % RANDOM_PRIME);
        return b;
    }

    internal static unsafe int HashMemory(void* pv, int numBytes, int hash)
    {
        var pb = (byte*)pv;

        while (numBytes-- > 0)
        {
            hash = HashMultiply(hash) + *pb;
            ++pb;
        }

        return hash;
    }

    internal static int HashString(string s, int hash)
    {
        foreach (var c in s) hash = HashMultiply(hash) + c;
        return hash;
    }
}

internal static class Util
{
    internal const int nullOffset = -1;

    internal const UriComponents UriWithoutFragment = UriComponents.AbsoluteUri & ~UriComponents.Fragment;

    private const string WinDir = "windir";
    private const string EmptyFontFamilyReference = "#";
    private const string EmptyCanonicalName = "";

    private static readonly string[] SupportedExtensions =
    [
        // .COMPOSITEFONT must remain the first entry in this array
        // because IsSupportedFontExtension and IsCompositeFont relies on this.
        ".COMPOSITEFONT",
        ".OTF",
        ".TTC",
        ".TTF",
        ".TTE"
    ];


    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

    private static readonly object _dpiLock = new();
    private static int _dpi;
    private static bool _dpiInitialized;


    static Util()
    {
#if WPF_XPLAT
        WindowsFontsLocalPath = OperatingSystem.IsWindows()
            ? (Environment.GetEnvironmentVariable(WinDir) + @"\Fonts\").ToUpperInvariant()
            : "/USR/SHARE/FONTS/";

        var uriPath = OperatingSystem.IsWindows() ? WindowsFontsLocalPath : "/usr/share/fonts/";
        WindowsFontsUriObject = new Uri(uriPath, UriKind.Absolute);
        WindowsFontsUriString = WindowsFontsUriObject.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
#else
        string s = Environment.GetEnvironmentVariable(WinDir) + @"\Fonts\";

        _windowsFontsLocalPath = s.ToUpperInvariant();

        _windowsFontsUriObject = new Uri(_windowsFontsLocalPath, UriKind.Absolute);

        // Characters that have reserved meanings (e.g., '%', '#', '/', etc.) remain escaped in the
        // string, but all others are not escaped.
        _windowsFontsUriString =
 _windowsFontsUriObject.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
#endif
    }

    internal static string CompositeFontExtension => SupportedExtensions[0];

    internal static string WindowsFontsLocalPath { get; }

    internal static float PixelsPerDip => (float)Dpi / 96;

    internal static int Dpi
    {
        get
        {
            if (!_dpiInitialized)
                lock (_dpiLock)
                {
                    if (!_dpiInitialized)
                    {
#if WPF_XPLAT
                        _dpi = 96;
                        _dpiInitialized = true;
#else
                        HandleRef desktopWnd = new HandleRef(null, IntPtr.Zero);

 // Win32Exception will get the Win32 error code so we don't have to
                        IntPtr dc = MS.Win32.UnsafeNativeMethods.GetDC(desktopWnd);

 // Detecting error case from unmanaged call, required by PREsharp to throw a Win32Exception
                        if (dc == IntPtr.Zero)
                        {
                            throw new Win32Exception();
                        }

                        try
                        {
                            _dpi =
 MS.Win32.UnsafeNativeMethods.GetDeviceCaps(new HandleRef(null, dc), NativeMethods.LOGPIXELSY);
                            _dpiInitialized = true;
                        }
                        finally
                        {
                            MS.Win32.UnsafeNativeMethods.ReleaseDC(desktopWnd, new HandleRef(null, dc));
                        }
#endif
                    }
                }

            return _dpi;
        }
    }

    internal static Uri WindowsFontsUriObject { get; }

    internal static string WindowsFontsUriString { get; }


    internal static bool IsReferenceToWindowsFonts(string s)
    {
        // Empty location always refers to Windows Fonts.
        if (string.IsNullOrEmpty(s) || s[0] == '#')
            return true;

        // Get the length of the location part.
        var length = s.IndexOf('#');
        if (length < 0)
            length = s.Length;

        // Check for invalid file name characters in the location. These include reserved path
        // characters ('/', '\\', ':'), wildcards ('?', '*'), control characters, etc.
        if (s.IndexOfAny(InvalidFileNameChars, 0, length) >= 0)
            return false;

        // A font family reference is a URI reference and may contain escaped characters. We need
        // to check their unescaped values to protect against cases like this:
        //   1. Create canonical name by concatenating "file:///c:/windows/Fonts/" + "foo%2fbar.ttf#Arial"
        //   2. Later we create a Uri from the canonical name and pass to FontSource class
        //   3. FontSource gets Uri.LocalPath which returns "c:\windows\Fonts\foo\bar.ttf"
        //   4. Doh!
        for (var i = s.IndexOf('%', 0, length); i >= 0; i = s.IndexOf('%', i, length - i))
        {
            // Get the unescaped character; this always advances i by at least 1.
            var unescapedChar = Uri.HexUnescape(s, ref i);

            // Is it a reserved character?
            if (Array.IndexOf(InvalidFileNameChars, unescapedChar) >= 0)
                return false;
        }

        // Check for special names "." and ".." which represent directories. Also reject
        // variations like "...", ".. ", etc., as none of these are valid file names.
        if (s[0] == '.')
        {
            // Advance past one or more '.'
            var i = 1;
            while (i < length && s[i] == '.')
                ++i;

            // advance past trailing spaces, e.g., ".. #Arial"
            while (i < length && char.IsWhiteSpace(s[i]))
                ++i;

            // return false if the whole location is just repeated '. followed by spaces
            if (i == length)
                return false;
        }

        // If we fall through to here the location part has no reserved or illegal characters.
        // The "file name" could still be a reserved device name like CON, PRN, etc., but since
        // none of these will have a known font extension we won't try to open the device.
        return true;
    }


    internal static bool IsSupportedSchemeForAbsoluteFontFamilyUri(Uri absoluteUri)
    {
        // The only absolute URIs we allow in font family references are "file:" URIs.
        return absoluteUri.IsFile;
    }


    internal static void SplitFontFaceIndex(Uri fontUri, out Uri fontSourceUri, out int faceIndex)
    {
        // extract face index
        var fragment = fontUri.GetComponents(UriComponents.Fragment, UriFormat.SafeUnescaped);
        if (!string.IsNullOrEmpty(fragment))
        {
            if (!int.TryParse(
                    fragment,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out faceIndex
                ))
                throw new ArgumentException(SR.FaceIndexMustBePositiveOrZero, nameof(fontUri));

            // face index was specified in a fragment, we need to strip off fragment from the source Uri
            fontSourceUri = new Uri(fontUri.GetComponents(UriWithoutFragment, UriFormat.SafeUnescaped));
        }
        else
        {
            // simple case, no face index specified
            faceIndex = 0;
            fontSourceUri = fontUri;
        }
    }

    internal static Uri CombineUriWithFaceIndex(string fontUri, int faceIndex)
    {
        if (faceIndex == 0)
            return new Uri(fontUri);

        // the Uri roundtrip is necessary for escaping possible '#' symbols in the folder path,
        // so that they don't conflict with the fragment part.
        var canonicalPathUri = new Uri(fontUri).GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        var faceIndexString = faceIndex.ToString(CultureInfo.InvariantCulture);
        return new Uri(canonicalPathUri + '#' + faceIndexString);
    }

    internal static bool IsSupportedFontExtension(string extension, out bool isComposite)
    {
        for (var i = 0; i < SupportedExtensions.Length; ++i)
        {
            var supportedExtension = SupportedExtensions[i];
            if (string.Equals(extension, supportedExtension, StringComparison.OrdinalIgnoreCase))
            {
                isComposite = i == 0; // First array entry is *.CompositeFont
                return true;
            }
        }

        isComposite = false;
        return false;
    }

    internal static bool IsCompositeFont(string extension)
    {
        return string.Equals(extension, CompositeFontExtension, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsEnumerableFontUriScheme(Uri fontLocation)
    {
        var isEnumerable = false;

        // We only support file:// and pack:// application Uris to reference logical fonts.
        if (fontLocation.IsAbsoluteUri)
        {
            if (fontLocation.IsFile)
            {
                // file scheme is always enumerable
                isEnumerable = true;
            }
            else if (fontLocation.Scheme == PackUriHelper.UriSchemePack)
            {
                // This is just an arbitrary file name which we use to construct a file URI.
                const string fakeFileName = "X";

                // The fontLocation could be a folder-like URI even though the pack scheme does not allow this.
                // We simulate the concept of subfolders for packaged fonts. Before calling any PackUriHelper
                // methods, create a Uri which we know to be a file-like (rather than folder-like) URI.
                if (Uri.TryCreate(fontLocation, fakeFileName, out var fileUri))
                    isEnumerable = BaseUriHelper.IsPackApplicationUri(fileUri);
            }
        }

        return isEnumerable;
    }

    internal static bool IsAppSpecificUri(Uri fontLocation)
    {
        // Only file:// Uris that refer to local drives can be cached across applications.
        // This function filters out some easy options, such as app specific pack:// Uris and
        // UNC paths.
        // Note that we make an assumption here that local drive letters stay the same across user sessions.
        // Also, we rely on session 0 not having access to any of the mapped drives.
        return !fontLocation.IsAbsoluteUri || !fontLocation.IsFile || fontLocation.IsUnc;
    }

    internal static string GetUriExtension(Uri uri)
    {
        var unescapedPath = uri.GetComponents(UriComponents.Path, UriFormat.Unescaped);
        return Path.GetExtension(unescapedPath);
    }

    internal static string GetNormalizedFontFamilyReference(string friendlyName, int startIndex, int length)
    {
        if (friendlyName.IndexOf(',', startIndex, length) < 0)
            // We don't need to unescape any commas.
            return NormalizeFontFamilyReference(friendlyName, startIndex, length);

        // Unescape commas and then convert to normalized form.
        return NormalizeFontFamilyReference(friendlyName.Substring(startIndex, length).Replace(",,", ","));
    }


    private static string NormalizeFontFamilyReference(string fontFamilyReference)
    {
        return NormalizeFontFamilyReference(fontFamilyReference, 0, fontFamilyReference.Length);
    }

    private static string NormalizeFontFamilyReference(string fontFamilyReference, int startIndex, int length)
    {
        if (length == 0)
            return EmptyFontFamilyReference;

        var fragmentIndex = fontFamilyReference.IndexOf('#', startIndex, length);
        if (fragmentIndex < 0)
            // No fragment separator. The entire string is a family name so convert to uppercase
            // and add a fragment separator at the beginning.
            return string.Concat("#", fontFamilyReference.AsSpan(startIndex, length)).ToUpperInvariant();

        if (fragmentIndex + 1 == startIndex + length)
            // No family name part.
            return EmptyFontFamilyReference;

        if (fragmentIndex == startIndex)
            // Empty location part; convert the whole string to uppercase.
            return fontFamilyReference.Substring(startIndex, length).ToUpperInvariant();

        // Convert the fragment to uppercase, but preserve the case of the location.
        var location = fontFamilyReference[startIndex..fragmentIndex];
        var fragment = fontFamilyReference[fragmentIndex..(startIndex + length)];
        return location + fragment.ToUpperInvariant();
    }


    internal static string ConvertFamilyNameAndLocationToFontFamilyReference(string familyName, string location)
    {
        // Escape reserved characters in the family name. In the fragment, we need only
        // worry about literal percent signs ('%') to avoid confusion with the escape prefix
        // and literal pound signs ('#') to avoid confusion with the fragment separator.
        var fontFamilyReference = familyName.Replace("%", "%25").Replace("#", "%23");

        // Is there a location part?
        if (!string.IsNullOrEmpty(location))
            // We just escaped the family name and the location part should already be a valid URI reference.
            fontFamilyReference = string.Concat(
                location,
                "#",
                fontFamilyReference
            );

        return fontFamilyReference;
    }

    internal static string ConvertFontFamilyReferenceToFriendlyName(string fontFamilyReference)
    {
        return fontFamilyReference.Replace(",", ",,");
    }

    internal static int CompareOrdinalIgnoreCase(string a, string b)
    {
        var aLength = a.Length;
        var bLength = b.Length;
        var minLength = Math.Min(aLength, bLength);
        for (var i = 0; i < minLength; ++i)
        {
            var result = CompareOrdinalIgnoreCase(a[i], b[i]);
            if (result != 0)
                return result;
        }

        return aLength - bLength;
    }

    private static int CompareOrdinalIgnoreCase(char a, char b)
    {
        var ca = char.ToUpperInvariant(a);
        var cb = char.ToUpperInvariant(b);
        return ca - cb;
    }

    internal static void ThrowWin32Exception(int errorCode, string fileName)
    {
        throw errorCode switch
        {
            NativeMethods.ERROR_FILE_NOT_FOUND => new FileNotFoundException(
                SR.Format(SR.FileNotFoundExceptionWithFileName, fileName), fileName),
            NativeMethods.ERROR_PATH_NOT_FOUND => new DirectoryNotFoundException(
                SR.Format(SR.DirectoryNotFoundExceptionWithFileName, fileName)),
            NativeMethods.ERROR_ACCESS_DENIED => new UnauthorizedAccessException(
                SR.Format(SR.UnauthorizedAccessExceptionWithFileName, fileName)),
            NativeMethods.ERROR_FILENAME_EXCED_RANGE => new PathTooLongException(
                SR.Format(SR.PathTooLongExceptionWithFileName, fileName)),
            _ => new IOException(SR.Format(SR.IOExceptionWithFileName, fileName),
                NativeMethods.MakeHRFromErrorCode(errorCode))
        };
    }

    internal static Exception ConvertInPageException(FontSource fontSource, SEHException e)
    {
        string fileName;
        if (fontSource.IsFile)
            fileName = fontSource.Uri.LocalPath;
        else
            fileName = fontSource.GetUriString();

        return new IOException(SR.Format(SR.IOExceptionWithFileName, fileName), e);
    }
}

internal class FileMapping : UnmanagedMemoryStream
{
    private bool _disposed;
    private UnsafeNativeMethods.SafeFileMappingHandle _mappingHandle;

    private UnsafeNativeMethods.SafeViewOfFileHandle _viewHandle;

    ~FileMapping()
    {
        Dispose(false);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!_disposed)
        {
            if (disposing)
            {
                _viewHandle?.Dispose();
                _mappingHandle?.Dispose();
            }

            // We only handle flat disk files read only, should never be writeable.
            Invariant.Assert(!CanWrite);
        }

        _disposed = true;
    }

    internal void OpenFile(string fileName)
    {
        NativeMethods.SECURITY_ATTRIBUTES sa = new();
        try
        {
            unsafe
            {
                long size;

                using (SafeFileHandle fileHandle = UnsafeNativeMethods.CreateFile(
                           fileName,
                           NativeMethods.GENERIC_READ,
                           NativeMethods.FILE_SHARE_READ,
                           null,
                           NativeMethods.OPEN_EXISTING,
                           0,
                           IntPtr.Zero
                       ))
                {
                    if (fileHandle.IsInvalid) Util.ThrowWin32Exception(Marshal.GetLastWin32Error(), fileName);

                    UnsafeNativeMethods.LARGE_INTEGER fileSize = new();
                    if (!UnsafeNativeMethods.GetFileSizeEx(fileHandle, ref fileSize))
                        throw new IOException(SR.Format(SR.IOExceptionWithFileName, fileName));

                    size = (long)fileSize.QuadPart;
                    if (size == 0)
                        throw new FileFormatException(new Uri(fileName));

                    _mappingHandle = UnsafeNativeMethods.CreateFileMapping(
                        fileHandle,
                        sa,
                        UnsafeNativeMethods.PAGE_READONLY,
                        0,
                        0,
                        null);
                }

                if (_mappingHandle.IsInvalid)
                    throw new IOException(SR.Format(SR.IOExceptionWithFileName, fileName));

                _viewHandle = UnsafeNativeMethods.MapViewOfFileEx(_mappingHandle, UnsafeNativeMethods.FILE_MAP_READ, 0,
                    0, IntPtr.Zero, IntPtr.Zero);
                if (_viewHandle.IsInvalid)
                    throw new IOException(SR.Format(SR.IOExceptionWithFileName, fileName));

                Initialize((byte*)_viewHandle.Memory, size, size, FileAccess.Read);
            }
        }
        finally
        {
            sa.Release();
            sa = null;
        }
    }
}

internal class LocalizedName
{
    private static readonly NameComparerClass _nameComparer = new();
    private static readonly LanguageComparerClass _languageComparer = new();

    internal LocalizedName(XmlLanguage language, string name) : this(language, name,
        language.GetEquivalentCulture().LCID)
    {
    }

    internal LocalizedName(XmlLanguage language, string name, int originalLCID)
    {
        Language = language;
        Name = name;
        OriginalLCID = originalLCID;
    }

    internal XmlLanguage Language { get; }

    internal string Name { get; }

    internal int OriginalLCID { get; }

    internal static IComparer<LocalizedName> NameComparer => _nameComparer;

    internal static IComparer<LocalizedName> LanguageComparer => _languageComparer;

    private class NameComparerClass : IComparer<LocalizedName>
    {
        int IComparer<LocalizedName>.Compare(LocalizedName x, LocalizedName y)
        {
            return Util.CompareOrdinalIgnoreCase(x.Name, y.Name);
        }
    }

    private class LanguageComparerClass : IComparer<LocalizedName>
    {
        int IComparer<LocalizedName>.Compare(LocalizedName x, LocalizedName y)
        {
            return string.Compare(x.Language.IetfLanguageTag, y.Language.IetfLanguageTag,
                StringComparison.OrdinalIgnoreCase);
        }
    }
}