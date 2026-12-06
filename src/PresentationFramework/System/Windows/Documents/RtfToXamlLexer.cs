// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Rtf lexer.
//

using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using MS.Internal.Text;
// Stream   

namespace System.Windows.Documents;

internal class RtfToXamlLexer
{
    private const int MAX_CONTROL_LENGTH = 32;
    private const int MAX_PARAM_LENGTH = 10; // 10 decimal digits in 32 bits

    private static readonly object _rtfControlTableMutex = new();
    private static Hashtable _rtfControlTable;


    private readonly byte[] _rtfBytes;

    private int _currentCodePage;

    private int _rtfIndex;
    private int _rtfLastIndex;


    internal RtfToXamlLexer(byte[] rtfBytes)
    {
        _rtfBytes = rtfBytes;

        _currentCodePage = CultureInfo.CurrentCulture.TextInfo.ANSICodePage;
        CurrentEncoding = InternalEncoding.GetEncoding(_currentCodePage);
    }


    internal int CodePage
    {
        set
        {
            if (_currentCodePage != value)
            {
                _currentCodePage = value;
                CurrentEncoding = InternalEncoding.GetEncoding(_currentCodePage);
            }
        }
    }

    internal Encoding CurrentEncoding { get; private set; }

    internal byte CurByte => _rtfBytes[_rtfIndex];


    internal RtfToXamlError Next(RtfToken token, FormatState formatState)
    {
        var rtfToXamlError = RtfToXamlError.None;

        _rtfLastIndex = _rtfIndex;

        token.Empty();

        if (_rtfIndex >= _rtfBytes.Length)
        {
            token.Type = RtfTokenType.TokenEOF;
            return rtfToXamlError;
        }

        var rtfStartIndex = _rtfIndex;
        var tokenChar = _rtfBytes[_rtfIndex++];

        switch (tokenChar)
        {
            // GroupStart
            case (byte)'{':
                token.Type = RtfTokenType.TokenGroupStart;
                break;

            // GroupEnd
            case (byte)'}':
                token.Type = RtfTokenType.TokenGroupEnd;
                break;

            // Control Word
            case (byte)'\r':
            case (byte)'\n':
                token.Type = RtfTokenType.TokenNewline;
                break;

            case 0:
                token.Type = RtfTokenType.TokenNullChar;
                break;

            case (byte)'\\':
                // Input ends with control sequence
                if (_rtfIndex >= _rtfBytes.Length)
                {
                    token.Type = RtfTokenType.TokenInvalid;
                }
                // Normal control character
                else
                {
                    if (IsControlCharValid(CurByte))
                    {
                        var controlStartIndex = _rtfIndex;

                        // Set _rtfIndex to get actual control
                        SetRtfIndex(token, controlStartIndex);

                        // Also provide actual control text - useful for unknown controls
                        token.Text = CurrentEncoding.GetString(_rtfBytes, controlStartIndex - 1,
                            _rtfIndex - rtfStartIndex);
                    }
                    // Hex character
                    else if (CurByte == (byte)'\'')
                    {
                        _rtfIndex--;
                        return NextText(token);
                    }
                    // Explicit destination
                    else if (CurByte == '*')
                    {
                        _rtfIndex++;
                        token.Type = RtfTokenType.TokenDestination;
                    }
                    // Quoted control character (be generous) - should be limited to "'-*;\_{|}~"
                    else
                    {
                        token.Type = RtfTokenType.TokenTextSymbol;
                        token.Text = CurrentEncoding.GetString(_rtfBytes, _rtfIndex, 1);

                        _rtfIndex++;
                    }
                }

                break;

            // Text or Picture data
            default:
                _rtfIndex--;

                if (formatState != null && formatState.RtfDestination == RtfDestination.DestPicture)
                {
                    token.Type = RtfTokenType.TokenPictureData;
                    break;
                }

                return NextText(token);
        }

        return rtfToXamlError;
    }

