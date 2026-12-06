// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Common container-related operations that can be shared among internal
//  components.

using System.Collections;
using System.IO;
using System.Text;
// for IList
// for StringBuilder
// for Debug.Assert


#if PBTCOMPILER
using MS.Utility;     // For SR.cs
using MS.Internal.PresentationBuildTasks;
#else
#endif

namespace MS.Internal.IO.Packaging.CompoundFile;

internal static class ContainerUtilities
{
    private static readonly byte[] _paddingBuf = new byte[4]; // for writing DWORD padding


    internal static int Int16Size { get; } = sizeof(short);

    //The length should be verified by the caller to be non-negative
    internal static int CalculateDWordPadBytesLength(int length)
    {
        Debug.Assert(length >= 0, "The length cannot be negative. Caller must verify this");

        var padLen = length & 3;

        if (padLen > 0) padLen = 4 - padLen;

        return padLen;
    }

    internal static int WriteByteLengthPrefixedDWordPaddedUnicodeString(BinaryWriter writer, string outputString)
    {
        checked
        {
            var strByteLen = 0;

            if (outputString != null) strByteLen = outputString.Length * 2;

            if (writer != null)
            {
                // Write length, in bytes, of the unicode string
                writer.Write(strByteLen);

                if (strByteLen != 0)
                    // Write the Unicode characters
                    writer.Write(outputString.ToCharArray());
            }

            if (strByteLen != 0)
            {
                var padLength = CalculateDWordPadBytesLength(strByteLen);

                if (padLength != 0)
                {
                    strByteLen += padLength;

                    writer?.Write(_paddingBuf, 0, padLength);
                }
            }

            strByteLen += Int32Size; // Size of the string length written at the beginning of this method

            return strByteLen;
        }
    }

    internal static void CheckAgainstNull(object paramRef,
        string testStringIdentifier)
    {
        if (paramRef == null)
            throw new ArgumentNullException(testStringIdentifier);
    }


#if !PBTCOMPILER

    internal static readonly char PathSeparator = Path.DirectorySeparatorChar;
    internal static readonly string PathSeparatorAsString = new(PathSeparator, 1);
#endif

#if !PBTCOMPILER
    internal static int Int32Size { get; } = sizeof(int);

    internal static int Int64Size { get; } = sizeof(long);
#endif

#if !PBTCOMPILER
    internal static string ReadByteLengthPrefixedDWordPaddedUnicodeString(BinaryReader reader)
    {
        return ReadByteLengthPrefixedDWordPaddedUnicodeString(reader, out var bytesRead);
    }

    internal static string ReadByteLengthPrefixedDWordPaddedUnicodeString(BinaryReader reader, out int bytesRead)
    {
        checked
        {
            bytesRead = 0;

            CheckAgainstNull(reader, "reader");

            bytesRead = reader.ReadInt32(); // Length of the string in bytes

            string inString = null;

            if (bytesRead > 0)
            {
                try
                {
                    if (reader.BaseStream.Length < bytesRead / 2)
                    {
#if !PBTCOMPILER
                        throw new FileFormatException(SR.InvalidStringFormat);
#else
                    throw new SerializationException(SR.InvalidStringFormat);
#endif
                    }
                }
                catch (NotSupportedException)
                {
                    // if the stream does not support the Length operator, it will throw a NotSupportedException.
                }

                inString = new string(reader.ReadChars(bytesRead / 2));

                // Make sure the length of string read matches the length specified
                if (inString.Length != bytesRead / 2)
                {
#if !PBTCOMPILER
                    throw new FileFormatException(SR.InvalidStringFormat);
#else
                throw new SerializationException(SR.InvalidStringFormat);
#endif
                }
            }
            else if (bytesRead == 0)
            {
                inString = string.Empty;
            }
            else
            {
#if !PBTCOMPILER
                throw new FileFormatException(SR.InvalidStringFormat);
#else
            throw new SerializationException(SR.InvalidStringFormat);
#endif
            }

            // skip the padding
            var padLength = CalculateDWordPadBytesLength(bytesRead);

            if (padLength > 0)
            {
                byte[] padding;

                padding = reader.ReadBytes(padLength);

                // Make sure the string is padded with the correct number of bytes
                if (padding.Length != padLength)
                {
#if !PBTCOMPILER
                    throw new FileFormatException(SR.InvalidStringFormat);
#else
                throw new SerializationException(SR.InvalidStringFormat);
#endif
                }

                bytesRead += padLength;
            }

            bytesRead += Int32Size; //// Size of the string length read at the beginning of this method

            return inString;
        }
    }
#endif

#if !PBTCOMPILER

