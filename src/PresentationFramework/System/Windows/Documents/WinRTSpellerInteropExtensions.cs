// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.WindowsRuntime.Windows.Data.Text;

using System.Windows.Documents.MsSpellCheckLib;
using static System.Windows.Documents.WinRTSpellerInterop;

namespace System.Windows.Documents
{
    internal static class WinRTSpellerInteropExtensions
    {
        public static IReadOnlyList<SpellerSegment> ComprehensiveGetTokens(
            this WordsSegmenter segmenter,
            string text,
            SpellChecker spellChecker,
            WinRTSpellerInterop owner)
        {
            IReadOnlyList<WordSegment> tokens = segmenter?.GetTokens(text) ?? Array.Empty<WordSegment>();
            if (tokens.Count == 0)
            {
                return Array.Empty<SpellerSegment>();
            }

            var allTokens = new List<SpellerSegment>();
            int predictedNextTokenStartPosition = 0;

            for (int i = 0; i < tokens.Count; i++)
            {
                int nextTokenStartPosition = (int)tokens[i].SourceTextSegment.StartPosition;
                int nextTokenLength = (int)tokens[i].SourceTextSegment.Length;

                if (spellChecker != null)
                {
                    if (nextTokenStartPosition > predictedNextTokenStartPosition)
                    {
                        // There is a "gap" between the last recorded token and the current token.
                        // Identify the missing token and add it as a "supplementary word segment" - but only if the token
                        // turns out to be a substantial one (i.e., if the string is non-blank/non-empty).
                        var missingFragment =
                            new SpellerSegment(
                                text,
                                new WinRTSpellerInterop.TextRange(
                                    predictedNextTokenStartPosition,
                                    nextTokenStartPosition - predictedNextTokenStartPosition),
                                spellChecker,
                                owner);
                        if (allTokens.Count > 0)
                        {
                            var substToken = GetSpellCheckCleanSubstitutionToken(spellChecker, text, allTokens[allTokens.Count - 1], missingFragment);
                            if (substToken != null)
                            {
                                allTokens[allTokens.Count - 1] = new SpellerSegment(text, substToken.Value, spellChecker, owner);
                            }
                        }
                    }
                }

                allTokens.Add(
                    new SpellerSegment(
                        text,
                        new WinRTSpellerInterop.TextRange(
                            nextTokenStartPosition,
                            nextTokenLength),
                        spellChecker,
                        owner));
                predictedNextTokenStartPosition = nextTokenStartPosition + nextTokenLength;
            }

            if (tokens.Count > 0 &&
                spellChecker != null &&
                spellChecker.HasErrors(tokens[tokens.Count - 1].Text) &&
                predictedNextTokenStartPosition < text.Length)
            {
                // There is a token possibly missing at the end of the string
                var missingFragment =
                    new SpellerSegment(
                        text,
                        new WinRTSpellerInterop.TextRange(
                            predictedNextTokenStartPosition,
                            text.Length - predictedNextTokenStartPosition),
                        spellChecker,
                        owner);

                if (allTokens.Count > 0)
                {
                    var substToken = GetSpellCheckCleanSubstitutionToken(spellChecker, text, allTokens[allTokens.Count - 1], missingFragment);
                    if (substToken != null)
                    {
                        allTokens[allTokens.Count - 1] = new SpellerSegment(text, substToken.Value, spellChecker, owner);
                    }
                }
            }

            return allTokens.AsReadOnly();
        }

        private static WinRTSpellerInterop.TextRange? GetSpellCheckCleanSubstitutionToken(
            SpellChecker spellChecker,
            string documentText,
            SpellerSegment lastToken,
            SpellerSegment missingFragment)
        {
            const int AlternateFormsMaximumCount = 4;

            string lastTokenText = lastToken?.Text;
            string missingFragmentText = missingFragment?.Text.TrimEnd('\0');

            if (string.IsNullOrWhiteSpace(missingFragmentText) ||
                string.IsNullOrWhiteSpace(lastTokenText) ||
                string.IsNullOrWhiteSpace(documentText) ||
                spellChecker == null ||
                !spellChecker.HasErrors(lastTokenText))
            {
                return null;
            }

            string previousAltForm = lastTokenText;
            int altFormsCount = Math.Min(missingFragmentText.Length, AlternateFormsMaximumCount);

            // One of the substring-permutations of the missingFragment - when concatenated with 'lastToken' - could be a viable
            // replacement for 'lastToken'
            for (int i = 1; i <= altFormsCount; i++)
            {
                var altForm = documentText.Substring(lastToken.TextRange.Start, lastTokenText.Length + i).TrimEnd('\0').TrimEnd();

                if (altForm.Length > previousAltForm.Length)
                {
                    previousAltForm = altForm;
                    if (!spellChecker.HasErrors(altForm))
                    {
                        // Use this altForm in place lastToken
                        return new WinRTSpellerInterop.TextRange(
                            lastToken.TextRange.Start,
                            altForm.Length);
                    }
                }
                else
                {
                    // trimming yielded an altForm we've already checked, don't check again.
                    // We could stop checking now if we knew that an altForm with
                    // embedded trimmable characters could never be a correctly spelled
                    // token.  That's probably true, but the spell-checking docs don't
                    // guarantee it.  So for safety, leaving the next line commented out.
                    // return null;
                }
            }

            return null;
        }
    }
}
