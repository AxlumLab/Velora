// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Controls;

namespace System.Windows.Documents;

internal abstract class SpellerInteropBase : IDisposable
{
    internal abstract SpellerMode Mode { set; }

    internal abstract bool MultiWordMode { set; }


    public abstract void Dispose();
    protected abstract void Dispose(bool disposing);


    public static SpellerInteropBase CreateInstance()
    {
#if WPF_XPLAT
        return null;
#else
        SpellerInteropBase spellerInterop = null;

        bool winRTSupport = false;
        
        try
        {
            spellerInterop = new WinRTSpellerInterop();
            winRTSupport = true;
        }
        catch (PlatformNotSupportedException)
        {
            winRTSupport = false;
        }
        catch (NotSupportedException)
        {
            // Any other exception besides PlatformNotSupportedException
            // indicates that WinRT API's are supportable on this OS 
            // platform, but failed to initialize for some reason.
            winRTSupport = true;
        }

        if (!winRTSupport)
        {
            try
            {
                spellerInterop = new NLGSpellerInterop();
            }
            catch (Exception ex) when 
                (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                return null;
            }
        }

        return spellerInterop;
#endif
    }


    internal abstract void SetLocale(CultureInfo culture);


    // Helper for methods that need to iterate over segments within a text run.
    // Returns the total number of segments encountered.
    internal abstract int EnumTextSegments(char[] text, int count,
        EnumSentencesCallback sentenceCallback, EnumTextSegmentsCallback segmentCallback, object data);

    internal abstract void UnloadDictionary(object dictionary);

    internal abstract object LoadDictionary(string lexiconFilePath);


    internal abstract object LoadDictionary(Uri item, string trustedFolder);

    internal abstract void ReleaseAllLexicons();

    internal abstract void SetReformMode(CultureInfo culture, SpellingReform spellingReform);

    internal abstract bool CanSpellCheck(CultureInfo culture);

    // Callback delegates for EnumTextSegments method.
    internal delegate bool EnumSentencesCallback(ISpellerSentence sentence, object data);

    internal delegate bool EnumTextSegmentsCallback(ISpellerSegment textSegment, object data);

    internal interface ITextRange
    {
        int Start { get; }
        int Length { get; }
    }

    internal interface ISpellerSegment
    {
        string SourceString { get; }

        IReadOnlyList<ISpellerSegment> SubSegments { get; }

        ITextRange TextRange { get; }

        string Text { get; }

        IReadOnlyList<string> Suggestions { get; }

        bool IsClean { get; }

        void EnumSubSegments(EnumTextSegmentsCallback segmentCallback, object data);
    }

    internal interface ISpellerSentence
    {
        IReadOnlyList<ISpellerSegment> Segments { get; }

        int EndOffset { get; }
    }

    [Flags]
    internal enum SpellerMode
    {
        None = 0x0000,
        WordBreaking = 0x0001,
        SpellingErrors = 0x0002,
        Suggestions = 0x0004,
        SpellingErrorsWithSuggestions = SpellingErrors | Suggestions,
        All = WordBreaking | SpellingErrorsWithSuggestions
    }
}