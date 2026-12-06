// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Packaging;
using System.Security.RightsManagement;
using System.Text;
using CU = MS.Internal.IO.Packaging.CompoundFile.ContainerUtilities;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class RightsManagementEncryptionTransform : IDataTransform
{
    //
    // All use licenses reside in streams whose names begin with this prefix:
    //
    private const string LicenseStreamNamePrefix = "EUL-";

    //
    // The RM version information for the current version of this class.
    //
    private const string FeatureName = "Microsoft.Metadata.DRMTransform";

    //
    //
    // Maximum permitted length, in characters, of a publish license.
    //
    private const int PublishLicenseLengthMax = 1000000;

    //
    // Maximum permitted length, in characters, of a use license.
    //
    private const int UseLicenseLengthMax = 1000000;

    //
    // Maximum permitted length, in characters, of a base-64-encoded type-prefixed user name.
    //
    private const int UserNameLengthMax = 1000;

    //
    // Maximum permitted length of the variable-length header in the publish
    // license stream. This limit is a security issue. Since the first 4 bytes
    // of the header specify the header length, and since we will allocate a
    // buffer to hold the header contents, we don't want somebody to give us
    // a malformed file that specifies a header of length 2^31 or so.
    //
    private const int MaxPublishLicenseHeaderLen = 4096;

    private const int SizeofByte = 1;

    //
    // Text encoding object used to read or write other strings used in the file
    // format. (false = little-endian, false = no byte order mark).
    //
    // NOTE: It doesn't always matter which encoding object we use. It matters when
    // we're reading or writing character data, but not when we're writing numeric
    // or byte data.
    //
    private static readonly UnicodeEncoding _unicodeEncoding = new(false, false);

    //
    // Minimum possible length, in bytes, of the header information in a user license
    // stream. The format of the header is:
    //      Int32   headerLength                    In bytes
    //      Int32   userNameLength                  In bytes
    //      Byte    userName[userNameLength]
    // So the shortest possible header, when userNameLength is 1 byte, is 2 Int32s
    // plus a Byte.
    //
    private static readonly int UseLicenseStreamLengthMin = 2 * CU.Int32Size + SizeofByte;

    private static readonly VersionPair CurrentFeatureVersion = new(1, 0);

    //
    // The minimum version number that can read the file format that this version of
    // the software writes.
    //
    private static readonly VersionPair MinimumReaderVersion = new(1, 0);

    //
    // The minimum version number that can update the file format that this version of
    // the software writes.
    //
    private static readonly VersionPair MinimumUpdaterVersion = new(1, 0);

    //
    // The stream in which the FormatVersion and publish license is stored.
    //
    private readonly VersionedStreamOwner _publishLicenseStream;

    //
    // The storage under which use licenses are stored.
    //
    private readonly StorageInfo _useLicenseStorage;


    private CryptoProvider _cryptoProvider;
    private PublishLicense _publishLicense;

    //
    // Uninterpreted bytes from the publish license stream header.
    //
    private byte[] _publishLicenseHeaderExtraBytes;


    internal
        RightsManagementEncryptionTransform(
            TransformEnvironment transformEnvironment
        )
    {
        Debug.Assert(transformEnvironment != null);

        var instanceDataStream = transformEnvironment.GetPrimaryInstanceData();

        Debug.Assert(instanceDataStream != null, SR.NoPublishLicenseStream);

        _useLicenseStorage = transformEnvironment.GetInstanceDataStorage();

        Debug.Assert(_useLicenseStorage != null, SR.NoUseLicenseStorage);

        // Create a wrapper that manages persistence and comparison of FormatVersion
        // in our InstanceData stream.  We can read/write to this stream as needed (though CompressionTransform
        // does not because we don't house any non-FormatVersion data in the instance data stream).
        // We need to give out our current code version so it can compare with any file version as appropriate.
        _publishLicenseStream = new VersionedStreamOwner(
            instanceDataStream,
            new FormatVersion(FeatureName, MinimumReaderVersion, MinimumUpdaterVersion, CurrentFeatureVersion));
    }

    internal int TransformIdentifierType => DataSpaceManager.TransformIdentifierTypes_PredefinedTransformName;


    internal CryptoProvider CryptoProvider
    {
        get => _cryptoProvider;
        set
        {
            if (FixedSettings) throw new InvalidOperationException(SR.CannotChangeCryptoProvider);

            ArgumentNullException.ThrowIfNull(value);

            if (!value.CanEncrypt && !value.CanDecrypt)
                throw new ArgumentException(SR.CryptoProviderIsNotReady, nameof(value));

            _cryptoProvider = value;
        }
    }

    internal static string ClassTransformIdentifier => "{C73DFACD-061F-43B0-8B64-0C620D2A8B50}";

    private static ReadOnlySpan<char> Base32EncodingTable =>
    [
        'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M',
        'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z',
        '2', '3', '4', '5', '6', '7', '='
    ];

    //
    // Used to DWORD-align a stream after writing a string to it:
    //
    private static ReadOnlySpan<byte> Padding => [0, 0, 0];


    public bool IsReady =>
        _cryptoProvider != null
        &&
        (_cryptoProvider.CanDecrypt || _cryptoProvider.CanEncrypt);

    public bool FixedSettings { get; private set; }

    public object TransformIdentifier => ClassTransformIdentifier;


    Stream
        IDataTransform.GetTransformedStream(
            Stream encodedStream,
            IDictionary transformContext
        )
    {
        //
        // The compound file code shouldn't be calling us until it's made us ready.
        //
        Debug.Assert(IsReady);

        //
        // After a stream has been handed out, we can't change settings any more.
        //
        FixedSettings = true;

        Stream s = new RightsManagementEncryptedStream(encodedStream, _cryptoProvider);

        // let the versioned stream update our FormatVersion information automatically
        return new VersionedStream(s, _publishLicenseStream);
    }


    internal PublishLicense
        LoadPublishLicense()
    {
        if (_publishLicenseStream.Length <= 0)
            return null;

        // We seek to position 0 but under the covers, the VersionedStream maintains a FormatVersion
        // structure before our logical position zero.
        _publishLicenseStream.Seek(0, SeekOrigin.Begin);

        //
        // Construct a BinaryReader to read the rest of the instance data.
        //
        // Although BinaryReader is IDisposable, we must not Close or Dispose it,
        // as that would close the underlying stream, which we do not own. Simply
        // allowing the BinaryReader to be finalized after it goes out of scope
        // does -not- close the underlying stream.
        //

        // The stream is not owned by the BlockManager, therefore we cannot 
        // close the BinaryWriter, as that would Close the stream underneath.
        // TODO: Use leaveOpen ctor
        BinaryReader utf8Reader = new(_publishLicenseStream, Encoding.UTF8);

        //
        // There follows a variable-length header (not to be confused with the physical
        // stream header). This header allows future expansion, in case we want to store
        // something in addition to the publish license in the primary instance data stream
        // for this transform. The first field in the header is the header length in bytes
        // (including the headerLen field itself).
        //
        var headerLen = utf8Reader.ReadInt32();
        if (headerLen < CU.Int32Size) throw new FileFormatException(SR.PublishLicenseStreamCorrupt);

        if (headerLen > MaxPublishLicenseHeaderLen)
            throw new FileFormatException(
                SR.Format(SR.PublishLicenseStreamHeaderTooLong,
                    headerLen,
                    MaxPublishLicenseHeaderLen
                ));

        //
        // Save any additional bytes in the header that we don't recognize, so we can
        // write them back out later if necessary. We've already read the headerLen field,
        // so subtract the size of that field from the amount we have to save.
        //
        // No need to use checked{} here since we already made sure that header length is greater than Int32Size
        var numPublishLicenseHeaderExtraBytes = headerLen - CU.Int32Size;
        if (numPublishLicenseHeaderExtraBytes > 0)
        {
            _publishLicenseHeaderExtraBytes = new byte[numPublishLicenseHeaderExtraBytes];
            if (PackagingUtilities.ReliableRead(_publishLicenseStream, _publishLicenseHeaderExtraBytes, 0,
                    numPublishLicenseHeaderExtraBytes)
                != numPublishLicenseHeaderExtraBytes)
                throw new FileFormatException(SR.PublishLicenseStreamCorrupt);
        }

        //
        // Read the publish license as a length-prefixed UTF-8 string. If the stream
        // is shorter than the length prefix implies, an exception will be thrown.
        //
        _publishLicense = new PublishLicense(
            ReadLengthPrefixedString(
                utf8Reader,
                Encoding.UTF8,
                PublishLicenseLengthMax
            )
        );

        return _publishLicense;
    }

    internal void
        SavePublishLicense(
            PublishLicense publishLicense
        )
    {
        ArgumentNullException.ThrowIfNull(publishLicense);

        if (FixedSettings) throw new InvalidOperationException(SR.CannotChangePublishLicense);

        // We seek to position 0 but under the covers, the VersionedStream maintains a FormatVersion
        // structure before our logical position zero.
        _publishLicenseStream.Seek(0, SeekOrigin.Begin);

        //
        // Construct a BinaryWriter to write the rest of the instance data.
        //
        // Although BinaryWriter is IDisposable, we must not Close or Dispose it,
        // as that would close the underlying stream, which we do not own. Simply
        // allowing the BinaryWriter to be finalized after it goes out of scope
        // does -not- close the underlying stream.
        //


        // The stream is not owned by the BlockManager, therefore we cannot 
        // close the BinaryWriter, as that would Close the stream underneath.
        // TODO: Use leaveOpen ctor
        BinaryWriter utf8Writer = new(_publishLicenseStream, Encoding.UTF8);

        //
        // There follows a variable-length header (not to be confused with the physical
        // stream header). This header allows future expansion, in case we want to store
        // something in addition to the publish license in the primary instance data stream
        // for this transform. In this version, there is no additional information, so the
        // header consists only of the headerLen field itself, so its length is 4 bytes.
        //
        //
        // If we have previously read in the publish license stream from a file whose format
        // included extra header bytes that we didn't interpret, write those bytes back out
        // (and include them in the header length).
        //
        var headerLen = CU.Int32Size;
        if (_publishLicenseHeaderExtraBytes != null)
            checked
            {
                headerLen += _publishLicenseHeaderExtraBytes.Length;
            }

        utf8Writer.Write(headerLen);

        if (_publishLicenseHeaderExtraBytes != null)
            _publishLicenseStream.Write(
                _publishLicenseHeaderExtraBytes,
                0,
                _publishLicenseHeaderExtraBytes.Length
            );

        // 
        // Write out the publish license as a length-prefixed, UTF-8 encoded string.
        //
        WriteByteLengthPrefixedDwordPaddedString(publishLicense.ToString(), utf8Writer, Encoding.UTF8);

        utf8Writer.Flush();

        _publishLicense = publishLicense;
    }

    internal UseLicense
        LoadUseLicense(
            ContentUser user
        )
    {
        ArgumentNullException.ThrowIfNull(user);

        LoadUseLicenseForUserParams param = new(user);

        EnumUseLicenseStreams(
            LoadUseLicenseForUser,
            param
        );

        return param.UseLicense;
    }

    internal void
        SaveUseLicense(
            ContentUser user,
            UseLicense useLicense
        )
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(useLicense);

        if (user.AuthenticationType is not AuthenticationType.Windows and
            not AuthenticationType.Passport)
            throw new ArgumentException(
                SR.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed,
                nameof(user)
            );

        //
        // Delete any existing use license for this user.
        //
        EnumUseLicenseStreams(
            DeleteUseLicenseForUser,
            user
        );

        //
        // Save the new use license for this user in a new stream.
        //
        SaveUseLicenseForUser(user, useLicense);
    }

    internal void
        DeleteUseLicense(
            ContentUser user
        )
    {
        ArgumentNullException.ThrowIfNull(user);

        EnumUseLicenseStreams(
            DeleteUseLicenseForUser,
            user
        );
    }

    internal IDictionary<ContentUser, UseLicense>
        GetEmbeddedUseLicenses()
    {
        UserUseLicenseDictionaryLoader loader = new(this);
        return new ReadOnlyDictionary<ContentUser, UseLicense>(loader.LoadedDictionary);
    }


    internal void EnumUseLicenseStreams(UseLicenseStreamCallback callback, object param)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var stop = false;

        foreach (var si in _useLicenseStorage.GetStreams())
            // Stream names: we preserve casing, but do case-insensitive comparison (Native CompoundFile API behavior)
            if (si.Name.StartsWith(LicenseStreamNamePrefix, StringComparison.OrdinalIgnoreCase))
            {
                callback(this, si, param, ref stop);
                if (stop) break;
            }
    }

    internal UseLicense
        LoadUseLicenseAndUserFromStream(
            BinaryReader utf8Reader,
            out ContentUser user
        )
    {
        utf8Reader.BaseStream.Seek(0, SeekOrigin.Begin);

        //
        // The stream begins with a header of the following format:
        //
        //      Int32   headerLength
        //      Int32   userNameLen
        //      Byte    userName[userNameLen]
        //
        // ... and then continues with:
        //
        //      In32    useLicenseLen
        //      Byte    useLicense[useLicenseLen];
        //
        var headerLength = utf8Reader.ReadInt32();
        if (headerLength < UseLicenseStreamLengthMin) throw new FileFormatException(SR.UseLicenseStreamCorrupt);

        //
        // The type-prefixed user name string (e.g., "windows:domain\alias") was
        // treated as a sequence of little-Endian UTF-16 characters. The octet
        // sequence representing those characters in that encoding were Base-64 
        // encoded. The resulting character string was then UTF-8 encoded. The
        // resulting byte-length-prefixed UTF-8 byte sequence is what was stored
        // in the use license stream.
        //
        var base64UserName = ReadLengthPrefixedString(utf8Reader, Encoding.UTF8, UserNameLengthMax);
        var userNameBytes = Convert.FromBase64String(base64UserName);

        string typePrefixedUserName =
            new(
                _unicodeEncoding.GetChars(userNameBytes)
            );

        //
        // Create and return the user object specified by the type-prefixed name.
        // If the type-prefixed name is not in a valid format, a FileFormatException
        // will be thrown.
        //
        ParseTypePrefixedUserName(typePrefixedUserName, out var authenticationType, out var userName);
        user = new ContentUser(userName, authenticationType);

        //
        // Read the use license as a length-prefixed string, and return it. If the stream
        // is shorter than the length prefix implies, an exception will be thrown.
        //
        return new UseLicense(
            ReadLengthPrefixedString(utf8Reader, Encoding.UTF8, UseLicenseLengthMax)
        );
    }

    private void
        LoadUseLicenseForUser(
            RightsManagementEncryptionTransform rmet,
            StreamInfo si,
            object param,
            ref bool stop
        )
    {
        if (param is not LoadUseLicenseForUserParams lulfup)
            throw new ArgumentException(SR.CallbackParameterInvalid, nameof(param));

        var userDesired = lulfup.User;
        Debug.Assert(userDesired != null);

        ContentUser userFromStream = null;
        using var stream = si.GetStream(FileMode.Open, FileAccess.Read);
        using BinaryReader utf8Reader = new(stream, Encoding.UTF8);
        userFromStream = rmet.LoadUserFromStream(utf8Reader);

        if (userFromStream.GenericEquals(userDesired))
        {
            lulfup.UseLicense = rmet.LoadUseLicenseFromStream(utf8Reader);
            stop = true;
        }
    }

    private void
        DeleteUseLicenseForUser(
            RightsManagementEncryptionTransform rmet,
            StreamInfo si,
            object param,
            ref bool stop
        )
    {
        if (param is not ContentUser userToDelete)
            throw new ArgumentException(SR.CallbackParameterInvalid, nameof(param));

        ContentUser userFromStream = null;
        using (var stream = si.GetStream(FileMode.Open, FileAccess.Read))
        {
            using BinaryReader utf8Reader = new(stream, Encoding.UTF8);
            userFromStream = rmet.LoadUserFromStream(utf8Reader);
        }

        if (userFromStream.GenericEquals(userToDelete)) si.Delete();
    }

    internal void SaveUseLicenseForUser(ContentUser user, UseLicense useLicense)
    {
        //
        // Generate a unique name for the use license stream, and create the stream.
        //
        var useLicenseStreamName = MakeUseLicenseStreamName();

        StreamInfo si = new(_useLicenseStorage, useLicenseStreamName);

        // This guarantees a call to Stream.Dispose, which is equivalent to Stream.Close.
        using var licenseStream = si.Create();
        // Create a BinaryWriter on the stream.
        using BinaryWriter utf8Writer = new(licenseStream, Encoding.UTF8);
        //
        // Construct a type-prefixed user name of the form
        // "Passport:john_smith@hotmail.com" or "Windows:domain\username",
        // depending on the authentication type of the user.
        //
        var typePrefixedUserName = MakeTypePrefixedUserName(user);

        //
        // For compatibility with Office, Base64 encode the type-prefixed user name
        // for the sake of some minimal obfuscation. The parameters to the
        // UnicodeEncoding ctor mean: "UTF-16 little-endian, no byte order mark".
        // Then convert the Base64 characters to UTF-8 encoding.
        //
        var userNameBytes = _unicodeEncoding.GetBytes(typePrefixedUserName);
        var base64UserName = Convert.ToBase64String(userNameBytes);

        var utf8Bytes = Encoding.UTF8.GetBytes(base64UserName);
        var utf8ByteLength = utf8Bytes.Length;

        //
        // Write out a header preceding the use license. The header is of the form:
        //      Int32   headerLength
        //      Int32   userNameLength          (in bytes)
        //      Byte    userName[userNameLength]
        //      Byte    paddings
        var headerLength =
            checked(
                2 * CU.Int32Size +
                utf8ByteLength +
                CU.CalculateDWordPadBytesLength(utf8ByteLength));

        utf8Writer.Write(headerLength);
        utf8Writer.Write(utf8ByteLength);
        utf8Writer.Write(utf8Bytes, 0, utf8ByteLength);
        WriteDwordPadding(utf8ByteLength, utf8Writer);

        //
        // Write out the use license itself.
        //
        WriteByteLengthPrefixedDwordPaddedString(useLicense.ToString(), utf8Writer, Encoding.UTF8);
    }


    private static ReadOnlySpan<char> Base32EncodeWithoutPadding(ReadOnlySpan<byte> bytes, Span<char> initialBuffer)
    {
        var numBytes = bytes.Length;
        var numBits = checked(numBytes * 8);
        var numChars = numBits / 5;

        // No need to do checked{} since numChars = numBits / 5 where numBits is int.
        if (numBits % 5 != 0)
            ++numChars;

        var chars = initialBuffer.Length >= numChars ? initialBuffer[..numChars] : new char[numChars];

        for (var iChar = 0; iChar < numChars; ++iChar)
        {
            // Starting bit offset from start of byte array.
            // No need to use checked{} here since iChar cannot be bigger than numChars which cannot be
            //  bigger than (max int / 5)
            var iBitStart = iChar * 5;

            // Index into encoding table.
            var index = 0;

            for (var iBit = iBitStart;
                 iBit - iBitStart < 5 && iBit < numBits;
                 ++iBit)
            {
                var iByte = iBit / 8;
                var iBitWithinByte = iBit % 8;

                if ((bytes[iByte] & (1 << iBitWithinByte)) != 0)
                    index += 1 << (iBit - iBitStart);
            }

            chars[iChar] = Base32EncodingTable[index];
        }

        return chars;
    }

    private static string MakeUseLicenseStreamName()
    {
        Span<byte> guidBytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(guidBytes);

        return string.Concat(LicenseStreamNamePrefix, Base32EncodeWithoutPadding(guidBytes, stackalloc char[26]));
    }

    private static string
        MakeTypePrefixedUserName(
            ContentUser user
        )
    {
        return string.Create(null, stackalloc char[128], $"{user.AuthenticationType}:{user.Name}");
    }

    private static void ParseTypePrefixedUserName(string typePrefixedUserName,
        out AuthenticationType authenticationType, out string userName)
    {
        // We don't actually know the authentication type yet, and we might find that
        // the type-prefixed user name doesn't even specify a valid authentication
        // type. But we have to assign to authenticationType because it's an out
        // parameter.
        var colonIndex = typePrefixedUserName.IndexOf(':');
        if (colonIndex < 1 || colonIndex >= typePrefixedUserName.Length - 1)
            throw new FileFormatException(SR.InvalidTypePrefixedUserName);

        // No need to use checked{} here since colonIndex cannot be >= to (max int - 1)
        userName = typePrefixedUserName[(colonIndex + 1)..];

        // Usernames: Case-Insensitive comparison
        var authenticationSpan = typePrefixedUserName.AsSpan(0, colonIndex);

        if (authenticationSpan.Equals(nameof(AuthenticationType.Windows), StringComparison.OrdinalIgnoreCase))
            authenticationType = AuthenticationType.Windows;
        else if (authenticationSpan.Equals(nameof(AuthenticationType.Passport), StringComparison.OrdinalIgnoreCase))
            authenticationType = AuthenticationType.Passport;
        else // Didn't find a matching enumeration constant.
            throw new FileFormatException(SR.Format(SR.InvalidAuthenticationTypeString, typePrefixedUserName));
    }

    private UseLicense
        LoadUseLicenseFromStream(
            BinaryReader utf8Reader
        )
    {
        utf8Reader.BaseStream.Seek(0, SeekOrigin.Begin);

        var headerLength = utf8Reader.ReadInt32();
        if (headerLength < UseLicenseStreamLengthMin) throw new FileFormatException(SR.UseLicenseStreamCorrupt);

        //
        // Skip over the type-prefixed user name string, because we only want the
        // use license.
        //
        ReadLengthPrefixedString(utf8Reader, Encoding.UTF8, UserNameLengthMax);

        return new UseLicense(
            ReadLengthPrefixedString(utf8Reader, Encoding.UTF8, UseLicenseLengthMax)
        );
    }

    private ContentUser
        LoadUserFromStream(
            BinaryReader utf8Reader
        )
    {
        utf8Reader.BaseStream.Seek(0, SeekOrigin.Begin);

        var headerLength = utf8Reader.ReadInt32();
        if (headerLength < UseLicenseStreamLengthMin) throw new FileFormatException(SR.UseLicenseStreamCorrupt);

        var base64UserName = ReadLengthPrefixedString(utf8Reader, Encoding.UTF8, UserNameLengthMax);
        var userNameBytes = Convert.FromBase64String(base64UserName);

        string typePrefixedUserName =
            new(
                _unicodeEncoding.GetChars(userNameBytes)
            );

        //
        // Create and return the user object specified by the type-prefixed name.
        // If the type-prefixed name is not in a valid format, a FileFormatException
        // will be thrown.
        //
        ParseTypePrefixedUserName(typePrefixedUserName, out var authenticationType, out var userName);
        return new ContentUser(userName, authenticationType);
    }

    private static string
        ReadLengthPrefixedString(
            BinaryReader reader,
            Encoding encoding,
            int maxLength
        )
    {
        var length = reader.ReadInt32();
        if (length > maxLength) throw new FileFormatException(SR.Format(SR.ExcessiveLengthPrefix, length, maxLength));

        var bytes = reader.ReadBytes(length);
        if (bytes.Length != length) throw new FileFormatException(SR.InvalidStringFormat);

        var s = encoding.GetString(bytes);

        SkipDwordPadding(bytes.Length, reader);

        return s;
    }

    private static void
        SkipDwordPadding(
            int length,
            BinaryReader reader
        )
    {
        var extra = length % CU.Int32Size;
        if (extra != 0)
        {
            // No need to use checked{} here since we already made sure that extra is smaller than Int32Size
            var bytes = reader.ReadBytes(CU.Int32Size - extra);
            if (bytes.Length != CU.Int32Size - extra) throw new FileFormatException(SR.InvalidStringFormat);
        }
    }

    private static void
        WriteDwordPadding(
            int length,
            BinaryWriter writer
        )
    {
        var extra = length % CU.Int32Size;
        if (extra != 0)
            // No need to use checked{} here since we already made sure that extra is smaller than Int32Size
            writer.Write(Padding[..(CU.Int32Size - extra)]);
    }

    private static void
        WriteByteLengthPrefixedDwordPaddedString(
            string s,
            BinaryWriter writer,
            Encoding encoding
        )
    {
        var bytes = encoding.GetBytes(s);
        var length = bytes.Length;

        writer.Write(length);

        //
        // NOTE: If we wrote out the string with "Write(string)", the
        // writer would precede the output with the UTF-8-encoded array
        // length, which we don't want since we need to write the length
        // ourselves. Use Encoding class to get the bytes and call "Write(bytes)
        //  to avoid that problem.
        //
        writer.Write(bytes);

        WriteDwordPadding(length, writer);
    }


    internal delegate void
        UseLicenseStreamCallback(
            RightsManagementEncryptionTransform rmet,
            StreamInfo si,
            object param,
            ref bool stop
        );


    private class LoadUseLicenseForUserParams
    {
        internal
            LoadUseLicenseForUserParams(
                ContentUser user
            )
        {
            User = user;
            UseLicense = null;
        }

        internal ContentUser User { get; }

        internal UseLicense UseLicense { get; set; }
    }
}