    internal RtfToXamlError AdvanceForUnicode(long nSkip)
    {
        var rtfToXamlError = RtfToXamlError.None;

        // Advancing for text is a little tricky
        RtfToken token = new();
        while (nSkip > 0 && rtfToXamlError == RtfToXamlError.None)
        {
            rtfToXamlError = Next(token, /*formatState:*/null);

            if (rtfToXamlError != RtfToXamlError.None)
                break;

            switch (token.Type)
            {
                default:
                case RtfTokenType.TokenGroupStart:
                case RtfTokenType.TokenGroupEnd:
                case RtfTokenType.TokenInvalid:
                case RtfTokenType.TokenEOF:
                case RtfTokenType.TokenDestination:
                    Backup();
                    nSkip = 0;
                    break;

                case RtfTokenType.TokenControl:
                    if (token.RtfControlWordInfo != null && token.RtfControlWordInfo.Control == RtfControlWord.Ctrl_BIN)
                        AdvanceForBinary((int)token.Parameter);
                    nSkip--;
                    break;

                case RtfTokenType.TokenNewline:
                    // Newlines don't count for skipping purposes
                    break;

                case RtfTokenType.TokenNullChar:
                    // Null chars don't count for skipping purposes
                    break;

                case RtfTokenType.TokenText:
                    // We need to skip *bytes*, considering hex-encoded control words as a single byte.
                    // Since Next() returned TokenText, we know that we can safely assume that the next
                    // sequence of bytes is either simple text or hex-encoded bytes.
                    var nEndTextIndex = _rtfIndex;
                    Backup();
                    while (nSkip > 0 && _rtfIndex < nEndTextIndex)
                    {
                        if (CurByte == '\\')
                            _rtfIndex += 4;
                        else
                            _rtfIndex++;
                        nSkip--;
                    }

                    break;
            }
        }

        return rtfToXamlError;
    }

    internal void AdvanceForBinary(int skip)
    {
        if (_rtfIndex + skip < _rtfBytes.Length)
            _rtfIndex += skip;
        else
            _rtfIndex = _rtfBytes.Length - 1;
    }

    // Advance for the image data
    internal void AdvanceForImageData()
    {
        var tokenChar = _rtfBytes[_rtfIndex];

        // Find the end position of image data
        while (tokenChar != (byte)'}') tokenChar = _rtfBytes[_rtfIndex++];

        // Move back to the group end char('}') to handle the group end token
        _rtfIndex--;
    }

    // Write the rtf image binary data to the image stream which is the image part of 
    // the container on WpfPayLoad
    internal void WriteImageData(Stream imageStream, bool isBinary)
    {
        var tokenChar = _rtfBytes[_rtfIndex];
        byte tokenNextChar;

        // Write the rtf image data(binary or hex) to the image stream of WpfPayLoad
        while (tokenChar is not (byte)'{' and not (byte)'}' and not (byte)'\\')
        {
            if (isBinary)
            {
                // Write the image binary data directly
                imageStream.WriteByte(tokenChar);
            }
            else
            {
                tokenNextChar = _rtfBytes[_rtfIndex + 1];

                // Write the image data after convert rtf image hex data to binary data
                if (IsHex(tokenChar) && IsHex(tokenNextChar))
                {
                    var firstHex = HexToByte(tokenChar);
                    var secondHex = HexToByte(tokenNextChar);

                    imageStream.WriteByte((byte)((firstHex << 4) | secondHex));

                    _rtfIndex++;
                }
            }

            _rtfIndex++;
            tokenChar = _rtfBytes[_rtfIndex];
        }
    }


    private RtfToXamlError NextText(RtfToken token)
    {
        var rtfToXamlError = RtfToXamlError.None;

        _rtfLastIndex = _rtfIndex;

        token.Empty();
        token.Type = RtfTokenType.TokenText;

        var s = _rtfIndex;
        var e = s;
        var bSawHex = false;

        while (e < _rtfBytes.Length)
            if (IsControl(_rtfBytes[e]))
            {
                if (_rtfBytes[e] == (byte)'\\'
                    && e + 3 < _rtfBytes.Length
                    && _rtfBytes[e + 1] == '\''
                    && IsHex(_rtfBytes[e + 2])
                    && IsHex(_rtfBytes[e + 3]))
                {
                    e += 4;
                    bSawHex = true;
                }
                else
                {
                    break;
                }
            }
            else if (_rtfBytes[e] is (byte)'\r' or (byte)'\n' or 0)
            {
                break;
            }
            else
            {
                e++;
            }

        if (s == e)
        {
            token.Type = RtfTokenType.TokenInvalid;
        }
        else
        {
            _rtfIndex = e;

            if (bSawHex)
            {
                var i = 0;
                var n = e - s;
                var bytes = new byte[n];
                while (s < e)
                    if (_rtfBytes[s] == '\\')
                    {
                        bytes[i++] = (byte)((byte)(HexToByte(_rtfBytes[s + 2]) << 4) + HexToByte(_rtfBytes[s + 3]));
                        s += 4;
                    }
                    else
                    {
                        bytes[i++] = _rtfBytes[s++];
                    }

                token.Text = CurrentEncoding.GetString(bytes, 0, i);
            }
            else
            {
                token.Text = CurrentEncoding.GetString(_rtfBytes, s, e - s);
            }
        }

        return rtfToXamlError;
    }

