// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Markup;
using System.Xml;

//
// Description:
//      Implements fast, paginated search functionality for Fixed documents
//      
//

namespace System.Windows.Documents;

internal sealed class FixedFindEngine
{
    private static readonly string[] _predefinedNamespaces =
    [
        "http://schemas.microsoft.com/xps/2005/06",
        XamlReaderHelper.DefinitionMetroNamespaceURI
    ];


    //Private constructor to prevent the compiler from generating a default constructor (fxcop)
    private FixedFindEngine()
    {
    }

    //Searches for the specified pattern and updates start *or* end pointers depending on search direction
    //At the end of the operation, start or end should be pointing to the beginning/end of the page
    //of occurance of pattern respectively
    internal static TextRange Find(ITextPointer start,
        ITextPointer end,
        string findPattern,
        CultureInfo cultureInfo,
        bool matchCase,
        bool matchWholeWord,
        bool matchLast,
        bool matchDiacritics,
        bool matchKashida,
        bool matchAlefHamza)
    {
        Debug.Assert(start != null);
        Debug.Assert(end != null);
        Debug.Assert((start is DocumentSequenceTextPointer && end is DocumentSequenceTextPointer) ||
                     (start is FixedTextPointer && end is FixedTextPointer));
        Debug.Assert(findPattern != null);

        if (findPattern.Length == 0) return null;

        var paginatorSource = start.TextContainer.Parent as IDocumentPaginatorSource;
        var paginator = paginatorSource.DocumentPaginator as DynamicDocumentPaginator;
        Debug.Assert(paginator != null);

        var pageNumber = -1;
        var endPageNumber = -1;

        if (matchLast)
        {
            endPageNumber = paginator.GetPageNumber((ContentPosition)start);
            pageNumber = paginator.GetPageNumber((ContentPosition)end);
        }
        else
        {
            endPageNumber = paginator.GetPageNumber((ContentPosition)end);
            pageNumber = paginator.GetPageNumber((ContentPosition)start);
        }

        TextRange result = null;

        var compareInfo = cultureInfo.CompareInfo;
        var compareOptions = _InitializeSearch(cultureInfo, matchCase, matchAlefHamza, matchDiacritics, ref findPattern,
            out var replaceAlefWithAlefHamza);

        //Translate the page number
        var translatedPageNumber = pageNumber;
        //If this is a DocumentSequence, we need to pass translated page number to the below call
        var documentSequence = paginatorSource as FixedDocumentSequence;
        DynamicDocumentPaginator childPaginator = null;

        documentSequence?.TranslatePageNumber(pageNumber, out childPaginator, out translatedPageNumber);

        if (pageNumber - endPageNumber != 0)
        {
            _GetFirstPageSearchPointers(start, end, translatedPageNumber, matchLast, out var firstSearchPageStart,
                out var firstSearchPageEnd);

            Debug.Assert(firstSearchPageStart != null);
            Debug.Assert(firstSearchPageEnd != null);

            //Need to search the first page using TextFindEngine to start exactly from the requested search location to avoid false positives
            result = TextFindEngine.InternalFind(firstSearchPageStart,
                firstSearchPageEnd,
                findPattern,
                cultureInfo,
                matchCase,
                matchWholeWord,
                matchLast,
                matchDiacritics,
                matchKashida,
                matchAlefHamza);
            if (result == null)
            {
                //Start from the next page and check all pages until the end
                pageNumber = matchLast ? pageNumber - 1 : pageNumber + 1;
                var increment = matchLast ? -1 : 1;
                for (; matchLast ? pageNumber >= endPageNumber : pageNumber <= endPageNumber; pageNumber += increment)
                {
                    FixedDocument fixedDoc = null;

                    translatedPageNumber = pageNumber;
                    childPaginator = null;
                    if (documentSequence != null)
                    {
                        documentSequence.TranslatePageNumber(pageNumber, out childPaginator, out translatedPageNumber);
                        fixedDoc = (FixedDocument)childPaginator.Source;
                    }
                    else
                    {
                        fixedDoc = paginatorSource as FixedDocument;
                    }

                    Debug.Assert(fixedDoc != null);

                    var pageString = _GetPageString(fixedDoc, translatedPageNumber, replaceAlefWithAlefHamza);

                    if (pageString == null)
                        //This is not a page-per-stream
                        //Default back to slow search
                        return TextFindEngine.InternalFind(start,
                            end,
                            findPattern,
                            cultureInfo,
                            matchCase,
                            matchWholeWord,
                            matchLast,
                            matchDiacritics,
                            matchKashida,
                            matchAlefHamza);

                    if (_FoundOnPage(pageString, findPattern, cultureInfo, compareOptions))
                    {
                        //Update end or start pointer depending on search direction
                        if (documentSequence != null)
                        {
                            var childBlock = documentSequence.TextContainer.FindChildBlock(fixedDoc.DocumentReference);
                            if (matchLast)
                            {
                                end = new DocumentSequenceTextPointer(childBlock,
                                    new FixedTextPointer(false, LogicalDirection.Backward,
                                        fixedDoc.FixedContainer.FixedTextBuilder.GetPageEndFlowPosition(
                                            translatedPageNumber)));
                                start = new DocumentSequenceTextPointer(childBlock,
                                    new FixedTextPointer(false, LogicalDirection.Forward,
                                        fixedDoc.FixedContainer.FixedTextBuilder.GetPageStartFlowPosition(
                                            translatedPageNumber)));
                            }
                            else
                            {
                                start = new DocumentSequenceTextPointer(childBlock,
                                    new FixedTextPointer(false, LogicalDirection.Forward,
                                        fixedDoc.FixedContainer.FixedTextBuilder.GetPageStartFlowPosition(
                                            translatedPageNumber)));
                                end = new DocumentSequenceTextPointer(childBlock,
                                    new FixedTextPointer(false, LogicalDirection.Backward,
                                        fixedDoc.FixedContainer.FixedTextBuilder.GetPageEndFlowPosition(
                                            translatedPageNumber)));
                            }
                        }
                        else
                        {
                            //We are working on a FixedDocument
                            var textBuilder = ((FixedDocument)paginatorSource).FixedContainer.FixedTextBuilder;
                            if (matchLast)
                            {
                                end = new FixedTextPointer(false, LogicalDirection.Backward,
                                    textBuilder.GetPageEndFlowPosition(pageNumber));
                                start = new FixedTextPointer(false, LogicalDirection.Forward,
                                    textBuilder.GetPageStartFlowPosition(pageNumber));
                            }
                            else
                            {
                                start = new FixedTextPointer(false, LogicalDirection.Forward,
                                    textBuilder.GetPageStartFlowPosition(pageNumber));
                                end = new FixedTextPointer(false, LogicalDirection.Backward,
                                    textBuilder.GetPageEndFlowPosition(pageNumber));
                            }
                        }

                        result = TextFindEngine.InternalFind(start,
                            end,
                            findPattern,
                            cultureInfo,
                            matchCase,
                            matchWholeWord,
                            matchLast,
                            matchDiacritics,
                            matchKashida,
                            matchAlefHamza);

                        //If the result is null, this means we had a false positive
                        if (result != null) return result;
                    }
                }
            }
        }

        else
        {
            //Make sure fast search result and slow search result are consistent
            var fixedDoc = childPaginator != null
                ? childPaginator.Source as FixedDocument
                : paginatorSource as FixedDocument;
            var pageString = _GetPageString(fixedDoc, translatedPageNumber, replaceAlefWithAlefHamza);
            if (pageString == null ||
                _FoundOnPage(pageString, findPattern, cultureInfo, compareOptions))
                //The search is only limited to the current page
                result = TextFindEngine.InternalFind(start,
                    end,
                    findPattern,
                    cultureInfo,
                    matchCase,
                    matchWholeWord,
                    matchLast,
                    matchDiacritics,
                    matchKashida,
                    matchAlefHamza);
        }

        return result;
    }

