// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
// 
// This file was generated from the codegen template located at:
//     wpf\src\WpfGfx\codegen\mcg\generators\FrameworkElementTemplate.cs
//
// Please see MilCodeGen.html for more information.
//

using System.Collections;
using System.Windows.Controls;
using System.Windows.Diagnostics;
using System.Windows.Media;
using MS.Internal;
using MS.Utility;
using System.Windows.Markup;

namespace System.Windows;

[RuntimeNamePropertyAttribute("Name")]
public partial class FrameworkElement
{
    internal static readonly EventPrivateKey ResourcesChangedKey = new();


    internal static readonly EventPrivateKey InheritedPropertyChangedKey = new();

    private static readonly UncommonField<DependencyObject> InheritanceContextField = new();
    private static readonly UncommonField<DependencyObject> MentorField = new();


    // The parent element in logical tree.
    private new DependencyObject _parent;


    public DependencyObject Parent =>
        // Verify Context Access
        // VerifyAccess();
        ContextVerifiedGetParent();


    protected internal virtual IEnumerator LogicalChildren => null;

    internal bool ThisHasLoadedChangeEventHandler
    {
        get
        {
            if (null != EventHandlersStore)
                if (EventHandlersStore.Contains(LoadedEvent) || EventHandlersStore.Contains(UnloadedEvent))
                    return true;

            if (null != Style && Style.HasLoadedChangeHandler) return true;
            if (null != ThemeStyle && ThemeStyle.HasLoadedChangeHandler) return true;

            if (null != TemplateInternal && TemplateInternal.HasLoadedChangeHandler) return true;

            if (HasFefLoadedChangeHandler) return true;
            return false;
        }
    }

    internal bool HasFefLoadedChangeHandler
    {
        get
        {
            if (null == TemplatedParent) return false;
            var fefRoot = BroadcastEventHelper.GetFEFTreeRoot(TemplatedParent);
            if (null == fefRoot) return false;
            var fef = StyleHelper.FindFEF(fefRoot, TemplateChildIndex);
            if (null == fef) return false;
            return fef.HasLoadedChangeHandler;
        }
    }

    // Define the DO's inheritance context
    internal override DependencyObject InheritanceContext => InheritanceContextField.GetValue(this);


    // Indicates if the Style is being re-evaluated
    internal bool IsStyleUpdateInProgress
    {
        get => ReadInternalFlag(InternalFlags.IsStyleUpdateInProgress);
        set => WriteInternalFlag(InternalFlags.IsStyleUpdateInProgress, value);
    }

    // Indicates if the ThemeStyle is being re-evaluated
    internal bool IsThemeStyleUpdateInProgress
    {
        get => ReadInternalFlag(InternalFlags.IsThemeStyleUpdateInProgress);
        set => WriteInternalFlag(InternalFlags.IsThemeStyleUpdateInProgress, value);
    }

    // Indicates that we are storing "container template" provided values
    // on this element -- see StyleHelper.ParentTemplateValuesField
    internal bool StoresParentTemplateValues
    {
        get => ReadInternalFlag(InternalFlags.StoresParentTemplateValues);
        set => WriteInternalFlag(InternalFlags.StoresParentTemplateValues, value);
    }

    // Indicates if this instance has had NumberSubstitutionChanged on it
    internal bool HasNumberSubstitutionChanged
    {
        get => ReadInternalFlag(InternalFlags.HasNumberSubstitutionChanged);
        set => WriteInternalFlag(InternalFlags.HasNumberSubstitutionChanged, value);
    }

    // Indicates if this instance has a tree that
    // was generated via a Template
    internal bool HasTemplateGeneratedSubTree
    {
        get => ReadInternalFlag(InternalFlags.HasTemplateGeneratedSubTree);
        set => WriteInternalFlag(InternalFlags.HasTemplateGeneratedSubTree, value);
    }

    // Indicates if this instance has an implicit style
    internal bool HasImplicitStyleFromResources
    {
        get => ReadInternalFlag(InternalFlags.HasImplicitStyleFromResources);
        set => WriteInternalFlag(InternalFlags.HasImplicitStyleFromResources, value);
    }

