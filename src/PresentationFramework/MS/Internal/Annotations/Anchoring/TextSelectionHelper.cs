// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//     TextSelectionHelper is a helper class used by TextSelectionProvcrssor
//     and DynamicSelectionProcessor
//
//

using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;

namespace MS.Internal.Annotations.Anchoring;

internal class TextSelectionHelper
{
    private TextSelectionHelper()
    {
    }


    public static bool MergeSelections(object anchor1, object anchor2, out object newAnchor)
    {
        var firstAnchor = anchor1 as TextAnchor;
        var secondAnchor = anchor2 as TextAnchor;

        if (anchor1 != null && firstAnchor == null)
            throw new ArgumentException(SR.WrongSelectionType, $"anchor1: type = {anchor1.GetType()}");

        if (anchor2 != null && secondAnchor == null)
            throw new ArgumentException(SR.WrongSelectionType, $"Anchor2: type = {anchor2.GetType()}");

        if (firstAnchor == null)
        {
            newAnchor = secondAnchor;
            return newAnchor != null;
        }

        if (secondAnchor == null)
        {
            newAnchor = firstAnchor;
            return newAnchor != null;
        }

        newAnchor = TextAnchor.ExclusiveUnion(firstAnchor, secondAnchor);

        return true;
    }


    public static IList<DependencyObject> GetSelectedNodes(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);


        CheckSelection(selection, out var start, out var end, out var segments);

        IList<DependencyObject> list = new List<DependencyObject>();

        // If the selection is of length 0, then we simply add the parent of the
        // text container and return.
        if (start.CompareTo(end) == 0)
        {
            list.Add(((TextPointer)start).Parent);

            return list;
        }

        var current = (TextPointer)start.CreatePointer();
        while (((ITextPointer)current).CompareTo(end) < 0)
        {
            var node = current.Parent;

            if (!list.Contains(node)) list.Add(node);

            current.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        return list;
    }

    public static UIElement GetParent(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);


        CheckSelection(selection, out var start, out var end, out var segments);