    private static bool _FoundOnPage(string pageString,
        string findPattern,
        CultureInfo cultureInfo,
        CompareOptions compareOptions)
    {
        var compareInfo = cultureInfo.CompareInfo;
        //We don't need to use LastIndexOf in this function even if mathcLast is true because
        //we are only trying to determine whether the pattern exists on a specific page or not.
        //Exact location will be determined in TextFindEngine.InternalFind

        var tokens = findPattern.Split(null);
        if (tokens != null)
            foreach (var token in tokens)
                if (!string.IsNullOrEmpty(token) &&
                    compareInfo.IndexOf(pageString, token, compareOptions) == -1)
                    return false;

        return true;
    }

    private static CompareOptions _InitializeSearch(CultureInfo cultureInfo,
        bool matchCase,
        bool matchAlefHamza,
        bool matchDiacritics,
        ref string findPattern,
        out bool replaceAlefWithAlefHamza)
    {
        var compareOptions = CompareOptions.None;
        replaceAlefWithAlefHamza = false;

        if (!matchCase) compareOptions |= CompareOptions.IgnoreCase;


        // Initialize Bidi flags whether the string contains the bidi characters
        // or alef character.
        TextFindEngine.InitializeBidiFlags(
            findPattern,
            out var stringContainedBidiCharacter,
            out var stringContainedAlefCharacter);

        if (stringContainedAlefCharacter && !matchAlefHamza)
        {
            // Replace the alef-hamza with the alef.
            findPattern = TextFindEngine.ReplaceAlefHamzaWithAlef(findPattern);
            replaceAlefWithAlefHamza = true;
        }

        // Ignore Bidi diacritics that use for only Bidi language.
        if (!matchDiacritics && stringContainedBidiCharacter)
            // Ignore Bidi diacritics with checking non-space character.
            compareOptions |= CompareOptions.IgnoreNonSpace;
        return compareOptions;
    }


