// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class TextParagraph : BaseParagraph
{
    private List<AttachedObject> _attachedObjects;

    private Line _currentLine;

    private List<InlineObject> _inlineObjects;

    private LineProperties _lineProperties;


    internal TextParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
    }


    internal TextRunCache TextRunCache { get; private set; } = new();

    internal LineProperties Properties
    {
        get
        {
            EnsureLineProperties();
            return _lineProperties;
        }
    }

    internal bool IsOptimalParagraph => StructuralCache.IsOptimalParagraphEnabled &&
                                        GetLineProperties(false, 0).TextWrapping != TextWrapping.NoWrap;
#if DEBUG
    internal List<AttachedObject> AttachedObjectDbg => _attachedObjects;
#endif


    public override void Dispose()
    {
        if (_attachedObjects != null)
        {
            foreach (var obj in _attachedObjects) obj.Dispose();
            _attachedObjects = null;
        }

        if (_inlineObjects != null)
        {
            foreach (var obj in _inlineObjects) obj.Dispose();
            _inlineObjects = null;
        }

        base.Dispose();
    }


    internal override void GetParaProperties(
        ref PTS.FSPAP fspap)
    {
        // Paragraph associated with the element (SegmentParagraph) will
        // take care of break control.
        fspap.fKeepWithNext = PTS.False;
        fspap.fBreakPageBefore = PTS.False;
        fspap.fBreakColumnBefore = PTS.False;

        GetParaProperties(ref fspap, true); // true means ignore element props
        fspap.idobj = PTS.fsidobjText;
    }

    internal override void CreateParaclient(
        out IntPtr paraClientHandle)
    {
        // TextParaClient is an UnmamangedHandle, that adds itself
        // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and
        // calls DestroyParaclient to get rid of it. DestroyParaclient will call Dispose() on the object
        // and remove it from HandleMapper.
        TextParaClient paraClient = new(this);
        paraClientHandle = paraClient.Handle;
    }

    internal void GetTextProperties(
        int iArea,
        ref PTS.FSTXTPROPS fstxtprops)
    {
        Debug.Assert(iArea == 0);

        fstxtprops.fswdir =
            PTS.FlowDirectionToFswdir((FlowDirection)Element.GetValue(FrameworkElement.FlowDirectionProperty));
        fstxtprops.dcpStartContent = 0;
        fstxtprops.fKeepTogether = PTS.FromBoolean(DynamicPropertyReader.GetKeepTogether(Element));
        fstxtprops.cMinLinesAfterBreak = DynamicPropertyReader.GetMinOrphanLines(Element);
        fstxtprops.cMinLinesBeforeBreak = DynamicPropertyReader.GetMinWidowLines(Element);
        fstxtprops.fDropCap = PTS.False;
        fstxtprops.fVerticalGrid = PTS.False;
        fstxtprops.fOptimizeParagraph = PTS.FromBoolean(IsOptimalParagraph);

        fstxtprops.fAvoidHyphenationAtTrackBottom = PTS.False;
        fstxtprops.fAvoidHyphenationOnLastChainElement = PTS.False;
        fstxtprops.cMaxConsecutiveHyphens = int.MaxValue;
    }


    internal void CreateOptimalBreakSession(
        TextParaClient textParaClient,
        int dcpStart,
        int durTrack,
        LineBreakRecord lineBreakRecord,
        out OptimalBreakSession optimalBreakSession,
        out bool isParagraphJustified)
    {
        TextRunCache = new TextRunCache();
        var textFormatter = StructuralCache.TextFormatterHost.TextFormatter;
        var textLineBreak = lineBreakRecord?.TextLineBreak;

        OptimalTextSource optimalTextSource = new(StructuralCache.TextFormatterHost, ParagraphStartCharacterPosition,
            durTrack, textParaClient, TextRunCache);
        StructuralCache.TextFormatterHost.Context = optimalTextSource;

        var paragraphCache = textFormatter.CreateParagraphCache(StructuralCache.TextFormatterHost,
            dcpStart,
            TextDpi.FromTextDpi(durTrack),
            GetLineProperties(true, dcpStart),
            textLineBreak,
            TextRunCache);

        StructuralCache.TextFormatterHost.Context = null;

        optimalBreakSession = new OptimalBreakSession(this, textParaClient, paragraphCache, optimalTextSource);
        isParagraphJustified = (TextAlignment)Element.GetValue(Block.TextAlignmentProperty) == TextAlignment.Justify;
    }


    internal void GetNumberFootnotes(
        int fsdcpStart,
        int fsdcpLim,
        out int nFootnote)
    {
        nFootnote = 0;
    }

    internal void FormatBottomText(
        int iArea,
        uint fswdir,
        Line lastLine,
        int dvrLine,
        out IntPtr mcsClient)
    {
        Invariant.Assert(iArea == 0);

        // Text paragraph does not handle margin collapsing. Margin collapsing
        // is done on container paragraph level.
        mcsClient = IntPtr.Zero;
    }

    internal bool InterruptFormatting(int dcpCur, int vrCur)
    {
        var backgroundFormatInfo = StructuralCache.BackgroundFormatInfo;

        if (!BackgroundFormatInfo.IsBackgroundFormatEnabled) return false;
        if (StructuralCache.CurrentFormatContext.FinitePage) return false;

        // Must format at least this much
        if (vrCur < TextDpi.ToTextDpi(double.IsPositiveInfinity(backgroundFormatInfo.ViewportHeight)
                ? 500
                : backgroundFormatInfo.ViewportHeight)) return false;

        if (backgroundFormatInfo.BackgroundFormatStopTime > DateTime.UtcNow) return false;

        if (!backgroundFormatInfo.DoesFinalDTRCoverRestOfText) return false;

        if (dcpCur + ParagraphStartCharacterPosition <= backgroundFormatInfo.LastCPUninterruptible) return false;

        StructuralCache.BackgroundFormatInfo.CPInterrupted = dcpCur + ParagraphStartCharacterPosition;

        return true;
    }


    internal IList<TextBreakpoint>
        FormatLineVariants(TextParaClient textParaClient,
            TextParagraphCache textParagraphCache,
            OptimalTextSource optimalTextSource,
            int dcp,
            TextLineBreak textLineBreak,
            uint fswdir,
            int urStartLine,
            int durLine,
            bool allowHyphenation,
            bool clearOnLeft,
            bool clearOnRight,
            bool treatAsFirstInPara,
            bool treatAsLastInPara,
            bool suppressTopSpace,
            IntPtr lineVariantRestriction,
            out int iLineBestVariant)

    {
        StructuralCache.TextFormatterHost.Context = optimalTextSource;

        var textBreakpoints = textParagraphCache.FormatBreakpoints(
            dcp,
            textLineBreak,
            lineVariantRestriction,
            TextDpi.FromTextDpi(durLine),
            out iLineBestVariant
        );

        StructuralCache.TextFormatterHost.Context = null;

        return textBreakpoints;
    }

    internal void ReconstructLineVariant(
        TextParaClient paraClient,
        int iArea,
        int dcp,
        IntPtr pbrlineIn,
        int dcpLineIn,
        uint fswdir,
        int urStartLine,
        int durLine,
        int urStartTrack,
        int durTrack,
        int urPageLeftMargin,
        bool fAllowHyphenation,
        bool fClearOnLeft,
        bool fClearOnRight,
        bool fTreatAsFirstInPara,
        bool fTreatAsLastInPara,
        bool fSuppressTopSpace,
        out IntPtr lineHandle,
        out int dcpLine,
        out IntPtr ppbrlineOut,
        out int fForcedBroken,
        out PTS.FSFLRES fsflres,
        out int dvrAscent,
        out int dvrDescent,
        out int urBBox,
        out int durBBox,
        out int dcpDepend,
        out int fReformatNeighborsAsLastLine)
    {
        // NOTE: there is no empty space added at the top of lines, so fSuppressTopSpace is never used.

        Invariant.Assert(iArea == 0);

        StructuralCache.CurrentFormatContext.OnFormatLine();

        // Create and format line
        // Line is an UnmamangedHandle, that adds itself
        // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and
        // calls DestroyLine to get rid of it. DestroyLine will call Dispose() on the object
        // and remove it from HandleMapper.
        Line line = new(StructuralCache.TextFormatterHost, paraClient, ParagraphStartCharacterPosition);

        Line.FormattingContext ctx = new(true, fClearOnLeft, fClearOnRight, TextRunCache)
        {
            LineFormatLengthTarget = dcpLineIn
        };
        FormatLineCore(line, pbrlineIn, ctx, dcp, durLine, durTrack, fTreatAsFirstInPara, dcp);

        // Retrieve line properties
        lineHandle = line.Handle;
        dcpLine = line.SafeLength;

        var textLineBreak = line.GetTextLineBreak();

        if (textLineBreak != null)
        {
            // Line is an UnmamangedHandle, that adds itself
            // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and
            // calls DestroyLineBreakRecord to get rid of it. DestroyLineBreakRecord will call Dispose() on the object
            // and remove it from HandleMapper.
            LineBreakRecord lineBreakRecord = new(PtsContext, textLineBreak);

            ppbrlineOut = lineBreakRecord.Handle;
        }
        else
        {
            ppbrlineOut = IntPtr.Zero;
        }

        fForcedBroken = PTS.FromBoolean(line.IsTruncated);
        fsflres = line.FormattingResult;
        dvrAscent = line.Baseline;
        dvrDescent = line.Height - line.Baseline;
        urBBox = urStartLine + line.Start;
        durBBox = line.Width;
        dcpDepend = line.DependantLength;
        fReformatNeighborsAsLastLine = PTS.False;
        // NOTE: When LL provides support for line height, following descent
        //       calculation will go away.
        CalcLineAscentDescent(dcp, ref dvrAscent, ref dvrDescent);

        // Ensure we don't include the paragraph break synthetic run into our DcpDepend calculation.
        // We can only trim to total text length, as _cch may not be calculated at this time, and if it's uncalculated, then ParagraphEndCharacterPosition
        // is potentially incorrect. All of this needs to be reviewed WRT TextSchema.
        var dcpDependAbsolute = ParagraphStartCharacterPosition + dcp + line.ActualLength + dcpDepend;
        var textSize = StructuralCache.TextContainer.SymbolCount;
        if (dcpDependAbsolute > textSize)
            dcpDependAbsolute = textSize;

        StructuralCache.CurrentFormatContext.DependentMax =
            StructuralCache.TextContainer.CreatePointerAtOffset(dcpDependAbsolute, LogicalDirection.Backward);

#if TEXTPANELLAYOUTDEBUG
        if (StructuralCache.CurrentFormatContext.IncrementalUpdate)
        {
            TextPanelDebug.Log("TextPara.FormatLine, Start=" + dcp + " Cch=" + dcpLine, TextPanelDebug.Category.ContentChange);
        }
#endif
    }


    internal void FormatLine(
        TextParaClient paraClient,
        int iArea,
        int dcp,
        IntPtr pbrlineIn,
        uint fswdir,
        int urStartLine,
        int durLine,
        int urStartTrack,
        int durTrack,
        int urPageLeftMargin,
        bool fAllowHyphenation,
        bool fClearOnLeft,
        bool fClearOnRight,
        bool fTreatAsFirstInPara,
        bool fTreatAsLastInPara,
        bool fSuppressTopSpace,
        out IntPtr lineHandle,
        out int dcpLine,
        out IntPtr ppbrlineOut,
        out int fForcedBroken,
        out PTS.FSFLRES fsflres,
        out int dvrAscent,
        out int dvrDescent,
        out int urBBox,
        out int durBBox,
        out int dcpDepend,
        out int fReformatNeighborsAsLastLine)
    {
        // NOTE: there is no empty space added at the top of lines, so fSuppressTopSpace is never used.

        Invariant.Assert(iArea == 0);

        StructuralCache.CurrentFormatContext.OnFormatLine();

        // Create and format line
        // Line is an UnmamangedHandle, that adds itself
        // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and
        // calls DestroyLine to get rid of it. DestroyLine will call Dispose() on the object
        // and remove it from HandleMapper.
        Line line = new(StructuralCache.TextFormatterHost, paraClient, ParagraphStartCharacterPosition);

        Line.FormattingContext ctx = new(true, fClearOnLeft, fClearOnRight, TextRunCache);
        FormatLineCore(line, pbrlineIn, ctx, dcp, durLine, durTrack, fTreatAsFirstInPara, dcp);

        // Retrieve line properties
        lineHandle = line.Handle;
        dcpLine = line.SafeLength;

        var textLineBreak = line.GetTextLineBreak();

        if (textLineBreak != null)
        {
            // Line is an UnmamangedHandle, that adds itself
            // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and
            // calls DestroyLineBreakRecord to get rid of it. DestroyLineBreakRecord will call Dispose() on the object
            // and remove it from HandleMapper.
            LineBreakRecord lineBreakRecord = new(PtsContext, textLineBreak);

            ppbrlineOut = lineBreakRecord.Handle;
        }
        else
        {
            ppbrlineOut = IntPtr.Zero;
        }

        fForcedBroken = PTS.FromBoolean(line.IsTruncated);
        fsflres = line.FormattingResult;
        dvrAscent = line.Baseline;
        dvrDescent = line.Height - line.Baseline;
        urBBox = urStartLine + line.Start;
        durBBox = line.Width;
        dcpDepend = line.DependantLength;
        fReformatNeighborsAsLastLine = PTS.False;
        // NOTE: When LL provides support for line height, following descent
        //       calculation will go away.
        CalcLineAscentDescent(dcp, ref dvrAscent, ref dvrDescent);

        // Ensure we don't include the paragraph break synthetic run into our DcpDepend calculation.
        // We can only trim to total text length, as _cch may not be calculated at this time, and if it's uncalculated, then ParagraphEndCharacterPosition
        // is potentially incorrect. All of this needs to be reviewed WRT TextSchema.
        var dcpDependAbsolute = ParagraphStartCharacterPosition + dcp + line.ActualLength + dcpDepend;
        var textSize = StructuralCache.TextContainer.SymbolCount;
        if (dcpDependAbsolute > textSize)
            dcpDependAbsolute = textSize;

        StructuralCache.CurrentFormatContext.DependentMax =
            StructuralCache.TextContainer.CreatePointerAtOffset(dcpDependAbsolute, LogicalDirection.Backward);

#if TEXTPANELLAYOUTDEBUG
        if (StructuralCache.CurrentFormatContext.IncrementalUpdate)
        {
            TextPanelDebug.Log("TextPara.FormatLine, Start=" + dcp + " Cch=" + dcpLine, TextPanelDebug.Category.ContentChange);
        }
#endif
    }


    internal void UpdGetChangeInText(
        out int dcpStart,
        out int ddcpOld,
        out int ddcpNew)
    {
        // Get dtr list for the text presenter
        var dtrs = StructuralCache.DtrsFromRange(ParagraphStartCharacterPosition, LastFormatCch);
        if (dtrs != null)
        {
            // Union all dtrs. Note: there are no overlapping entries in the list of DTRs.
            dcpStart = dtrs[0].StartIndex - ParagraphStartCharacterPosition;
            ddcpNew = dtrs[0].PositionsAdded;
            ddcpOld = dtrs[0].PositionsRemoved;
            if (dtrs.Length > 1)
                for (var i = 1; i < dtrs.Length; i++)
                {
                    var delta = dtrs[i].StartIndex - dtrs[i - 1].StartIndex;
                    ddcpNew += delta + dtrs[i].PositionsAdded;
                    ddcpOld += delta + dtrs[i].PositionsRemoved;
                }

            // Get rid of embedded objects within dirty range and
            // update dcp of all object which are following dirty range
            // For finite page paragraph is reformatted from scrach, so all caches
            // are up to date and PTS needs only info about the change.
            if (!StructuralCache.CurrentFormatContext.FinitePage)
            {
                UpdateEmbeddedObjectsCache(ref _attachedObjects, dcpStart, ddcpOld, ddcpNew - ddcpOld);
                UpdateEmbeddedObjectsCache(ref _inlineObjects, dcpStart, ddcpOld, ddcpNew - ddcpOld);
            }

            Invariant.Assert(dcpStart >= 0 && Cch >= dcpStart && LastFormatCch >= dcpStart);

            // Max out at possible number of chars in old and new ranges, adding one for EOP dcp.
            ddcpOld = Math.Min(ddcpOld, LastFormatCch - dcpStart + 1);
            ddcpNew = Math.Min(ddcpNew, Cch - dcpStart + 1);
        }
        else
        {
            // PTS may call this callback for paragraph which has not been changed in
            // case of complex page layout (with figures). Return 0 to notify that
            // there is no change.
            dcpStart = ddcpOld = ddcpNew = 0;
        }
#if TEXTPANELLAYOUTDEBUG
        if (StructuralCache.CurrentFormatContext.IncrementalUpdate)
        {
            TextPanelDebug.Log("TextPara.UpdGetChangeInText, Start=" + dcpStart + " Old=" + ddcpOld + " New=" + ddcpNew, TextPanelDebug.Category.ContentChange);
        }
#endif
    }

    internal void GetDvrAdvance(
        int dcp,
        uint fswdir,
        out int dvr)
    {
        EnsureLineProperties();

        // When tight wrap is enabled, PTS may not fit line that starts at 'dcp'
        // at the current vertical offset.
        // In this situation PTS asks the client by how much it needs to
        // advance in vertical direction to try again.
        // For optimal results 1px should be enough, but this has performance hit.
        // Word decide to use height a character in the paragraph font. The similar
        // logic is used here. Advance by value of the default line height.
        dvr = TextDpi.ToTextDpi(_lineProperties.CalcLineAdvanceForTextParagraph(this, dcp,
            _lineProperties.DefaultTextRunProperties.FontRenderingEmSize));
    }

    internal int GetLastDcpAttachedObjectBeforeLine(int dcpFirst)
    {
        var textPointer = TextContainerHelper.GetTextPointerFromCP(StructuralCache.TextContainer,
            ParagraphStartCharacterPosition + dcpFirst, LogicalDirection.Forward);
        var textPointerContentStart = TextContainerHelper.GetContentStart(StructuralCache.TextContainer, Element);

        while (textPointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart)
        {
            var element = ((TextPointer)textPointer).GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);

            if (element is not Figure and not Floater) break;

            textPointer.MoveByOffset(element.SymbolCount);
        }

        return textPointerContentStart.GetOffsetToPosition(textPointer);
    }

    private List<TextElement> GetAttachedObjectElements(int dcpFirst, int dcpLast)
    {
        List<TextElement> attachedElements = new();
        var textPointerContentStart = TextContainerHelper.GetContentStart(StructuralCache.TextContainer, Element);
        var textPointer = TextContainerHelper.GetTextPointerFromCP(StructuralCache.TextContainer,
            ParagraphStartCharacterPosition + dcpFirst, LogicalDirection.Forward);

        if (dcpLast > Cch) dcpLast = Cch; // Remove end of paragraph run cp.

        while (textPointerContentStart.GetOffsetToPosition(textPointer) < dcpLast)
            if (textPointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart)
            {
                var element = ((TextPointer)textPointer).GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);

                if (element is Figure or Floater)
                {
                    attachedElements.Add(element);
                    textPointer.MoveByOffset(element.SymbolCount);
                }
                else
                {
                    textPointer.MoveToNextContextPosition(LogicalDirection.Forward);
                }
            }
            else
            {
                textPointer.MoveToNextContextPosition(LogicalDirection.Forward);
            }

        return attachedElements;
    }

    internal int GetAttachedObjectCount(int dcpFirst, int dcpLast)
    {
        var textElements = GetAttachedObjectElements(dcpFirst, dcpLast);

        if (textElements.Count == 0) SubmitAttachedObjects(dcpFirst, dcpLast, null);

        return textElements.Count;
    }

    internal List<AttachedObject> GetAttachedObjects(int dcpFirst, int dcpLast)
    {
        var textPointerContentStart = TextContainerHelper.GetContentStart(StructuralCache.TextContainer, Element);
        List<AttachedObject> attachedObjects = new();
        var textElements = GetAttachedObjectElements(dcpFirst, dcpLast);

        for (var index = 0; index < textElements.Count; index++)
        {
            var textElement = textElements[index];

            if (textElement is Figure && StructuralCache.CurrentFormatContext.FinitePage)
            {
                // FigureParagraph is passed to attached objects
                // which will do following:
                // a) store this object in TextParagraph._floaters collection. Later when
                //    TextParagraph is disposed, all objects in _floaters collection will be
                //    also disposed.
                // b) call Dispose() on this object, if it already exists in TextParagraph._floaters
                //    collection.
                // c) call Dipose() on this object during layout pass following removal of floater.

                FigureParagraph figurePara = new(textElement, StructuralCache);

                if (StructuralCache.CurrentFormatContext.IncrementalUpdate)
                    figurePara.SetUpdateInfo(PTS.FSKCHANGE.fskchNew, false);
                FigureObject figureObject = new(textPointerContentStart.GetOffsetToPosition(textElement.ElementStart),
                    figurePara);
                attachedObjects.Add(figureObject);
            }
            else
            {
                // FigureParagraph is passed to attached objects
                // which will do following:
                // a) store this object in TextParagraph._floaters collection. Later when
                //    TextParagraph is disposed, all objects in _floaters collection will be
                //    also disposed.
                // b) call Dispose() on this object, if it already exists in TextParagraph._floaters
                //    collection.
                // c) call Dipose() on this object during layout pass following removal of floater.

                FloaterParagraph floaterPara = new(textElement, StructuralCache);

                if (StructuralCache.CurrentFormatContext.IncrementalUpdate)
                    floaterPara.SetUpdateInfo(PTS.FSKCHANGE.fskchNew, false);
                FloaterObject floaterObject = new(textPointerContentStart.GetOffsetToPosition(textElement.ElementStart),
                    floaterPara);
                attachedObjects.Add(floaterObject);
            }
        }

        // If it were 0, should have been submitted when count was queried.
        if (attachedObjects.Count != 0) SubmitAttachedObjects(dcpFirst, dcpLast, attachedObjects);

        return attachedObjects;
    }


    internal void SubmitInlineObjects(int dcpStart, int dcpLim, List<InlineObject> inlineObjects)
    {
        SubmitEmbeddedObjects(ref _inlineObjects, dcpStart, dcpLim, inlineObjects);
    }

    internal void SubmitAttachedObjects(int dcpStart, int dcpLim, List<AttachedObject> attachedObjects)
    {
        SubmitEmbeddedObjects(ref _attachedObjects, dcpStart, dcpLim, attachedObjects);
    }

    internal List<InlineObject> InlineObjectsFromRange(int dcpStart, int dcpLast)
    {
        List<InlineObject> objects = null;
        if (_inlineObjects != null)
        {
            objects = new List<InlineObject>(_inlineObjects.Count);
            for (var i = 0; i < _inlineObjects.Count; i++)
            {
                var obj = _inlineObjects[i];
                if (obj.Dcp >= dcpStart && obj.Dcp < dcpLast)
                    objects.Add(obj);
                else if (obj.Dcp >= dcpLast)
                    // No reason to continue
                    break;
            }
        }

        if (objects == null || objects.Count == 0) return null;

        return objects;
    }

    internal void CalcLineAscentDescent(int dcp, ref int dvrAscent, ref int dvrDescent)
    {
        EnsureLineProperties();

        var thisLineAdvance = dvrAscent + dvrDescent;
        var calculatedLineAdvance =
            TextDpi.ToTextDpi(
                _lineProperties.CalcLineAdvanceForTextParagraph(this, dcp, TextDpi.FromTextDpi(thisLineAdvance)));

        if (thisLineAdvance != calculatedLineAdvance)
        {
            var scale = 1.0 * calculatedLineAdvance / (1.0 * thisLineAdvance);
            dvrAscent = (int)(dvrAscent * scale);
            dvrDescent = (int)(dvrDescent * scale);
        }
    }

    internal override void SetUpdateInfo(PTS.FSKCHANGE fskch, bool stopAsking)
    {
        base.SetUpdateInfo(fskch, stopAsking);

        if (fskch == PTS.FSKCHANGE.fskchInside)
        {
            // Update _cch so we always have correct value during update process
            TextRunCache = new TextRunCache();
            _lineProperties = null;
        }
    }

    internal override void ClearUpdateInfo()
    {
        base.ClearUpdateInfo();

        // Clear update info of all floaters and figures
        if (_attachedObjects != null)
            for (var index = 0; index < _attachedObjects.Count; index++)
                _attachedObjects[index].Para.ClearUpdateInfo();
    }

    internal override bool InvalidateStructure(int startPosition)
    {
        // Change must be inside text paragraph.
        Invariant.Assert(ParagraphEndCharacterPosition >= startPosition);

        var invalid = false;

        // Thre are 2 situations:
        // 1) the beginning is startPosition, in this case paragraph content is valid only if
        //    the first element in the para is figure/floater and the element owner has not
        //    been changed.
        // 2) startPosition is in the middle of paragraph, in this case paragraph content is valid.
        if (ParagraphStartCharacterPosition == startPosition)
        {
            // 1) the beginning is startPosition, in this case paragraph content is valid only if
            //    the first element in the para is figure/floater and the element owner has not
            //    been changed.

            invalid = true;

            // Get element owner of the first figure or floater, whichever comes first
            AnchoredBlock objectElement = null;

            if (_attachedObjects != null && _attachedObjects.Count > 0)
                objectElement = (AnchoredBlock)_attachedObjects[0].Element;

            // If figure/floater starts at the beginning of paragraph and element owner did
            // not change, treat the paragraph as valid.
            if (objectElement != null)
                if (startPosition == objectElement.ElementStartOffset)
                {
                    var position =
                        TextContainerHelper.GetStaticTextPointerFromCP(StructuralCache.TextContainer, startPosition);
                    if (position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart)
                        invalid = objectElement != position.GetAdjacentElement(LogicalDirection.Forward);
                    // else invalid
                }
            // else invalid
            // else invalid
        }
        // else
        // 2) startPosition is in the middle of paragraph, in this case paragraph content is valid.

        // Invalidate text format caches.
        InvalidateTextFormatCache();

        // Invalidate structure of floaters and figures
        if (_attachedObjects != null)
            for (var index = 0; index < _attachedObjects.Count; index++)
            {
                var attachedObjectPara = _attachedObjects[index].Para;

                if (attachedObjectPara.ParagraphEndCharacterPosition >= startPosition)
                    attachedObjectPara.InvalidateStructure(startPosition);
            }

        return invalid;
    }

    internal override void InvalidateFormatCache()
    {
        InvalidateTextFormatCache();

        // Invalidate structure of floaters and figures
        if (_attachedObjects != null)
            for (var index = 0; index < _attachedObjects.Count; index++)
                _attachedObjects[index].Para.InvalidateFormatCache();
    }

    internal void InvalidateTextFormatCache()
    {
        TextRunCache = new TextRunCache();
        _lineProperties = null;
    }

    internal void FormatLineCore(Line line, IntPtr pbrLineIn, Line.FormattingContext ctx, int dcp, int width,
        bool firstLine, int dcpLine)
    {
        FormatLineCore(line, pbrLineIn, ctx, dcp, width, -1, firstLine, dcpLine);
    }

    internal void FormatLineCore(Line line, IntPtr pbrLineIn, Line.FormattingContext ctx, int dcp, int width,
        int trackWidth, bool firstLine, int dcpLine)
    {
        TextDpi.EnsureValidLineWidth(ref width);
        _currentLine = line;

        TextLineBreak textLineBreak = null;
        if (pbrLineIn != IntPtr.Zero)
        {
            var lineBreakRecord = PtsContext.HandleToObject(pbrLineIn) as LineBreakRecord;
            PTS.ValidateHandle(lineBreakRecord);

            textLineBreak = lineBreakRecord.TextLineBreak;
        }

        try
        {
            line.Format(ctx, dcp, width, trackWidth, GetLineProperties(firstLine, dcpLine), textLineBreak);
        }
        finally
        {
            _currentLine = null;
        }
    }

    internal Size MeasureChild(InlineObjectRun inlineObject)
    {
        if (_currentLine == null)
            return ((OptimalTextSource)StructuralCache.TextFormatterHost.Context).MeasureChild(inlineObject);

        return _currentLine.MeasureChild(inlineObject);
    }

    internal bool HasFiguresFloatersOrInlineObjects()
    {
        if (HasFiguresOrFloaters() || (_inlineObjects != null && _inlineObjects.Count > 0)) return true;

        return false;
    }

    internal bool HasFiguresOrFloaters()
    {
        return _attachedObjects != null && _attachedObjects.Count > 0;
    }


    internal void UpdateTextContentRangeFromAttachedObjects(TextContentRange textContentRange, int dcpFirst,
        int dcpLast, PTS.FSATTACHEDOBJECTDESCRIPTION[] arrayAttachedObjectDesc)
    {
        var cpCur = dcpFirst;

        for (var index = 0; _attachedObjects != null && index < _attachedObjects.Count; index++)
        {
            var attachedObject = _attachedObjects[index];

            var startContentPosition = attachedObject.Para.ParagraphStartCharacterPosition;
            var paraCch = attachedObject.Para.Cch;

            if (startContentPosition >= cpCur && startContentPosition < dcpLast)
            {
                textContentRange.Merge(new TextContentRange(cpCur, startContentPosition,
                    StructuralCache.TextContainer));
                cpCur = startContentPosition + paraCch; // Skip past para content range
            }

            if (dcpLast < cpCur) break;
        }

        if (cpCur < dcpLast)
            textContentRange.Merge(new TextContentRange(cpCur, dcpLast, StructuralCache.TextContainer));

        for (var index = 0; arrayAttachedObjectDesc != null && index < arrayAttachedObjectDesc.Length; index++)
        {
            var attachedObject = arrayAttachedObjectDesc[index];
            BaseParaClient paraClient;

            paraClient = PtsContext.HandleToObject(arrayAttachedObjectDesc[index].pfsparaclient) as BaseParaClient;
            PTS.ValidateHandle(paraClient);

            textContentRange.Merge(paraClient.GetTextContentRange());
        }
    }

    internal void OnUIElementDesiredSizeChanged(object sender, DesiredSizeChangedEventArgs e)
    {
        StructuralCache.FormattingOwner.OnChildDesiredSizeChanged(e.Child);
    }


    private void EnsureLineProperties()
    {
        // We also need to recreate line properties if DPI has changed.
        if (_lineProperties == null || (_lineProperties != null &&
                                        _lineProperties.DefaultTextRunProperties.PixelsPerDip !=
                                        StructuralCache.TextFormatterHost.PixelsPerDip))
        {
            // For default text properties always set background to null.
            // REASON: If element associated with the text run is block element, ignore background
            //         brush, because it is handled by paragraph itself.

            // This textProperties object is eventually used in creation of LineProperties, which leads to creation of a TextMarkerSource. TextMarkerSource relies on PixelsPerDip
            // from TextProperties, therefore it must be set here properly.

            TextProperties defaultTextProperties = new(Element, StaticTextPointer.Null, false /* inline objects */,
                false /* get background */,
                StructuralCache.TextFormatterHost.PixelsPerDip);

            _lineProperties =
                new LineProperties(Element, StructuralCache.FormattingOwner, defaultTextProperties,
                    null); // No marker properties

            var isHyphenationEnabled = (bool)Element.GetValue(Block.IsHyphenationEnabledProperty);
            if (isHyphenationEnabled) _lineProperties.Hyphenator = StructuralCache.Hyphenator;
        }
    }

    private void SubmitEmbeddedObjects<T>(ref List<T> objectsCached, int dcpStart, int dcpLim, List<T> objectsNew)
        where T : EmbeddedObject
    {
        ErrorHandler.Assert(objectsNew == null || (objectsNew[0].Dcp >= dcpStart && objectsNew[^1].Dcp <= dcpLim),
            ErrorHandler.SubmitInvalidList);

        // Make sure that cached objects array exists
        if (objectsCached == null)
        {
            if (objectsNew == null)
                // Nothing to do
                return;
            objectsCached = new List<T>(objectsNew.Count);
        }

        // Find affected range of cached objects
        var end = objectsCached.Count;
        while (end > 0 && objectsCached[end - 1].Dcp >= dcpLim) --end;
        var start = end;
        while (start > 0 && objectsCached[start - 1].Dcp >= dcpStart) --start;

        // There are 3 situations, which may happen when submitting embedded objects:
        // (1) Only remove obsolete objects (no objects to add)
        // (2) Only add new objects (no objects are obsolete)
        // (3) Merge new objects into existing list (may add and remove objects)
        if (objectsNew == null)
        {
            // (1) Only remove obsolete objects (no objects to add)
            for (var index = start; index < end; index++) objectsCached[index].Dispose();
            objectsCached.RemoveRange(start, end - start);
        }
        else if (end == start)
        {
            // (2) Only add new objects (no objects are obsolete)
            objectsCached.InsertRange(start, objectsNew);
        }
        else
        {
            // (3) Merge new objects into existing list (may add and remove objects)
            var idxNew = 0;
            while (start < end)
            {
                // Iterate through list of existing objects, which are affected by the
                // change range. There are 2 possibilities:
                // (1) There is matching object in the list of new objects.
                // (2) The object is obsolete, it should be removed.
                var oldEmbeddedObject = objectsCached[start];
                var idx = idxNew;
                while (idx < objectsNew.Count)
                {
                    var newEmbeddedObject = objectsNew[idx];
                    if (oldEmbeddedObject.Element == newEmbeddedObject.Element)
                    {
                        // (1) There is matching object in the list of new objects.
                        //     In this case:
                        //     * insert all preceding objects from new object list
                        //     * update object information
                        if (idx > idxNew)
                        {
                            objectsCached.InsertRange(start, objectsNew.GetRange(idxNew, idx - idxNew));
                            end += idx - idxNew;
                            start += idx - idxNew;
                        }

                        oldEmbeddedObject.Update(newEmbeddedObject);
                        objectsNew[idx] = oldEmbeddedObject;
                        idxNew = idx + 1;
                        ++start;
                        // Dispose unused EmbeddedObject
                        newEmbeddedObject.Dispose();
                        break;
                    }

                    ++idx;
                }

                if (idx >= objectsNew.Count)
                {
                    // (2) The object is obsolete - remove it.
                    objectsCached[start].Dispose();
                    objectsCached.RemoveAt(start);
                    --end;
                }
            }

            if (idxNew < objectsNew.Count)
                // If we have any objects left in the new object list, insert them.
                objectsCached.InsertRange(end, objectsNew.GetRange(idxNew, objectsNew.Count - idxNew));
        }
    }


    private void UpdateEmbeddedObjectsCache<T>(
        ref List<T> objectsCached,
        int dcpStart,
        int cchDeleted,
        int cchDiff) where T : EmbeddedObject
    {
        if (objectsCached != null)
        {
            // Find the first and last affected object
            var first = 0;
            while (first < objectsCached.Count && objectsCached[first].Dcp < dcpStart) ++first;
            var last = first;
            while (last < objectsCached.Count && objectsCached[last].Dcp < dcpStart + cchDeleted) ++last;

            // Remove obsolete embedded objects
            if (first != last)
            {
                for (var index = first; index < last; index++) objectsCached[index].Dispose();
                objectsCached.RemoveRange(first, last - first);
            }

            // Update dcp of all objects following dirty range
            while (last < objectsCached.Count)
            {
                objectsCached[last].Dcp += cchDiff;
                ++last;
            }

            if (objectsCached.Count == 0) objectsCached = null;
        }
    }

    private TextParagraphProperties GetLineProperties(bool firstLine, int dcpLine)
    {
        EnsureLineProperties();

        if (firstLine && _lineProperties.HasFirstLineProperties)
        {
            // There are 2 situations, where PTS claims that it is the first line.
            // a) first complex composite line - only the first element
            //    should be treated as the first line.
            // b) paragraph nesting - if there are 2 or more TextParagraphs representing
            //    the same Element, only the first one has the first line properties.
            // In those cases need to ignore first line properties.
            if (dcpLine != 0)
            {
                // a) first complex composite line - only the first element
                //    should be treated as the first line.
                firstLine = false;
            }
            else
            {
                // b) paragraph nesting - if there are 2 or more TextParagraphs representing
                //    the same Element, only the first one has the first line properties.
                var cpElement =
                    TextContainerHelper.GetCPFromElement(StructuralCache.TextContainer, Element,
                        ElementEdge.AfterStart);
                if (cpElement < ParagraphStartCharacterPosition) firstLine = false;
            }

            // If we still have the first line, use first line properties.
            if (firstLine) return _lineProperties.FirstLineProps;
        }

        return _lineProperties;
    }
}