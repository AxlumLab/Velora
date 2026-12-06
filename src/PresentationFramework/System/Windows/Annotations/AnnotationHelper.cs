// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using MS.Internal;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Annotations.Component;
using MS.Utility;

namespace System.Windows.Annotations;

public static class AnnotationHelper
{
    public static Annotation CreateHighlightForSelection(AnnotationService service, string author, Brush highlightBrush)
    {
        Annotation highlight = null;
        //fire start trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.CreateHighlightBegin);

        try
        {
            highlight = Highlight(service, author, highlightBrush, true);
            Invariant.Assert(highlight != null, "Highlight not returned from create call.");
        }
        finally
        {
            //fire end trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.CreateHighlightEnd);
        }

        return highlight;
    }

    public static Annotation CreateTextStickyNoteForSelection(AnnotationService service, string author)
    {
        return CreateStickyNoteForSelection(service, StickyNoteControl.TextSchemaName, author);
    }

    public static Annotation CreateInkStickyNoteForSelection(AnnotationService service, string author)
    {
        return CreateStickyNoteForSelection(service, StickyNoteControl.InkSchemaName, author);
    }

    public static void ClearHighlightsForSelection(AnnotationService service)
    {
        //fire start trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.ClearHighlightBegin);
        try
        {
            Highlight(service, null, null, false);
        }
        finally
        {
            //fire end trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.ClearHighlightEnd);
        }
    }

    public static void DeleteTextStickyNotesForSelection(AnnotationService service)
    {
        //fire start trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeleteTextNoteBegin);
        try
        {
            DeleteSpannedAnnotations(service, StickyNoteControl.TextSchemaName);
        }
        finally
        {
            //fire end trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeleteTextNoteEnd);
        }
    }

    public static void DeleteInkStickyNotesForSelection(AnnotationService service)
    {
        //fire start trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeleteInkNoteBegin);
        try
        {
            DeleteSpannedAnnotations(service, StickyNoteControl.InkSchemaName);
        }
        finally
        {
            //fire end trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.DeleteInkNoteEnd);
        }
    }

    public static IAnchorInfo GetAnchorInfo(AnnotationService service, Annotation annotation)
    {
        CheckInputs(service);

        ArgumentNullException.ThrowIfNull(annotation);

        var isFlow = true;

        // Determine if we are using a viewer that supports pagination
        if (service.Root is not DocumentViewerBase viewer)
        {
            if (service.Root is FlowDocumentReader fdr) viewer = GetFdrHost(fdr) as DocumentViewerBase;
        }
        else
        {
            // Only paginated viewers support non-FlowDocuments, so
            // if we have one, check its content type
            isFlow = viewer.Document is FlowDocument;
        }

        IList<IAttachedAnnotation> attachedAnnotations = null;


        // Use the method specific to the kind of content we are displaying
        if (isFlow)
        {
            var rangeProcessor =
                service.LocatorManager.GetSelectionProcessor(typeof(TextRange)) as TextSelectionProcessor;
            var anchorProcessor =
                service.LocatorManager.GetSelectionProcessor(typeof(TextAnchor)) as TextSelectionProcessor;
            Invariant.Assert(rangeProcessor != null,
                "TextSelectionProcessor should be available for TextRange if we are processing flow content.");
            Invariant.Assert(anchorProcessor != null,
                "TextSelectionProcessor should be available for TextAnchor if we are processing flow content.");

            try
            {
                // Turn resolving for non-visible content on
                rangeProcessor.Clamping = false;
                anchorProcessor.Clamping = false;

                attachedAnnotations = ResolveAnnotations(service, new[] { annotation });
            }
            finally
            {
                // Turn resolving of non-visible content off again
                rangeProcessor.Clamping = true;
                anchorProcessor.Clamping = true;
            }
        }
        else
        {
            var processor =
                service.LocatorManager.GetSubTreeProcessorForLocatorPart(FixedPageProcessor.CreateLocatorPart(0)) as
                    FixedPageProcessor;
            Invariant.Assert(processor != null,
                "FixedPageProcessor should be available if we are processing fixed content.");

            try
            {
                // Turn resolving of non-visible anchors on
                processor.UseLogicalTree = true;

                attachedAnnotations = ResolveAnnotations(service, new[] { annotation });
            }
            finally
            {
                // Turn resolving of non-visible anchors off again
                processor.UseLogicalTree = false;
            }
        }


        Invariant.Assert(attachedAnnotations != null);
        if (attachedAnnotations.Count > 0)
            return attachedAnnotations[0];

        return null;
    }


