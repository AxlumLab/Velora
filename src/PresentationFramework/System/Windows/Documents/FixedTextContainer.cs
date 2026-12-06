// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MS.Internal.Documents;

namespace System.Windows.Documents;

internal sealed class FixedTextContainer : ITextContainer
{
    private readonly DependencyObject _parent;
    private FixedElement _containerElement;
    private FixedTextPointer _end;


    private FixedDocument _fixedPanel; // the fixed document

    private FixedTextBuilder _fixedTextBuilder; // heuristics to build text stream from fixed document

    // Collection of highlights applied to TextContainer content.
    private Highlights _highlights;
    private FixedTextPointer _start;

    // TextView associated with this TextContainer.

    internal FixedTextContainer(DependencyObject parent)
    {
        Debug.Assert(parent != null && parent is FixedDocument);
        _parent = parent;
        _CreateEmptyContainer();
    }


    // Return the Fixed Document
    internal FixedDocument FixedDocument
    {
        get
        {
            if (_fixedPanel == null)
                if (_parent is FixedDocument)
                    _fixedPanel = (FixedDocument)_parent;

            return _fixedPanel;
        }
    }

    internal FixedTextBuilder FixedTextBuilder
    {
        get
        {
            Debug.Assert(_fixedTextBuilder != null);
            return _fixedTextBuilder;
        }
    }

    internal FixedElement ContainerElement
    {
        get
        {
            Debug.Assert(_containerElement != null);
            return _containerElement;
        }
    }

    internal Highlights Highlights
    {
        get
        {
            _highlights ??= new Highlights(this);

            return _highlights;
        }
    }

    // TextSelection associated with this container.
    internal ITextSelection TextSelection { get; private set; }


    //
    // This is readonly Text OM. All modification methods returns false
    //

    void ITextContainer.BeginChange()
    {
    }

    void ITextContainer.BeginChangeNoUndo()
    {
        // We don't support undo, so follow the BeginChange codepath.
        ((ITextContainer)this).BeginChange();
    }

    void ITextContainer.EndChange()
    {
        ((ITextContainer)this).EndChange(false /* skipEvents */);
    }

    void ITextContainer.EndChange(bool skipEvents)
    {
    }

    // Allocate a new ITextPointer at the specified offset.
    // Equivalent to this.Start.CreatePointer(offset), but does not
    // necessarily allocate this.Start.
    ITextPointer ITextContainer.CreatePointerAtOffset(int offset, LogicalDirection direction)
    {
        return ((ITextContainer)this).Start.CreatePointer(offset, direction);
    }

    // Not Implemented.
    ITextPointer ITextContainer.CreatePointerAtCharOffset(int charOffset, LogicalDirection direction)
    {
        throw new NotImplementedException();
    }

    ITextPointer ITextContainer.CreateDynamicTextPointer(StaticTextPointer position, LogicalDirection direction)
    {
        return ((ITextPointer)position.Handle0).CreatePointer(direction);
    }

    StaticTextPointer ITextContainer.CreateStaticPointerAtOffset(int offset)
    {
        return new StaticTextPointer(this,
            ((ITextContainer)this).CreatePointerAtOffset(offset, LogicalDirection.Forward));
    }

    TextPointerContext ITextContainer.GetPointerContext(StaticTextPointer pointer, LogicalDirection direction)
    {
        return ((ITextPointer)pointer.Handle0).GetPointerContext(direction);
    }

    int ITextContainer.GetOffsetToPosition(StaticTextPointer position1, StaticTextPointer position2)
    {
        return ((ITextPointer)position1.Handle0).GetOffsetToPosition((ITextPointer)position2.Handle0);
    }

    int ITextContainer.GetTextInRun(StaticTextPointer position, LogicalDirection direction, char[] textBuffer,
        int startIndex, int count)
    {
        return ((ITextPointer)position.Handle0).GetTextInRun(direction, textBuffer, startIndex, count);
    }

    object ITextContainer.GetAdjacentElement(StaticTextPointer position, LogicalDirection direction)
    {
        return ((ITextPointer)position.Handle0).GetAdjacentElement(direction);
    }

    DependencyObject ITextContainer.GetParent(StaticTextPointer position)
    {
        return null;
    }

    StaticTextPointer ITextContainer.CreatePointer(StaticTextPointer position, int offset)
    {
        return new StaticTextPointer(this, ((ITextPointer)position.Handle0).CreatePointer(offset));
    }

