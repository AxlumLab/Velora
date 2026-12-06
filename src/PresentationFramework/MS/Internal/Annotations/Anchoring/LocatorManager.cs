// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;
using System.Windows.Threading;

namespace MS.Internal.Annotations.Anchoring;

internal sealed class LocatorManager : DispatcherObject
{
    public static readonly DependencyProperty SubTreeProcessorIdProperty = DependencyProperty.RegisterAttached(
        "SubTreeProcessorId",
        typeof(string),
        typeof(LocatorManager),
        new FrameworkPropertyMetadata(string.Empty,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    // Optional store, used if passed in, otherwise we grab the service's store
    private readonly AnnotationStore _internalStore;


    // Hashtable of locator part handlers - keyed by XmlQualifiedName
    private readonly Hashtable _locatorPartHandlers;

    // Hashtable of selection processors - keyed by selection Type
    private readonly Hashtable _selectionProcessors;

    // Hashtable of subtree processors - keyed by processor id
    private readonly Hashtable _subtreeProcessors;


    public LocatorManager() : this(null)
    {
    }

    public LocatorManager(AnnotationStore store)
    {
        _locatorPartHandlers = new Hashtable();
        _subtreeProcessors = new Hashtable();
        _selectionProcessors = new Hashtable();

        RegisterSubTreeProcessor(new DataIdProcessor(this), DataIdProcessor.Id);
        RegisterSubTreeProcessor(new FixedPageProcessor(this), FixedPageProcessor.Id);
        TreeNodeSelectionProcessor nodeProcessor = new();
        RegisterSelectionProcessor(nodeProcessor, typeof(FrameworkElement));
        RegisterSelectionProcessor(nodeProcessor, typeof(FrameworkContentElement));
        TextSelectionProcessor textProcessor = new();
        RegisterSelectionProcessor(textProcessor, typeof(TextRange));
        RegisterSelectionProcessor(textProcessor, typeof(TextAnchor));

        _internalStore = store;
    }

    // Potential separators for subtree processor class names
    private static ReadOnlySpan<char> Separators => [',', ' ', ';'];


    public void RegisterSubTreeProcessor(SubTreeProcessor processor, string processorId)
    {
        VerifyAccess();

        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(processorId);

        var locatorPartTypes = processor.GetLocatorPartTypes();

        _subtreeProcessors[processorId] = processor;

        if (locatorPartTypes != null)
            foreach (var typeName in locatorPartTypes)
                _locatorPartHandlers[typeName] = processor;
    }

    public SubTreeProcessor GetSubTreeProcessor(DependencyObject node)
    {
        VerifyAccess();

        ArgumentNullException.ThrowIfNull(node);

        // This property should contain one or more (comma-delimited) 
        // registered string IDs for subtree processors.
        var processorString = node.GetValue(SubTreeProcessorIdProperty) as string;
        if (!string.IsNullOrEmpty(processorString))
        {
            var processor = (SubTreeProcessor)_subtreeProcessors[processorString];

            if (processor != null)
                return processor;
            throw new ArgumentException(SR.Format(SR.InvalidSubTreeProcessor, processorString));
        }

        return _subtreeProcessors[DataIdProcessor.Id] as SubTreeProcessor;
    }

    public SubTreeProcessor GetSubTreeProcessorForLocatorPart(ContentLocatorPart locatorPart)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(locatorPart);

        return _locatorPartHandlers[locatorPart.PartType] as SubTreeProcessor;
    }

    public void RegisterSelectionProcessor(SelectionProcessor processor, Type selectionType)
    {
        VerifyAccess();

        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(selectionType);

        var locatorPartTypes = processor.GetLocatorPartTypes();
        _selectionProcessors[selectionType] = processor;

        if (locatorPartTypes != null)
            foreach (var type in locatorPartTypes)
                _locatorPartHandlers[type] = processor;
    }

    public SelectionProcessor GetSelectionProcessor(Type selectionType)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(selectionType);

        SelectionProcessor processor = null;

        // We keep looking until we find a processor or
        // there are no more base types to check for
        do
        {
            processor = _selectionProcessors[selectionType] as SelectionProcessor;
            selectionType = selectionType.BaseType;
        } while (processor == null && selectionType != null);

        return processor;
    }

