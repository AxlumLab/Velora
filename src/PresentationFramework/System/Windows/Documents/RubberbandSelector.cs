// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MS.Internal;
using MS.Internal.Documents;
// For Invariant.Assert
// Canvas
// CharacterHit

namespace System.Windows.Documents;

internal sealed class RubberbandSelector
{
    private bool _isSelecting; // true if mouse is down and we are currently drawing the box
    private Point _origin; // point where we started dragging
    private int _pageIndex; // index of _page

    private FixedDocument _panel; // FixedDocument on which we are selecting
    private UIElement _scope; // element to which we are attached
    private Rect _selectionRect; // rectangle in page coordinates, or empty
    private FrameworkElement _uiScope; // parent of _scope, if _scope is a DocumentGrid.

    internal FixedPage Page { get; private set; }

    internal Rect SelectionRect => _selectionRect;

    internal bool HasSelection => Page != null && _panel != null && !_selectionRect.IsEmpty;

    internal void ClearSelection()
    {
        if (HasSelection)
        {
            var p = Page;
            Page = null;
            UpdateHighlightVisual(p);
        }

        _selectionRect = Rect.Empty;
    }

    internal void AttachRubberbandSelector(FrameworkElement scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        ClearSelection();
        scope.MouseLeftButtonDown += OnLeftMouseDown;
        scope.MouseLeftButtonUp += OnLeftMouseUp;
        scope.MouseMove += OnMouseMove;
        scope.QueryCursor += OnQueryCursor;
        scope.Cursor = null; // Cursors.Cross;

        //If the passed-in scope is DocumentGrid, we want to
        //attach our commands to its DocumentViewerOwner, since
        //DocumentGrid is not focusable by default.
        if (scope is DocumentGrid)
        {
            _uiScope = ((DocumentGrid)scope).DocumentViewerOwner;
            Invariant.Assert(_uiScope != null, "DocumentGrid's DocumentViewerOwner cannot be null.");
        }
        else
        {
            _uiScope = scope;
        }

        //Attach the RubberBandSelector's Copy command to the UIScope.
        CommandBinding binding = new(ApplicationCommands.Copy);
        binding.Executed += OnCopy;
        binding.CanExecute += QueryCopy;
        _uiScope.CommandBindings.Add(binding);

        _scope = scope;
    }

    internal void DetachRubberbandSelector()
    {
        ClearSelection();

        if (_scope != null)
        {
            _scope.MouseLeftButtonDown -= OnLeftMouseDown;
            _scope.MouseLeftButtonUp -= OnLeftMouseUp;
            _scope.MouseMove -= OnMouseMove;
            _scope.QueryCursor -= OnQueryCursor;
            _scope = null;
        }

        if (_uiScope != null)
        {
            var commandBindings = _uiScope.CommandBindings;
            foreach (CommandBinding binding in commandBindings)
                if (binding.Command == ApplicationCommands.Copy)
                {
                    binding.Executed -= OnCopy;
                    binding.CanExecute -= QueryCopy;
                }

            _uiScope = null;
        }
    }

    // extends current selection to point
    private void ExtendSelection(Point pt)
    {
        // clip to page
        var pageSize = _panel.ComputePageSize(Page);

        if (pt.X < 0)
            pt.X = 0;
        else if (pt.X > pageSize.Width) pt.X = pageSize.Width;

        if (pt.Y < 0)
            pt.Y = 0;
        else if (pt.Y > pageSize.Height) pt.Y = pageSize.Height;

        //create rectangle extending from selection origin to current point
        _selectionRect = new Rect(_origin, pt);

        UpdateHighlightVisual(Page);
    }

    //redraws highlights on page
    private void UpdateHighlightVisual(FixedPage page)
    {
        if (page != null)
        {
            var hv = HighlightVisual.GetHighlightVisual(page);
            hv?.UpdateRubberbandSelection(this);
        }
    }

    private void OnCopy(object sender, ExecutedRoutedEventArgs e)
    {
        if (HasSelection && _selectionRect.Width > 0 && _selectionRect.Height > 0)
        {
            //Copy to clipboard
            IDataObject dataObject;
            var textString = GetText();
            object bmp = null;

            bmp = SystemDrawingHelper.GetBitmapFromBitmapSource(GetImage());

            dataObject = new DataObject();
            // Order of data is irrelevant, the pasting application will determine format
            dataObject.SetData(DataFormats.Text, textString, true);
            dataObject.SetData(DataFormats.UnicodeText, textString, true);
            if (bmp != null) dataObject.SetData(DataFormats.Bitmap, bmp, true);

            try
            {
                Clipboard.SetDataObject(dataObject, true);
            }
            catch (ExternalException)
            {
                // Clipboard is failed to set the data object.
            }
        }
    }