    StaticTextPointer ITextContainer.GetNextContextPosition(StaticTextPointer position, LogicalDirection direction)
    {
        return new StaticTextPointer(this, ((ITextPointer)position.Handle0).GetNextContextPosition(direction));
    }

    int ITextContainer.CompareTo(StaticTextPointer position1, StaticTextPointer position2)
    {
        return ((ITextPointer)position1.Handle0).CompareTo((ITextPointer)position2.Handle0);
    }

    int ITextContainer.CompareTo(StaticTextPointer position1, ITextPointer position2)
    {
        return ((ITextPointer)position1.Handle0).CompareTo(position2);
    }

    object ITextContainer.GetValue(StaticTextPointer position, DependencyProperty formattingProperty)
    {
        return ((ITextPointer)position.Handle0).GetValue(formattingProperty);
    }


    bool ITextContainer.IsReadOnly => true;

    ITextPointer ITextContainer.Start
    {
        get
        {
            Debug.Assert(_start != null);
            return _start;
        }
    }


    ITextPointer ITextContainer.End
    {
        get
        {
            Debug.Assert(_end != null);
            return _end;
        }
    }

    uint ITextContainer.Generation =>
        // For read-only content, return some constant value.
        0;

    Highlights ITextContainer.Highlights => Highlights;

    DependencyObject ITextContainer.Parent => _parent;

    // TextEditor owns setting and clearing this property inside its
    // ctor/OnDetach methods.
    ITextSelection ITextContainer.TextSelection
    {
        get => TextSelection;
        set => TextSelection = value;
    }

    // Optional undo manager, always null for this ITextContainer.
    UndoManager ITextContainer.UndoManager => null;

    // <see cref="System.Windows.Documents.ITextContainer/>
    ITextView ITextContainer.TextView { get; set; }

    // Count of symbols in this tree, equivalent to this.Start.GetOffsetToPosition(this.End),
    // but doesn't necessarily allocate anything.
    int ITextContainer.SymbolCount => ((ITextContainer)this).Start.GetOffsetToPosition(((ITextContainer)this).End);

    // Not implemented.
    int ITextContainer.IMECharCount => throw new NotImplementedException();


    public event EventHandler Changing
    {
        add { }
        remove { }
    }

    public event TextContainerChangeEventHandler Change
    {
        add { }
        remove { }
    }

    public event TextContainerChangedEventHandler Changed
    {
        add { }
        remove { }
    }


    internal FixedTextPointer VerifyPosition(ITextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);

        if (position.TextContainer != this)
            throw new ArgumentException(SR.Format(SR.NotInAssociatedContainer, "position"));


        if (position is not FixedTextPointer ftp)
            throw new ArgumentException(SR.Format(SR.BadFixedTextPosition, "position"));