        return GetParent(start);
    }


    public static UIElement GetParent(ITextPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);

        var document = pointer.TextContainer.Parent;
        var parent = PathNode.GetParent(document);

        if (parent is FlowDocumentScrollViewer scrollViewer) return (UIElement)scrollViewer.ScrollViewer.Content;

        // Special case - for paginated content we want the DocumentPageHost for the
        // specific page instead of the viewer.
        if (parent is DocumentViewerBase documentViewerBase)
        {
            // We get the content again here GetPointerPage handles
            // special cases like FixedDocumentSequences
            var content = GetPointerPage(pointer.CreatePointer(LogicalDirection.Forward), out var pageNumber);

            if (pageNumber >= 0)
            {
                foreach (var dpv in documentViewerBase.PageViews)
                    if (dpv.PageNumber == pageNumber)
                    {
                        // DPVs always have one child - the DocumentPageHost 
                        var count = VisualTreeHelper.GetChildrenCount(dpv);
                        Invariant.Assert(count == 1);
                        return VisualTreeHelper.GetChild(dpv, 0) as DocumentPageHost;
                    }

                // Page must not be visible.
                return null;
            }
        }

        return parent as UIElement;
    }

    public static Point GetAnchorPoint(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);


        if (selection is not TextAnchor anchor)
            throw new ArgumentException(SR.WrongSelectionType, nameof(selection));

        return GetAnchorPointForPointer(anchor.Start.CreatePointer(LogicalDirection.Forward));
    }

    public static Point GetAnchorPointForPointer(ITextPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);

        var rect = GetAnchorRectangle(pointer);

        if (rect != Rect.Empty) return new Point(rect.Left, rect.Top + rect.Height);

        return new Point(0, 0);
    }


    public static Point GetPointForPointer(ITextPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);

        var rect = GetAnchorRectangle(pointer);

        if (rect != Rect.Empty) return new Point(rect.Left, rect.Top + rect.Height / 2);

        return new Point(0, 0);
    }

    public static Rect GetAnchorRectangle(ITextPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);
        var extension = false;

        var textView = GetDocumentPageTextView(pointer);
        if (pointer.CompareTo(pointer.TextContainer.End) == 0)
        {
            //we can not get rectangle for the end of the TextContainer
            //so get the last symbol
            Point endPoint = new(double.MaxValue, double.MaxValue);
            pointer = textView.GetTextPositionFromPoint(endPoint, true);
            //we need to move the resulting rectangle at half space because
            //the geometry calculating function does the same
            extension = true;
        }

        if (textView != null && textView.IsValid && TextDocumentView.Contains(pointer, textView.TextSegments))
        {
            var rect = textView.GetRectangleFromTextPosition(pointer);
            if (extension && rect != Rect.Empty) rect.X += rect.Height / 2.0;
            return rect;
        }

        return Rect.Empty;
    }

    public static IDocumentPaginatorSource GetPointerPage(ITextPointer pointer, out int pageNumber)
    {
        Invariant.Assert(pointer != null, "unknown pointer");

        var idp = pointer.TextContainer.Parent as IDocumentPaginatorSource;
        if (idp is FixedDocument fixedDoc)
            if (fixedDoc.Parent is FixedDocumentSequence sequence)
                idp = sequence;

        Invariant.Assert(idp != null);
        pageNumber = idp.DocumentPaginator is DynamicDocumentPaginator ddp
            ? ddp.GetPageNumber((ContentPosition)pointer)
            : -1;

        return idp;
    }


    internal static void CheckSelection(object selection, out ITextPointer start, out ITextPointer end,
        out IList<TextSegment> segments)
    {
        if (selection is ITextRange textRange)
        {
            start = textRange.Start;
            end = textRange.End;
            segments = textRange.TextSegments;
        }
        else
        {
            if (selection is not TextAnchor textAnchor)
                throw new ArgumentException(SR.WrongSelectionType, nameof(selection));

            start = textAnchor.Start;
            end = textAnchor.End;
            segments = textAnchor.TextSegments;
        }
    }

    internal static ITextView GetDocumentPageTextView(ITextPointer pointer)
    {
        if (pointer.TextContainer.Parent is DependencyObject content)
            if (PathNode.GetParent(content) is FlowDocumentScrollViewer scrollViewer)
            {
                var provider = scrollViewer.ScrollViewer.Content as IServiceProvider;
                Invariant.Assert(provider != null, "FlowDocumentScrollViewer should be an IServiceProvider.");
                return provider.GetService(typeof(ITextView)) as ITextView;
            }

        var idp = GetPointerPage(pointer, out var pageNumber);
        if (idp != null && pageNumber >= 0)
        {
            var docPage = idp.DocumentPaginator.GetPage(pageNumber);
            if (docPage is IServiceProvider isp)
                return isp.GetService(typeof(ITextView)) as ITextView;
        }

        return null;
    }

    internal static List<ITextView> GetDocumentPageTextViews(TextSegment segment)
    {
        List<ITextView> res = null;
        int endPageNumber;

        //revert the logical direction of the pointers
        var start = segment.Start.CreatePointer(LogicalDirection.Forward);
        var end = segment.End.CreatePointer(LogicalDirection.Backward);

        if (start.TextContainer.Parent is DependencyObject content)
            if (PathNode.GetParent(content) is FlowDocumentScrollViewer scrollViewer)
            {
                var provider = scrollViewer.ScrollViewer.Content as IServiceProvider;
                Invariant.Assert(provider != null, "FlowDocumentScrollViewer should be an IServiceProvider.");
                res = new List<ITextView>(1);
                res.Add(provider.GetService(typeof(ITextView)) as ITextView);
                return res;
            }

        var idp = GetPointerPage(start, out var startPageNumber);
        endPageNumber = idp.DocumentPaginator is DynamicDocumentPaginator ddp
            ? ddp.GetPageNumber((ContentPosition)end)
            : -1;

        if (startPageNumber == -1 || endPageNumber == -1)
            // If either page couldn't be found, we return an empty list.  This
            // could be caused by a failure in paginating the document.
            res = new List<ITextView>(0);
        else if (startPageNumber == endPageNumber)
            res = ProcessSinglePage(idp, startPageNumber);
        else
            res = ProcessMultiplePages(idp, startPageNumber, endPageNumber);

        return res;
    }


    private static List<ITextView> ProcessSinglePage(IDocumentPaginatorSource idp, int pageNumber)
    {
        Invariant.Assert(idp != null, "IDocumentPaginatorSource is null");

        var docPage = idp.DocumentPaginator.GetPage(pageNumber);
        List<ITextView> res = null;
        if (docPage is IServiceProvider isp)
        {
            res = new List<ITextView>(1);
            if (isp.GetService(typeof(ITextView)) is ITextView view)
                res.Add(view);
        }

        return res;
    }

    private static List<ITextView> ProcessMultiplePages(IDocumentPaginatorSource idp, int startPageNumber,
        int endPageNumber)
    {
        Invariant.Assert(idp != null, "IDocumentPaginatorSource is null");

        //now get available views
        var viewer = PathNode.GetParent(idp as DependencyObject) as DocumentViewerBase;
        Invariant.Assert(viewer != null, "DocumentViewer not found");

        // If the pages for the text segment are reversed (possibly a floater where the floater
        // reflow on to a page that comes after its anchor) we just swap them
        if (endPageNumber < startPageNumber)
        {
            var temp = endPageNumber;
            endPageNumber = startPageNumber;
            startPageNumber = temp;
        }

        List<ITextView> res = null;
        if (idp != null && startPageNumber >= 0 && endPageNumber >= startPageNumber)
        {
            res = new List<ITextView>(endPageNumber - startPageNumber + 1);
            for (var pageNb = startPageNumber; pageNb <= endPageNumber; pageNb++)
            {
                var view = AnnotationHelper.FindView(viewer, pageNb);
                if (view != null)
                    if (view.DocumentPage is IServiceProvider serviceProvider)
                        if (serviceProvider.GetService(typeof(ITextView)) is ITextView textView)
                            res.Add(textView);
            }
        }

        return res;
    }
}