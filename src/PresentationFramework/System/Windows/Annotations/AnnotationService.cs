// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AnnotationService provides DynamicProperties and API for configuring
//      and invoking the annotation framework.
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Annotations.Storage;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Annotations.Component;
using MS.Utility;

namespace System.Windows.Annotations;

public sealed class AnnotationService : DispatcherObject
{
    //maximum number of annotations to be loaded at once
    private const int _maxAnnotationsBatch = 10;


    public static readonly RoutedUICommand CreateHighlightCommand =
        new(SR.CreateHighlight, "CreateHighlight", typeof(AnnotationService), null);

    public static readonly RoutedUICommand CreateTextStickyNoteCommand =
        new(SR.CreateTextNote, "CreateTextStickyNote", typeof(AnnotationService), null);

    public static readonly RoutedUICommand CreateInkStickyNoteCommand =
        new(SR.CreateInkNote, "CreateInkStickyNote", typeof(AnnotationService), null);

    public static readonly RoutedUICommand ClearHighlightsCommand =
        new(SR.ClearHighlight, "ClearHighlights", typeof(AnnotationService), null);

    public static readonly RoutedUICommand DeleteStickyNotesCommand =
        new(SR.DeleteNotes, "DeleteStickyNotes", typeof(AnnotationService), null);

    public static readonly RoutedUICommand DeleteAnnotationsCommand =
        new(SR.DeleteAnnotations, "DeleteAnnotations", typeof(AnnotationService), null);