    // Indicates if there are any implicit styles in the ancestry
    internal bool ShouldLookupImplicitStyles
    {
        get => ReadInternalFlag(InternalFlags.ShouldLookupImplicitStyles);
        set => WriteInternalFlag(InternalFlags.ShouldLookupImplicitStyles, value);
    }

    // Indicates if this instance has a style set by a generator
    internal bool IsStyleSetFromGenerator
    {
        get => ReadInternalFlag2(InternalFlags2.IsStyleSetFromGenerator);
        set => WriteInternalFlag2(InternalFlags2.IsStyleSetFromGenerator, value);
    }

    // Indicates if the StyleProperty has changed following a UpdateStyleProperty
    // call in OnAncestorChangedInternal
    internal bool HasStyleChanged
    {
        get => ReadInternalFlag2(InternalFlags2.HasStyleChanged);
        set => WriteInternalFlag2(InternalFlags2.HasStyleChanged, value);
    }


    // Indicates if the TemplateProperty has changed during a tree walk
    internal bool HasTemplateChanged
    {
        get => ReadInternalFlag2(InternalFlags2.HasTemplateChanged);
        set => WriteInternalFlag2(InternalFlags2.HasTemplateChanged, value);
    }


    // Indicates if the StyleProperty has been invalidated during a tree walk
    internal bool HasStyleInvalidated
    {
        get => ReadInternalFlag2(InternalFlags2.HasStyleInvalidated);
        set => WriteInternalFlag2(InternalFlags2.HasStyleInvalidated, value);
    }

    // Indicates that the StyleProperty full fetch has been
    // performed atleast once on this node
    internal bool HasStyleEverBeenFetched
    {
        get => ReadInternalFlag(InternalFlags.HasStyleEverBeenFetched);
        set => WriteInternalFlag(InternalFlags.HasStyleEverBeenFetched, value);
    }

    // Indicates that the StyleProperty has been set locally on this element
    internal bool HasLocalStyle
    {
        get => ReadInternalFlag(InternalFlags.HasLocalStyle);
        set => WriteInternalFlag(InternalFlags.HasLocalStyle, value);
    }

    // Indicates that the ThemeStyleProperty full fetch has been
    // performed atleast once on this node
    internal bool HasThemeStyleEverBeenFetched
    {
        get => ReadInternalFlag(InternalFlags.HasThemeStyleEverBeenFetched);
        set => WriteInternalFlag(InternalFlags.HasThemeStyleEverBeenFetched, value);
    }

    // Indicates that an ancestor change tree walk is progressing
    // through the given node
    internal bool AncestorChangeInProgress
    {
        get => ReadInternalFlag(InternalFlags.AncestorChangeInProgress);
        set => WriteInternalFlag(InternalFlags.AncestorChangeInProgress, value);
    }

    // Stores the inheritable properties that will need to invalidated on the children of this
    // node.This is a transient cache that is active only during an AncestorChange operation.
    internal FrugalObjectList<DependencyProperty> InheritableProperties { get; set; }

    // Says if there is a loaded event pending
    internal object[] LoadedPending => (object[])GetValue(LoadedPendingProperty);

    // Says if there is an unloaded event pending
    internal object[] UnloadedPending => (object[])GetValue(UnloadedPendingProperty);

    // Indicates if this instance has multiple inheritance contexts
    internal override bool HasMultipleInheritanceContexts =>
        ReadInternalFlag2(InternalFlags2.HasMultipleInheritanceContexts);

    // Indicates if the current element has or had mentees at some point.
    internal bool PotentiallyHasMentees
    {
        get => ReadInternalFlag(InternalFlags.PotentiallyHasMentees);
        set
        {
            Debug.Assert(value,
                "This flag is set to true when a mentee attaches a listeners to either the " +
                "InheritedPropertyChanged event or the ResourcesChanged event. It never goes " +
                "back to being false because this would involve counting the remaining listeners " +
                "for either of the aforementioned events. This seems like an overkill for the perf " +
                "optimization we are trying to achieve here.");

            WriteInternalFlag(InternalFlags.PotentiallyHasMentees, value);
        }
    }