    internal static void OnCreateHighlightCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is DependencyObject viewer)
            CreateHighlightForSelection(AnnotationService.GetService(viewer), null,
                e.Parameter != null ? e.Parameter as Brush : null);
    }

    internal static void OnCreateTextStickyNoteCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is DependencyObject viewer)
            CreateTextStickyNoteForSelection(AnnotationService.GetService(viewer), e.Parameter as string);
    }

    internal static void OnCreateInkStickyNoteCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is DependencyObject viewer)
            CreateInkStickyNoteForSelection(AnnotationService.GetService(viewer), e.Parameter as string);
    }

    internal static void OnClearHighlightsCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is DependencyObject viewer) ClearHighlightsForSelection(AnnotationService.GetService(viewer));
    }

    internal static void OnDeleteStickyNotesCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is DependencyObject viewer)
        {
            DeleteTextStickyNotesForSelection(AnnotationService.GetService(viewer));
            DeleteInkStickyNotesForSelection(AnnotationService.GetService(viewer));
        }
    }

    internal static void OnDeleteAnnotationsCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (sender is FrameworkElement viewer)
        {
            // Only clear highlights if the selection is not empty.
            var selection = GetTextSelection(viewer);
            if (selection != null)
            {
                var service = AnnotationService.GetService(viewer);
                DeleteTextStickyNotesForSelection(service);
                DeleteInkStickyNotesForSelection(service);
                //ClearHighlightsForSelection will clear the selection, so it should be called last
                if (!selection.IsEmpty) ClearHighlightsForSelection(service);
            }
        }
    }

    internal static void OnQueryCreateHighlightCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = IsCommandEnabled(sender, true);
        e.Handled = true;
    }

    internal static void OnQueryCreateTextStickyNoteCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = IsCommandEnabled(sender, true);
        e.Handled = true;
    }

    internal static void OnQueryCreateInkStickyNoteCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = IsCommandEnabled(sender, true);
        e.Handled = true;
    }

    internal static void OnQueryClearHighlightsCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = IsCommandEnabled(sender, true);
        e.Handled = true;
    }

    internal static void OnQueryDeleteStickyNotesCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = IsCommandEnabled(sender, false);
        e.Handled = true;
    }

    internal static void OnQueryDeleteAnnotationsCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = IsCommandEnabled(sender, false);
        e.Handled = true;
    }

    internal static DocumentPageView FindView(DocumentViewerBase viewer, int pageNb)
    {
        Invariant.Assert(viewer != null, "viewer is null");
        Invariant.Assert(pageNb >= 0, "negative pageNb");

        foreach (var view in viewer.PageViews)
            if (view.PageNumber == pageNb)
                return view;

        return null;
    }


    private static Annotation CreateStickyNoteForSelection(AnnotationService service, XmlQualifiedName noteType,
        string author)
    {
        CheckInputs(service);

        // Get the selection for the viewer
        var selection = GetTextSelection((FrameworkElement)service.Root);
        Invariant.Assert(selection != null, "TextSelection is null");

        // Cannot create an annotation with zero length text anchor
        if (selection.IsEmpty) throw new InvalidOperationException(SR.EmptySelectionNotSupported);

        Annotation annotation = null;

        //fire start trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.CreateStickyNoteBegin);
        try
        {
            // Create the annotation
            annotation = CreateAnnotationForSelection(service, selection, noteType, author);
            Invariant.Assert(annotation != null, "CreateAnnotationForSelection returned null.");

            // Add annotation to the store - causing it to be resolved and displayed, if possible
            service.Store.AddAnnotation(annotation);

            // Clear the selection
            selection.SetCaretToPosition(selection.MovingPosition, selection.MovingPosition.LogicalDirection, true,
                true);
        }
        finally
        {
            //fire end trace event
            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.CreateStickyNoteEnd);
        }

        return annotation;
    }


    private static bool AreAllPagesVisible(DocumentViewerBase viewer, int startPage, int endPage)
    {
        Invariant.Assert(viewer != null, "viewer is null.");
        Invariant.Assert(endPage >= startPage, "EndPage is less than StartPage");

        var pageVisibility = true;

        //if visible pages are less than selected then we have invisible pages
        // for sure
        if (viewer.PageViews.Count <= endPage - startPage)
            return false;

        for (var page = startPage; page <= endPage; page++)
            if (FindView(viewer, page) == null)
            {
                //there is at least one invisible page
                pageVisibility = false;
                break;
            }

        return pageVisibility;
    }


    private static IList<IAttachedAnnotation> GetSpannedAnnotations(AnnotationService service)
    {
        CheckInputs(service);

        var isFlow = true;

        // Determine if we are using a viewer that supports pagination
        var viewer = service.Root as DocumentViewerBase;
        if (viewer == null)
        {
            if (service.Root is FlowDocumentReader fdr) viewer = GetFdrHost(fdr) as DocumentViewerBase;
        }
        else
        {
            // Only paginated viewers support non-FlowDocuments, so
            // if we have one, check its content type
            isFlow = viewer.Document is FlowDocument;
        }

        var allPagesVisible = true;

        var selection = GetTextSelection((FrameworkElement)service.Root);
        Invariant.Assert(selection != null, "TextSelection is null");
        int selStartPage = 0, selEndPage = 0;

        if (viewer != null)
        {
            //if this is a DocumentViewerBase check the selection pages
            TextSelectionHelper.GetPointerPage(selection.Start, out selStartPage);
            TextSelectionHelper.GetPointerPage(selection.End, out selEndPage);

            // If either page cannot be found, the selection we are trying to anchor to
            // is invalid.  This can happen if the selection was created programmatically
            // for TextPointers that don't have pages because pagination failed.
            if (selStartPage == -1 || selEndPage == -1)
                throw new ArgumentException(SR.InvalidSelectionPages);

            allPagesVisible = AreAllPagesVisible(viewer, selStartPage, selEndPage);
        }

        IList<IAttachedAnnotation> attachedAnnotations = null;

        if (allPagesVisible)
        {
            // If viewer is not a DocumentViewerBase or the selection has
            // no parts on non-visible pages, just use the attached annotations
            attachedAnnotations = service.GetAttachedAnnotations();
        }
        else
        {
            // Use the method specific to the kind of content we are displaying
            if (isFlow)
                attachedAnnotations = GetSpannedAnnotationsForFlow(service, selection);
            else
                attachedAnnotations = GetSpannedAnnotationsForFixed(service, selStartPage, selEndPage);
        }

        IList<TextSegment> textSegments = selection.TextSegments;
        Debug.Assert(textSegments != null && textSegments.Count > 0, "Invalid selection TextSegments");

        if (attachedAnnotations != null && attachedAnnotations.Count > 0)
            if (allPagesVisible || !isFlow)
                //if the list contains all currently attached annotations or the Annotations
                // from all visible fixed pages we must remove the annotations that are not
                // overlapped by the selection. This is not needed for Flow because
                // GetSpannedAnnotationsForFlow will retrieve only the annotations covered by the selection
                for (var i = attachedAnnotations.Count - 1; i >= 0; i--)
                    if (attachedAnnotations[i].AttachedAnchor is not TextAnchor ta || !ta.IsOverlapping(textSegments))
                        //remove this attached annotation - it is out of selection scope
                        attachedAnnotations.RemoveAt(i);

        return attachedAnnotations;
    }

    internal static object GetFdrHost(FlowDocumentReader fdr)
    {
        Invariant.Assert(fdr != null, "Null FDR");

        Decorator host = null;
        if (fdr.TemplateInternal != null)
            host = StyleHelper.FindNameInTemplateContent(fdr, "PART_ContentHost", fdr.TemplateInternal) as Decorator;
        return host?.Child;
    }

    private static IList<IAttachedAnnotation> GetSpannedAnnotationsForFlow(AnnotationService service,
        ITextSelection selection)
    {
        Invariant.Assert(service != null);

        // Expand the range to get annotations that sit just outside the selection - important for merging
        var start = selection.Start.CreatePointer();
        var end = selection.End.CreatePointer();
        start.MoveToNextInsertionPosition(LogicalDirection.Backward);
        end.MoveToNextInsertionPosition(LogicalDirection.Forward);
        ITextRange textRange = new TextRange(start, end);

        // Create locator that reflects all spanned annotations for the current selection
        var locators = service.LocatorManager.GenerateLocators(textRange);
        Invariant.Assert(locators != null && locators.Count > 0);

        var rangeProcessor = service.LocatorManager.GetSelectionProcessor(typeof(TextRange)) as TextSelectionProcessor;
        var anchorProcessor =
            service.LocatorManager.GetSelectionProcessor(typeof(TextAnchor)) as TextSelectionProcessor;
        Invariant.Assert(rangeProcessor != null,
            "TextSelectionProcessor should be available for TextRange if we are processing flow content.");
        Invariant.Assert(anchorProcessor != null,
            "TextSelectionProcessor should be available for TextAnchor if we are processing flow content.");

        IList<IAttachedAnnotation> attachedAnnotations = null;
        IList<Annotation> annotations = null;
        try
        {
            // Turn resolving for non-visible content on
            rangeProcessor.Clamping = false;
            anchorProcessor.Clamping = false;

            var locator = locators[0] as ContentLocator;
            Invariant.Assert(locator != null,
                "Locators for selection in Flow should always be ContentLocators.  ContentLocatorSets not supported.");

            // Make sure we get all annotations that overlap with the selection
            locator.Parts[^1].NameValuePairs.Add(TextSelectionProcessor.IncludeOverlaps, bool.TrueString);

            // Query for the annotations
            annotations = service.Store.GetAnnotations(locator);

            // Impact to Perf here - we could avoid resolving those already attached annotations
            attachedAnnotations = ResolveAnnotations(service, annotations);
        }
        finally
        {
            // Turn resolving of non-visible content off again
            rangeProcessor.Clamping = true;
            anchorProcessor.Clamping = true;
        }

        return attachedAnnotations;
    }

    private static IList<IAttachedAnnotation> GetSpannedAnnotationsForFixed(AnnotationService service, int startPage,
        int endPage)
    {
        Invariant.Assert(service != null, "Need non-null service to get spanned annotations for fixed content.");

        var processor =
            service.LocatorManager.GetSubTreeProcessorForLocatorPart(FixedPageProcessor.CreateLocatorPart(0)) as
                FixedPageProcessor;
        Invariant.Assert(processor != null,
            "FixedPageProcessor should be available if we are processing fixed content.");

        List<IAttachedAnnotation> attachedAnnotations = null;
        List<Annotation> annotations = new();
        try
        {
            // Turn resolving of non-visible anchors on
            processor.UseLogicalTree = true;

            // For each non-visible page, query the store for annotations on that page
            for (var pageNumber = startPage; pageNumber <= endPage; pageNumber++)
            {
                ContentLocator locator = new();
                locator.Parts.Add(FixedPageProcessor.CreateLocatorPart(pageNumber));
                AddRange(annotations, service.Store.GetAnnotations(locator));
            }

            attachedAnnotations = ResolveAnnotations(service, annotations);
        }
        finally
        {
            // Turn resolving of non-visible anchors off again
            processor.UseLogicalTree = false;
        }

        return attachedAnnotations;
    }

    private static void AddRange(List<Annotation> annotations, IList<Annotation> newAnnotations)
    {
        Invariant.Assert(annotations != null && newAnnotations != null, "annotations or newAnnotations array is null");
        foreach (var newAnnotation in newAnnotations)
        {
            var insert = true;
            foreach (var annotation in annotations)
                if (annotation.Id.Equals(newAnnotation.Id))
                {
                    insert = false;
                    break;
                }

            if (insert)
                annotations.Add(newAnnotation);
        }
    }


    private static List<IAttachedAnnotation> ResolveAnnotations(AnnotationService service,
        IList<Annotation> annotations)
    {
        Invariant.Assert(annotations != null);
        List<IAttachedAnnotation> attachedAnnotations = new(annotations.Count);

        // Now resolve any that we queried and add them to list of attached annotations
        foreach (var annot in annotations)
        {
            var anchor = service.LocatorManager.ResolveLocator(annot.Anchors[0].ContentLocators[0], 0, service.Root,
                out var level);
            if (level != AttachmentLevel.Incomplete && level != AttachmentLevel.Unresolved && anchor != null)
                attachedAnnotations.Add(new AttachedAnnotation(service.LocatorManager, annot, annot.Anchors[0], anchor,
                    level));
        }

        return attachedAnnotations;
    }


    private static void DeleteSpannedAnnotations(AnnotationService service, XmlQualifiedName annotationType)
    {
        CheckInputs(service);

        // Limited set of annotation types supported in V1
        Invariant.Assert(annotationType != null &&
                         (annotationType == HighlightComponent.TypeName ||
                          annotationType == StickyNoteControl.TextSchemaName ||
                          annotationType == StickyNoteControl.InkSchemaName), "Invalid Annotation Type");

        // Get the selection from the viewer
        var selection = GetTextSelection((FrameworkElement)service.Root);
        Invariant.Assert(selection != null, "TextSelection is null");

        // Get annotations spanned by current selection
        var attachedAnnotations = GetSpannedAnnotations(service);

        // Find the annotations that overlap with the selection
        foreach (var attachedAnnot in attachedAnnotations)
            if (annotationType.Equals(attachedAnnot.Annotation.AnnotationType))
            {
                // Only annotations with TextRange anchors can be compared to
                // the text selection, we ignore others
                if (attachedAnnot.AttachedAnchor is not TextAnchor anchor)
                    continue;

                // Remove any annotations that overlap in anyway
                if ((selection.Start.CompareTo(anchor.Start) > 0 && selection.Start.CompareTo(anchor.End) < 0) ||
                    (selection.End.CompareTo(anchor.Start) > 0 && selection.End.CompareTo(anchor.End) < 0) ||
                    (selection.Start.CompareTo(anchor.Start) <= 0 && selection.End.CompareTo(anchor.End) >= 0) ||
                    CheckCaret(selection, anchor, annotationType))
                    service.Store.DeleteAnnotation(attachedAnnot.Annotation.Id);
            }
    }

    private static bool CheckCaret(ITextSelection selection, TextAnchor anchor, XmlQualifiedName type)
    {
        //selection must be empty
        if (!selection.IsEmpty)
            return false;

        if ((anchor.Start.CompareTo(selection.Start) == 0 &&
             selection.Start.LogicalDirection == LogicalDirection.Forward) ||
            (anchor.End.CompareTo(selection.End) == 0 &&
             selection.End.LogicalDirection == LogicalDirection.Backward))
            return true;

        return false;
    }


    private static Annotation CreateAnnotationForSelection(AnnotationService service, ITextRange textSelection,
        XmlQualifiedName annotationType, string author)
    {
        Invariant.Assert(service != null && textSelection != null, "Parameter 'service' or 'textSelection' is null.");

        // Limited set of annotation types supported in V1
        Invariant.Assert(annotationType != null &&
                         (annotationType == HighlightComponent.TypeName ||
                          annotationType == StickyNoteControl.TextSchemaName ||
                          annotationType == StickyNoteControl.InkSchemaName), "Invalid Annotation Type");

        Annotation annotation = new(annotationType);

        SetAnchor(service, annotation, textSelection);

        // Add the author to the annotation
        if (author != null) annotation.Authors.Add(author);

        return annotation;
    }

    private static Annotation Highlight(AnnotationService service, string author, Brush highlightBrush, bool create)
    {
        CheckInputs(service);

        // Get the selection for the viewer and wrap it in a TextRange
        var selection = GetTextSelection((FrameworkElement)service.Root);
        Invariant.Assert(selection != null, "TextSelection is null");

        // Cannot create an annotation with zero length text anchor
        if (selection.IsEmpty) throw new InvalidOperationException(SR.EmptySelectionNotSupported);

        Color? color = null;
        if (highlightBrush != null)
        {
            if (highlightBrush is not SolidColorBrush brush)
                throw new ArgumentException(SR.InvalidHighlightColor, nameof(highlightBrush));

            // Opacity less than 0 is treated as 0; greater than 1 is treated a 1.
            byte alpha;
            if (brush.Opacity <= 0)
                alpha = 0;
            else if (brush.Opacity >= 1)
                alpha = brush.Color.A;
            else
                alpha = (byte)(brush.Opacity * brush.Color.A);

            color = Color.FromArgb(alpha, brush.Color.R, brush.Color.G, brush.Color.B);
        }

        // Create a range so we can move its ends without changing the selection
        ITextRange anchor = new TextRange(selection.Start, selection.End);

        var highlight = ProcessHighlights(service, anchor, author, color, create);

        // Clear the selection
        selection.SetCaretToPosition(selection.MovingPosition, selection.MovingPosition.LogicalDirection, true, true);

        return highlight;
    }

    private static Annotation ProcessHighlights(AnnotationService service, ITextRange textRange, string author,
        Color? color, bool create)
    {
        Invariant.Assert(textRange != null, "Parameter 'textRange' is null.");

        var spannedAnnots = GetSpannedAnnotations(service);

        // Step one: trim all the spanned annotations so there is no overlap with the new annotation
        foreach (var attachedAnnotation in spannedAnnots)
            if (HighlightComponent.TypeName.Equals(attachedAnnotation.Annotation.AnnotationType))
            {
                var textAnchor = attachedAnnotation.FullyAttachedAnchor as TextAnchor;
                Invariant.Assert(textAnchor != null, "FullyAttachedAnchor must not be null.");
                TextAnchor copy = new(textAnchor);

                // This modifies the current fully resolved anchor
                copy = TextAnchor.TrimToRelativeComplement(copy, textRange.TextSegments);

                // If the trimming resulting in no more content being in the anchor,
                // delete the annotation
                if (copy == null || copy.IsEmpty)
                {
                    service.Store.DeleteAnnotation(attachedAnnotation.Annotation.Id);
                    continue;
                }

                // If there was some portion of content still in the anchor,
                // generate new locators representing the modified anchor
                SetAnchor(service, attachedAnnotation.Annotation, copy);
            }

        // Step two: create new annotation
        if (create)
        {
            //create one annotation and return
            var highlight = CreateHighlight(service, textRange, author, color);
            service.Store.AddAnnotation(highlight);
            return highlight;
        }

        return null;
    }

    private static Annotation CreateHighlight(AnnotationService service, ITextRange textRange, string author,
        Color? color)
    {
        Invariant.Assert(textRange != null, "textRange is null");

        var annotation = CreateAnnotationForSelection(service, textRange, HighlightComponent.TypeName, author);

        // Set the cargo with highlight color
        if (color != null)
        {
            ColorConverter converter = new();
            XmlDocument doc = new();
            var colorsElement = doc.CreateElement(HighlightComponent.ColorsContentName,
                AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);
            colorsElement.SetAttribute(HighlightComponent.BackgroundAttributeName,
                converter.ConvertToInvariantString(color.Value));

            AnnotationResource cargo = new(HighlightComponent.HighlightResourceName);
            cargo.Contents.Add(colorsElement);

            annotation.Cargos.Add(cargo);
        }

        return annotation;
    }

    private static ITextSelection GetTextSelection(FrameworkElement viewer)
    {
        // Special case for FDR - get the nested viewer which has the editor attached
        if (viewer is FlowDocumentReader reader) viewer = GetFdrHost(reader) as FrameworkElement;

        // Get the selection for the viewer and wrap it in a TextRange
        return viewer == null ? null : TextEditor.GetTextSelection(viewer);
    }


    private static void SetAnchor(AnnotationService service, Annotation annot, object selection)
    {
        Invariant.Assert(annot != null && selection != null, "null input parameter");

        // Generate locators for the selection - add them to the anchor
        var locators = service.LocatorManager.GenerateLocators(selection);
        Invariant.Assert(locators != null && locators.Count > 0, "No locators generated for selection.");

        // Create an annotation with a single anchor
        AnnotationResource anchor = new();

        // Add the locators to the anchor
        foreach (var locator in locators) anchor.ContentLocators.Add(locator);

        annot.Anchors.Clear();
        annot.Anchors.Add(anchor);
    }

    private static void CheckInputs(AnnotationService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        if (!service.IsEnabled) throw new ArgumentException(SR.AnnotationServiceNotEnabled, nameof(service));

        if (service.Root is not DocumentViewerBase viewer)
        {
            var scrollViewer = service.Root as FlowDocumentScrollViewer;
            var reader = service.Root as FlowDocumentReader;
            Invariant.Assert(scrollViewer != null || reader != null,
                "Service's Root must be either a FlowDocumentReader, DocumentViewerBase or a FlowDocumentScrollViewer.");
        }
        else
        {
            if (viewer.Document == null) throw new InvalidOperationException(SR.OnlyFlowFixedSupported);
        }
    }

    private static bool IsCommandEnabled(object sender, bool checkForEmpty)
    {
        Invariant.Assert(sender != null, "Parameter 'sender' is null.");

        if (sender is FrameworkElement viewer)
        {
            var parent = viewer.Parent as FrameworkElement;

            var service = AnnotationService.GetService(viewer);
            if (service != null && service.IsEnabled &&
                // service is on the viewer or
                (service.Root == viewer ||
                 // service is on a viewer that's part of another element's Template (such as Reader)
                 (parent != null && service.Root == parent.TemplatedParent)))
            {
                var selection = GetTextSelection(viewer);
                if (selection != null)
                {
                    if (checkForEmpty) return !selection.IsEmpty;
                    return true;
                }
            }
        }

        return false;
    }
}