    internal static readonly DependencyProperty ChooserProperty = DependencyProperty.RegisterAttached("Chooser",
        typeof(AnnotationComponentChooser), typeof(AnnotationService),
        new FrameworkPropertyMetadata(new AnnotationComponentChooser(),
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    internal static readonly DependencyProperty SubTreeProcessorIdProperty =
        LocatorManager.SubTreeProcessorIdProperty.AddOwner(typeof(AnnotationService));

    internal static readonly DependencyProperty DataIdProperty =
        DataIdProcessor.DataIdProperty.AddOwner(typeof(AnnotationService));


    internal static readonly DependencyProperty ServiceProperty = DependencyProperty.RegisterAttached("Service",
        typeof(AnnotationService), typeof(AnnotationService),
        new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));


    private static readonly DependencyProperty AttachedAnnotationsProperty =
        DependencyProperty.RegisterAttached("AttachedAnnotations", typeof(IList<IAttachedAnnotation>),
            typeof(AnnotationService));

    // The annotation/component/anchor map used by the system to
    // keep track of relationships between the different instances
    private readonly AnnotationMap _annotationMap = new();

    // List of DPVs that we have registered on.  These are the ones
    // we need to unregister on once we detach from the viewer.
    private readonly Collection<DocumentPageView> _views = new();

    // the annotation component manager creates annotation components and adds them to the appropriate adorner layer
    private AnnotationComponentManager _annotationComponentManager;

    private DispatcherOperation _asyncLoadFromListOperation;

    // Operation for asynchronously loading annotations; can be
    // aborted before the operation is triggered by calling Disable
    private DispatcherOperation _asyncLoadOperation;

    // Is the service currently attached to its root - this value allows for
    // step by step and asynchronous initialization

    // Provides locator resolving and generating functionality

    // The root of the subtree for which this AnnotationService is managing annotations.

    // the annotation store instance associated with this service


    static AnnotationService()
    {
        CommandManager.RegisterClassCommandBinding(typeof(DocumentViewerBase),
            new CommandBinding(CreateHighlightCommand, AnnotationHelper.OnCreateHighlightCommand,
                AnnotationHelper.OnQueryCreateHighlightCommand));

        CommandManager.RegisterClassCommandBinding(typeof(DocumentViewerBase),
            new CommandBinding(CreateTextStickyNoteCommand, AnnotationHelper.OnCreateTextStickyNoteCommand,
                AnnotationHelper.OnQueryCreateTextStickyNoteCommand));

        CommandManager.RegisterClassCommandBinding(typeof(DocumentViewerBase),
            new CommandBinding(CreateInkStickyNoteCommand, AnnotationHelper.OnCreateInkStickyNoteCommand,
                AnnotationHelper.OnQueryCreateInkStickyNoteCommand));

        CommandManager.RegisterClassCommandBinding(typeof(DocumentViewerBase),
            new CommandBinding(ClearHighlightsCommand, AnnotationHelper.OnClearHighlightsCommand,
                AnnotationHelper.OnQueryClearHighlightsCommand));

        CommandManager.RegisterClassCommandBinding(typeof(DocumentViewerBase),
            new CommandBinding(DeleteStickyNotesCommand, AnnotationHelper.OnDeleteStickyNotesCommand,
                AnnotationHelper.OnQueryDeleteStickyNotesCommand));

        CommandManager.RegisterClassCommandBinding(typeof(DocumentViewerBase),
            new CommandBinding(DeleteAnnotationsCommand, AnnotationHelper.OnDeleteAnnotationsCommand,
                AnnotationHelper.OnQueryDeleteAnnotationsCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentScrollViewer),
            new CommandBinding(CreateHighlightCommand, AnnotationHelper.OnCreateHighlightCommand,
                AnnotationHelper.OnQueryCreateHighlightCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentScrollViewer),
            new CommandBinding(CreateTextStickyNoteCommand, AnnotationHelper.OnCreateTextStickyNoteCommand,
                AnnotationHelper.OnQueryCreateTextStickyNoteCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentScrollViewer),
            new CommandBinding(CreateInkStickyNoteCommand, AnnotationHelper.OnCreateInkStickyNoteCommand,
                AnnotationHelper.OnQueryCreateInkStickyNoteCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentScrollViewer),
            new CommandBinding(ClearHighlightsCommand, AnnotationHelper.OnClearHighlightsCommand,
                AnnotationHelper.OnQueryClearHighlightsCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentScrollViewer),
            new CommandBinding(DeleteStickyNotesCommand, AnnotationHelper.OnDeleteStickyNotesCommand,
                AnnotationHelper.OnQueryDeleteStickyNotesCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentScrollViewer),
            new CommandBinding(DeleteAnnotationsCommand, AnnotationHelper.OnDeleteAnnotationsCommand,
                AnnotationHelper.OnQueryDeleteAnnotationsCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentReader),
            new CommandBinding(CreateHighlightCommand, AnnotationHelper.OnCreateHighlightCommand,
                AnnotationHelper.OnQueryCreateHighlightCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentReader),
            new CommandBinding(CreateTextStickyNoteCommand, AnnotationHelper.OnCreateTextStickyNoteCommand,
                AnnotationHelper.OnQueryCreateTextStickyNoteCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentReader),
            new CommandBinding(CreateInkStickyNoteCommand, AnnotationHelper.OnCreateInkStickyNoteCommand,
                AnnotationHelper.OnQueryCreateInkStickyNoteCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentReader),
            new CommandBinding(ClearHighlightsCommand, AnnotationHelper.OnClearHighlightsCommand,
                AnnotationHelper.OnQueryClearHighlightsCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentReader),
            new CommandBinding(DeleteStickyNotesCommand, AnnotationHelper.OnDeleteStickyNotesCommand,
                AnnotationHelper.OnQueryDeleteStickyNotesCommand));

        CommandManager.RegisterClassCommandBinding(typeof(FlowDocumentReader),
            new CommandBinding(DeleteAnnotationsCommand, AnnotationHelper.OnDeleteAnnotationsCommand,
                AnnotationHelper.OnQueryDeleteAnnotationsCommand));
    }

    public AnnotationService(DocumentViewerBase viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        Initialize(viewer);
    }

    public AnnotationService(FlowDocumentScrollViewer viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        Initialize(viewer);
    }

    public AnnotationService(FlowDocumentReader viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        Initialize(viewer);
    }


    internal AnnotationService(DependencyObject root)
    {
        ArgumentNullException.ThrowIfNull(root);

        if (root is not (FrameworkElement or FrameworkContentElement))
            throw new ArgumentException(SR.ParameterMustBeLogicalNode, nameof(root));

        Initialize(root);
    }

    public bool IsEnabled { get; private set; }

    public AnnotationStore Store { get; private set; }


    internal LocatorManager LocatorManager { get; private set; }

    internal DependencyObject Root { get; private set; }


    public void Enable(AnnotationStore annotationStore)
    {
        ArgumentNullException.ThrowIfNull(annotationStore);

        VerifyAccess();

        if (IsEnabled)
            throw new InvalidOperationException(SR.AnnotationServiceIsAlreadyEnabled);

        // Make sure there isn't a service above or below us
        VerifyServiceConfiguration(Root);

        // Post a background work item to load existing annotations.  Do this early in the
        // Enable method in case any later code causes an indirect call to LoadAnnotations,
        // this cached operation will make that LoadAnnotations call a no-op.
        _asyncLoadOperation = Root.Dispatcher.BeginInvoke(DispatcherPriority.Background,
            new DispatcherOperationCallback(LoadAnnotationsAsync), this);

        // Enable the store and set it on the tree
        IsEnabled = true;
        Root.SetValue(ServiceProperty, this);
        Store = annotationStore;

        // If our root is a DocumentViewerBase we need to setup some special processors.
        if (Root is DocumentViewerBase viewer)
        {
            var isFixed = viewer.Document is FixedDocument or FixedDocumentSequence;
            var isFlow = !isFixed && viewer.Document is FlowDocument;

            if (isFixed || isFlow || viewer.Document == null)
            {
                // Take care of some special processors here
                if (isFixed)
                {
                    LocatorManager.RegisterSelectionProcessor(new FixedTextSelectionProcessor(), typeof(TextRange));
                    LocatorManager.RegisterSelectionProcessor(new FixedTextSelectionProcessor(), typeof(TextAnchor));
                }
                else if (isFlow)
                {
                    LocatorManager.RegisterSelectionProcessor(new TextSelectionProcessor(), typeof(TextRange));
                    LocatorManager.RegisterSelectionProcessor(new TextSelectionProcessor(), typeof(TextAnchor));
                    LocatorManager.RegisterSelectionProcessor(new TextViewSelectionProcessor(),
                        typeof(DocumentViewerBase));
                }
            }
            else
            {
                throw new InvalidOperationException(SR.OnlyFlowFixedSupported);
            }
        }

        // Don't register on the store until the service is ready to accept events.
        // Register for content change and anchor change events - we'll need to attach/detach
        // annotations as they are added/removed from the store or their anchors change
        annotationStore.StoreContentChanged += OnStoreContentChanged;
        annotationStore.AnchorChanged += OnAnchorChanged;
    }

    public void Disable()
    {
        VerifyAccess();

        if (!IsEnabled)
            throw new InvalidOperationException(SR.AnnotationServiceNotEnabled);

        // If it hasn't been run yet, abort the pending operation.  Still need to
        // unregister and unload annotations.  They may have been loaded due to a
        // store event.
        _asyncLoadOperation?.Abort();
        _asyncLoadOperation = null;

        // Unregister for changes to the store - add/deletes/anchor changes - before
        // unloading annotations.  We don't want any events between unloading and unregistering.
        try
        {
            Store.StoreContentChanged -= OnStoreContentChanged;
            Store.AnchorChanged -= OnAnchorChanged;
        }
        finally
        {
            GetViewerAndDocument(Root, out var viewer, out var document);
            if (viewer != null)
            {
                // If our root is a DocumentViewerBase or Reader in pageView mode -
                // we need to unregister for changes
                // to its collection of DocumentPageViews.
                UnregisterOnDocumentViewer(viewer);
            }
            else if (document != null)
            {
                // If working with a FlowDocumentScrollViewer or a FlowDocumentReader
                // in Scroll mode, we need to unregister for TextViewUpdated events
                var textView = GetTextView(document);
                // ITextView may have gone away already
                textView?.Updated -= OnContentChanged;
            }

            // Unload annotations
            UnloadAnnotations();

            // This must be cleared no matter what else fails
            IsEnabled = false;
            Root.ClearValue(ServiceProperty);
        }
    }

    public static AnnotationService GetService(DocumentViewerBase viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        return viewer.GetValue(ServiceProperty) as AnnotationService;
    }

    public static AnnotationService GetService(FlowDocumentReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        return reader.GetValue(ServiceProperty) as AnnotationService;
    }

    public static AnnotationService GetService(FlowDocumentScrollViewer viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);

        return viewer.GetValue(ServiceProperty) as AnnotationService;
    }