        return ftp;
    }


    internal int GetPageNumber(ITextPointer textPointer)
    {
        var pageNumber = int.MaxValue;

        if (textPointer is FixedTextPointer fixedTextPointer)
        {
            if (fixedTextPointer.CompareTo(((ITextContainer)this).Start) == 0)
            {
                pageNumber = 0;
            }
            else if (fixedTextPointer.CompareTo(((ITextContainer)this).End) == 0)
            {
                pageNumber = FixedDocument.PageCount - 1;
            }
            else
            {
                fixedTextPointer.FlowPosition.GetFlowNode(fixedTextPointer.LogicalDirection, out var flowNode,
                    out var flowOffset);


                if (flowNode.Type == FlowNodeType.Boundary)
                {
                    if (flowNode.Fp > 0)
                        //Document end boundary node
                        pageNumber = FixedDocument.PageCount - 1;
                    else
                        //Document start boundary node
                        pageNumber = 0;
                }
                else if (flowNode.Type is FlowNodeType.Virtual or FlowNodeType.Noop)
                {
                    pageNumber = (int)flowNode.Cookie;
                }
                else if (flowNode.Cookie is FixedElement fixedElement)
                {
                    pageNumber = fixedElement.PageIndex;
                }
                else
                {
                    var res = FixedTextBuilder.GetFixedPosition(fixedTextPointer.FlowPosition,
                        fixedTextPointer.LogicalDirection, out var fixPos);
                    Debug.Assert(res);
                    if (res) pageNumber = fixPos.Page;
                }
            }
        }

        return pageNumber;
    }

    // Get the highlights, in Glyphs granularity, that covers this range
    internal void GetMultiHighlights(FixedTextPointer start, FixedTextPointer end,
        Dictionary<FixedPage, ArrayList> highlights, FixedHighlightType t,
        Brush foregroundBrush, Brush backgroundBrush)
    {
        Debug.Assert(highlights != null);
        if (start.CompareTo(end) > 0)
        {
            // make sure start <= end
            var temp = start;
            start = end;
            end = temp;
        }

        //Start and end indices in selection for first and last FixedSOMElements respectively
        if (_GetFixedNodesForFlowRange(start, end, out var elements, out var startIndex, out var endIndex))
            for (var i = 0; i < elements.Length; i++)
            {
                var elem = elements[i];

                var fn = elem.FixedNode;
                // Get the FixedPage if possible
                var page = FixedDocument.SyncGetPageWithCheck(fn.Page);
                if (page == null) continue;

                var o = page.GetElement(fn);
                if (o == null) continue;

                var beginOffset = 0;
                int endOffset;
                UIElement e;
                if (o is Image or Path)
                {
                    e = (UIElement)o;
                    endOffset = 1;
                }
                else
                {
                    if (o is not Glyphs g) continue;
                    e = (UIElement)o;
                    beginOffset = elem.StartIndex;
                    endOffset = elem.EndIndex;
                }

                if (i == 0) beginOffset = startIndex;

                if (i == elements.Length - 1) endOffset = endIndex;

                ArrayList lfs;
                if (highlights.ContainsKey(page))
                {
                    lfs = highlights[page];
                }
                else
                {
                    lfs = new ArrayList();
                    highlights.Add(page, lfs);
                }

                if (elem is FixedSOMTextRun textRun && textRun.IsReversed)
                {
                    var oldBeginOffset = beginOffset;
                    beginOffset = elem.EndIndex - endOffset;
                    endOffset = elem.EndIndex - oldBeginOffset;
                }

                FixedHighlight fh = new(e, beginOffset, endOffset, t, foregroundBrush, backgroundBrush);
                lfs.Add(fh);
            }
    }


    private void _CreateEmptyContainer()
    {
        // new text builder with map
        _fixedTextBuilder = new FixedTextBuilder(this);

        // create initial TextPointer and container element
        _start = new FixedTextPointer(false, LogicalDirection.Backward,
            new FlowPosition(this, FixedTextBuilder.FixedFlowMap.FlowStartEdge, 1));
        _end = new FixedTextPointer(false, LogicalDirection.Forward,
            new FlowPosition(this, FixedTextBuilder.FixedFlowMap.FlowEndEdge, 0));

        _containerElement = new FixedElement(FixedElement.ElementType.Container, _start, _end, int.MaxValue);
        _start.FlowPosition.AttachElement(_containerElement);
        _end.FlowPosition.AttachElement(_containerElement);
    }

    internal void OnNewFlowElement(FixedElement parentElement, FixedElement.ElementType elementType,
        FlowPosition pStart, FlowPosition pEnd, object source, int pageIndex)
    {
        FixedTextPointer eStart = new(false, LogicalDirection.Backward, pStart);
        FixedTextPointer eEnd = new(false, LogicalDirection.Forward, pEnd);
        FixedElement e = new(elementType, eStart, eEnd, pageIndex);
        if (source != null) e.Object = source;
        // hook up logical tree
        parentElement.Append(e);

        // attach element to flownode for faster lookup later.
        pStart.AttachElement(e);
        pEnd.AttachElement(e);
    }


    // given a TextPointer range, find out all fixed position included in this range and
    // offset into the begin and end fixed element
    private bool _GetFixedNodesForFlowRange(ITextPointer start, ITextPointer end, out FixedSOMElement[] elements,
        out int startIndex, out int endIndex)
    {
        Debug.Assert(start.CompareTo(end) <= 0);
        elements = null;
        startIndex = 0;
        endIndex = 0;

        if (start.CompareTo(end) == 0) return false;

        var pStart = (FixedTextPointer)start;
        var pEnd = (FixedTextPointer)end;

        return FixedTextBuilder.GetFixedNodesForFlowRange(pStart.FlowPosition, pEnd.FlowPosition, out elements,
            out startIndex, out endIndex);
    } //endofGetFixedNodes
}