    private static void _GetFirstPageSearchPointers(ITextPointer start,
        ITextPointer end,
        int pageNumber,
        bool matchLast,
        out ITextPointer firstSearchPageStart,
        out ITextPointer firstSearchPageEnd)
    {
        if (matchLast)
        {
            //The page in question is the last page
            //Need to search between the start of the last page and the end pointer
            if (end is DocumentSequenceTextPointer endAsDSTP)
            {
                var pageStartFlowPosition =
                    ((FixedTextContainer)endAsDSTP.ChildBlock.ChildContainer).FixedTextBuilder.GetPageStartFlowPosition(
                        pageNumber);
                firstSearchPageStart = new DocumentSequenceTextPointer(endAsDSTP.ChildBlock,
                    new FixedTextPointer(false, LogicalDirection.Forward, pageStartFlowPosition));
            }
            else
            {
                var endAsFTP = end as FixedTextPointer;
                Debug.Assert(endAsFTP != null);
                firstSearchPageStart = new FixedTextPointer(false, LogicalDirection.Forward,
                    endAsFTP.FixedTextContainer.FixedTextBuilder.GetPageStartFlowPosition(pageNumber));
            }

            firstSearchPageEnd = end;
        }
        else
        {
            //The page in question is the first page
            //Need to search between the start pointer and the end of the first page
            if (start is DocumentSequenceTextPointer startAsDSTP)
            {
                var pageEndFlowPosition =
                    ((FixedTextContainer)startAsDSTP.ChildBlock.ChildContainer).FixedTextBuilder.GetPageEndFlowPosition(
                        pageNumber);
                firstSearchPageEnd = new DocumentSequenceTextPointer(startAsDSTP.ChildBlock,
                    new FixedTextPointer(false, LogicalDirection.Backward, pageEndFlowPosition));
            }
            else
            {
                var startAsFTP = start as FixedTextPointer;
                Debug.Assert(startAsFTP != null);
                firstSearchPageEnd = new FixedTextPointer(false, LogicalDirection.Backward,
                    startAsFTP.FixedTextContainer.FixedTextBuilder.GetPageEndFlowPosition(pageNumber));
            }

            firstSearchPageStart = start;
        }
    }

    private static string _GetPageString(FixedDocument doc, int translatedPageNo, bool replaceAlefWithAlefHamza)
    {
        string pageString = null;

        Debug.Assert(doc != null);
        Debug.Assert(translatedPageNo >= 0 && translatedPageNo < doc.PageCount);

        var pageContent = doc.Pages[translatedPageNo];
        using var pageStream = pageContent.GetPageStream();
        var reverseRTL = true;
        if (doc.HasExplicitStructure) reverseRTL = false;
        if (pageStream != null)
        {
            pageString = _ConstructPageString(pageStream, reverseRTL);

            if (replaceAlefWithAlefHamza)
                // Replace the alef-hamza with the alef.
                pageString = TextFindEngine.ReplaceAlefHamzaWithAlef(pageString);
        }

        return pageString;
    }


    private static string _ConstructPageString(Stream pageStream, bool reverseRTL)
    {
        Debug.Assert(pageStream != null);

        XmlTextReader xmlTextReader = new(pageStream);

        //Wrap around a compatibility reader
        XmlReader xmlReader = new XmlCompatibilityReader(xmlTextReader, _predefinedNamespaces);

        XmlReaderSettings settings = new()
        {
            IgnoreWhitespace = true,
            IgnoreComments = true,
            ProhibitDtd = true
        };

        xmlReader = XmlReader.Create(xmlReader, settings);

        xmlReader.MoveToContent();

        StringBuilder pageString = new();
        string unicodeStr = null;

        while (xmlReader.Read())
            switch (xmlReader.NodeType)
            {
                case XmlNodeType.Element:
                {
                    if (xmlReader.Name == "Glyphs")
                    {
                        unicodeStr = xmlReader.GetAttribute("UnicodeString");

                        if (!string.IsNullOrEmpty(unicodeStr))
                        {
                            var sidewaysString = xmlReader.GetAttribute("IsSideways");
                            var isSideways = string.Equals(sidewaysString, "True", StringComparison.OrdinalIgnoreCase);

                            if (reverseRTL)
                            {
                                //This is to cover for MXDW generation
                                //RTL Glyphs are saved LTR and bidi level is not set
                                //In this case we need to reverse the UnicodeString
                                var bidiLevelAsString = xmlReader.GetAttribute("BidiLevel");
                                var bidiLevel = 0;
                                if (!string.IsNullOrEmpty(bidiLevelAsString))
                                    try
                                    {
                                        bidiLevel = Convert.ToInt32(bidiLevelAsString, CultureInfo.InvariantCulture);
                                    }
                                    catch (Exception)
                                    {
                                    }

                                var caretStops = xmlReader.GetAttribute("CaretStops");

                                if (bidiLevel == 0 &&
                                    !isSideways &&
                                    string.IsNullOrEmpty(caretStops) &&
                                    FixedTextBuilder.MostlyRTL(unicodeStr))
                                {
                                    var chars = unicodeStr.ToCharArray();
                                    Array.Reverse(chars);
                                    unicodeStr = new string(chars);
                                }
                            }


                            pageString.Append(unicodeStr);
                        }
                    }
                }
                    break;
            }

        return pageString.ToString();
    }
}