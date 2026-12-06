// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
//
//
//  Contents:  A type that can be used for a property meant to hold the
//             a value expressed as xml:lang.
//
//

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;

namespace System.Windows.Markup;

[TypeConverter(typeof(XmlLanguageConverter))]
public class XmlLanguage
{
    private const int InitialDictionarySize = 10; // Three for "en-us", "en", and "", plus a few more

    private const int MaxCultureDepth = 32;

    // There is a conscious choice here to use Hashtable rather than
    //   Dictionary<string, XmlLanguage>. Dictionary<K, T> offers no
    //   concurrency guarantees whatsoever.  So if we used it, we would
    //   have to take one of two implementations approaches.  Either, we
    //   would have to take a simple lock around every read and write
    //   operation, causing needless thread-contention amongst threads
    //   doing read operations.  Or we have have to use a ReaderWriterLock,
    //   which has measurable negative perf impact in simple real-world
    //   scenarios that don't have heavy thread contention.
    //
    // Hashtable is implemented so that as long as writers are protected
    //   by a lock, readers do not need to take a lock.  This eliminates
    //   the thread contention problem of the first Dictionary<K, T>
    //   solutions.  And furthermore, it has measurable performance benefits
    //   over both of the Dictionary<K, T> solutions.
    private static readonly Hashtable _cache = new(InitialDictionarySize);
    private static XmlLanguage _empty;

    private CultureInfo _compatibleCulture;
    private CultureInfo _equivalentCulture;
    private bool _equivalentCultureFailed; // only consult after checking _equivalentCulture == null
    private CultureInfo _specificCulture;
    private int _specificity;

    private XmlLanguage(string lowercase)
    {
        IetfLanguageTag = lowercase;
        _equivalentCulture = null;
        _specificCulture = null;
        _compatibleCulture = null;
        _specificity = -1;
        _equivalentCultureFailed = false;
    }

    public static XmlLanguage Empty
    {
        get
        {
            // We MUST NOT call the private constructor, but instead call GetLanguage()!
            _empty ??= GetLanguage(string.Empty);
            return _empty;
        }
    }


    public string IetfLanguageTag { get; }

    internal MatchingLanguageCollection MatchingLanguages => new(this);

    private XmlLanguage PrefixLanguage
    {
        get
        {
            var prefix = Shorten(IetfLanguageTag); // can return null

            // We MUST NOT call the private constructor, but instead call GetLanguage()!
            return GetLanguage(prefix); // throws on null
        }
    }

    public static XmlLanguage GetLanguage(string ietfLanguageTag)
    {
        XmlLanguage language;

        ArgumentNullException.ThrowIfNull(ietfLanguageTag);

        var lowercase = AsciiToLower(ietfLanguageTag); // throws on non-ascii

        language = (XmlLanguage)_cache[lowercase];
        if (language == null)
        {
            ValidateLowerCaseTag(lowercase); // throws on RFC 3066 validation failure
            lock (_cache.SyncRoot)
            {
                // Double-check that it is still the case that language-tag is not
                //  present in cache.  Without this double-check, there would
                //  be some risk that clients on two different threads might
                //  get two different XmlLanguage instances for the same language
                //  tag.
                language = (XmlLanguage)_cache[lowercase];
                if (language == null) _cache[lowercase] = language = new XmlLanguage(lowercase);
            }
        }

        return language;
    }

    public override string ToString()
    {
        return IetfLanguageTag;
    }