    public void RegisterName(string name, object scopedElement)
    {
        var nameScope = FindScope(this);
        if (nameScope != null)
            nameScope.RegisterName(name, scopedElement);
        else
            throw new InvalidOperationException(SR.Format(SR.NameScopeNotFound, name, "register"));
    }

    public void UnregisterName(string name)
    {
        var nameScope = FindScope(this);
        if (nameScope != null)
            nameScope.UnregisterName(name);
        else
            throw new InvalidOperationException(SR.Format(SR.NameScopeNotFound, name, "unregister"));
    }

    public object FindName(string name)
    {
        return FindName(name, out var scopeOwner);
    }

    // internal version of FindName that returns the scope owner
    internal object FindName(string name, out DependencyObject scopeOwner)
    {
        var nameScope = FindScope(this, out scopeOwner);
        if (nameScope != null) return nameScope.FindName(name);

        return null;
    }

    public void UpdateDefaultStyle()
    {
        TreeWalkHelper.InvalidateOnResourcesChange( /* fe = */ this, /* fce = */ null,
            ResourcesChangeInfo.ThemeChangeInfo);
    }


    internal object FindResourceOnSelf(object resourceKey, bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference)
    {
        var resources = ResourcesField.GetValue(this);
        if (resources != null && resources.Contains(resourceKey))
            return resources.FetchResource(resourceKey, allowDeferredResourceReference,
                mustReturnDeferredResourceReference, out var canCache);

        return DependencyProperty.UnsetValue;
    }

    internal DependencyObject ContextVerifiedGetParent()
    {
        return _parent;
    }

    // mark whether Add should be called *before* or *after* the element adds it to its structure
    protected internal void AddLogicalChild(object child)
    {
        if (child != null)
        {
            // It is invalid to modify the children collection that we
            // might be iterating during a property invalidation tree walk.
            if (IsLogicalChildrenIterationInProgress)
                throw new InvalidOperationException(SR.CannotModifyLogicalChildrenDuringTreeWalk);

            // Now that the child is going to be added, the FE/FCE construction is considered finished,
            // so we do not expect a change of InheritanceBehavior property,
            // so we can pick up properties from styles and resources.
            TryFireInitialized();

            var exceptionThrown = true;
            try
            {
                HasLogicalChildren = true;

                // Child is present; reparent him to this element
                FrameworkObject fo = new(child as DependencyObject);
                fo.ChangeLogicalParent(this);

                exceptionThrown = false;
            }
            finally
            {
                if (exceptionThrown)
                {
                    // Future: ILTN removal: make this more robust
                    // At the very least we should disconnect the child that we failed to add.

                    // Consider doing this...
                    //RemoveLogicalChild(child);
                }
            }
        }
    }


    // mark whether Remove should be called *before* or *after* the element removes it from it's structure
    protected internal void RemoveLogicalChild(object child)
    {
        if (child != null)
        {
            // It is invalid to modify the children collection that we
            // might be iterating during a property invalidation tree walk.
            if (IsLogicalChildrenIterationInProgress)
                throw new InvalidOperationException(SR.CannotModifyLogicalChildrenDuringTreeWalk);

            // Child is present
            FrameworkObject fo = new(child as DependencyObject);
            if (fo.Parent == this) fo.ChangeLogicalParent(null);

            // This could have been the last child, so check if we have any more children
            var children = LogicalChildren;

            // if null, there are no children.
            if (children == null)
                HasLogicalChildren = false;
            else
                // If we can move next, there is at least one child
                HasLogicalChildren = children.MoveNext();
        }
    }