    public SelectionProcessor GetSelectionProcessorForLocatorPart(ContentLocatorPart locatorPart)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(locatorPart);

        return _locatorPartHandlers[locatorPart.PartType] as SelectionProcessor;
    }


    public IList<IAttachedAnnotation> ProcessAnnotations(DependencyObject node)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(node);

        IList<IAttachedAnnotation> attachedAnnotations = new List<IAttachedAnnotation>();
        var locators = GenerateLocators(node);
        if (locators.Count > 0)
        {
            AnnotationStore store = null;
            if (_internalStore != null)
            {
                store = _internalStore;
            }
            else
            {
                var service = AnnotationService.GetService(node);
                if (service == null || !service.IsEnabled)
                    throw new InvalidOperationException(SR.AnnotationServiceNotEnabled);
                store = service.Store;
            }

            // LocatorBases for a single node should always be Locators
            var lists = new ContentLocator[locators.Count];
            locators.CopyTo(lists, 0);

            var annotations = store.GetAnnotations(lists[0]);

            foreach (ContentLocator locator in locators)
                if (locator.Parts[^1].NameValuePairs.ContainsKey(TextSelectionProcessor.IncludeOverlaps))
                    locator.Parts.RemoveAt(locator.Parts.Count - 1);

            foreach (var annotation in annotations)
            foreach (var anchor in annotation.Anchors)
            foreach (var locator in anchor.ContentLocators)
            {
                var attachedAnchor = FindAttachedAnchor(node, lists, locator, out var attachmentLevel);

                if (attachmentLevel != AttachmentLevel.Unresolved)
                {
                    Debug.Assert(attachedAnchor != null,
                        "AttachedAnchor cannot be null if attachmentLevel is not Unresolved.");
                    attachedAnnotations.Add(new AttachedAnnotation(this, annotation, anchor, attachedAnchor,
                        attachmentLevel));

                    // Only process one locator per resource
                    break;
                }
            }
        }

        return attachedAnnotations;
    }


    public IList<ContentLocatorBase> GenerateLocators(object selection)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(selection);

        ICollection nodes = null;
        var selProcessor = GetSelectionProcessor(selection.GetType());

        if (selProcessor != null)
            nodes = (ICollection)selProcessor.GetSelectedNodes(selection);
        else
            throw new ArgumentException("Unsupported Selection", nameof(selection));

        IList<ContentLocatorBase> returnLocators = null;
        var pathRoot = PathNode.BuildPathForElements(nodes);

        if (pathRoot != null)
        {
            var processor = GetSubTreeProcessor(pathRoot.Node);
            Debug.Assert(processor != null, "SubtreeProcessor can not be null");

            returnLocators = GenerateLocators(processor, pathRoot, selection);
        }

        // We never return null.  A misbehaved processor might return null so we fix it up.
        returnLocators ??= new List<ContentLocatorBase>(0);

        return returnLocators;
    }


    public object ResolveLocator(ContentLocatorBase locator, int offset, DependencyObject startNode,
        out AttachmentLevel attachmentLevel)
    {
        VerifyAccess();

        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(startNode);

        // Offset need only be checked for Locators
        if (locator is ContentLocator realLocator)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(offset);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(offset, realLocator.Parts.Count);
        }

        return InternalResolveLocator(locator, offset, startNode, false /*skipStartNode*/, out attachmentLevel);
    }

    public static void SetSubTreeProcessorId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);

        //d will check the  context
        d.SetValue(SubTreeProcessorIdProperty, id);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public static string GetSubTreeProcessorId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);

        //d will check the  context
        return d.GetValue(SubTreeProcessorIdProperty) as string;
    }


    internal IList<IAttachedAnnotation> ProcessSubTree(DependencyObject subTree)
    {
        ArgumentNullException.ThrowIfNull(subTree);

        ProcessingTreeState data = new();
        PrePostDescendentsWalker<ProcessingTreeState> walker = new(TreeWalkPriority.VisualTree, PreVisit, PostVisit,
            data);
        walker.StartWalk(subTree);

        return data.AttachedAnnotations;
    }


    internal object FindAttachedAnchor(DependencyObject startNode, ContentLocator[] prefixes,
        ContentLocatorBase locator, out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locator);

        // Set it to unresolved initially
        attachmentLevel = AttachmentLevel.Unresolved;

        object anchor = null;
        var locatorPartIdx = FindMatchingPrefix(prefixes, locator, out var matched);

        // The annotation's locator starts with at least 
        // one of the locators for the local root.
        if (matched)
        {
            var realLocator = locator as ContentLocator;
            if (realLocator == null || locatorPartIdx < realLocator.Parts.Count)
                // Now we try to resolve.  If any locator parts were matched to the startNode we want to 
                // start resolving with its children, skipping a revisit to the startNode.
                anchor = InternalResolveLocator(locator, locatorPartIdx, startNode,
                    locatorPartIdx != 0 /*skipStartNode*/, out attachmentLevel);

            // If nothing was returned, we base our return values on the results
            // of matching against the local root.
            if (attachmentLevel == AttachmentLevel.Unresolved && locatorPartIdx > 0)
            {
                if (locatorPartIdx == 0)
                {
                    attachmentLevel = AttachmentLevel.Unresolved;
                }
                // If there was anything left to resolve then its incomplete
                // what if its an incompletely resolved locator set? Can that happen?
                else if (realLocator != null && locatorPartIdx < realLocator.Parts.Count)
                {
                    attachmentLevel = AttachmentLevel.Incomplete;
                    anchor = startNode;
                }
                // otherwise its fully resolved 
                else
                {
                    attachmentLevel = AttachmentLevel.Full;
                    anchor = startNode;
                }
            }
        }

        return anchor;
    }

    private int FindMatchingPrefix(ContentLocator[] prefixes, ContentLocatorBase locator, out bool matched)
    {
        matched = true;
        var locatorPartIdx = 0;

        // If we have a locator set or there are no prefixes then we
        // are 'matched' implicitly.
        if (locator is ContentLocator realLocator && prefixes != null && prefixes.Length > 0)
        {
            matched = false;
            foreach (var prefix in prefixes)
                if (realLocator.StartsWith(prefix))
                {
                    locatorPartIdx = prefix.Parts.Count;
                    matched = true;
                    break;
                }
        }

        return locatorPartIdx;
    }


    private IList<ContentLocatorBase> GenerateLocators(SubTreeProcessor processor, PathNode startNode, object selection)
    {
        Debug.Assert(startNode != null, "startNode can not be null");

        List<ContentLocatorBase> locatorsToReturn = new();

        // Process the current PathNode, with the possibilty of doing the whole
        // subtree (in which case continueProcessing comes back false).
        var list = processor.GenerateLocator(startNode, out var continueProcessing);
        var processSelection = list != null;
        IList<ContentLocatorBase> newLocators = null;

        // If we should continue processing, we look at the children of the 
        // root.  Depending on the number of children we do  different things.
        if (continueProcessing)
        {
            switch (startNode.Children.Count)
            {
                case 0:
                    // No children - we just return what we have so far
                    if (list != null) locatorsToReturn.Add(list);

                    break;

                case 1:
                    // One child - we ask the root of the subtree for the processor
                    // to use and then ask the processor to handle the subtree.
                    var newProcessor = GetSubTreeProcessor(startNode.Node);
                    newLocators = GenerateLocators(newProcessor, (PathNode)startNode.Children[0], selection);

                    if (newLocators != null && newLocators.Count > 0)
                        processSelection = false;

                    if (list != null)
                        locatorsToReturn.AddRange(Merge(list, newLocators));
                    else
                        locatorsToReturn.AddRange(newLocators);

                    break;

                default:
                    // Multiple children - we must process all the children as a
                    // locator set.  This returns one or more locators that all start
                    // start with a ContentLocatorGroup which can have one locator for each
                    // child.
                    var newLocator = GenerateLocatorGroup(startNode, selection);

                    if (newLocator != null)
                        processSelection = false;

                    if (list != null)
                        locatorsToReturn.Add(list.Merge(newLocator));
                    else if (newLocator != null)
                        locatorsToReturn.Add(newLocator);
                    break;
            }
        }
        else
        {
            // If we shouldn't continue processing we package up the
            // locator we got from the first GenerateLocator call
            if (list != null) locatorsToReturn.Add(list);
        }

        // If we produced a locator for root and no one below us did as well,
        // we need to process the selection, if any
        if (processSelection && selection != null)
        {
            var selProcessor = GetSelectionProcessor(selection.GetType());

            if (selProcessor != null)
            {
                var locatorParts = selProcessor.GenerateLocatorParts(selection, startNode.Node);
                // Possible bug - AddLocatorPartsToLocator was only written to handle normal locators, not
                // locator groups. ToDo
                if (locatorParts != null && locatorParts.Count > 0)
                {
                    List<ContentLocatorBase> tempLocators = new(locatorsToReturn.Count * locatorParts.Count);

                    foreach (var loc in locatorsToReturn)
                        tempLocators.AddRange(((ContentLocator)loc).DotProduct(locatorParts)); // TODO

                    locatorsToReturn = tempLocators;
                }
            }
        }

        return locatorsToReturn;
    }

    private ContentLocatorBase GenerateLocatorGroup(PathNode node, object selection)
    {
        Debug.Assert(node != null, "node can not be null");

        var processor = GetSubTreeProcessor(node.Node);
        IList<ContentLocatorBase> tempLocators = null;

        ContentLocatorGroup ContentLocatorGroup = new();

        // Produce a locator representing each child and add it
        // to the locator set.  NOTE - We currently only support one
        // locator per branch.
        foreach (PathNode child in node.Children)
        {
            tempLocators = GenerateLocators(processor, child, selection);
            if (tempLocators != null && tempLocators.Count > 0)
                // Don't add empty Locators to the ContentLocatorGroup
                if (tempLocators[0] != null)
                {
                    if (tempLocators[0] is ContentLocator locator && locator.Parts.Count != 0)
                    {
                        // NOTE - We currently only support producing one locator
                        // per branch of the locator set.
                        ContentLocatorGroup.Locators.Add(locator);
                    }
                    else if (tempLocators[0] is ContentLocatorGroup locatorGroup)
                    {
                        // TODO - need to merge two locator groups
                        // Not supported in V1
                    }
                }
        }

        // If the locators set is empty, we return null
        // If only one locator was generated for the children, we return that
        // locator directly.  No need for a ContentLocatorGroup
        // Otherwise return the ContentLocatorGroup
        if (ContentLocatorGroup.Locators.Count == 0) return null;

        if (ContentLocatorGroup.Locators.Count == 1)
        {
            var list = ContentLocatorGroup.Locators[0];
            ContentLocatorGroup.Locators.Remove(list);
            return list;
        }

        return ContentLocatorGroup;
    }


    private bool PreVisit(DependencyObject dependencyObject, ProcessingTreeState data, bool visitedViaVisualTree)
    {
        Debug.Assert(data != null, "dataBlob is either null or not of ProcessingTreeState type");


        var processor = GetSubTreeProcessor(dependencyObject);
        Debug.Assert(processor != null, "SubtreeProcessor can not be null"); // There is always a default processor

        var attachedAnnotations = processor.PreProcessNode(dependencyObject, out var calledProcessAnnotations);
        if (attachedAnnotations != null)
            data.AttachedAnnotations.AddRange(attachedAnnotations);

        // Combine whether this processor called ProcessAnnotations with the info of its siblings
        data.CalledProcessAnnotations = data.CalledProcessAnnotations || calledProcessAnnotations;
        data.Push();

        // Returning true here prevents children from being called
        return !calledProcessAnnotations;
    }

    private bool PostVisit(DependencyObject dependencyObject, ProcessingTreeState data, bool visitedViaVisualTree)
    {
        Debug.Assert(data != null, "dataBlob is either null or not of ProcessingTreeState type");

        var childrenCalledProcessAnnotations = data.Pop();
        var processor = GetSubTreeProcessor(dependencyObject);
        Debug.Assert(processor != null, "SubtreeProcessor can not be null");

        var attachedAnnotations = processor.PostProcessNode(dependencyObject, childrenCalledProcessAnnotations,
            out var calledProcessAnnotations);
        if (attachedAnnotations != null)
            data.AttachedAnnotations.AddRange(attachedAnnotations);

        // This flag is information available to PostVisit calls
        data.CalledProcessAnnotations = data.CalledProcessAnnotations || calledProcessAnnotations ||
                                        childrenCalledProcessAnnotations;

        // This return value is not used by PrePostDescendentsWalker
        return true;
    }


    private object InternalResolveLocator(ContentLocatorBase locator, int offset, DependencyObject startNode,
        bool skipStartNode, out AttachmentLevel attachmentLevel)
    {
        Debug.Assert(locator != null, "locator can not be null");
        Debug.Assert(startNode != null, "startNode can not be null");

        // Set it to unresolved initially
        attachmentLevel = AttachmentLevel.Full;
        object selection = null;
        var realLocator = locator as ContentLocator;
        var individualAttachmentLevel = AttachmentLevel.Unresolved;

        // If only one locator part left, it might represent a selection so we take
        // care of that case before trying to resolve the locator part
        if (realLocator != null && offset == realLocator.Parts.Count - 1)
        {
            var locatorPart = realLocator.Parts[offset];
            var selProcessor = GetSelectionProcessorForLocatorPart(locatorPart);

            if (selProcessor != null)
            {
                selection = selProcessor.ResolveLocatorPart(locatorPart, startNode, out individualAttachmentLevel);
                attachmentLevel = individualAttachmentLevel;
                // No node has actually been matched in this case so we 
                // return the default Unresolved (set at top of method).  
                // Its up to the caller to know if the node and 
                // index passed in represented an incomplete resolution.

                return selection;
            }
        }

        IList<ContentLocator> locators = null;

        // Setup the locators and other inputs before the loop.  Normal locators
        // are put in an array of locators (with one element).  LocatorGroups have
        // their Locators collection used.
        if (locator is not ContentLocatorGroup locatorGroup)
        {
            Debug.Assert(offset >= 0 && offset < realLocator.Parts.Count, "offset out of range");

            locators = new List<ContentLocator>(1);
            locators.Add(realLocator);
        }
        else
        {
            // If there is a service, start at its root.
            var svc = AnnotationService.GetService(startNode);
            if (svc != null) startNode = svc.Root;

            locators = locatorGroup.Locators;

            // Always start resolving locator groups from the beginning
            // and use the node the service is enabled on to start
            offset = 0;
            skipStartNode = false;
        }

        var middlePortionExists = true;

        if (locators.Count > 0)
        {
            // Otherwise we need to resolve each of the locators in the locator set
            // and then try to merge the anchors that are returned
            var data = ResolveSingleLocator(ref selection, ref attachmentLevel, AttachmentLevel.StartPortion,
                locators[0], offset, startNode, skipStartNode);

            // Special case - when there is only one locator we simply use the anchor and level
            // returned from resolving that single locator
            if (locators.Count == 1)
            {
                selection = data.AttachedAnchor;
                attachmentLevel = data.AttachmentLevel;
            }
            else
            {
                // Resolve all locators after the first and before the last
                if (locators.Count > 2)
                {
                    var tempLevel = AttachmentLevel.Unresolved;
                    var savedLevel = attachmentLevel;
                    for (var i = 1; i < locators.Count - 1; i++)
                    {
                        data = ResolveSingleLocator(ref selection, ref attachmentLevel, AttachmentLevel.MiddlePortion,
                            locators[i], offset, startNode, skipStartNode);

                        //if there are >1 middle locators some of them might be resolved, some other - not
                        //if even one middle locator is resolved we should save its attachmenLevel
                        if (tempLevel == AttachmentLevel.Unresolved ||
                            (attachmentLevel & AttachmentLevel.MiddlePortion) != 0)
                            tempLevel = attachmentLevel;

                        attachmentLevel = savedLevel;
                    }

                    attachmentLevel = tempLevel;
                }
                else
                {
                    // We make note that there were no middle portion locators
                    middlePortionExists = false;
                }

                // Process the last locator
                data = ResolveSingleLocator(ref selection, ref attachmentLevel, AttachmentLevel.EndPortion,
                    locators[locators.Count - 1], offset, startNode, skipStartNode);

                // If no locators exists for the middle portion we need to make
                // sure its not the only portion left on.
                if (!middlePortionExists && attachmentLevel == AttachmentLevel.MiddlePortion)
                    attachmentLevel &= ~AttachmentLevel.MiddlePortion;

                //if start and end is resolved we consider this as fully resolved
                //this will handle the case of empty middle page in fixed
                if (attachmentLevel == (AttachmentLevel.StartPortion | AttachmentLevel.EndPortion))
                    attachmentLevel = AttachmentLevel.Full;
            }
        }
        else
        {
            // There are no locators to resolve
            attachmentLevel = AttachmentLevel.Unresolved;
        }

        return selection;
    }

    private ResolvingLocatorState ResolveSingleLocator(ref object selection, ref AttachmentLevel attachmentLevel,
        AttachmentLevel attemptedLevel, ContentLocator locator, int offset, DependencyObject startNode,
        bool skipStartNode)
    {
        ResolvingLocatorState data = new()
        {
            LocatorPartIndex = offset,
            ContentLocatorBase = locator
        };

        PrePostDescendentsWalker<ResolvingLocatorState> walker = new(TreeWalkPriority.VisualTree, ResolveLocatorPart,
            TerminateResolve, data);
        walker.StartWalk(startNode, skipStartNode);

        if (data.AttachmentLevel == AttachmentLevel.Full && data.AttachedAnchor != null)
        {
            // Merge the results with pre-existing selection
            if (selection != null)
            {
                var selProcessor = GetSelectionProcessor(selection.GetType());
                if (selProcessor != null)
                {
                    if (selProcessor.MergeSelections(selection, data.AttachedAnchor, out var newSelection))
                        selection = newSelection;
                    else
                        // If we can't merge, them this locator isn't included in final results so we
                        // we turn off the level that we are attempting to resolve
                        attachmentLevel &= ~attemptedLevel;
                }
                else
                {
                    // If not selection processor, the locator can't be resolved so 
                    // we turn off the level that we were attempting to resolve
                    attachmentLevel &= ~attemptedLevel;
                }
            }
            else
            {
                selection = data.AttachedAnchor;
            }
        }
        else
        {
            // ContentLocator didn't fully resolve so we turn off the level
            // that we were attempting to resolve
            attachmentLevel &= ~attemptedLevel;
        }

        return data;
    }

    private bool ResolveLocatorPart(DependencyObject dependencyObject, ResolvingLocatorState data,
        bool visitedViaVisualTree)
    {
        if (data.Finished)
            return false;

        var locator = data.ContentLocatorBase;

        Debug.Assert(locator != null, "locator can not be null");
        Debug.Assert(data.LocatorPartIndex >= 0 && data.LocatorPartIndex < locator.Parts.Count,
            "LocatorPartIndex out of range");

        var keepResolving = true;
        DependencyObject node = null;
        SubTreeProcessor processor = null;
        var locatorPart = locator.Parts[data.LocatorPartIndex];
        if (locatorPart == null)
            // Can't resolve a null ContentLocatorPart
            keepResolving = false;

        processor = GetSubTreeProcessorForLocatorPart(locatorPart);
        if (processor == null)
            // Can't keep resolving if there is no processor for this ContentLocatorBase Part                
            keepResolving = false;

        if (locatorPart != null && processor != null)
        {
            node = processor.ResolveLocatorPart(locatorPart, dependencyObject, out keepResolving);
            if (node != null)
            {
                // At a minimum we are incompletely resolved
                data.AttachmentLevel = AttachmentLevel.Incomplete;
                data.AttachedAnchor = node;
                keepResolving = true;

                data.LastNodeMatched = node;
                data.LocatorPartIndex++;

                // We might already be finished here - if there are no more locator parts
                // we are fully resolved and there's no need to keep resolving
                if (data.LocatorPartIndex == locator.Parts.Count)
                {
                    data.AttachmentLevel = AttachmentLevel.Full;
                    data.AttachedAnchor = node;
                    keepResolving = false;
                }

                // If all we have left is the last locatorPart, lets try to resolve it as a
                // selection. If there is no selection processor, it will fall through and
                // be handled by resolving on one of the children
                else if (data.LocatorPartIndex == locator.Parts.Count - 1)
                {
                    locatorPart = locator.Parts[data.LocatorPartIndex];

                    var selProcessor = GetSelectionProcessorForLocatorPart(locatorPart);
                    if (selProcessor != null)
                    {
                        var selection = selProcessor.ResolveLocatorPart(locatorPart, node, out var attachmentLevel);
                        if (selection != null)
                        {
                            data.AttachmentLevel = attachmentLevel;
                            data.AttachedAnchor = selection;
                            keepResolving = false;
                        }
                        else
                        {
                            // In this case the processor couldn't resolve the selection
                            // locator part.  There's no use in continuing.
                            keepResolving = false;
                        }
                    }
                }
            }
        }

        return keepResolving;
    }

    private bool TerminateResolve(DependencyObject dependencyObject, ResolvingLocatorState data,
        bool visitedViaVisualTree)
    {
        // If we are finished with the subtree for the last node matched, we've
        // resolved as much as we can and we should not bother looking at the
        // rest of the tree.  Finished is a property we use to short-circuit
        // vising the rest of the tree.  Note: Returning false only prevents 
        // the children from being visited, we need to not visit siblings either.
        if (!data.Finished && data.LastNodeMatched == dependencyObject) data.Finished = true;

        return false;
    }


    private IList<ContentLocatorBase> Merge(ContentLocatorBase initialLocator,
        IList<ContentLocatorBase> additionalLocators)
    {
        if (additionalLocators == null || additionalLocators.Count == 0)
        {
            List<ContentLocatorBase> res = new(1);

            res.Add(initialLocator);
            return res;
        }

        for (var i = 1; i < additionalLocators.Count; i++)
            additionalLocators[i] = ((ContentLocatorBase)initialLocator.Clone()).Merge(additionalLocators[i]);

        // Avoid making one too many clones...
        additionalLocators[0] = initialLocator.Merge(additionalLocators[0]);
        return additionalLocators;
    }


    private class ProcessingTreeState
    {
        private readonly Stack<bool> _calledProcessAnnotations = new();

        public ProcessingTreeState()
        {
            _calledProcessAnnotations.Push(false);
        }

        public List<IAttachedAnnotation> AttachedAnnotations { get; } = new();

        public bool CalledProcessAnnotations
        {
            get => _calledProcessAnnotations.Peek();
            set
            {
                if (_calledProcessAnnotations.Peek() != value)
                {
                    _calledProcessAnnotations.Pop();
                    _calledProcessAnnotations.Push(value);
                }
            }
        }

        public void Push()
        {
            // Push on a fresh bool value
            _calledProcessAnnotations.Push(false);
        }

        public bool Pop()
        {
            return _calledProcessAnnotations.Pop();
        }
    }

    private class ResolvingLocatorState
    {
        public object AttachedAnchor;

        public AttachmentLevel AttachmentLevel = AttachmentLevel.Unresolved;
        public ContentLocator ContentLocatorBase;

        public bool Finished;

        public object LastNodeMatched;

        public int LocatorPartIndex;
    }
}