    public CultureInfo GetEquivalentCulture()
    {
        if (_equivalentCulture == null)
        {
            var lowerCaseTag = IetfLanguageTag;

            // xml:lang="und"
            // see http://www.w3.org/International/questions/qa-no-language
            //
            // Just treat it the same as xml:lang=""
            if (string.Equals(lowerCaseTag, "und", StringComparison.Ordinal)) lowerCaseTag = string.Empty;

            try
            {
                // Even if we previously failed to find an EquivalentCulture, we retry, if only to
                //   capture inner exception.
                _equivalentCulture = CultureInfo.GetCultureInfoByIetfLanguageTag(lowerCaseTag);
            }
            catch (ArgumentException e)
            {
                _equivalentCultureFailed = true;
                throw new InvalidOperationException(SR.Format(SR.XmlLangGetCultureFailure, lowerCaseTag), e);
            }
        }

        return _equivalentCulture;
    }

    public CultureInfo GetSpecificCulture()
    {
        if (_specificCulture == null)
        {
            if (IetfLanguageTag.Length == 0 || string.Equals(IetfLanguageTag, "und", StringComparison.Ordinal))
            {
                _specificCulture = GetEquivalentCulture();
            }
            else
            {
                var culture = GetCompatibleCulture();

                if (culture.IetfLanguageTag.Length == 0)
                    throw new InvalidOperationException(SR.Format(SR.XmlLangGetSpecificCulture, IetfLanguageTag));

                if (!culture.IsNeutralCulture)
                    _specificCulture = culture;
                else
                    try
                    {
                        // note that it's important that we use culture.Name, not culture.IetfLanguageTag, here
                        culture = CultureInfo.CreateSpecificCulture(culture.Name);
                        _specificCulture = CultureInfo.GetCultureInfoByIetfLanguageTag(culture.IetfLanguageTag);
                    }
                    catch (ArgumentException e)
                    {
                        throw new InvalidOperationException(SR.Format(SR.XmlLangGetSpecificCulture, IetfLanguageTag),
                            e);
                    }
            }
        }

        return _specificCulture;
    }

    internal CultureInfo GetCompatibleCulture()
    {
        if (_compatibleCulture == null)
        {
            if (!TryGetEquivalentCulture(out var culture))
            {
                var languageTag = IetfLanguageTag;

                do
                {
                    languageTag = Shorten(languageTag);
                    if (languageTag == null)
                        // Should never happen, because GetCultureinfoByIetfLanguageTag("") should
                        //  return InvariantCulture!
                        culture = CultureInfo.InvariantCulture;
                    else
                        try
                        {
                            culture = CultureInfo.GetCultureInfoByIetfLanguageTag(languageTag);
                        }
                        catch (ArgumentException)
                        {
                        }
                } while (culture == null);
            }

            _compatibleCulture = culture;
        }

        return _compatibleCulture;
    }

    internal bool RangeIncludes(XmlLanguage language)
    {
        if (IsPrefixOf(language.IetfLanguageTag)) return true;

        // We still need to do CultureInfo.Parent-aware processing, to cover, for example,
        //  the case that "zh-hant" includes "zh-hk".
        return RangeIncludes(language.GetCompatibleCulture());
    }

    internal bool RangeIncludes(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        // no need for special cases for InvariantCulture, which has IetfLanguageTag == ""

        // Limit how far we'll walk up the hierarchy to avoid security threat.
        // We could check for cycles (e.g., culture.Parent.Parent == culture)
        // but in in the case of non-malicious code there should be no cycles,
        // whereas in malicious code, checking for cycles doesn't mitigate the
        // threat; one could always implement Parent such that it always returns
        // a new CultureInfo for which Equals always returns false.
        for (var i = 0; i < MaxCultureDepth; ++i)
        {
            // Note that we don't actually insist on a there being CultureInfo corresponding
            //  to familyMapLanguage.
            // The use of language.StartsWith() catches, for example,the case
            //  where this="sr-latn", and culture.IetfLanguageTag=="sr-latn-sp".
            // In such a case, culture.Parent.IetfLanguageTag=="sr".
            //  (There is no registered CultureInfo with IetfLanguageTag=="sr-latn".)
            if (IsPrefixOf(culture.IetfLanguageTag)) return true;

            var parentCulture = culture.Parent;

            if (parentCulture == null
                || parentCulture.Equals(CultureInfo.InvariantCulture)
                || parentCulture == culture)
                break;

            culture = parentCulture;
        }

        return false;
    }