    internal void ChangeLogicalParent(DependencyObject newParent)
    {
        // OnNewParent:

        //
        // -- Approved By The Core Team --
        //
        // Do not allow foreign threads to change the tree.
        // (This is a noop if this object is not assigned to a Dispatcher.)
        //
        // We also need to ensure that the tree is homogenous with respect
        // to the dispatchers that the elements belong to.
        //
        VerifyAccess();
        newParent?.VerifyAccess();

        // Logical Parent must first be dropped before you are attached to a newParent
        // This mitigates illegal tree state caused by logical child stealing as illustrated in bug 970706
        if (_parent != null && newParent != null && _parent != newParent)
            throw new InvalidOperationException(SR.HasLogicalParent);

        // Trivial check to avoid loops
        if (newParent == this) throw new InvalidOperationException(SR.CannotBeSelfParent);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(this);

        // Logical Parent implies no InheritanceContext
        if (newParent != null) ClearInheritanceContext();

        IsParentAnFE = newParent is FrameworkElement;

        var oldParent = _parent;
        OnNewParent(newParent);

        // Update Has[Loaded/Unloaded]Handler Flags
        BroadcastEventHelper.AddOrRemoveHasLoadedChangeHandlerFlag(this, oldParent, newParent);


        // OnParentChanged:

        // Invalidate relevant properties for this subtree
        var parent = newParent ?? oldParent;
        TreeWalkHelper.InvalidateOnTreeChange( /* fe = */ this, /* fce = */ null, parent, newParent != null);

        // If no one has called BeginInit then mark the element initialized and fire Initialized event
        // (non-parser programmatic tree building scenario)
        TryFireInitialized();
    }

    internal virtual void OnNewParent(DependencyObject newParent)
    {
        //
        // This API is only here for compatability with the old
        // behavior.  Note that FrameworkElement does not have
        // this virtual, so why do we need it here?
        //

        var oldParent = _parent;
        _parent = newParent;


        // Synchronize ForceInherit properties
        if (_parent is not null and ContentElement)
            SynchronizeForceInheritProperties(this, null, null, _parent);
        else if (oldParent is ContentElement) SynchronizeForceInheritProperties(this, null, null, oldParent);


        // Synchronize ReverseInheritProperty Flags
        //
        // NOTE: do this AFTER synchronizing force-inherited flags, since
        // they often effect focusability and such.
        SynchronizeReverseInheritPropertyFlags(oldParent, false);
    }

    // OnAncestorChangedInternal variant when we know what type (FE/FCE) the
    //  tree node is.
    internal void OnAncestorChangedInternal(TreeChangeInfo parentTreeState)
    {
        // Cache the IsSelfInheritanceParent flag
        var wasSelfInheritanceParent = IsSelfInheritanceParent;

        if (parentTreeState.Root != this)
        {
            // Clear the HasStyleChanged flag
            HasStyleChanged = false;
            HasStyleInvalidated = false;
            HasTemplateChanged = false;
        }

        // If this is a tree add operation update the ShouldLookupImplicitStyles
        // flag with respect to your parent.
        if (parentTreeState.IsAddOperation)
        {
            FrameworkObject fo =
                new(this, null);

            fo.SetShouldLookupImplicitStyles();
        }

        // Invalidate ResourceReference properties
        if (HasResourceReference)
            // This operation may cause a style change and hence should be done before the call to
            // InvalidateTreeDependents as it relies on the HasStyleChanged flag
            TreeWalkHelper.OnResourcesChanged(this, ResourcesChangeInfo.TreeChangeInfo, false);

        // If parent is a FrameworkElement
        // This is also an operation that could change the style
        var currentInheritableProperties =
            InvalidateTreeDependentProperties(parentTreeState, IsSelfInheritanceParent, wasSelfInheritanceParent);

        // we have inherited properties that changes as a result of the above;
        // invalidation; push that list of inherited properties on the stack
        // for the children to use
        parentTreeState.InheritablePropertiesStack.Push(currentInheritableProperties);


        // Call OnAncestorChanged
        OnAncestorChanged();

        // Notify mentees if they exist
        if (PotentiallyHasMentees)
            // Raise the ResourcesChanged Event so that ResourceReferenceExpressions
            // on non-[FE/FCE] listening for this can then update their values
            RaiseClrEvent(ResourcesChangedKey, EventArgs.Empty);
    }

