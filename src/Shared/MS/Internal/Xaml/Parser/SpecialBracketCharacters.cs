// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Data model for the Bracket characters specified on a Markup Extension property.

using System.ComponentModel;
using System.Text;

namespace MS.Internal.Xaml.Parser;

internal class SpecialBracketCharacters : ISupportInitialize
{
    private static readonly ISet<char> _restrictedCharSet =
        new SortedSet<char>(new[] { '=', ',', '\'', '"', '{', '}', '\\' });

    private StringBuilder _endCharactersStringBuilder;
    private bool _initializing;
    private StringBuilder _startCharactersStringBuilder;

    internal SpecialBracketCharacters()
    {
        BeginInit();
    }

    internal SpecialBracketCharacters(IReadOnlyDictionary<char, char> attributeList)
    {
        BeginInit();
        if (attributeList is not null && attributeList.Count > 0) Tokenize(attributeList);
    }

    internal string StartBracketCharacters { get; private set; }

    internal string EndBracketCharacters { get; private set; }

    public void BeginInit()
    {
        _initializing = true;
        _startCharactersStringBuilder = new StringBuilder();
        _endCharactersStringBuilder = new StringBuilder();
    }

    public void EndInit()
    {
        StartBracketCharacters = _startCharactersStringBuilder.ToString();
        EndBracketCharacters = _endCharactersStringBuilder.ToString();
        _initializing = false;
    }

    internal void AddBracketCharacters(char openingBracket, char closingBracket)
    {
        if (_initializing)
        {
            _startCharactersStringBuilder.Append(openingBracket);
            _endCharactersStringBuilder.Append(closingBracket);
        }
        else
        {
            throw new InvalidOperationException();
        }
    }

    private void Tokenize(IReadOnlyDictionary<char, char> attributeList)
    {
        if (_initializing)
            foreach (var openingBracket in attributeList.Keys)
            {
                var closingBracket = attributeList[openingBracket];
                var errorMessage = string.Empty;
                if (IsValidBracketCharacter(openingBracket, closingBracket))
                {
                    _startCharactersStringBuilder.Append(openingBracket);
                    _endCharactersStringBuilder.Append(closingBracket);
                }
            }
    }

    private bool IsValidBracketCharacter(char openingBracket, char closingBracket)
    {
        if (openingBracket == closingBracket)
            throw new InvalidOperationException(
                "Opening bracket character cannot be the same as closing bracket character.");

        if (char.IsLetterOrDigit(openingBracket) || char.IsLetterOrDigit(closingBracket) ||
            char.IsWhiteSpace(openingBracket) || char.IsWhiteSpace(closingBracket))
            throw new InvalidOperationException("Bracket characters cannot be alpha-numeric or whitespace.");

        if (_restrictedCharSet.Contains(openingBracket) || _restrictedCharSet.Contains(closingBracket))
            throw new InvalidOperationException(
                "Bracket characters cannot be one of the following: '=' , ',', '\'', '\"', '{ ', ' }', '\\'");

        return true;
    }

    internal bool IsSpecialCharacter(char ch)
    {
        return StartBracketCharacters.Contains(ch.ToString()) || EndBracketCharacters.Contains(ch.ToString());
    }

    internal bool StartsEscapeSequence(char ch)
    {
        return StartBracketCharacters.Contains(ch.ToString());
    }

    internal bool EndsEscapeSequence(char ch)
    {
        return EndBracketCharacters.Contains(ch.ToString());
    }

    internal bool Match(char start, char end)
    {
        return EndBracketCharacters.IndexOf(end.ToString(), StringComparison.Ordinal) ==
               StartBracketCharacters.IndexOf(start.ToString(), StringComparison.Ordinal);
    }
}