    internal int GetSpecificity()
    {
        if (_specificity < 0)
        {
            var compatibleCulture = GetCompatibleCulture();

            var specificity = GetSpecificity(compatibleCulture, MaxCultureDepth);

            if (compatibleCulture != _equivalentCulture)
                specificity += GetSubtagCount(IetfLanguageTag) - GetSubtagCount(compatibleCulture.IetfLanguageTag);

            _specificity = specificity;
        }

        return _specificity;
    }

    private static int GetSpecificity(CultureInfo culture, int maxDepth)
    {
        var specificity = 0;

        if (maxDepth != 0 && culture != null)
        {
            var languageTag = culture.IetfLanguageTag;

            if (languageTag.Length > 0)
                specificity = Math.Max(GetSubtagCount(languageTag), 1 + GetSpecificity(culture.Parent, maxDepth - 1));
        }

        return specificity;
    }

    private static int GetSubtagCount(string languageTag)
    {
        var tagLength = languageTag.Length;
        var subtagCount = 0;

        if (tagLength > 0)
        {
            subtagCount = 1;

            for (var i = 0; i < tagLength; i++)
                if (languageTag[i] == '-')
                    subtagCount += 1;
        }

        return subtagCount;
    }


    private bool IsPrefixOf(string longTag)
    {
        var prefix = IetfLanguageTag;


        // if we fail a simple string-prefix test, we know we don't have a subtag-prefix.
        if (!longTag.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;

        // string-prefix test passed -- now determine if we're at a subtag-boundary
        return prefix.Length == 0 || prefix.Length == longTag.Length || longTag[prefix.Length] == '-';
    }

    private bool TryGetEquivalentCulture(out CultureInfo culture)
    {
        culture = null;

        if (_equivalentCulture == null && !_equivalentCultureFailed)
            try
            {
                GetEquivalentCulture();
            }
            catch (InvalidOperationException)
            {
            }

        culture = _equivalentCulture;

        return culture != null;
    }

    private static string Shorten(string languageTag)
    {
        if (languageTag.Length == 0) return null;

        var i = languageTag.Length - 1;

        while (languageTag[i] != '-' && i > 0) i -= 1;

        // i now contains of index of first character to be omitted from smaller tag
        return languageTag[..i];
    }


    private static void ValidateLowerCaseTag(string ietfLanguageTag)
    {
        ArgumentNullException.ThrowIfNull(ietfLanguageTag);

        if (ietfLanguageTag.Length > 0)
        {
            using StringReader reader = new(ietfLanguageTag);
            int i;

            i = ParseSubtag(ietfLanguageTag, reader, true);
            while (i != -1) i = ParseSubtag(ietfLanguageTag, reader, false);
        }
    }

    // returns the character which terminated the subtag -- either '-' or -1 for
    //  end of string.
    // throws exception on improper formatting
    // It is assumed that caller has already converted to lower-case.
    private static int ParseSubtag(string ietfLanguageTag, StringReader reader, bool isPrimary)
    {
        int c;
        bool ok;
        const int maxCharsPerSubtag = 8;

        c = reader.Read();

        ok = IsLowerAlpha(c);
        if (!ok && !isPrimary)
            ok = IsDigit(c);

        if (!ok) ThrowParseException(ietfLanguageTag);

        var charsRead = 1;
        for (;;)
        {
            c = reader.Read();
            charsRead++;

            ok = IsLowerAlpha(c);
            if (!ok && !isPrimary) ok = IsDigit(c);

            if (!ok)
            {
                if (c is -1 or '-') return c;

                ThrowParseException(ietfLanguageTag);
            }
            else
            {
                if (charsRead > maxCharsPerSubtag) ThrowParseException(ietfLanguageTag);
            }
        }
    }

    private static bool IsLowerAlpha(int c)
    {
        return c is >= 'a' and <= 'z';
    }

    private static bool IsDigit(int c)
    {
        return c is >= '0' and <= '9';
    }

    private static void ThrowParseException(string ietfLanguageTag)
    {
        throw new ArgumentException(SR.Format(SR.XmlLangMalformed, ietfLanguageTag), nameof(ietfLanguageTag));
    }

    // throws if there is a non-7-bit ascii character
    private static string AsciiToLower(string tag)
    {
        var length = tag.Length;

        for (var i = 0; i < length; i++)
            if (tag[i] > 127)
                ThrowParseException(tag);

        return tag.ToLowerInvariant();
    }

    // collection of matching languages, ordered from most specific to least specific, starting
    //  with the start language and ending with invariant language ("")
    internal struct MatchingLanguageCollection : IEnumerable<XmlLanguage>, IEnumerable
    {
        private readonly XmlLanguage _start;

        public MatchingLanguageCollection(XmlLanguage start)
        {
            _start = start;
        }


        // strongly typed, avoids boxing
        public MatchingLanguageEnumerator GetEnumerator()
        {
            return new MatchingLanguageEnumerator(_start);
        }

        // strongly typed, boxes
        IEnumerator<XmlLanguage> IEnumerable<XmlLanguage>.GetEnumerator()
        {
            return GetEnumerator();
        }

        // weakly typed, boxed
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    internal struct MatchingLanguageEnumerator : IEnumerator<XmlLanguage>, IEnumerator
    {
        private readonly XmlLanguage _start;
        private XmlLanguage _current;
        private bool _atStart;
        private bool _pastEnd;
        private int _maxCultureDepth;

        public MatchingLanguageEnumerator(XmlLanguage start)
        {
            _start = start;
            _current = start;
            _pastEnd = false;
            _atStart = true;
            _maxCultureDepth = MaxCultureDepth;
        }

        public void Reset()
        {
            _current = _start;
            _pastEnd = false;
            _atStart = true;
            _maxCultureDepth = MaxCultureDepth;
        }

        public XmlLanguage Current
        {
            get
            {
                if (_atStart) throw new InvalidOperationException(SR.Enumerator_NotStarted);
                if (_pastEnd) throw new InvalidOperationException(SR.Enumerator_ReachedEnd);

                return _current;
            }
        }

        public bool MoveNext()
        {
            if (_atStart)
            {
                _atStart = false;
                return true;
            }

            if (_current.IetfLanguageTag.Length == 0)
            {
                _atStart = false;
                _pastEnd = true;
                return false;
            }

            var prefixLanguage = _current.PrefixLanguage;
            CultureInfo culture = null;

            if (_maxCultureDepth > 0)
            {
                if (_current.TryGetEquivalentCulture(out culture))
                    culture = culture.Parent;
                else
                    culture = null;
            }

            if (culture == null)
            {
                _current = prefixLanguage;
                _atStart = false;
                return true;
            }

            // We MUST NOT call the private constructor, but instead call GetLanguage()!
            var parentLanguage = GetLanguage(culture.IetfLanguageTag);

            if (parentLanguage.IsPrefixOf(prefixLanguage.IetfLanguageTag))
            {
                _current = prefixLanguage;
                _atStart = false;
                return true;
            }
            // We definitely do this if
            //   prefixLanguage.IsPrefixOf(parentLanguage.IetfLanguageTag)
            // But if this is not true, then we are faced with a problem with
            //   divergent paths between prefix-tags and parent-CultureInfos.
            //   This code makes the arbitrary decision to follow the parent
            //   path when faced with this divergence.
            // 


            // 
            _maxCultureDepth -= 1;
            _current = parentLanguage;
            _atStart = false;
            return true;
        }

        object IEnumerator.Current => Current;

        void IDisposable.Dispose()
        {
        }
    }
}