    // Invalidate all the properties that may have changed as a result of
    //  changing this element's parent in the logical (and sometimes visual tree.)
    internal FrugalObjectList<DependencyProperty> InvalidateTreeDependentProperties(TreeChangeInfo parentTreeState,
        bool isSelfInheritanceParent, bool wasSelfInheritanceParent)
    {
        AncestorChangeInProgress = true;

        InVisibilityCollapsedTree = false; // False == we don't know whether we're in a visibility collapsed tree.

        if (parentTreeState.TopmostCollapsedParentNode == null)
        {
            // There is no ancestor node with Visibility=Collapsed.
            //  See if "fe" is the root of a collapsed subtree.
            if (Visibility == Visibility.Collapsed)
            {
                // This is indeed the root of a collapsed subtree.
                //  remember this information as we proceed on the tree walk.
                parentTreeState.TopmostCollapsedParentNode = this;

                // Yes, this FE node is in a visibility collapsed subtree.
                InVisibilityCollapsedTree = true;
            }
        }
        else
        {
            // There is an ancestor node somewhere above us with
            //  Visibility=Collapsed.  We're in a visibility collapsed subtree.
            InVisibilityCollapsedTree = true;
        }


        try
        {
            // Style property is a special case of a non-inherited property that needs
            // invalidation for parent changes. Invalidate StyleProperty if it hasn't been
            // locally set because local value takes precedence over implicit references
            if (IsInitialized && !HasLocalStyle && this != parentTreeState.Root) UpdateStyleProperty();

            Style selfStyle = null;
            Style selfThemeStyle = null;
            DependencyObject templatedParent = null;

            var childIndex = -1;
            ChildRecord childRecord = new();

            selfStyle = Style;
            selfThemeStyle = ThemeStyle;
            templatedParent = TemplatedParent;
            childIndex = TemplateChildIndex;

            // StyleProperty could have changed during invalidation of ResourceReferenceExpressions if it
            // were locally set or during the invalidation of unresolved implicitly referenced style
            var hasStyleChanged = HasStyleChanged;

            // Fetch selfStyle, hasStyleChanged and childIndex for the current node
            GetTemplatedParentChildRecord(templatedParent, childIndex, out childRecord, out var isChildRecordValid);

            var hasParent = GetFrameworkParent(this, out var parentFE, out var parentFCE);

            DependencyObject parent = null;
            var parentInheritanceBehavior = InheritanceBehavior.Default;
            if (hasParent)
            {
                if (parentFE != null)
                {
                    parent = parentFE;
                    parentInheritanceBehavior = parentFE.InheritanceBehavior;
                }
                else
                {
                    parent = parentFCE;
                    parentInheritanceBehavior = parentFCE.InheritanceBehavior;
                }
            }

            if (!TreeWalkHelper.SkipNext(InheritanceBehavior) && !TreeWalkHelper.SkipNow(parentInheritanceBehavior))
                // Synchronize InheritanceParent
                SynchronizeInheritanceParent(parent);
            else if (!IsSelfInheritanceParent)
                // Set IsSelfInheritanceParet on the root node at a tree boundary
                // so that all inheritable properties are cached on it.
                SetIsSelfInheritanceParent();

            // Loop through all cached inheritable properties for the parent to see if they should be invalidated.
            return TreeWalkHelper.InvalidateTreeDependentProperties(parentTreeState, /* fe = */ this, /* fce = */ null,
                selfStyle, selfThemeStyle,
                ref childRecord, isChildRecordValid, hasStyleChanged, isSelfInheritanceParent,
                wasSelfInheritanceParent);
        }
        finally
        {
            AncestorChangeInProgress = false;
            InVisibilityCollapsedTree =
                false; // 'false' just means 'we don't know' - see comment at definition of the flag.
        }
    }


