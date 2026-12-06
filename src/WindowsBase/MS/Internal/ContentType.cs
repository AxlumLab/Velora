// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  ContentType class parses and validates the content-type string.
//  It provides functionality to compare the type/subtype values.
//
// Details:
// Grammar which this class follows - 
//
// Content-type grammar MUST conform to media-type grammar as per 
// RFC 2616 (ABNF notation):
// 
// media-type     = type "/" subtype *( ";" parameter )
// type           = token
// subtype        = token
// parameter      = attribute "=" value
// attribute      = token
// value          = token | quoted-string
// quoted-string  = ( <"> *(qdtext | quoted-pair ) <"> )
// qdtext         = <any TEXT except <">>
// quoted-pair    = "\" CHAR
// token          = 1*<any CHAR except CTLs or separators>
// separators     = "(" | ")" | "<" | ">" | "@"
//                  | "," | ";" | ":" | "\" | <">
//                  | "/" | "[" | "]" | "?" | "="
//                  | "{" | "}" | SP | HT
// TEXT           = <any OCTET except CTLs, but including LWS>
// OCTET          = <any 8-bit sequence of data>
// CHAR           = <any US-ASCII character (octets 0 - 127)>
// CTL            = <any US-ASCII control character(octets 0 - 31)and DEL(127)>
// CR             = <US-ASCII CR, carriage return (13)>
// LF             = <US-ASCII LF, linefeed (10)>
// SP             = <US-ASCII SP, space (32)>
// HT             = <US-ASCII HT, horizontal-tab (9)>
// <">            = <US-ASCII double-quote mark (34)>
// LWS            = [CRLF] 1*( SP | HT )
// CRLF           = CR LF
// Linear white space (LWS) MUST NOT be used between the type and subtype, nor 
// between an attribute and its value. Leading and trailing LWS are prohibited.

using System.Text;

namespace MS.Internal;

internal sealed class ContentType
{
    private const string _quote = "\"";
    private const char _semicolonSeparator = ';';
    private const char _equalSeparator = '=';

    //Linear White Space characters
    private static readonly char[] _linearWhiteSpaceChars =
    [
        ' ', // space           - \x20
        '\n', // new line        - \x0A
        '\r', // carriage return - \x0D
        '\t' // horizontal tab  - \x09
    ];

    private readonly bool _isInitialized;


    private string _contentType;
    private Dictionary<string, string> _parameterDictionary;


    internal ContentType(string contentType)
    {
        ArgumentNullException.ThrowIfNull(contentType);

        if (contentType.Length == 0)
        {
            _contentType = string.Empty;
        }
        else
        {
            if (IsLinearWhiteSpaceChar(contentType[0]) || IsLinearWhiteSpaceChar(contentType[^1]))
                throw new ArgumentException(SR.ContentTypeCannotHaveLeadingTrailingLWS);

            //Carriage return can be expressed as '\r\n' or '\n\r'
            //We need to make sure that a \r is accompanied by \n
            ValidateCarriageReturns(contentType);

            //Begin Parsing                
            var semiColonIndex = contentType.IndexOf(_semicolonSeparator);

            if (semiColonIndex == -1)
            {
                // Parse content type similar to - type/subtype
                ParseTypeAndSubType(contentType);
            }
            else
            {
                // Parse content type similar to - type/subtype ; param1=value1 ; param2=value2 ; param3="value3"
                ParseTypeAndSubType(contentType.AsSpan(0, semiColonIndex));
                ParseParameterAndValue(contentType.AsSpan(semiColonIndex));
            }
        }

        // keep this untouched for return from OriginalString property
        OriginalString = contentType;

        //This variable is used to print out the correct content type string representation
        //using the ToString method. This is mainly important while debugging and seeing the
        //value of the content type object in the debugger.
        _isInitialized = true;
    }


    internal string TypeComponent { get; private set; } = string.Empty;

    internal string SubTypeComponent { get; private set; } = string.Empty;

    internal Dictionary<string, string>.Enumerator ParameterValuePairs
    {
        get
        {
            EnsureParameterDictionary();
            return _parameterDictionary.GetEnumerator();
        }
    }


    internal static ContentType Empty { get; } = new("");

    internal string OriginalString { get; }

    //This array is sorted by the ascii value of these characters.
    private static ReadOnlySpan<char> AllowedCharacters =>
    [
        '!' /*33*/, '#' /*35*/, '$' /*36*/,
        '%' /*37*/, '&' /*38*/, '\'' /*39*/,
        '*' /*42*/, '+' /*43*/, '-' /*45*/,
        '.' /*46*/, '^' /*94*/, '_' /*95*/,
        '`' /*96*/, '|' /*124*/, '~' /*126*/
    ];


    internal bool AreTypeAndSubTypeEqual(ContentType contentType)
    {
        return AreTypeAndSubTypeEqual(contentType, false);
    }

