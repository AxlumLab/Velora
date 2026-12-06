// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: BaseParagraph represents a paragraph corresponding to part
//              of a text based content.
//

using System.Windows;
using System.Windows.Documents;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal abstract class BaseParagraph : UnmanagedHandle
{
    protected readonly DependencyObject _element;
    protected readonly StructuralCache _structuralCache;


    internal BaseParagraph Next;
    internal BaseParagraph Previous;

    protected PTS.FSKCHANGE _changeType;

    protected int _lastFormatCch;
    protected bool _stopAsking;


    protected BaseParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(structuralCache.PtsContext)
    {
        _element = element;
        _structuralCache = structuralCache;
        _changeType = PTS.FSKCHANGE.fskchNone;
        _stopAsking = false;

        UpdateLastFormatPositions();
    }


    internal int ParagraphStartCharacterPosition
    {
        get
        {
            // This is done here, rather than deriving for two reasons - This is special cased for text paragraph - no other 
            // paras should use their cps in this way, and this is also not a virtual method, so can be used from C'Tor.
            if (this is TextParagraph)
                return TextContainerHelper.GetCPFromElement(StructuralCache.TextContainer, Element,
                    ElementEdge.AfterStart);

            return TextContainerHelper.GetCPFromElement(StructuralCache.TextContainer, Element,
                ElementEdge.BeforeStart);
        }
    }

    internal int ParagraphEndCharacterPosition
    {
        get
        {
            // This is done here, rather than deriving for two reasons - This is special cased for text paragraph - no other 
            // paras should use their cps in this way, and this is also not a virtual method, so can be used from C'Tor.
            if (this is TextParagraph)
                return TextContainerHelper.GetCPFromElement(StructuralCache.TextContainer, Element,
                    ElementEdge.BeforeEnd);

            return TextContainerHelper.GetCPFromElement(StructuralCache.TextContainer, Element, ElementEdge.AfterEnd);
        }
    }

    internal int Cch
    {
        get
        {
            var cch = TextContainerHelper.GetCchFromElement(StructuralCache.TextContainer, Element);

            // This is done here, rather than deriving for two reasons - This is special cased for text paragraph - no other 
            // paras should use their cps in this way, and this is also not a virtual method, so can be used from C'Tor.
            if (this is TextParagraph && Element is TextElement)
            {
                Invariant.Assert(cch >= 2);
                cch -= 2;
            }

            return cch;
        }
    }

    internal int LastFormatCch => _lastFormatCch;


    internal StructuralCache StructuralCache => _structuralCache;

    internal DependencyObject Element => _element;


    internal virtual void UpdGetParaChange(
        out PTS.FSKCHANGE fskch,
        out int fNoFurtherChanges)
    {
        fskch = _changeType;
        fNoFurtherChanges = PTS.FromBoolean(_stopAsking);

#if TEXTPANELLAYOUTDEBUG
        if (StructuralCache.CurrentFormatContext.IncrementalUpdate)
        {
            TextPanelDebug.Log("Para.UpdGetParaChange, Para=" + this.GetType().Name + " Change=" + _changeType.ToString(), TextPanelDebug.Category.ContentChange);
        }
#endif
    }

    internal virtual void CollapseMargin(
        BaseParaClient paraClient,
        MarginCollapsingState mcs,
        uint fswdir,
        bool suppressTopSpace,
        out int dvr)
    {
        // Suppress top space only in paginated scenarios.
        dvr = mcs == null || suppressTopSpace ? 0 : mcs.Margin;
    }

    internal abstract void GetParaProperties(
        ref PTS.FSPAP fspap);

    internal abstract void CreateParaclient(
        out IntPtr pfsparaclient);


    internal virtual void SetUpdateInfo(PTS.FSKCHANGE fskch, bool stopAsking)
    {
        _changeType = fskch;
        _stopAsking = stopAsking;
    }

    internal virtual void ClearUpdateInfo()
    {
        _changeType = PTS.FSKCHANGE.fskchNone;
        _stopAsking = true;
    }

    internal virtual bool InvalidateStructure(int startPosition)
    {
        Debug.Assert(ParagraphEndCharacterPosition >= startPosition);
        var openEdgeCp =
            TextContainerHelper.GetCPFromElement(StructuralCache.TextContainer, Element, ElementEdge.BeforeStart);
        return openEdgeCp == startPosition;
    }

    internal virtual void InvalidateFormatCache()
    {
    }

    internal void UpdateLastFormatPositions()
    {
        _lastFormatCch = Cch;
    }


    protected void GetParaProperties(ref PTS.FSPAP fspap, bool ignoreElementProps)
    {
        if (!ignoreElementProps)
        {
            fspap.fKeepWithNext = PTS.FromBoolean(DynamicPropertyReader.GetKeepWithNext(_element));
            // Can be broken only if Block.BreakPageBefore is set
            fspap.fBreakPageBefore = _element is Block
                ? PTS.FromBoolean(StructuralCache.CurrentFormatContext.FinitePage && ((Block)_element).BreakPageBefore)
                : PTS.FromBoolean(false);
            // Can be broken only if Block.BreakColumnBefore is set
            fspap.fBreakColumnBefore = _element is Block
                ? PTS.FromBoolean(((Block)_element).BreakColumnBefore)
                : PTS.FromBoolean(false);
        }
    }
}