    internal void LoadAnnotations(DependencyObject element)
    {
        // If a LoadAnnotations call has happened before our initial asynchronous
        // load has happened, we should just ignore this call
        if (_asyncLoadOperation != null)
            return;

        ArgumentNullException.ThrowIfNull(element);

        if (element is not (FrameworkElement or FrameworkContentElement))
            throw new ArgumentException(SR.ParameterMustBeLogicalNode, nameof(element));

        VerifyAccess();

        if (!IsEnabled)
            throw new InvalidOperationException(SR.AnnotationServiceNotEnabled);

        //fire start trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.LoadAnnotationsBegin);

        var attachedAnnotations = LocatorManager.ProcessSubTree(element);

        LoadAnnotationsFromList(attachedAnnotations);

        //fire end trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.LoadAnnotationsEnd);
    }

    internal void UnloadAnnotations(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        if (element is not (FrameworkElement or FrameworkContentElement))
            throw new ArgumentException(SR.ParameterMustBeLogicalNode, nameof(element));

        VerifyAccess();

        if (!IsEnabled)
            throw new InvalidOperationException(SR.AnnotationServiceNotEnabled);

        // Short circuit search for annotations if the service has no attached annotations
        if (_annotationMap.IsEmpty)
            return;

        // We have to clear all the attached annotations underneath this DependencyObject
        var attachedAnnotations = GetAllAttachedAnnotationsFor(element);
        UnloadAnnotationsFromList(attachedAnnotations);
    }

    private void UnloadAnnotations()
    {
        IList attachedAnnotations = _annotationMap.GetAllAttachedAnnotations();
        UnloadAnnotationsFromList(attachedAnnotations);
    }

    internal IList<IAttachedAnnotation> GetAttachedAnnotations()
    {
        VerifyAccess();

        if (!IsEnabled)
            throw new InvalidOperationException(SR.AnnotationServiceNotEnabled);

        return _annotationMap.GetAllAttachedAnnotations();
    }


    internal static AnnotationService GetService(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        return d.GetValue(ServiceProperty) as AnnotationService;
    }

    internal static AnnotationComponentChooser GetChooser(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        return (AnnotationComponentChooser)d.GetValue(ChooserProperty);
    }

    internal static void SetSubTreeProcessorId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(id);