    //gets snapshot image
    private BitmapSource GetImage()
    {
        //get copy of page
        var v = GetVisual(-_selectionRect.Left, -_selectionRect.Top);

        //create image of appropriate size
        double dpi = 96; // default screen dpi, in fact no other dpi seems to work if you want something at 100% scale
        var scale = dpi / 96.0;
        RenderTargetBitmap data = new((int)(scale * _selectionRect.Width), (int)(scale * _selectionRect.Height), dpi,
            dpi, PixelFormats.Pbgra32);

        data.Render(v);
        return data;
    }

    private Visual GetVisual(double offsetX, double offsetY)
    {
        ContainerVisual root = new();
        DrawingVisual visual = new();

        root.Children.Add(visual);
        visual.Offset = new Vector(offsetX, offsetY);

        var dc = visual.RenderOpen();
        dc.DrawDrawing(Page.GetDrawing());
        dc.Close();

        var vc = Page.Children;
        foreach (UIElement child in vc) CloneVisualTree(visual, child);

        return root;
    }

    private void CloneVisualTree(ContainerVisual parent, Visual old)
    {
        DrawingVisual visual = new();
        parent.Children.Add(visual);

        visual.Clip = VisualTreeHelper.GetClip(old);
        visual.Offset = VisualTreeHelper.GetOffset(old);
        visual.Transform = VisualTreeHelper.GetTransform(old);
        visual.Opacity = VisualTreeHelper.GetOpacity(old);
        visual.OpacityMask = VisualTreeHelper.GetOpacityMask(old);

#pragma warning disable 0618
        visual.BitmapEffectInput = VisualTreeHelper.GetBitmapEffectInput(old);
        visual.BitmapEffect = VisualTreeHelper.GetBitmapEffect(old);
#pragma warning restore 0618

        // snapping guidelines??

        var dc = visual.RenderOpen();
        dc.DrawDrawing(old.GetDrawing());
        dc.Close();

        var count = VisualTreeHelper.GetChildrenCount(old);
        for (var i = 0; i < count; i++)
        {
            var child = old.InternalGetVisualChild(i);
            CloneVisualTree(visual, child);
        }
    }

    //gets text within selected area
    private string GetText()
    {
        var top = _selectionRect.Top;
        var bottom = _selectionRect.Bottom;
        var left = _selectionRect.Left;
        var right = _selectionRect.Right;

        double lastBaseline = 0;
        double baseline = 0;
        double lastHeight = 0;
        double height = 0;

        var nChildren = Page.Children.Count;
        ArrayList ranges = new(); //text ranges in area

        var nodesInLine = _panel.FixedContainer.FixedTextBuilder.GetFirstLine(_pageIndex);

        while (nodesInLine != null && nodesInLine.Length > 0)
        {
            TextPositionPair textRange = null; //current text range

            foreach (var node in nodesInLine)
            {
                var g = Page.GetGlyphsElement(node);
                if (g != null)
                {
                    //first and last index in range
                    //is the end of this glyphs included in selection?
                    if (IntersectGlyphs(g, top, left, bottom, right, out var begin, out var end, out var includeEnd,
                            out baseline, out height))
                    {
                        if (textRange == null || begin > 0)
                        {
                            //begin new text range
                            textRange = new TextPositionPair
                            {
                                first = _GetTextPosition(node, begin)
                            };
                            ranges.Add(textRange);
                        }

                        textRange.second = _GetTextPosition(node, end);

                        if (!includeEnd)
                            // so future textRanges aren't concatenated with this one
                            textRange = null;
                    }
                    else
                    {
                        //this Glyphs completely outside selected region
                        textRange = null;
                    }

                    lastBaseline = baseline;
                    lastHeight = height;
                }
            }

            var count = 1;
            nodesInLine = _panel.FixedContainer.FixedTextBuilder.GetNextLine(nodesInLine[0], true, ref count);
        }

        var text = "";
        foreach (TextPositionPair range in ranges)
        {
            Debug.Assert(range.first != null && range.second != null);
            text = $"{text}{TextRangeBase.GetTextInternal(range.first, range.second)}\r\n"; //CRLF
        }

        return text;
    }

    private ITextPointer _GetTextPosition(FixedNode node, int charIndex)
    {
        FixedPosition fixedPosition = new(node, charIndex);

        // Create a FlowPosition to represent this fixed position
        var flowHit = _panel.FixedContainer.FixedTextBuilder.CreateFlowPosition(fixedPosition);
        if (flowHit != null)
            // Create a TextPointer from the flow position
            return new FixedTextPointer(false, LogicalDirection.Forward, flowHit);
        return null;
    }


    //determines whether and where a rectangle intersects a Glyphs
    private bool IntersectGlyphs(Glyphs g, double top, double left, double bottom, double right, out int begin,
        out int end, out bool includeEnd, out double baseline, out double height)
    {
        begin = 0;
        end = 0;
        includeEnd = false;

        var run = g.ToGlyphRun();
        var boundingRect = run.ComputeAlignmentBox();
        boundingRect.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);

        //useful for same line detection
        baseline = run.BaselineOrigin.Y;
        height = boundingRect.Height;