    private RtfToXamlError Backup()
    {
        if (_rtfLastIndex == 0)
        {
            // This is a programming error.
            Debug.Assert(false);
            return RtfToXamlError.InvalidFormat;
        }

        _rtfIndex = _rtfLastIndex;
        _rtfLastIndex = 0;

        return RtfToXamlError.None;
    }

    private void SetRtfIndex(RtfToken token, int controlStartIndex)
    {
        while (_rtfIndex < _rtfBytes.Length && IsControlCharValid(CurByte)) _rtfIndex++;

        var controlLength = _rtfIndex - controlStartIndex;
        var controlName = CurrentEncoding.GetString(_rtfBytes, controlStartIndex, controlLength);

        // If control sequence > MAX_CONTROL_LENGTH characters, invalid input.
        if (controlLength > MAX_CONTROL_LENGTH)
        {
            token.Type = RtfTokenType.TokenInvalid;
        }
        else
        {
            token.Type = RtfTokenType.TokenControl;
            token.RtfControlWordInfo = RtfControlWordLookup(controlName);

            if (_rtfIndex < _rtfBytes.Length)
            {
                if (CurByte == ' ')
                {
                    _rtfIndex++;
                }
                else if (IsParameterStart(CurByte))
                {
                    var isNegative = false;

                    if (CurByte == '-')
                    {
                        isNegative = true;
                        _rtfIndex++;
                    }

                    long parameter = 0;

                    var paramStartIndex = _rtfIndex;

                    while (_rtfIndex < _rtfBytes.Length && IsParameterFollow(CurByte))
                    {
                        parameter = parameter * 10 + (CurByte - '0');
                        _rtfIndex++;
                    }

                    var paramLength = _rtfIndex - paramStartIndex;

                    // Following space is not part of text input
                    if (_rtfIndex < _rtfBytes.Length && CurByte == ' ') _rtfIndex++;

                    if (isNegative) parameter = -parameter;

                    // If parameter is too long, invalid input.
                    if (paramLength > MAX_PARAM_LENGTH)
                        token.Type = RtfTokenType.TokenInvalid;
                    else
                        token.Parameter = parameter;
                }
            }
        }
    }

    private bool IsControl(byte controlChar)
    {
        return controlChar is (byte)'\\' or (byte)'{' or (byte)'}';
    }

    private bool IsControlCharValid(byte controlChar)
    {
        return controlChar is >= (byte)'a' and <= (byte)'z' or >= (byte)'A' and <= (byte)'Z';
    }

    private bool IsParameterStart(byte controlChar)
    {
        return controlChar is (byte)'-' or >= (byte)'0' and <= (byte)'9';
    }

    private bool IsParameterFollow(byte controlChar)
    {
        return controlChar is >= (byte)'0' and <= (byte)'9';
    }

    private bool IsHex(byte controlChar)
    {
        return controlChar is >= (byte)'0' and <= (byte)'9' or
            >= (byte)'a' and <= (byte)'f' or
            >= (byte)'A' and <= (byte)'F';
    }

    private byte HexToByte(byte hexByte)
    {
        if (hexByte is >= (byte)'0' and <= (byte)'9') return (byte)(hexByte - (byte)'0');

        if (hexByte is >= (byte)'a' and <= (byte)'f') return (byte)(10 + hexByte - (byte)'a');

        if (hexByte is >= (byte)'A' and <= (byte)'F') return (byte)(10 + hexByte - (byte)'A');

        return 0;
    }

    private static RtfControlWordInfo RtfControlWordLookup(string controlName)
    {
        // Initialize hashtable
        lock (_rtfControlTableMutex)
        {
            if (_rtfControlTable == null)
            {
                var controlWordInfoTable = RtfControls.ControlTable;
                _rtfControlTable = new Hashtable(controlWordInfoTable.Length);

                for (var i = 0; i < controlWordInfoTable.Length; i++)
                    _rtfControlTable.Add(controlWordInfoTable[i].ControlName, controlWordInfoTable[i]);
            }
        }

        var cwi = (RtfControlWordInfo)_rtfControlTable[controlName];
        if (cwi == null)
        {
            // OK, then canonicalize it
            controlName = controlName.ToLower(CultureInfo.InvariantCulture);
            cwi = (RtfControlWordInfo)_rtfControlTable[controlName];
        }

        return cwi;
    }
} // RtfToXamlLexer