    internal void UpdateStyleProperty()
    {
        if (!HasStyleInvalidated)
        {
            if (!IsStyleUpdateInProgress)
            {
                IsStyleUpdateInProgress = true;
                try
                {
                    InvalidateProperty(StyleProperty);
                    HasStyleInvalidated = true;
                }
                finally
                {
                    IsStyleUpdateInProgress = false;
                }
            }
            else
            {
                throw new InvalidOperationException(SR.Format(SR.CyclicStyleReferenceDetected, this));
            }
        }
    }

    internal void UpdateThemeStyleProperty()
    {
        if (!IsThemeStyleUpdateInProgress)
        {
            IsThemeStyleUpdateInProgress = true;
            try
            {
                StyleHelper.GetThemeStyle( /* fe = */ this, /* fce = */ null);

                // Update the ContextMenu and ToolTips separately because they aren't in the tree
                if (GetValueEntry(
                        LookupEntry(ContextMenuProperty.GlobalIndex),
                        ContextMenuProperty,
                        null,
                        RequestFlags.DeferredReferences).Value is ContextMenu contextMenu)
                    TreeWalkHelper.InvalidateOnResourcesChange(contextMenu, null, ResourcesChangeInfo.ThemeChangeInfo);


                if (GetValueEntry(
                        LookupEntry(ToolTipProperty.GlobalIndex),
                        ToolTipProperty,
                        null,
                        RequestFlags.DeferredReferences).Value is DependencyObject toolTip)
                {
                    FrameworkObject toolTipFO = new(toolTip);
                    if (toolTipFO.IsValid)
                        TreeWalkHelper.InvalidateOnResourcesChange(toolTipFO.FE, toolTipFO.FCE,
                            ResourcesChangeInfo.ThemeChangeInfo);
                }

                OnThemeChanged();
            }
            finally
            {
                IsThemeStyleUpdateInProgress = false;
            }
        }
        else
        {
            throw new InvalidOperationException(SR.Format(SR.CyclicThemeStyleReferenceDetected, this));
        }
    }

    // Called when the theme changes so resources not in the tree can be updated by subclasses
    internal virtual void OnThemeChanged()
    {
    }

    internal void FireLoadedOnDescendentsInternal()
    {
        // This is to prevent duplicate Broadcasts for the Loaded event
        if (LoadedPending == null)
        {
            var parent = Parent;

            parent ??= VisualTreeHelper.GetParent(this);


            // Check if this Loaded cancels against a previously queued Unloaded event
            // Note that if the Loaded and the Unloaded do not change the position of
            // the node within the loagical tree they are considered to cancel each other out.
            var unloadedPending = UnloadedPending;
            if (unloadedPending == null || unloadedPending[2] != parent)
                // Add a callback to the MediaContext which will be called
                // before the first render after this point
                BroadcastEventHelper.AddLoadedCallback(this, parent);
            else
                // Dequeue Unloaded
                BroadcastEventHelper.RemoveUnloadedCallback(this, unloadedPending);
        }
    }

    internal void FireUnloadedOnDescendentsInternal()
    {
        // This is to prevent duplicate Broadcasts for the Unloaded event
        if (UnloadedPending == null)
        {
            var parent = Parent;

            parent ??= VisualTreeHelper.GetParent(this);


            // Check if this Unloaded cancels against a previously queued Loaded event
            // Note that if the Loaded and the Unloaded do not change the position of
            // the node within the loagical tree they are considered to cancel each other out.
            var loadedPending = LoadedPending;
            if (loadedPending == null)
                // Add a callback to the MediaContext which will be called
                // before the first render after this point
                BroadcastEventHelper.AddUnloadedCallback(this, parent);
            else
                // Dequeue Loaded
                BroadcastEventHelper.RemoveLoadedCallback(this, loadedPending);
        }
    }

    internal override bool ShouldProvideInheritanceContext(DependencyObject target, DependencyProperty property)
    {
        // return true if the target is neither a FE or FCE
        FrameworkObject fo = new(target);
        return !fo.IsValid;
    }

    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        base.AddInheritanceContext(context, property);

        // Initialize, if not already done
        TryFireInitialized();