    internal bool AreTypeAndSubTypeEqual(ContentType contentType, bool allowParameterValuePairs)
    {
        var result = false;

        if (contentType != null)
        {
            if (!allowParameterValuePairs)
            {
                //Return false if this content type object has parameters
                if (_parameterDictionary != null && _parameterDictionary.Count > 0)
                    return false;

                //Return false if the content type object passed in has parameters
                Dictionary<string, string>.Enumerator contentTypeEnumerator;
                contentTypeEnumerator = contentType.ParameterValuePairs;
                contentTypeEnumerator.MoveNext();
                if (contentTypeEnumerator.Current.Key != null)
                    return false;
            }

            // Perform a case-insensitive comparison on the type/subtype strings.  This is a
            // safe comparison because the _type and _subType strings have been restricted to
            // ASCII characters, digits, and a small set of symbols.  This is not a safe comparison
            // for the broader set of strings that have not been restricted in the same way.
            result = string.Equals(TypeComponent, contentType.TypeComponent, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(SubTypeComponent, contentType.SubTypeComponent, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }

    public override string ToString()
    {
        if (_contentType == null)
        {
            //This is needed so that while debugging we get the correct 
            //string
            if (!_isInitialized)
                return string.Empty;

            Debug.Assert(!string.IsNullOrEmpty(TypeComponent)
                         || !string.IsNullOrEmpty(SubTypeComponent));

            StringBuilder stringBuilder = new(TypeComponent);
            stringBuilder.Append('/');
            stringBuilder.Append(SubTypeComponent);

            if (_parameterDictionary != null && _parameterDictionary.Count > 0)
                foreach (var paramterKey in _parameterDictionary.Keys)
                {
                    stringBuilder.Append(_linearWhiteSpaceChars[0]);
                    stringBuilder.Append(_semicolonSeparator);
                    stringBuilder.Append(_linearWhiteSpaceChars[0]);
                    stringBuilder.Append(paramterKey);
                    stringBuilder.Append(_equalSeparator);
                    stringBuilder.Append(_parameterDictionary[paramterKey]);
                }

            _contentType = stringBuilder.ToString();
        }

        return _contentType;
    }


    private static void ValidateCarriageReturns(string contentType)
    {
        Debug.Assert(!IsLinearWhiteSpaceChar(contentType[0]) && !IsLinearWhiteSpaceChar(contentType[^1]));

        //Prior to calling this method we have already checked that first and last
        //character of the content type are not Linear White Spaces. So its safe to
        //assume that the index will be greater than 0 and less that length-2.

        var index = contentType.IndexOf(_linearWhiteSpaceChars[2]);

        while (index != -1)
            if (contentType[index - 1] == _linearWhiteSpaceChars[1] ||
                contentType[index + 1] == _linearWhiteSpaceChars[1])
                index = contentType.IndexOf(_linearWhiteSpaceChars[2], ++index);
            else
                throw new ArgumentException(SR.InvalidLinearWhiteSpaceCharacter);
    }

    private void ParseTypeAndSubType(ReadOnlySpan<char> typeAndSubType)
    {
        //okay to trim at this point the end of the string as Linear White Spaces(LWS) chars are allowed here.
        typeAndSubType = typeAndSubType.TrimEnd(_linearWhiteSpaceChars);

        var forwardSlashPos = typeAndSubType.IndexOf('/');
        if (forwardSlashPos < 0 || // no slashes
            typeAndSubType[(forwardSlashPos + 1)..].IndexOf('/') >= 0) // more than one slash
            throw new ArgumentException(SR.InvalidTypeSubType);

        TypeComponent = ValidateToken(typeAndSubType[..forwardSlashPos].ToString());
        SubTypeComponent = ValidateToken(typeAndSubType[(forwardSlashPos + 1)..].ToString());
    }

    private void ParseParameterAndValue(ReadOnlySpan<char> parameterAndValue)
    {
        while (!parameterAndValue.IsEmpty)
        {
            //At this point the first character MUST be a semi-colon
            //First time through this test is serving more as an assert.
            if (parameterAndValue[0] != _semicolonSeparator)
                throw new ArgumentException(SR.ExpectingSemicolon);

            //At this point if we have just one semicolon, then its an error.
            //Also, there can be no trailing LWS characters, as we already checked for that
            //in the constructor.
            if (parameterAndValue.Length == 1)
                throw new ArgumentException(SR.ExpectingParameterValuePairs);

            //Removing the leading ; from the string
            parameterAndValue = parameterAndValue[1..];

            //okay to trim start as there can be spaces before the begining
            //of the parameter name.
            parameterAndValue = parameterAndValue.TrimStart(_linearWhiteSpaceChars);

            var equalSignIndex = parameterAndValue.IndexOf(_equalSeparator);

            if (equalSignIndex <= 0 || equalSignIndex == parameterAndValue.Length - 1)
                throw new ArgumentException(SR.InvalidParameterValuePair);

            var parameterStartIndex = equalSignIndex + 1;

            //Get length of the parameter value
            var parameterValueLength = GetLengthOfParameterValue(parameterAndValue, parameterStartIndex);

            EnsureParameterDictionary();

            _parameterDictionary.Add(
                ValidateToken(parameterAndValue[..equalSignIndex].ToString()),
                ValidateQuotedStringOrToken(parameterAndValue.Slice(parameterStartIndex, parameterValueLength)
                    .ToString()));

            parameterAndValue = parameterAndValue[(parameterStartIndex + parameterValueLength)..]
                .TrimStart(_linearWhiteSpaceChars);
        }
    }

    private static int GetLengthOfParameterValue(ReadOnlySpan<char> s, int startIndex)
    {
        int length;

        //if the parameter value does not start with a '"' then,
        //we expect a valid token. So we look for Linear White Spaces or
        //a ';' as the terminator for the token value.
        if (s[startIndex] != '"')
        {
            var semicolonIndex = s[startIndex..].IndexOf(_semicolonSeparator);

            if (semicolonIndex != -1)
            {
                var lwsIndex = s[startIndex..].IndexOfAny(_linearWhiteSpaceChars);
                length = lwsIndex != -1 && lwsIndex < semicolonIndex ? lwsIndex : semicolonIndex;
                length += startIndex; // the indexes from IndexOf{Any} are based on slicing from startIndex
            }
            else
            {
                //If there is no linear white space found we treat the entire remaining string as 
                //parameter value.
                length = s.Length;
            }
        }
        else
        {
            //if the parameter value starts with a '"' then, we need to look for the
            //pairing '"' that is not preceded by a "\" ["\" is used to escape the '"']
            var found = false;
            length = startIndex;

            while (!found)
            {
                var startingLength = ++length;
                length = s[startingLength..].IndexOf('"');

                if (length == -1)
                    throw new ArgumentException(SR.InvalidParameterValue);
                length += startingLength; // IndexOf result is based on slicing from startingLength

                if (s[length - 1] != '\\')
                {
                    found = true;
                    length++;
                }
            }
        }

        return length - startIndex;
    }

    private static string ValidateToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            throw new ArgumentException(SR.InvalidToken);

        for (var i = 0; i < token.Length; i++)
        {
            if (IsAsciiLetterOrDigit(token[i]))
                continue;
            if (IsAllowedCharacter(token[i]))
                continue;
            throw new ArgumentException(SR.InvalidToken);
        }

        return token;
    }

    private static string ValidateQuotedStringOrToken(string parameterValue)
    {
        if (string.IsNullOrEmpty(parameterValue))
            throw new ArgumentException(SR.InvalidParameterValue);

        if (parameterValue.Length >= 2 &&
            parameterValue.StartsWith(_quote, StringComparison.Ordinal) &&
            parameterValue.EndsWith(_quote, StringComparison.Ordinal))
            ValidateQuotedText(parameterValue.AsSpan(1, parameterValue.Length - 2));
        else
            ValidateToken(parameterValue);

        return parameterValue;
    }

    private static void ValidateQuotedText(ReadOnlySpan<char> quotedText)
    {
        //empty is okay

        for (var i = 0; i < quotedText.Length; i++)
        {
            if (IsLinearWhiteSpaceChar(quotedText[i]))
                continue;

            if (quotedText[i] is <= ' ' or >= (char)0xFF)
                throw new ArgumentException(SR.InvalidParameterValue);
            if (quotedText[i] == '"' &&
                (i == 0 || quotedText[i - 1] != '\\'))
                throw new ArgumentException(SR.InvalidParameterValue);
        }
    }

    private static bool IsAllowedCharacter(char character)
    {
        return AllowedCharacters.Contains(character);
    }

    private static bool IsAsciiLetterOrDigit(char character)
    {
        return (((uint)character - 'A') & ~0x20) < 26 ||
               (uint)character - '0' < 10;
    }

    private static bool IsLinearWhiteSpaceChar(char ch)
    {
        return new ReadOnlySpan<char>(_linearWhiteSpaceChars).Contains(ch);
    }

    private void EnsureParameterDictionary()
    {
        _parameterDictionary ??= new Dictionary<string, string>(); //initial size 0
    }


    internal class StrongComparer : IEqualityComparer<ContentType>
    {
        public bool Equals(ContentType x, ContentType y)
        {
            if (x == null) return y == null;

            return x.AreTypeAndSubTypeEqual(y);
        }

        public int GetHashCode(ContentType obj)
        {
            return StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ToString());
        }
    }

    internal class WeakComparer : IEqualityComparer<ContentType>
    {
        public bool Equals(ContentType x, ContentType y)
        {
            if (x == null) return y == null;

            return x.AreTypeAndSubTypeEqual(y, true);
        }

        public int GetHashCode(ContentType obj)
        {
            return StringComparer.OrdinalIgnoreCase.GetHashCode(obj.TypeComponent) ^
                   StringComparer.OrdinalIgnoreCase.GetHashCode(obj.SubTypeComponent);
        }
    }
}