    // In theory, parsing strings should be done with regular expressions.
    // In practice, the RegEx class is too heavyweight for this application.

    // IMPORTANT: When updating this, make sure the counterpart is similarly
    //  updated.
    internal static string[] ConvertBackSlashPathToStringArrayPath(string backSlashPath)
    {
        // A null string will get a null array
        if (null == backSlashPath || 0 == backSlashPath.Length)
            return [];

        // Reject leading/trailing whitespace
        if (char.IsWhiteSpace(backSlashPath[0]) ||
            char.IsWhiteSpace(backSlashPath[^1]))
            throw new ArgumentException(SR.MalformedCompoundFilePath);

        // Build the array
        var splitArray =
            backSlashPath.Split(PathSeparator);

        // Look for empty strings in the array
        foreach (var arrayElement in splitArray)
            if (0 == arrayElement.Length)
                throw new ArgumentException(
                    SR.PathHasEmptyElement, nameof(backSlashPath));

        // No empty strings, this array should be fine.
        return splitArray;
    }


    // IMPORTANT: When updating this, make sure the counterpart is similarly
    //  updated.

    internal static string ConvertStringArrayPathToBackSlashPath(IList arrayPath)
    {
        // Null array gets a null string
        if (null == arrayPath || 1 > arrayPath.Count)
            return string.Empty;

        // Length of one gets that element returned
        if (1 == arrayPath.Count)
            return (string)arrayPath[0];

        // More than one - OK it's time to build something.
        CheckStringForEmbeddedPathSeparator((string)arrayPath[0], "Path array element");
        StringBuilder pathBuilder =
            new((string)arrayPath[0]);
        for (var counter = 1; counter < arrayPath.Count; counter++)
        {
            CheckStringForEmbeddedPathSeparator((string)arrayPath[counter], "Path array element");
            pathBuilder.Append(PathSeparator);
            pathBuilder.Append((string)arrayPath[counter]);
        }

        return pathBuilder.ToString();
    }

    internal static string ConvertStringArrayPathToBackSlashPath(IList storages, string streamName)
    {
        var result = ConvertStringArrayPathToBackSlashPath(storages);
        if (result.Length > 0)
            return result + PathSeparator + streamName;
        return streamName;
    }

    internal static void CheckStringAgainstNullAndEmpty(string testString,
        string testStringIdentifier)
    {
        if (testString == null)
            throw new ArgumentNullException(testStringIdentifier);

        if (testString.Length == 0)
            throw new ArgumentException(SR.StringEmpty, testStringIdentifier);
    }

    internal static void CheckStringAgainstReservedName(string nameString,
        string nameStringIdentifier)
    {
        if (IsReservedName(nameString))
            throw new ArgumentException(
                SR.Format(SR.StringCanNotBeReservedName, nameStringIdentifier));
    }

    internal static bool IsReservedName(string nameString)
    {
        CheckStringAgainstNullAndEmpty(nameString, "nameString");

        return nameString[0] is >= '\x0001'
            and
            <= '\x001F';
    }

    internal static void CheckStringForEmbeddedPathSeparator(string testString,
        string testStringIdentifier)
    {
        CheckStringAgainstNullAndEmpty(testString, testStringIdentifier);

        if (testString.Contains(PathSeparator))
            throw new ArgumentException(
                SR.Format(SR.NameCanNotHaveDelimiter,
                    testStringIdentifier,
                    PathSeparator), nameof(testString));
    }

#endif
}