        // accept the new inheritance context provided that
        // a) the requested link uses VisualBrush.Visual or BitmapCacheBrush.TargetProperty
        // b) this element has no visual or logical parent
        // c) the context does not introduce a cycle
        if ((property == VisualBrush.VisualProperty || property == BitmapCacheBrush.TargetProperty)
            && GetFrameworkParent(this) == null
            //!FrameworkObject.IsEffectiveAncestor(this, context, property))
            && !FrameworkObject.IsEffectiveAncestor(this, context))
        {
            //FrameworkObject.Log("+ {0}", FrameworkObject.LogIC(context, property, this));
            if (!HasMultipleInheritanceContexts && InheritanceContext == null)
            {
                // first request - accept the new inheritance context
                InheritanceContextField.SetValue(this, context);
                OnInheritanceContextChanged(EventArgs.Empty);
            }
            else if (InheritanceContext != null)
            {
                // second request - remove all context and enter "shared" mode
                InheritanceContextField.ClearValue(this);
                WriteInternalFlag2(InternalFlags2.HasMultipleInheritanceContexts, true);
                OnInheritanceContextChanged(EventArgs.Empty);
            }
            // else already in shared mode - ignore the request
        }
    }

    // Remove an inheritance context
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (InheritanceContext == context)
        {
            //FrameworkObject.Log("- {0}", FrameworkObject.LogIC(context, property, this));
            InheritanceContextField.ClearValue(this);
            OnInheritanceContextChanged(EventArgs.Empty);
        }

        base.RemoveInheritanceContext(context, property);
    }

    // Clear the inheritance context (called when the element
    // gets a real parent
    private void ClearInheritanceContext()
    {
        if (InheritanceContext != null)
        {
            InheritanceContextField.ClearValue(this);
            OnInheritanceContextChanged(EventArgs.Empty);
        }
    }

    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        var oldMentor = MentorField.GetValue(this);
        var newMentor = Helper.FindMentor(InheritanceContext);

        if (oldMentor != newMentor)
        {
            MentorField.SetValue(this, newMentor);

            if (oldMentor != null) DisconnectMentor(oldMentor);
            if (newMentor != null) ConnectMentor(newMentor);
        }
    }

    // connect to a new mentor
    private void ConnectMentor(DependencyObject mentor)
    {
        FrameworkObject foMentor = new(mentor);

        // register for InheritedPropertyChanged events
        foMentor.InheritedPropertyChanged += OnMentorInheritedPropertyChanged;

        // register for ResourcesChanged events
        foMentor.ResourcesChanged += OnMentorResourcesChanged;

        // invalidate the mentee's tree
        TreeWalkHelper.InvalidateOnTreeChange(
            this, null,
            foMentor.DO,
            true /* isAddOperation */
        );

        // register for Loaded/Unloaded events.
        // Do this last so the tree is ready when Loaded is raised.
        if (SubtreeHasLoadedChangeHandler)
        {
            var isLoaded = foMentor.IsLoaded;

            ConnectLoadedEvents(ref foMentor, isLoaded);

            if (isLoaded) FireLoadedOnDescendentsInternal();
        }
    }

    // disconnect from an old mentor
    private void DisconnectMentor(DependencyObject mentor)
    {
        FrameworkObject foMentor = new(mentor);

        // unregister for InheritedPropertyChanged events
        foMentor.InheritedPropertyChanged -= OnMentorInheritedPropertyChanged;

        // unregister for ResourcesChanged events
        foMentor.ResourcesChanged -= OnMentorResourcesChanged;

        // invalidate the mentee's tree
        TreeWalkHelper.InvalidateOnTreeChange(
            this, null,
            foMentor.DO,
            false /* isAddOperation */
        );

        // unregister for Loaded/Unloaded events
        if (SubtreeHasLoadedChangeHandler)
        {
            var isLoaded = foMentor.IsLoaded;

            DisconnectLoadedEvents(ref foMentor, isLoaded);

            if (foMentor.IsLoaded) FireUnloadedOnDescendentsInternal();
        }
    }

    // called by BroadcastEventHelper when the SubtreeHasLoadedChangedHandler
    // flag changes on a mentored FE/FCE
    internal void ChangeSubtreeHasLoadedChangedHandler(DependencyObject mentor)
    {
        FrameworkObject foMentor = new(mentor);
        var isLoaded = foMentor.IsLoaded;

        if (SubtreeHasLoadedChangeHandler)
            ConnectLoadedEvents(ref foMentor, isLoaded);
        else
            DisconnectLoadedEvents(ref foMentor, isLoaded);
    }

    // handle the Loaded event from the mentor
    private void OnMentorLoaded(object sender, RoutedEventArgs e)
    {
        FrameworkObject foMentor = new((DependencyObject)sender);

        // stop listening for Loaded, start listening for Unloaded
        foMentor.Loaded -= OnMentorLoaded;
        foMentor.Unloaded += OnMentorUnloaded;

        // broadcast the Loaded event to my framework subtree
        //FireLoadedOnDescendentsInternal();
        BroadcastEventHelper.BroadcastLoadedSynchronously(this, IsLoaded);
    }

    // handle the Unloaded event from the mentor
    private void OnMentorUnloaded(object sender, RoutedEventArgs e)
    {
        FrameworkObject foMentor = new((DependencyObject)sender);

        // stop listening for Unloaded, start listening for Loaded
        foMentor.Unloaded -= OnMentorUnloaded;
        foMentor.Loaded += OnMentorLoaded;

        // broadcast the Unloaded event to my framework subtree
        //FireUnloadedOnDescendentsInternal();
        BroadcastEventHelper.BroadcastUnloadedSynchronously(this, IsLoaded);
    }

    private void ConnectLoadedEvents(ref FrameworkObject foMentor, bool isLoaded)
    {
        if (foMentor.IsValid)
        {
            if (isLoaded)
                foMentor.Unloaded += OnMentorUnloaded;
            else
                foMentor.Loaded += OnMentorLoaded;
        }
    }

    private void DisconnectLoadedEvents(ref FrameworkObject foMentor, bool isLoaded)
    {
        if (foMentor.IsValid)
        {
            if (isLoaded)
                foMentor.Unloaded -= OnMentorUnloaded;
            else
                foMentor.Loaded -= OnMentorLoaded;
        }
    }

    // handle the InheritedPropertyChanged event from the mentor
    private void OnMentorInheritedPropertyChanged(object sender, InheritedPropertyChangedEventArgs e)
    {
        TreeWalkHelper.InvalidateOnInheritablePropertyChange(
            this, null,
            e.Info, false /*skipStartNode*/);
    }

    // handle the ResourcesChanged event from the mentor
    private void OnMentorResourcesChanged(object sender, EventArgs e)
    {
        TreeWalkHelper.InvalidateOnResourcesChange(
            this, null,
            ResourcesChangeInfo.CatastrophicDictionaryChangeInfo);
    }

    // Helper method to retrieve and fire the InheritedPropertyChanged event
    internal void RaiseInheritedPropertyChangedEvent(ref InheritablePropertyChangeInfo info)
    {
        var store = EventHandlersStore;
        if (store != null)
        {
            var handler = store.Get(InheritedPropertyChangedKey);
            if (handler != null)
            {
                InheritedPropertyChangedEventArgs args = new(ref info);
                ((InheritedPropertyChangedEventHandler)handler)(this, args);
            }
        }
    }


    internal event EventHandler ResourcesChanged
    {
        add
        {
            PotentiallyHasMentees = true;
            EventHandlersStoreAdd(ResourcesChangedKey, value);
        }
        remove => EventHandlersStoreRemove(ResourcesChangedKey, value);
    }


    internal event InheritedPropertyChangedEventHandler InheritedPropertyChanged
    {
        add
        {
            PotentiallyHasMentees = true;
            EventHandlersStoreAdd(InheritedPropertyChangedKey, value);
        }
        remove => EventHandlersStoreRemove(InheritedPropertyChangedKey, value);
    }
}