        var centerLine = boundingRect.Y + .5 * boundingRect.Height;
        var t = g.TransformToAncestor(Page);

        t.TryTransform(new Point(boundingRect.Left, centerLine), out var pt1);
        t.TryTransform(new Point(boundingRect.Right, centerLine), out var pt2);

        double dStart, dEnd;

        var cross = false;
        if (pt1.X < left)
        {
            if (pt2.X < left) return false;
            cross = true;
        }
        else if (pt1.X > right)
        {
            if (pt2.X > right) return false;
            cross = true;
        }
        else if (pt2.X < left || pt2.X > right)
        {
            cross = true;
        }

        if (cross)
        {
            var d1 = (left - pt1.X) / (pt2.X - pt1.X);
            var d2 = (right - pt1.X) / (pt2.X - pt1.X);
            if (d2 > d1)
            {
                dStart = d1;
                dEnd = d2;
            }
            else
            {
                dStart = d2;
                dEnd = d1;
            }
        }
        else
        {
            dStart = 0;
            dEnd = 1;
        }

        cross = false;
        if (pt1.Y < top)
        {
            if (pt2.Y < top) return false;
            cross = true;
        }
        else if (pt1.Y > bottom)
        {
            if (pt2.Y > bottom) return false;
            cross = true;
        }
        else if (pt2.Y < top || pt2.Y > bottom)
        {
            cross = true;
        }

        if (cross)
        {
            var d1 = (top - pt1.Y) / (pt2.Y - pt1.Y);
            var d2 = (bottom - pt1.Y) / (pt2.Y - pt1.Y);
            if (d2 > d1)
            {
                if (d1 > dStart) dStart = d1;
                if (d2 < dEnd) dEnd = d2;
            }
            else
            {
                if (d2 > dStart) dStart = d2;
                if (d1 < dEnd) dEnd = d1;
            }
        }

        dStart = boundingRect.Left + boundingRect.Width * dStart;
        dEnd = boundingRect.Left + boundingRect.Width * dEnd;

        var leftToRight = (run.BidiLevel & 1) == 0;

        begin = GlyphRunHitTest(run, dStart, leftToRight);
        end = GlyphRunHitTest(run, dEnd, leftToRight);

        if (begin > end)
        {
            var temp = begin;
            begin = end;
            end = temp;
        }

        Debug.Assert(end >= begin);

        var characterCount = run.Characters == null ? 0 : run.Characters.Count;
        includeEnd = end == characterCount;

        return true;
    }

    //Returns the character offset in a GlyphRun given an X position
    private int GlyphRunHitTest(GlyphRun run, double xoffset, bool LTR)
    {
        var distance = LTR ? xoffset - run.BaselineOrigin.X : run.BaselineOrigin.X - xoffset;
        var hit = run.GetCaretCharacterHitFromDistance(distance, out var isInside);
        return hit.FirstCharacterIndex + hit.TrailingLength;
    }

    //queryenabled handler for copy command
    private void QueryCopy(object sender, CanExecuteRoutedEventArgs e)
    {
        if (HasSelection) e.CanExecute = true;
    }

    private void OnLeftMouseDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;

        var dp = GetFixedPanelDocumentPage(e.GetPosition(_scope));
        if (dp != null)
        {
            //give focus to the UI Scope so that actions like
            //Copy will work after making a selection.
            _uiScope.Focus();

            //turn on mouse capture
            _scope.CaptureMouse();

            ClearSelection();

            //mark start position
            _panel = dp.Owner;
            Page = dp.FixedPage;
            _isSelecting = true;
            _origin = e.GetPosition(Page);
            _pageIndex = dp.PageIndex;
        }
    }

    private void OnLeftMouseUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _scope.ReleaseMouseCapture();

        if (_isSelecting)
        {
            _isSelecting = false;
            if (Page != null) ExtendSelection(e.GetPosition(Page));
        }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        e.Handled = true;

        if (e.LeftButton == MouseButtonState.Released)
            _isSelecting = false;
        else if (_isSelecting)
            if (Page != null)
                ExtendSelection(e.GetPosition(Page));
    }

    private void OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        if (_isSelecting || GetFixedPanelDocumentPage(e.GetPosition(_scope)) != null)
            e.Cursor = Cursors.Cross;
        else
            e.Cursor = Cursors.Arrow;

        e.Handled = true;
    }

    private FixedDocumentPage GetFixedPanelDocumentPage(Point pt)
    {
        if (_scope is DocumentGrid mpScope)
        {
            var dp = mpScope.GetDocumentPageFromPoint(pt);
            var fdp = dp as FixedDocumentPage;
            if (fdp == null)
                if (dp is FixedDocumentSequenceDocumentPage fdsdp)
                    fdp = fdsdp.ChildDocumentPage as FixedDocumentPage;

            return fdp;
        }

        return null;
    }

    // a lightweight TextRange like class used in GetText.  We needed a class
    // here because we needed this to be a reference type.
    private class TextPositionPair
    {
        public ITextPointer first;
        public ITextPointer second;
    }
}