        //d will check the context if needed
        d.SetValue(SubTreeProcessorIdProperty, id);
    }

    internal static string GetSubTreeProcessorId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        //d will check the context if needed
        return d.GetValue(SubTreeProcessorIdProperty) as string;
    }

    internal static void SetDataId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(id);

        //d will check the context if needed
        d.SetValue(DataIdProperty, id);
    }

    internal static string GetDataId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        //d will check the context if needed
        return d.GetValue(DataIdProperty) as string;
    }


    internal event AttachedAnnotationChangedEventHandler AttachedAnnotationChanged;


    private void Initialize(DependencyObject root)
    {
        Invariant.Assert(root != null, "Parameter 'root' is null.");

        // Root of the subtree this service will operate on
        Root = root;

        // Object that resolves and generates locators
        LocatorManager = new LocatorManager();

        // sets up dependency for AnnotationComponentManager
        _annotationComponentManager = new AnnotationComponentManager(this);

        //set known component types priorities
        AdornerPresentationContext.SetTypeZLevel(typeof(StickyNoteControl), 0);
        AdornerPresentationContext.SetTypeZLevel(typeof(MarkedHighlightComponent), 1);
        AdornerPresentationContext.SetTypeZLevel(typeof(HighlightComponent), 1);
        //set ZRanges for the ZLevels
        AdornerPresentationContext.SetZLevelRange(0, int.MaxValue / 2 + 1, int.MaxValue);
        AdornerPresentationContext.SetZLevelRange(1, 0, 0);
    }

    private object LoadAnnotationsAsync(object obj)
    {
        Invariant.Assert(IsEnabled, "Service was disabled before attach operation executed.");

        // Operation is now being executed so we can clear the cached operation
        _asyncLoadOperation = null;


        GetViewerAndDocument(Root, out var documentViewerBase, out var document);

        if (documentViewerBase != null)
        {
            // If our root is a DocumentViewerBase - we need to register for changes
            // to its collection of DocumentPageViews.  This allows us to unload/load
            // annotations as the DPVs change.  Prevents us from loading an annotation
            // because of a store event and not unloading it becuase we havent' registered
            // on the DPV yet.
            RegisterOnDocumentViewer(documentViewerBase);
        }
        else if (document != null)
        {
            // If working with a FlowDocumentScrollViewer or FlowDocumentReader
            // in Scroll mode, we must register on ITextView to
            // get notified about relayout changes. For the ScrollViewer OnTextViewUpdated
            // happens synchronously which is not true for the FDPV - we register OnPageConnected
            // for each page there.
            var textView = GetTextView(document);
            textView?.Updated += OnContentChanged;
        }

        //if there are too many visible annotations the application will freeze if we load them
        // synchronously - so do it in batches
        var attachedAnnotations = LocatorManager.ProcessSubTree(Root);
        LoadAnnotationsFromListAsync(attachedAnnotations);

        return null;
    }

    private object LoadAnnotationsFromListAsync(object obj)
    {
        //if we are executed from the Dispather queue _asyncLoadFromListOperation
        // will point to us. Set it to null, to avoid Abort
        _asyncLoadFromListOperation = null;

        if (obj is not List<IAttachedAnnotation> annotations)
            return null;

        if (annotations.Count > _maxAnnotationsBatch)
        {
            //put the overhead in a new array
            List<IAttachedAnnotation> leftover = new(annotations.Count);
            leftover = annotations.GetRange(_maxAnnotationsBatch, annotations.Count - _maxAnnotationsBatch);
            //put another item in the queue for the rest
            _asyncLoadFromListOperation = Root.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                new DispatcherOperationCallback(LoadAnnotationsFromListAsync), leftover);

            //trim the annotations to process list
            annotations.RemoveRange(_maxAnnotationsBatch, annotations.Count - _maxAnnotationsBatch);
        }

        LoadAnnotationsFromList(annotations);

        return null;
    }

    private bool AttachedAnchorsEqual(IAttachedAnnotation firstAttachedAnnotation,
        IAttachedAnnotation secondAttachedAnnotation)
    {
        //the annotation exists, but we do not know if the attached anchor has
        //changed, so we we always modify it
        var oldAttachedAnchor = firstAttachedAnnotation.AttachedAnchor;

        // WorkItem 41404 - Until we have a design that lets us get around
        // anchor specifics in the service we need this here.
        // If the attachment levels are the same, we want to test to see if the
        // anchors are the same as well - if they are we do nothing
        if (firstAttachedAnnotation.AttachmentLevel == secondAttachedAnnotation.AttachmentLevel)
            // If new anchor is text anchor - compare it to old anchor to
            // detect if any changes actually happened.
            if (secondAttachedAnnotation.AttachedAnchor is TextAnchor newAnchor)
                if (newAnchor.Equals(oldAttachedAnchor))
                    return true;

        return false;
    }

    private void LoadAnnotationsFromList(IList<IAttachedAnnotation> attachedAnnotations)
    {
        Invariant.Assert(attachedAnnotations != null, "null attachedAnnotations list");

        List<AttachedAnnotationChangedEventArgs> eventsToFire = new(attachedAnnotations.Count);

        IAttachedAnnotation matchingAnnotation = null;
        foreach (var attachedAnnotation in attachedAnnotations)
        {
            Invariant.Assert(attachedAnnotation != null && attachedAnnotation.Annotation != null,
                "invalid attached annotation");
            matchingAnnotation = FindAnnotationInList(attachedAnnotation,
                _annotationMap.GetAttachedAnnotations(attachedAnnotation.Annotation.Id));

            if (matchingAnnotation != null)
            {
                //the annotation exists, but we do not know if the attached anchor has
                //changed, so we we always modify it
                var oldAttachedAnchor = matchingAnnotation.AttachedAnchor;
                var oldAttachmentLevel = matchingAnnotation.AttachmentLevel;
                if (attachedAnnotation.AttachmentLevel is not AttachmentLevel.Unresolved
                    and not AttachmentLevel.Incomplete)
                {
                    if (AttachedAnchorsEqual(matchingAnnotation, attachedAnnotation))
                        continue;

                    ((AttachedAnnotation)matchingAnnotation).Update(attachedAnnotation.AttachedAnchor,
                        attachedAnnotation.AttachmentLevel, null);
                    FullyResolveAnchor(matchingAnnotation);

                    eventsToFire.Add(AttachedAnnotationChangedEventArgs.Modified(matchingAnnotation,
                        oldAttachedAnchor, oldAttachmentLevel));
                }
                // It went from being attached to being partially attached.  Since we don't
                // support attaching partially resolved anchors we remove it here
                else
                {
                    DoRemoveAttachedAnnotation(attachedAnnotation);
                    eventsToFire.Add(AttachedAnnotationChangedEventArgs.Unloaded(attachedAnnotation));
                }
            }
            else
            {
                if (attachedAnnotation.AttachmentLevel is not AttachmentLevel.Unresolved
                    and not AttachmentLevel.Incomplete)
                {
                    DoAddAttachedAnnotation(attachedAnnotation);
                    eventsToFire.Add(AttachedAnnotationChangedEventArgs.Loaded(attachedAnnotation));
                }
            }
        }

        FireEvents(eventsToFire);
    }

    private void UnloadAnnotationsFromList(IList attachedAnnotations)
    {
        Invariant.Assert(attachedAnnotations != null, "null attachedAnnotations list");

        List<AttachedAnnotationChangedEventArgs> eventsToFire = new(attachedAnnotations.Count);

        foreach (IAttachedAnnotation attachedAnnotation in attachedAnnotations)
        {
            DoRemoveAttachedAnnotation(attachedAnnotation);
            eventsToFire.Add(AttachedAnnotationChangedEventArgs.Unloaded(attachedAnnotation));
        }

        FireEvents(eventsToFire);
    }


    private void OnLayoutUpdated(object sender, EventArgs args)
    {
        // Unregister for the event
        var root = Root as UIElement;
        root?.LayoutUpdated -= OnLayoutUpdated;

        UpdateAnnotations();
    }

    private void UpdateAnnotations()
    {
        // If a UpdateAnnotations call has happened before our initial asynchronous
        // load has finished, we should just ignore this call
        if (_asyncLoadOperation != null)
            return;

        //the service must be Enabled
        if (!IsEnabled)
            return;

        IList<IAttachedAnnotation> attachedAnnotations = null;
        IList<IAttachedAnnotation> dirtyAnnotations = new List<IAttachedAnnotation>();
        //first get the list of annotations to be
        attachedAnnotations = LocatorManager.ProcessSubTree(Root);

        //now make list of annotations to remove
        var existingAnnotations = _annotationMap.GetAllAttachedAnnotations();
        for (var i = existingAnnotations.Count - 1; i >= 0; i--)
        {
            var match = FindAnnotationInList(existingAnnotations[i], attachedAnnotations);
            if (match != null && AttachedAnchorsEqual(match, existingAnnotations[i]))
            {
                //we do not need to load the matching one
                attachedAnnotations.Remove(match);

                dirtyAnnotations.Add(existingAnnotations[i]);

                //we do not need to unload the existing one too
                existingAnnotations.RemoveAt(i);
            }
        }

        //now every thing that is left in existingAnnotations must be removed
        if (existingAnnotations != null && existingAnnotations.Count > 0)
            UnloadAnnotationsFromList(existingAnnotations);

        //invalidate the annotations that are left
        IList<UIElement> processedElements = new List<UIElement>();
        foreach (var annotation in dirtyAnnotations)
            if (annotation.Parent is UIElement parent && !processedElements.Contains(parent))
            {
                processedElements.Add(parent);
                InvalidateAdorners(parent);
            }

        //stop this one - we  will set a new one in the queue
        _asyncLoadFromListOperation?.Abort();
        _asyncLoadFromListOperation = null;

        if (attachedAnnotations?.Count > 0)
            LoadAnnotationsFromListAsync(attachedAnnotations);
    }

    private static void InvalidateAdorners(UIElement element)
    {
        var layer = AdornerLayer.GetAdornerLayer(element);
        if (layer != null)
        {
            //mark the components that adorn the same element as dirty
            var adorners = layer.GetAdorners(element);
            if (adorners != null)
            {
                for (var i = 0; i < adorners.Length; i++)
                    if (adorners[i] is AnnotationAdorner adorner)
                    {
                        Invariant.Assert(adorner.AnnotationComponent != null, "AnnotationAdorner component undefined");
                        adorner.AnnotationComponent.IsDirty = true;
                    }

                layer.Update(element);
            }
        }
    }

    private static void VerifyServiceConfiguration(DependencyObject root)
    {
        Invariant.Assert(root != null, "Parameter 'root' is null.");

        // First make sure there isn't a service above us
        if (GetService(root) != null)
            throw new InvalidOperationException(SR.AnnotationServiceAlreadyExists);

        // Now check the tree below us for an existing service
        DescendentsWalker<object> walker = new(TreeWalkPriority.VisualTree, VerifyNoServiceOnNode, null);
        walker.StartWalk(root);
    }

    private static void GetViewerAndDocument(DependencyObject root, out DocumentViewerBase documentViewerBase,
        out IDocumentPaginatorSource document)
    {
        documentViewerBase = root as DocumentViewerBase;

        // Initialize out parameters
        document = null;

        if (documentViewerBase != null)
        {
            document = documentViewerBase.Document;
        }
        else
        {
            if (root is FlowDocumentReader reader)
            {
                documentViewerBase = AnnotationHelper.GetFdrHost(reader) as DocumentViewerBase;
                document = reader.Document;
            }
            else
            {
                // For backwards compatibility with internal APIs - you can enable
                // a service on any element with internal APIs - so the root might
                // not be neither an FDR or a FDSV
                if (root is FlowDocumentScrollViewer docScrollViewer) document = docScrollViewer.Document;
            }
        }
    }

    private static ITextView GetTextView(IDocumentPaginatorSource document)
    {
        ITextView textView = null;
        if (document is IServiceProvider provider)
            if (provider.GetService(typeof(ITextContainer)) is ITextContainer textContainer)
                textView = textContainer.TextView;
        return textView;
    }

    private static bool VerifyNoServiceOnNode(DependencyObject node, object data, bool visitedViaVisualTree)
    {
        Invariant.Assert(node != null, "Parameter 'node' is null.");

        // Check that there is no existing service for this node - we use the local value
        // because we don't want to get a false positive based on a service set further
        // up the tree.
        if (node.ReadLocalValue(ServiceProperty) is AnnotationService existingService)
            throw new InvalidOperationException(SR.AnnotationServiceAlreadyExists);

        return true;
    }

    private IAttachedAnnotation FindAnnotationInList(IAttachedAnnotation attachedAnnotation,
        IList<IAttachedAnnotation> list)
    {
        foreach (var aa in list)
            if (aa.Annotation == attachedAnnotation.Annotation &&
                aa.Anchor == attachedAnnotation.Anchor &&
                aa.Parent == attachedAnnotation.Parent)
                return aa;

        return null;
    }

    private IList GetAllAttachedAnnotationsFor(DependencyObject element)
    {
        Invariant.Assert(element != null, "Parameter 'element' is null.");

        List<IAttachedAnnotation> result = new();
        DescendentsWalker<List<IAttachedAnnotation>> walker = new(TreeWalkPriority.VisualTree,
            GetAttachedAnnotationsFor, result);
        walker.StartWalk(element);

        return result;
    }

    private bool GetAttachedAnnotationsFor(DependencyObject node, List<IAttachedAnnotation> result,
        bool visitedViaVisualTree)
    {
        Invariant.Assert(node != null, "Parameter 'node' is null.");
        Invariant.Assert(result != null, "Incorrect data passed - should be a List<IAttachedAnnotation>.");

        if (node.GetValue(AttachedAnnotationsProperty) is List<IAttachedAnnotation> annotationsOnNode)
            result.AddRange(annotationsOnNode);

        return true;
    }

    private void OnStoreContentChanged(object node, StoreContentChangedEventArgs args)
    {
        VerifyAccess();

        switch (args.Action)
        {
            case StoreContentAction.Added:
                AnnotationAdded(args.Annotation);
                break;

            case StoreContentAction.Deleted:
                AnnotationDeleted(args.Annotation.Id);
                break;

            default:
                Invariant.Assert(false, "Unknown StoreContentAction.");
                break;
        }
    }

    private void OnAnchorChanged(object sender, AnnotationResourceChangedEventArgs args)
    {
        VerifyAccess();

        // Ignore null resources added to an annotation
        if (args.Resource == null)
            return;

        AttachedAnnotationChangedEventArgs newArgs = null;

        switch (args.Action)
        {
            case AnnotationAction.Added:
                newArgs = AnchorAdded(args.Annotation, args.Resource);
                break;

            case AnnotationAction.Removed:
                newArgs = AnchorRemoved(args.Annotation, args.Resource);
                break;

            case AnnotationAction.Modified:
                newArgs = AnchorModified(args.Annotation, args.Resource);
                break;

            default:
                Invariant.Assert(false, "Unknown AnnotationAction.");
                break;
        }

        if (newArgs != null) AttachedAnnotationChanged(this, newArgs);
    }


    private void AnnotationAdded(Annotation annotation)
    {
        Invariant.Assert(annotation != null, "Parameter 'annotation' is null.");

        // if we already have an annotation in our map - then something is messed up (store has bug)
        // we are getting an add event on something that already exists - throw an exception
        if (_annotationMap.GetAttachedAnnotations(annotation.Id).Count > 0)
            throw new Exception(SR.AnnotationAlreadyExistInService);

        List<AttachedAnnotationChangedEventArgs> eventsToFire = new(annotation.Anchors.Count);

        foreach (var anchor in annotation.Anchors)
        {
            if (anchor.ContentLocators.Count == 0)
                continue; // attachedAnchor without locator, keep looping

            var args = AnchorAdded(annotation, anchor);
            if (args != null) eventsToFire.Add(args);
        }

        FireEvents(eventsToFire);
    }

    private void AnnotationDeleted(Guid annotationId)
    {
        IList<IAttachedAnnotation> annotations = _annotationMap.GetAttachedAnnotations(annotationId);

        // Do nothing if this annotation isn't already loaded
        if (annotations.Count > 0)
        {
            // Since we will be modifying this collection, we make a copy of it to iterate on
            var list = new IAttachedAnnotation[annotations.Count];
            annotations.CopyTo(list, 0);

            List<AttachedAnnotationChangedEventArgs> eventsToFire = new(list.Length);

            foreach (var attachedAnnotation in list)
            {
                DoRemoveAttachedAnnotation(attachedAnnotation);
                eventsToFire.Add(AttachedAnnotationChangedEventArgs.Deleted(attachedAnnotation));
            }

            FireEvents(eventsToFire);
        }
    }

    private AttachedAnnotationChangedEventArgs AnchorAdded(Annotation annotation, AnnotationResource anchor)
    {
        Invariant.Assert(annotation != null && anchor != null, "Parameter 'annotation' or 'anchor' is null.");

        AttachedAnnotationChangedEventArgs args = null;

        var attachedAnchor = FindAttachedAnchor(anchor, out var attachmentLevel);

        if (attachmentLevel is not AttachmentLevel.Unresolved and not AttachmentLevel.Incomplete)
        {
            Invariant.Assert(attachedAnchor != null, "Must have a valid attached anchor.");
            AttachedAnnotation attachedAnnotation = new(
                LocatorManager,
                annotation,
                anchor,
                attachedAnchor,
                attachmentLevel);
            DoAddAttachedAnnotation(attachedAnnotation);
            args = AttachedAnnotationChangedEventArgs.Added(attachedAnnotation);
        }

        return args;
    }

    private AttachedAnnotationChangedEventArgs AnchorRemoved(Annotation annotation, AnnotationResource anchor)
    {
        Invariant.Assert(annotation != null && anchor != null, "Parameter 'annotation' or 'anchor' is null.");

        AttachedAnnotationChangedEventArgs args = null;

        IList<IAttachedAnnotation> annotations = _annotationMap.GetAttachedAnnotations(annotation.Id);

        if (annotations.Count > 0)
        {
            // Since we will be modifying this collection, we make a copy of it to iterate on
            var list = new IAttachedAnnotation[annotations.Count];
            annotations.CopyTo(list, 0);

            foreach (var attachedAnnotation in list)
                if (attachedAnnotation.Anchor == anchor)
                {
                    DoRemoveAttachedAnnotation(attachedAnnotation);
                    args = AttachedAnnotationChangedEventArgs.Deleted(attachedAnnotation);
                    break;
                }
        }

        return args;
    }


    private AttachedAnnotationChangedEventArgs AnchorModified(Annotation annotation, AnnotationResource anchor)
    {
        Invariant.Assert(annotation != null && anchor != null, "Parameter 'annotation' or 'anchor' is null.");

        AttachedAnnotationChangedEventArgs args = null;
        var previouslyAttached = false;

        // anchor has changed, need to find new attached anchor
        var newAttachedAnchor = FindAttachedAnchor(anchor, out var newAttachmentLevel);

        // Since we will be modifying this collection, we make a copy of it to iterate on
        IList<IAttachedAnnotation> annotations = _annotationMap.GetAttachedAnnotations(annotation.Id);
        var list = new IAttachedAnnotation[annotations.Count];
        annotations.CopyTo(list, 0);

        foreach (var attachedAnnotation in list)
            if (attachedAnnotation.Anchor == anchor)
            {
                previouslyAttached = true;

                if (newAttachmentLevel != AttachmentLevel.Unresolved)
                {
                    Invariant.Assert(newAttachedAnchor != null,
                        "AttachedAnnotation with AttachmentLevel != Unresolved should have non-null AttachedAnchor.");

                    var oldAttachedAnchor = attachedAnnotation.AttachedAnchor;
                    var oldAttachmentLevel = attachedAnnotation.AttachmentLevel;

                    ((AttachedAnnotation)attachedAnnotation).Update(newAttachedAnchor, newAttachmentLevel, null);

                    // Update the full anchor
                    FullyResolveAnchor(attachedAnnotation);

                    // No need to update map - we just changed the AttachedAnnotation in-place
                    args = AttachedAnnotationChangedEventArgs.Modified(attachedAnnotation, oldAttachedAnchor,
                        oldAttachmentLevel);
                }
                else
                {
                    // the new modified anchor doesn't resolve
                    // we need to delete the original attached annotation
                    DoRemoveAttachedAnnotation(attachedAnnotation);
                    args = AttachedAnnotationChangedEventArgs.Deleted(attachedAnnotation);
                }

                break;
            }

        // If it wasn't previously attached, but can be resolved now we create an AttachedAnnotation
        if (!previouslyAttached && newAttachmentLevel != AttachmentLevel.Unresolved &&
            newAttachmentLevel != AttachmentLevel.Incomplete)
        {
            Invariant.Assert(newAttachedAnchor != null,
                "AttachedAnnotation with AttachmentLevel != Unresolved should have non-null AttachedAnchor.");
            AttachedAnnotation attachedAnnotation = new(
                LocatorManager,
                annotation,
                anchor,
                newAttachedAnchor,
                newAttachmentLevel);

            DoAddAttachedAnnotation(attachedAnnotation);
            args = AttachedAnnotationChangedEventArgs.Added(attachedAnnotation);
        }

        return args;
    }

    private void DoAddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null, "Parameter 'attachedAnnotation' is null.");

        var element = attachedAnnotation.Parent;
        Invariant.Assert(element != null, "AttachedAnnotation being added should have non-null Parent.");


        if (element.GetValue(AttachedAnnotationsProperty) is not List<IAttachedAnnotation> list)
        {
            list = new List<IAttachedAnnotation>(1);
            element.SetValue(AttachedAnnotationsProperty, list);
        }

        list.Add(attachedAnnotation);

        _annotationMap.AddAttachedAnnotation(attachedAnnotation);

        // Now we do a full resolve of the anchor - fully anchors are used for activation of sticky notes
        FullyResolveAnchor(attachedAnnotation);
    }

    private void DoRemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null, "Parameter 'attachedAnnotation' is null.");

        var element = attachedAnnotation.Parent;
        Invariant.Assert(element != null, "AttachedAnnotation being added should have non-null Parent.");

        _annotationMap.RemoveAttachedAnnotation(attachedAnnotation);


        if (element.GetValue(AttachedAnnotationsProperty) is List<IAttachedAnnotation> list)
        {
            list.Remove(attachedAnnotation);
            // note, we do not guarantee DP change event firing, this is not used in our framework and the DP is internal

            if (list.Count == 0) element.ClearValue(AttachedAnnotationsProperty);
        }
    }

    private void FullyResolveAnchor(IAttachedAnnotation attachedAnnotation)
    {
        Invariant.Assert(attachedAnnotation != null, "Attached annotation cannot be null.");

        // Do nothing if attachment level is already full.
        if (attachedAnnotation.AttachmentLevel == AttachmentLevel.Full)
            return;

        FixedPageProcessor fixedProcessor = null;
        TextSelectionProcessor flowRangeProcessor = null;
        TextSelectionProcessor flowAnchorProcessor = null;

        var isFlow = false;
        var viewer = Root as FrameworkElement;

        if (viewer is DocumentViewerBase)
            isFlow = ((DocumentViewerBase)viewer).Document is FlowDocument;
        else if (viewer is FlowDocumentScrollViewer or FlowDocumentReader)
            isFlow = true;
        else
            viewer = null;

        if (viewer != null)
            try
            {
                if (isFlow)
                {
                    flowRangeProcessor =
                        LocatorManager.GetSelectionProcessor(typeof(TextRange)) as TextSelectionProcessor;
                    Invariant.Assert(flowRangeProcessor != null,
                        "TextSelectionProcessor should be available if we are processing flow content.");
                    flowRangeProcessor.Clamping = false;
                    flowAnchorProcessor =
                        LocatorManager.GetSelectionProcessor(typeof(TextAnchor)) as TextSelectionProcessor;
                    Invariant.Assert(flowAnchorProcessor != null,
                        "TextSelectionProcessor should be available if we are processing flow content.");
                    flowAnchorProcessor.Clamping = false;
                }
                else
                {
                    fixedProcessor =
                        LocatorManager.GetSubTreeProcessorForLocatorPart(FixedPageProcessor.CreateLocatorPart(0)) as
                            FixedPageProcessor;
                    Invariant.Assert(fixedProcessor != null,
                        "FixedPageProcessor should be available if we are processing fixed content.");
                    fixedProcessor.UseLogicalTree = true;
                }

                var fullAnchor = FindAttachedAnchor(attachedAnnotation.Anchor, out var attachmentLevel);
                if (attachmentLevel == AttachmentLevel.Full)
                    ((AttachedAnnotation)attachedAnnotation).SetFullyAttachedAnchor(fullAnchor);
            }
            finally
            {
                if (isFlow)
                {
                    flowRangeProcessor.Clamping = true;
                    flowAnchorProcessor.Clamping = true;
                }
                else
                {
                    fixedProcessor.UseLogicalTree = false;
                }
            }
    }


    private object FindAttachedAnchor(AnnotationResource anchor, out AttachmentLevel attachmentLevel)
    {
        Invariant.Assert(anchor != null, "Parameter 'anchor' is null.");

        attachmentLevel = AttachmentLevel.Unresolved;
        object attachedAnchor = null;

        foreach (var locator in anchor.ContentLocators)
        {
            attachedAnchor = LocatorManager.FindAttachedAnchor(Root,
                null,
                locator,
                out attachmentLevel);
            if (attachedAnchor != null)
                break;
        }

        return attachedAnchor;
    }

    private void FireEvents(List<AttachedAnnotationChangedEventArgs> eventsToFire)
    {
        Invariant.Assert(eventsToFire != null, "Parameter 'eventsToFire' is null.");

        if (AttachedAnnotationChanged != null)
            foreach (var args in eventsToFire)
                AttachedAnnotationChanged(this, args);
    }


    private void RegisterOnDocumentViewer(DocumentViewerBase viewer)
    {
        Invariant.Assert(viewer != null, "Parameter 'viewer' is null.");
        Invariant.Assert(_views.Count == 0, "Failed to unregister on a viewer before registering on new viewer.");
        foreach (var view in viewer.PageViews)
        {
            view.PageConnected += OnContentChanged;
            _views.Add(view);
        }

        viewer.PageViewsChanged += OnPageViewsChanged;
    }

    private void UnregisterOnDocumentViewer(DocumentViewerBase viewer)
    {
        Invariant.Assert(viewer != null, "Parameter 'viewer' is null.");
        foreach (var view in _views) view.PageConnected -= OnContentChanged;
        _views.Clear();
        viewer.PageViewsChanged -= OnPageViewsChanged;
    }

    private void OnPageViewsChanged(object sender, EventArgs e)
    {
        var viewer = sender as DocumentViewerBase;
        Invariant.Assert(viewer != null, "Sender for PageViewsChanged event should be a DocumentViewerBase.");

        // First unregister from all page views
        UnregisterOnDocumentViewer(viewer);

        try
        {
            UpdateAnnotations();
        }
        finally
        {
            // Now register on all present page views
            RegisterOnDocumentViewer(viewer);
        }
    }

    private void OnContentChanged(object sender, EventArgs e)
    {
        var root = Root as UIElement;
        root?.LayoutUpdated += OnLayoutUpdated;
    }
}