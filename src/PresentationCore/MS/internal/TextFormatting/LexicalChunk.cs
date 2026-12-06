// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Lexical chunk represents the character analysis of a piece of raw character string.
//
//


using System.Windows.Media.TextFormatting;
using MS.Internal.Generic;

namespace MS.Internal.TextFormatting;

internal struct LexicalChunk
{
    private SpanVector<int> _ichVector; // spans of offsets to the ich-correspondence LSCP


    internal TextLexicalBreaks Breaks { get; }


    internal bool IsNoBreak => Breaks == null;


    internal LexicalChunk(
        TextLexicalBreaks breaks,
        SpanVector<int> ichVector
    )
    {
        Invariant.Assert(breaks != null);
        Breaks = breaks;
        _ichVector = ichVector;
    }


    internal int LSCPToCharacterIndex(int lsdcp)
    {
        if (_ichVector.Count > 0)
        {
            var ich = 0;
            var cchLast = 0;
            var lsdcpLast = 0;

            for (var i = 0; i < _ichVector.Count; i++)
            {
                var span = _ichVector[i];
                var lsdcpCurrent = span.Value;

                if (lsdcpCurrent > lsdcp) return ich - cchLast + Math.Min(cchLast, lsdcp - lsdcpLast);

                ich += span.Length;
                cchLast = span.Length;
                lsdcpLast = lsdcpCurrent;
            }

            return ich - cchLast + Math.Min(cchLast, lsdcp - lsdcpLast);
        }

        return lsdcp;
    }


    internal int CharacterIndexToLSCP(int ich)
    {
        if (_ichVector.Count > 0)
        {
            SpanRider<int> ichRider = new(_ichVector);
            ichRider.At(ich);
            return ichRider.CurrentValue + ich - ichRider.CurrentSpanStart;
        }

        return ich;
    }
}