// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: This file contains the implementation of TokenizerHelper.
//              This class should be used by most - if not all - MIL parsers.
//

using System.Globalization;

#if PBTCOMPILER
using System;
using System.Diagnostics;
using MS.Utility;

namespace MS.Internal.Markup
#else
namespace MS.Internal
#endif
{

internal class TokenizerHelper
{
    private char _argSeparator;
    private int _charIndex;
    internal int _currentTokenIndex;
    internal int _currentTokenLength;

    private char _quoteChar;
    private string _str;
    private int _strLen;

    internal TokenizerHelper(string str, IFormatProvider formatProvider)
    {
        var numberSeparator = GetNumericListSeparator(formatProvider);

        Initialize(str, '\'', numberSeparator);
    }

    internal TokenizerHelper(string str,
        char quoteChar,
        char separator)
    {
        Initialize(str, quoteChar, separator);
    }

    internal bool FoundSeparator { get; private set; }

    private void Initialize(string str,
        char quoteChar,
        char separator)
    {
        _str = str;
        _strLen = str == null ? 0 : str.Length;
        _currentTokenIndex = -1;
        _quoteChar = quoteChar;
        _argSeparator = separator;

        // immediately forward past any whitespace so
        // NextToken() logic always starts on the first
        // character of the next token.
        while (_charIndex < _strLen)
        {
            if (!char.IsWhiteSpace(_str, _charIndex)) break;

            ++_charIndex;
        }
    }

    internal string GetCurrentToken()
    {
        // if no current token, return null
        if (_currentTokenIndex < 0) return null;

        return _str.Substring(_currentTokenIndex, _currentTokenLength);
    }

    internal void LastTokenRequired()
    {
        if (_charIndex != _strLen)
            throw new InvalidOperationException(SR.Format(SR.TokenizerHelperExtraDataEncountered, _charIndex, _str));
    }

    internal bool NextToken()
    {
        return NextToken(false);
    }

    internal string NextTokenRequired()
    {
        if (!NextToken(false))
            throw new InvalidOperationException(SR.Format(SR.TokenizerHelperPrematureStringTermination, _str));

        return GetCurrentToken();
    }

    internal string NextTokenRequired(bool allowQuotedToken)
    {
        if (!NextToken(allowQuotedToken))
            throw new InvalidOperationException(SR.Format(SR.TokenizerHelperPrematureStringTermination, _str));

        return GetCurrentToken();
    }

    internal bool NextToken(bool allowQuotedToken)
    {
        // use the currently-set separator character.
        return NextToken(allowQuotedToken, _argSeparator);
    }

    internal bool NextToken(bool allowQuotedToken, char separator)
    {
        _currentTokenIndex = -1; // reset the currentTokenIndex
        FoundSeparator = false; // reset

        // If we're at end of the string, just return false.
        if (_charIndex >= _strLen) return false;

        var currentChar = _str[_charIndex];

        Debug.Assert(!char.IsWhiteSpace(currentChar), "Token started on Whitespace");

        // setup the quoteCount
        var quoteCount = 0;

        // If we are allowing a quoted token and this token begins with a quote,
        // set up the quote count and skip the initial quote
        if (allowQuotedToken &&
            currentChar == _quoteChar)
        {
            quoteCount++; // increment quote count
            ++_charIndex; // move to next character
        }

        var newTokenIndex = _charIndex;
        var newTokenLength = 0;

        // loop until hit end of string or hit a , or whitespace
        // if at end of string ust return false.
        while (_charIndex < _strLen)
        {
            currentChar = _str[_charIndex];

            // if have a QuoteCount and this is a quote
            // decrement the quoteCount
            if (quoteCount > 0)
            {
                // if anything but a quoteChar we move on
                if (currentChar == _quoteChar)
                {
                    --quoteCount;

                    // if at zero which it always should for now
                    // break out of the loop
                    if (0 == quoteCount)
                    {
                        ++_charIndex; // move past the quote
                        break;
                    }
                }
            }
            else if (char.IsWhiteSpace(currentChar) || currentChar == separator)
            {
                if (currentChar == separator) FoundSeparator = true;
                break;
            }

            ++_charIndex;
            ++newTokenLength;
        }

        // if quoteCount isn't zero we hit the end of the string
        // before the ending quote
        if (quoteCount > 0) throw new InvalidOperationException(SR.Format(SR.TokenizerHelperMissingEndQuote, _str));

        ScanToNextToken(separator); // move so at the start of the nextToken for next call

        // finally made it, update the _currentToken values
        _currentTokenIndex = newTokenIndex;
        _currentTokenLength = newTokenLength;

        if (_currentTokenLength < 1)
            throw new InvalidOperationException(SR.Format(SR.TokenizerHelperEmptyToken, _charIndex, _str));

        return true;
    }

    // helper to move the _charIndex to the next token or to the end of the string
    private void ScanToNextToken(char separator)
    {
        // if already at end of the string don't bother
        if (_charIndex < _strLen)
        {
            var currentChar = _str[_charIndex];

            // check that the currentChar is a space or the separator.  If not
            // we have an error. this can happen in the quote case
            // that the char after the quotes string isn't a char.
            if (!(currentChar == separator) &&
                !char.IsWhiteSpace(currentChar))
                throw new InvalidOperationException(SR.Format(SR.TokenizerHelperExtraDataEncountered, _charIndex,
                    _str));

            // loop until hit a character that isn't
            // an argument separator or whitespace.
            var argSepCount = 0;
            while (_charIndex < _strLen)
            {
                currentChar = _str[_charIndex];

                if (currentChar == separator)
                {
                    FoundSeparator = true;
                    ++argSepCount;
                    _charIndex++;

                    if (argSepCount > 1)
                        throw new InvalidOperationException(SR.Format(SR.TokenizerHelperEmptyToken, _charIndex, _str));
                }
                else if (char.IsWhiteSpace(currentChar))
                {
                    ++_charIndex;
                }
                else
                {
                    break;
                }
            }

            // if there was a separatorChar then we shouldn't be
            // at the end of string or means there was a separator
            // but there isn't an arg

            if (argSepCount > 0 && _charIndex >= _strLen)
                throw new InvalidOperationException(SR.Format(SR.TokenizerHelperEmptyToken, _charIndex, _str));
        }
    }

    // Helper to get the numeric list separator for a given IFormatProvider.
    // Separator is a comma [,] if the decimal separator is not a comma, or a semicolon [;] otherwise.
    internal static char GetNumericListSeparator(IFormatProvider provider)
    {
        var numericSeparator = ',';

        // Get the NumberFormatInfo out of the provider, if possible
        // If the IFormatProvider doesn't not contain a NumberFormatInfo, then
        // this method returns the current culture's NumberFormatInfo.
        var numberFormat = NumberFormatInfo.GetInstance(provider);

        Debug.Assert(null != numberFormat);

        // Is the decimal separator is the same as the list separator?
        // If so, we use the ";".
        if (numberFormat.NumberDecimalSeparator.Length > 0 &&
            numericSeparator == numberFormat.NumberDecimalSeparator[0]) numericSeparator = ';';

        return numericSeparator;
    }
}
}