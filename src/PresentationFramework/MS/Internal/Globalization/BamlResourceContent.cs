// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Utility that handles parsing Baml Resource Content
// 

using System.Buffers;
using System.Runtime.InteropServices;
using System.Text;

namespace MS.Internal.Globalization;

internal static class BamlResourceContentUtil
{
    private static readonly SearchValues<string> s_escapeTokens =
        SearchValues.Create(["\\", "&quot;", "&apos;", "&amp;", "&lt;", "&gt;"], StringComparison.Ordinal);

    internal static string EscapeString(string content)
    {
        if (content is null)
            return null;

        StringBuilder builder = new(content.Length * 2);
        for (var i = 0; i < content.Length; i++)
            switch (content[i])
            {
                case BamlConst.ChildStart:
                case BamlConst.ChildEnd:
                case BamlConst.EscapeChar:
                {
                    builder.Append(BamlConst.EscapeChar);
                    builder.Append(content[i]);
                    break;
                }
                case '&':
                {
                    builder.Append("&amp;");
                    break;
                }
                case '<':
                {
                    builder.Append("&lt;");
                    break;
                }
                case '>':
                {
                    builder.Append("&gt;");
                    break;
                }
                case '\'':
                {
                    builder.Append("&apos;");
                    break;
                }
                case '\"':
                {
                    builder.Append("&quot;");
                    break;
                }
                default:
                {
                    builder.Append(content[i]);
                    break;
                }
            }

        return builder.ToString();
    }

    internal static string UnescapeString(string content)
    {
        return UnescapeString(content.AsSpan(), false) ?? content;
    }

    internal static string UnescapeString(ReadOnlySpan<char> contentSpan, bool returnNewInstance = true)
    {
        // Check whether there's anything to unescape
        var firstEscapeToken = contentSpan.IndexOfAny(s_escapeTokens);
        if (firstEscapeToken == -1)
            return returnNewInstance ? new string(contentSpan) : null;

        // Allocate buffer and append the chunk without tokens (unescaped)
        StringBuilder stringBuilder = new(contentSpan.Length);
        stringBuilder.Append(contentSpan[..firstEscapeToken]);

        for (var i = firstEscapeToken; i < contentSpan.Length; i++)
            if (contentSpan[i] == BamlConst.EscapeChar) // An escape token ('\')
            {
                if (contentSpan.Length > i + 1) // Check whether we're at the end
                {
                    i++;
                    stringBuilder.Append(contentSpan[i]);
                }
                else // We are, break out of the loop
                {
                    break;
                }
            }
            else if (contentSpan[i] == '&') // A known escape sequence shall follow
            {
                EvaulateEscapeSequence(stringBuilder, contentSpan, ref i);
            }
            else // Nothing interesting, append character
            {
                stringBuilder.Append(contentSpan[i]);
            }

        // Evaluates whether any of the known escape sequences follows '&' (&quot; - &apos; - &amp; - &lt; - &gt;)
        static void EvaulateEscapeSequence(StringBuilder stringBuilder, ReadOnlySpan<char> contentSpan, ref int i)
        {
            contentSpan = contentSpan[i..];

            if (contentSpan.Length > 5 && contentSpan[5] == ';')
            {
                if (contentSpan[..6].SequenceEqual("&quot;"))
                {
                    stringBuilder.Append('"');
                    i += 5;
                    return;
                }

                if (contentSpan[..6].SequenceEqual("&apos;"))
                {
                    stringBuilder.Append('\'');
                    i += 5;
                    return;
                }
            }
            else if (contentSpan.Length > 4 && contentSpan[4] == ';')
            {
                if (contentSpan[..5].SequenceEqual("&amp;"))
                {
                    stringBuilder.Append('&');
                    i += 4;
                    return;
                }
            }
            else if (contentSpan.Length > 3 && contentSpan[3] == ';')
            {
                if (contentSpan[..4].SequenceEqual("&lt;"))
                {
                    stringBuilder.Append('<');
                    i += 3;
                    return;
                }

                if (contentSpan[..4].SequenceEqual("&gt;"))
                {
                    stringBuilder.Append('>');
                    i += 3;
                    return;
                }
            }

            // Default case, no escaped sequence found
            stringBuilder.Append('&');
        }

        return stringBuilder.ToString();
    }

    internal static ReadOnlySpan<BamlStringToken> ParseChildPlaceholder(string input)
    {
        if (input is null)
            return [];

        List<BamlStringToken> tokens = new(8);
        var tokenStart = 0;
        var inPlaceHolder = false;

        for (var i = 0; i < input.Length; i++)
            if (input[i] == BamlConst.ChildStart)
            {
                if (i == 0 || input[i - 1] != BamlConst.EscapeChar)
                {
                    if (inPlaceHolder)
                        // All # needs to be escaped in a child place holder
                        return []; // error

                    inPlaceHolder = true;
                    if (tokenStart < i)
                    {
                        tokens.Add(
                            new BamlStringToken(
                                BamlStringToken.TokenType.Text,
                                UnescapeString(input.AsSpan(tokenStart, i - tokenStart))
                            )
                        );
                        tokenStart = i;
                    }
                }
            }
            else if (input[i] == BamlConst.ChildEnd)
            {
                if (i > 0
                    && input[i - 1] != BamlConst.EscapeChar
                    && inPlaceHolder)
                {
                    // It is a valid child placeholder end
                    tokens.Add(
                        new BamlStringToken(
                            BamlStringToken.TokenType.ChildPlaceHolder,
                            UnescapeString(input.AsSpan(tokenStart + 1, i - tokenStart - 1))
                        )
                    );

                    // Advance the token index
                    tokenStart = i + 1;
                    inPlaceHolder = false;
                }
            }

        if (inPlaceHolder)
            // at the end of the string, all child placeholder must be closed
            return []; // error

        if (tokenStart < input.Length)
            tokens.Add(
                new BamlStringToken(
                    BamlStringToken.TokenType.Text,
                    UnescapeString(input.AsSpan(tokenStart))
                )
            );

        return CollectionsMarshal.AsSpan(tokens);
    }
}

internal readonly struct BamlStringToken
{
    internal readonly TokenType Type;
    internal readonly string Value;

    internal BamlStringToken(TokenType type, string value)
    {
        Type = type;
        Value = value;
    }

    internal enum TokenType
    {
        Text,
        ChildPlaceHolder
    }
}