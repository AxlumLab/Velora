// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

// Used to store mapping information for names occuring
// within the logical tree section.

using System.Globalization;

namespace System.Xaml;

internal static class NameValidationHelper
{
    internal static bool IsValidIdentifierName(string name)
    {
        // Grammar:
        // <identifier> ::= <identifier_start> ( <identifier_start> | <identifier_extend> )*
        // <identifier_start> ::= [{Lu}{Ll}{Lt}{Lo}{Nl}('_')]
        // <identifier_extend> ::= [{Mn}{Mc}{Lm}{Nd}]
        UnicodeCategory uc;
        for (var i = 0; i < name.Length; i++)
        {
            uc = char.GetUnicodeCategory(name[i]);
            var idStart = uc == UnicodeCategory.UppercaseLetter || // (Lu)
                          uc == UnicodeCategory.LowercaseLetter || // (Ll)
                          uc == UnicodeCategory.TitlecaseLetter || // (Lt)
                          uc == UnicodeCategory.OtherLetter || // (Lo)
                          uc == UnicodeCategory.LetterNumber || // (Nl)
                          name[i] == '_';
            var idExtend = uc is UnicodeCategory.NonSpacingMark or // (Mn)
                UnicodeCategory.SpacingCombiningMark or // (Mc)
                UnicodeCategory.ModifierLetter or // (Lm)
                UnicodeCategory.DecimalDigitNumber; // (Nd)
            if (i == 0)
            {
                if (!idStart) return false;
            }
            else if (!(idStart || idExtend))
            {
                return false;
            }
        }

        return true;
    }
}