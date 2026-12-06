// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Globalization;
using System.Threading;
using System.Windows.Baml2006;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Utility;
// For ArrayList
// HybridDictionary

namespace System.Windows;

[Localizability(LocalizationCategory.NeverLocalize)]
public class FrameworkElementFactory
{
    // Auto-generated ChildID uniqueness
    // Synchronized: Covered by Interlocked.Increment
    private static int AutoGenChildNamePostfix = 1;
    private static readonly string AutoGenChildNamePrefix = "~ChildID";

    // Instance-based synchronization
    private readonly object _synchronized = new();

    // Synchronized (write locks, lock-free reads): Covered by FrameworkElementFactory instance lock
    /* property */
    internal FrugalStructList<PropertyValue> PropertyValues;
    internal int _childIndex = -1; // Being used in Style.ProcessTemplateStyles
    private string _childName;

    // Store all the event handlers for this FEF
    // NOTE: We cannot use UnCommonField<T> because that uses property engine
    // storage that can be set only on a DependencyObject

    internal bool _hasLoadedChangeHandler;
    private Func<object> _knownTypeFactory;
    private FrameworkElementFactory _lastChild;


    private string _text;

    private Type _type;

    public FrameworkElementFactory() : this(null, null)
    {
        // Forwarding
    }

    public FrameworkElementFactory(Type type) : this(type, null)
    {
        // Forwarding
    }

    public FrameworkElementFactory(string text) : this(null, null)
    {
        Text = text;
    }

    public FrameworkElementFactory(Type type, string name)
    {
        Type = type;
        Name = name;
    }


    public Type Type
    {
        get => _type;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

            if (_text != null) throw new InvalidOperationException(SR.FrameworkElementFactoryCannotAddText);

            if (value != null) // We allow null up until Seal
                // If non-null, must be derived from one of the supported types
                if (!typeof(FrameworkElement).IsAssignableFrom(value) &&
                    !typeof(FrameworkContentElement).IsAssignableFrom(value) &&
                    !typeof(Visual3D).IsAssignableFrom(value))
                    throw new ArgumentException(SR.Format(SR.MustBeFrameworkOr3DDerived, value.Name));

            // It is possible that _type is null when a FEF is created for text content within a tag
            _type = value;

            // If this is a KnownType in the BamlSchemaContext, then there is a faster way to create
            // an instance of that type than using Activator.CreateInstance.  So in that case
            // save the delegate for later creation.
            WpfKnownType knownType = null;
            if (_type != null) knownType = XamlReader.BamlSharedSchemaContext.GetKnownXamlType(_type) as WpfKnownType;
            _knownTypeFactory = knownType?.DefaultConstructor;
        }
    }

    public string Text
    {
        get => _text;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

            if (FirstChild != null) throw new InvalidOperationException(SR.FrameworkElementFactoryCannotAddText);

            ArgumentNullException.ThrowIfNull(value);

            _text = value;
        }
    }

    public string Name
    {
        get => _childName;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));
            if (value == string.Empty) throw new ArgumentException(SR.NameNotEmptyString);

            _childName = value;
        }
    }

    internal EventHandlersStore EventHandlersStore { get; set; }


    //
    // Says if we have anything listening for the Loaded or Unloaded
    // event (used for an optimization in FrameworkElement).
    //

    internal bool HasLoadedChangeHandler
    {
        get => _hasLoadedChangeHandler;
        set => _hasLoadedChangeHandler = value;
    }

    public bool IsSealed { get; private set; }


    public FrameworkElementFactory Parent { get; private set; }

    public FrameworkElementFactory FirstChild { get; private set; }

    public FrameworkElementFactory NextSibling { get; private set; }

    internal FrameworkTemplate FrameworkTemplate { get; private set; }


    public void AppendChild(FrameworkElementFactory child)
    {
        if (IsSealed)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

        ArgumentNullException.ThrowIfNull(child);

        if (child.Parent != null) throw new ArgumentException(SR.FrameworkElementFactoryAlreadyParented);

        if (_text != null) throw new InvalidOperationException(SR.FrameworkElementFactoryCannotAddText);

        // Build tree of factories
        if (FirstChild == null)
        {
            FirstChild = child;
            _lastChild = child;
        }
        else
        {
            _lastChild.NextSibling = child;
            _lastChild = child;
        }

        child.Parent = this;
    }

    public void SetValue(DependencyProperty dp, object value)
    {
        if (IsSealed)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

        ArgumentNullException.ThrowIfNull(dp);

        // Value needs to be valid for the DP, or Binding/MultiBinding/PriorityBinding.
        //  (They all have MarkupExtension, which we don't actually support, see above check.)

        if (!dp.IsValidValue(value) && value is not MarkupExtension && value is not DeferredReference)
            throw new ArgumentException(SR.Format(SR.InvalidPropertyValue, value, dp.Name));

        // Styling the logical tree is not supported
        if (StyleHelper.IsStylingLogicalTree(dp, value))
            throw new NotSupportedException(SR.Format(SR.ModifyingLogicalTreeViaStylesNotImplemented, value,
                "FrameworkElementFactory.SetValue"));

        if (dp.ReadOnly)
            // Read-only properties will not be consulting FrameworkElementFactory for value.
            //  Rather than silently do nothing, throw error.
            throw new ArgumentException(SR.Format(SR.ReadOnlyPropertyNotAllowed, dp.Name, GetType().Name));
        object resourceKey = null;

        if (value is ResourceReferenceExpression resourceExpression)
            resourceKey = resourceExpression.ResourceKey;
        else if (value is DynamicResourceExtension dynamicResourceExtension)
            resourceKey = dynamicResourceExtension.ResourceKey;

        if (resourceKey == null)
        {
            if (value is not TemplateBindingExtension templateBinding)
                UpdatePropertyValueList(dp, PropertyValueType.Set, value);
            else
                UpdatePropertyValueList(dp, PropertyValueType.TemplateBinding, templateBinding);
        }
        else
        {
            UpdatePropertyValueList(dp, PropertyValueType.Resource, resourceKey);
        }
    }

    public void SetBinding(DependencyProperty dp, BindingBase binding)
    {
        // store Binding in the style - this will get converted to Binding
        // on demand (see Style.ProcessApplyValuesHelper)
        SetValue(dp, binding);
    }

    public void SetResourceReference(DependencyProperty dp, object name)
    {
        if (IsSealed)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

        ArgumentNullException.ThrowIfNull(dp);

        UpdatePropertyValueList(dp, PropertyValueType.Resource, name);
    }

    public void AddHandler(RoutedEvent routedEvent, Delegate handler)
    {
        // HandledEventToo defaults to false
        // Call forwarded
        AddHandler(routedEvent, handler, false);
    }

    public void AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
    {
        if (IsSealed)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);

        if (handler.GetType() != routedEvent.HandlerType) throw new ArgumentException(SR.HandlerTypeIllegal);

        EventHandlersStore ??= new EventHandlersStore();

        EventHandlersStore.AddRoutedEventHandler(routedEvent, handler, handledEventsToo);

        // Keep track of whether we're listening to the loaded or unloaded events;
        // if so, we have to trigger a listener in the FE/FCE (as a performance
        // optimization).

        if (routedEvent == FrameworkElement.LoadedEvent
            || routedEvent == FrameworkElement.UnloadedEvent)
            HasLoadedChangeHandler = true;
    }

    public void RemoveHandler(RoutedEvent routedEvent, Delegate handler)
    {
        if (IsSealed)
            throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "FrameworkElementFactory"));

        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);

        if (handler.GetType() != routedEvent.HandlerType) throw new ArgumentException(SR.HandlerTypeIllegal);

        if (EventHandlersStore != null)
        {
            EventHandlersStore.RemoveRoutedEventHandler(routedEvent, handler);

            // Update the loaded/unloaded optimization flags if necessary

            if (routedEvent == FrameworkElement.LoadedEvent
                || routedEvent == FrameworkElement.UnloadedEvent)
                if (!EventHandlersStore.Contains(FrameworkElement.LoadedEvent)
                    && !EventHandlersStore.Contains(FrameworkElement.UnloadedEvent))
                    HasLoadedChangeHandler = false;
        }
    }


    private void UpdatePropertyValueList(
        DependencyProperty dp,
        PropertyValueType valueType,
        object value)
    {
        // Check for existing value on dp
        var existingIndex = -1;
        for (var i = 0; i < PropertyValues.Count; i++)
            if (PropertyValues[i].Property == dp)
            {
                existingIndex = i;
                break;
            }

        if (existingIndex >= 0)
        {
            // Overwrite existing value for dp
            lock (_synchronized)
            {
                var propertyValue = PropertyValues[existingIndex];
                propertyValue.ValueType = valueType;
                propertyValue.ValueInternal = value;
                // Put back modified struct
                PropertyValues[existingIndex] = propertyValue;
            }
        }
        else
        {
            // Store original data
            PropertyValue propertyValue = new()
            {
                ValueType = valueType,
                ChildName = null, // Delayed
                Property = dp,
                ValueInternal = value
            };

            lock (_synchronized)
            {
                PropertyValues.Add(propertyValue);
            }
        }
    }

    private DependencyObject CreateDependencyObject()
    {
        // Not expecting InvalidCastException - Type.set should have
        //  verified that it is a FrameworkElement or FrameworkContentElement.

        if (_knownTypeFactory != null) return _knownTypeFactory.Invoke() as DependencyObject;

        return (DependencyObject)Activator.CreateInstance(_type);
    }


    internal object GetValue(DependencyProperty dp)
    {
        // Retrieve a value previously set

        // Scan for record
        for (var i = 0; i < PropertyValues.Count; i++)
        {
            var propertyValue = PropertyValues[i];
            if (propertyValue.ValueType == PropertyValueType.Set &&
                propertyValue.Property == dp)
                // Found a Set record, return the value
                return propertyValue.ValueInternal;
        }

        return DependencyProperty.UnsetValue;
    }

    // Seal this FEF
    internal void Seal(FrameworkTemplate ownerTemplate)
    {
        if (IsSealed) return;

        // Store owner Template
        FrameworkTemplate = ownerTemplate;

        // Perform actual Seal operation
        Seal();
    }

    private void Seal()
    {
        if (_type == null && _text == null) throw new InvalidOperationException(SR.NullTypeIllegal);

        if (FirstChild != null)
            // This factory has children, it must implement IAddChild so that these
            // children can be added to the logical tree
            if (!typeof(IAddChild).IsAssignableFrom(_type))
                throw new InvalidOperationException(SR.Format(SR.TypeMustImplementIAddChild, _type.Name));

        ApplyAutoAliasRules();

        if (_childName != null && _childName != string.Empty)
        {
            // ChildName provided
            if (!IsChildNameValid(_childName))
                throw new InvalidOperationException(SR.Format(SR.ChildNameNamePatternReserved, _childName));

            _childName = string.Intern(_childName);
        }
        else
        {
            // ChildName not provided

            _childName = GenerateChildName();
        }


        lock (_synchronized)
        {
            // Set delayed ChildID for all property triggers
            for (var i = 0; i < PropertyValues.Count; i++)
            {
                var propertyValue = PropertyValues[i];
                propertyValue.ChildName = _childName;

                // Freeze the FEF property value
                StyleHelper.SealIfSealable(propertyValue.ValueInternal);

                // Put back modified struct
                PropertyValues[i] = propertyValue;
            }
        }


        IsSealed = true;

        // Convert ChildName to Template-specific ChildIndex, if applicable
        if (_childName != null && _childName != string.Empty &&
            FrameworkTemplate != null)
            _childIndex = StyleHelper.CreateChildIndexFromChildName(_childName, FrameworkTemplate);

        // Seal all children
        var child = FirstChild;
        while (child != null)
        {
            if (FrameworkTemplate != null) child.Seal(FrameworkTemplate);

            child = child.NextSibling;
        }
    }

    // Instantiate a tree.  This is a recursive routine that will build the
    //  subtree via calls to itself.  The root node being instantiated will
    //  have identical references for the "container" and "parent" parameters.
    // The "affectedChildren" and "noChildIndexChildren" parameters refer to the children
    //  chain for the "container" object.  This chain will have all the
    //  children - not just the immediate children.  The node being
    //  instantiated here will be added to this chain.
    // The tree is instantiated in a depth-first traversal, so children nodes
    //  are added to the chain in depth-first order as well.
    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    internal DependencyObject InstantiateTree(
        UncommonField<HybridDictionary[]> dataField,
        DependencyObject container,
        DependencyObject parent,
        List<DependencyObject> affectedChildren,
        ref List<DependencyObject> noChildIndexChildren,
        ref FrugalStructList<ChildPropertyDependent> resourceDependents)
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml, EventTrace.Level.Verbose,
            EventTrace.Event.WClientParseFefCrInstBegin);

        var containerAsFE = container as FrameworkElement;
        var isContainerAnFE = containerAsFE != null;

        DependencyObject treeNode = null;
        // If we have text, just add it to the parent.  Otherwise create the child
        // subtree
        if (_text != null)
        {
            // of FrameworkContentElement parent.  This is the logical equivalent
            // to what happens when adding a child to a visual collection.

            if (parent is not IAddChild addChildParent)
                throw new InvalidOperationException(SR.Format(SR.TypeMustImplementIAddChild,
                    parent.GetType().Name));

            addChildParent.AddText(_text);
        }
        else
        {
            // Factory create instance
            treeNode = CreateDependencyObject();

            EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordXamlBaml, EventTrace.Level.Verbose,
                EventTrace.Event.WClientParseFefCrInstEnd);

            // The tree node is either a FrameworkElement or a FrameworkContentElement.
            //  we'll deal with one or the other...
            FrameworkObject treeNodeFO = new(treeNode);

            Visual3D treeNodeVisual3D = null;
            var treeNodeIsVisual3D = false;

            if (!treeNodeFO.IsValid)
            {
                // If it's neither of those, we have special support for Visual3D

                treeNodeVisual3D = treeNode as Visual3D;
                if (treeNodeVisual3D != null)
                    treeNodeIsVisual3D = true;
            }

            Debug.Assert(treeNodeFO.IsValid || treeNodeVisual3D != null,
                "We should not be trying to instantiate a node that is neither FrameworkElement nor FrameworkContentElement.  A type check should have been done when Type is set");

            // And here's the bool we'll use to make the decision.
            var treeNodeIsFE = treeNodeFO.IsFE;

            // Handle FE/FCE-specific optimizations

            if (!treeNodeIsVisual3D)
            {
                // Postpone "Initialized" event
                NewNodeBeginInit(treeNodeIsFE, treeNodeFO.FE, treeNodeFO.FCE);

                // Set the resource reference flags
                if (StyleHelper.HasResourceDependentsForChild(_childIndex, ref resourceDependents))
                    treeNodeFO.HasResourceReference = true;

                // Update the two chains that tracks all the nodes created
                //  from all the FrameworkElementFactory of this Style.
                UpdateChildChains(_childName, _childIndex,
                    treeNodeIsFE, treeNodeFO.FE, treeNodeFO.FCE,
                    affectedChildren, ref noChildIndexChildren);

                // All FrameworkElementFactory-created elements point to the object
                //  whose Style.VisualTree definition caused all this to occur
                NewNodeStyledParentProperty(container, isContainerAnFE, treeNodeIsFE, treeNodeFO.FE, treeNodeFO.FCE);

                // Initialize the per-instance data for the new element.  This
                // needs to be done before any properties are invalidated.
                if (_childIndex != -1)
                {
                    Debug.Assert(FrameworkTemplate != null);

                    StyleHelper.CreateInstanceDataForChild(dataField, container, treeNode, _childIndex,
                        FrameworkTemplate.HasInstanceValues, ref FrameworkTemplate.ChildRecordFromChildIndex);
                }

                // If this element needs to know about the Loaded or Unloaded events, set the optimization
                // bit in the element

                if (HasLoadedChangeHandler) BroadcastEventHelper.AddHasLoadedChangeHandlerFlagInAncestry(treeNode);
            }
            else
            {
                if (_childName != null)
                {
                    // Add this instance to the child index chain so that it may
                    // be tracked by the style

                    affectedChildren.Add(treeNode);
                }
                else
                {
                    // Child nodes with no _childID (hence no _childIndex) are
                    //  tracked on a separate chain that will be appended to the
                    //  main chain for cleanup purposes.
                    noChildIndexChildren ??= new List<DependencyObject>(4);

                    noChildIndexChildren.Add(treeNode);
                }
            }


            // New node is initialized, build tree top down
            // (Node added before children of node)
            if (container == parent)
            {
                // Set the NameScope on the root of the Template generated tree
                TemplateNameScope templateNameScope = new(container);
                NameScope.SetNameScope(treeNode, templateNameScope);

                // This is the root of the tree
                if (isContainerAnFE)
                    // The root is added to the Visual tree (not logical) for the
                    // case of FrameworkElement parents
                    containerAsFE.TemplateChild = treeNodeFO.FE;
                else
                    // The root is added to the logical tree for the case
                    // of FrameworkContentElement parent.  This is the logical equivalent
                    // to what happens when adding a child to a visual collection.
                    AddNodeToLogicalTree((FrameworkContentElement)parent, _type,
                        treeNodeIsFE, treeNodeFO.FE, treeNodeFO.FCE);
            }
            else
            {
                // Call parent IAddChild to add treeNodeFO
                AddNodeToParent(parent, treeNodeFO);
            }

            // Either set properties or invalidate them, depending on the type

            if (!treeNodeIsVisual3D)
            {
                // For non-3D content, we need to invalidate any properties that
                // came from FrameworkElementFactory.SetValue or VisulaTrigger.SetValue
                // so that they can get picked up.

                Debug.Assert(FrameworkTemplate != null);
                StyleHelper.InvalidatePropertiesOnTemplateNode(
                    container,
                    treeNodeFO,
                    _childIndex,
                    ref FrameworkTemplate.ChildRecordFromChildIndex,
                    false /*isDetach*/,
                    this);
            }
            else
            {
                // For 3D, which doesn't understand templates, we set the properties directly
                // onto the newly-instantiated element.

                for (var i = 0; i < PropertyValues.Count; i++)
                {
                    var propertyValue = PropertyValues[i];
                    if (propertyValue.ValueType == PropertyValueType.Set)
                    {
                        // Get the value out of the table.
                        var o = propertyValue.ValueInternal;


                        // If it's a freezable that can't be frozen, it's probably not sharable,
                        // so we make a copy of it.
                        if (o is Freezable freezableValue && !freezableValue.CanFreeze) o = freezableValue.Clone();

                        // Or, if it's a markup extension, get the value
                        // to set on this property from the MarkupExtension itself.
                        if (o is MarkupExtension me)
                        {
                            ProvideValueServiceProvider serviceProvider = new();
                            serviceProvider.SetData(treeNodeVisual3D, propertyValue.Property);
                            o = me.ProvideValue(serviceProvider);
                        }

                        // Finally, set the value onto the object.
                        treeNodeVisual3D.SetValue(propertyValue.Property, o);
                    }
                    else
                    {
                        // We don't support resource references, triggers, etc within the 3D content
                        throw new NotSupportedException(SR.Format(SR.Template3DValueOnly, propertyValue.Property));
                    }
                }
            }


            // Build child tree from factories
            var childFactory = FirstChild;
            while (childFactory != null)
            {
                childFactory.InstantiateTree(
                    dataField,
                    container,
                    treeNode,
                    affectedChildren,
                    ref noChildIndexChildren,
                    ref resourceDependents);

                childFactory = childFactory.NextSibling;
            }

            if (!treeNodeIsVisual3D)
                // Fire "Initialized" event
                NewNodeEndInit(treeNodeIsFE, treeNodeFO.FE, treeNodeFO.FCE);
        }

        return treeNode;
    }


    //
    //  Add a child to a parent, using IAddChild.  This has special support for Grid,
    //  to allow backward compatibility with FEF-based templates that have Column/RowDefinition
    //  children directly  under the Grid.
    //

    private void AddNodeToParent(DependencyObject parent, FrameworkObject childFrameworkObject)
    {
        ColumnDefinition childNodeColumnDefinition;
        RowDefinition childNodeRowDefinition = null;

        if (childFrameworkObject.IsFCE
            && parent is Grid parentGrid
            && ((childNodeColumnDefinition = childFrameworkObject.FCE as ColumnDefinition) != null
                || (childNodeRowDefinition = childFrameworkObject.FCE as RowDefinition) != null)
           )
        {
            if (childNodeColumnDefinition != null)
                parentGrid.ColumnDefinitions.Add(childNodeColumnDefinition);
            else if (childNodeRowDefinition != null) parentGrid.RowDefinitions.Add(childNodeRowDefinition);
        }
        else
        {
            // CALLBACK
            // Inheritable property invalidations will occur due to
            //   OnParentChanged resulting from AddChild

            if (parent is not IAddChild)
                throw new InvalidOperationException(SR.Format(SR.TypeMustImplementIAddChild,
                    parent.GetType().Name));

            ((IAddChild)parent).AddChild(childFrameworkObject.DO);
        }
    }


    // This tree is used to instantiate a tree, represented by this factory.
    // It is instantiated as a normal tree without any template optimizations.
    // This is used by designers to inspect a template.

    internal FrameworkObject InstantiateUnoptimizedTree()
    {
        if (!IsSealed) throw new InvalidOperationException(SR.FrameworkElementFactoryMustBeSealed);

        // Create the object.

        FrameworkObject frameworkObject = new(CreateDependencyObject());

        // Mark the beginning of initialization

        frameworkObject.BeginInit();

        // Set values for this object, taking them from the shared values table.

        ProvideValueServiceProvider provideValueServiceProvider = null;
        FrameworkTemplate.SetTemplateParentValues(Name, frameworkObject.DO, FrameworkTemplate,
            ref provideValueServiceProvider);

        // Get the first child

        var childFactory = FirstChild;

        // If we have children, get this object's IAddChild, because it's going to be a parent.

        IAddChild iAddChild = null;
        if (childFactory != null)
        {
            iAddChild = frameworkObject.DO as IAddChild;
            if (iAddChild == null)
                throw new InvalidOperationException(SR.Format(SR.TypeMustImplementIAddChild,
                    frameworkObject.DO.GetType().Name));
        }

        // Build the children.

        while (childFactory != null)
        {
            if (childFactory._text != null)
            {
                iAddChild.AddText(childFactory._text);
            }
            else
            {
                // Use frameworkObject's IAddChild to add this node.
                var childFrameworkObject = childFactory.InstantiateUnoptimizedTree();
                AddNodeToParent(frameworkObject.DO, childFrameworkObject);
            }

            childFactory = childFactory.NextSibling;
        }

        // Mark the end of the initialization phase

        frameworkObject.EndInit();

        return frameworkObject;
    }


    private static void UpdateChildChains(string childID, int childIndex,
        bool treeNodeIsFE, FrameworkElement treeNodeFE, FrameworkContentElement treeNodeFCE,
        List<DependencyObject> affectedChildren, ref List<DependencyObject> noChildIndexChildren)
    {
        if (childID != null)
        {
            // If a child ID exists, then, a valid child index exists as well
            if (treeNodeIsFE)
                treeNodeFE.TemplateChildIndex = childIndex;
            else
                treeNodeFCE.TemplateChildIndex = childIndex;

            // Add this instance to the child index chain so that it may
            // be tracked by the style

            affectedChildren.Add(treeNodeIsFE ? treeNodeFE : treeNodeFCE);
        }
        else
        {
            // Child nodes with no _childID (hence no _childIndex) are
            //  tracked on a separate chain that will be appended to the
            //  main chain for cleanup purposes.
            noChildIndexChildren ??= new List<DependencyObject>(4);

            noChildIndexChildren.Add(treeNodeIsFE ? treeNodeFE : treeNodeFCE);
        }
    }

    internal static void NewNodeBeginInit(bool treeNodeIsFE,
        FrameworkElement treeNodeFE, FrameworkContentElement treeNodeFCE)
    {
        if (treeNodeIsFE)
            // Mark the beginning of the initialization phase
            treeNodeFE.BeginInit();
        else
            // Mark the beginning of the initialization phase
            treeNodeFCE.BeginInit();
    }

    private static void NewNodeEndInit(bool treeNodeIsFE,
        FrameworkElement treeNodeFE, FrameworkContentElement treeNodeFCE)
    {
        if (treeNodeIsFE)
            // Mark the beginning of the initialization phase
            treeNodeFE.EndInit();
        else
            // Mark the beginning of the initialization phase
            treeNodeFCE.EndInit();
    }

    private static void NewNodeStyledParentProperty(
        DependencyObject container, bool isContainerAnFE,
        bool treeNodeIsFE, FrameworkElement treeNodeFE, FrameworkContentElement treeNodeFCE)
    {
        if (treeNodeIsFE)
        {
            treeNodeFE._templatedParent = container;
            treeNodeFE.IsTemplatedParentAnFE = isContainerAnFE;
        }
        else
        {
            treeNodeFCE._templatedParent = container;
            treeNodeFCE.IsTemplatedParentAnFE = isContainerAnFE;
        }
    }

    internal static void AddNodeToLogicalTree(DependencyObject parent, Type type,
        bool treeNodeIsFE, FrameworkElement treeNodeFE, FrameworkContentElement treeNodeFCE)
    {
        // If the logical parent already has children, then we can't add
        // a logical subtree from the style, since there would be a conflict.
        // Throw an exception in this case.
        if (parent is FrameworkContentElement logicalParent)
        {
            var childEnumerator = logicalParent.LogicalChildren;
            if (childEnumerator != null && childEnumerator.MoveNext())
                throw new InvalidOperationException(SR.Format(SR.AlreadyHasLogicalChildren,
                    parent.GetType().Name));
        }

        if (parent is not IAddChild addChildParent)
            throw new InvalidOperationException(SR.Format(SR.CannotHookupFCERoot,
                type.Name));

        if (treeNodeFE != null)
            addChildParent.AddChild(treeNodeFE);
        else
            addChildParent.AddChild(treeNodeFCE);
    }

    // This method is also used by XamlStyleSerializer to decide whether
    // or not to emit the Name attribute for a VisualTree node.
    internal bool IsChildNameValid(string childName)
    {
        return !childName.StartsWith(AutoGenChildNamePrefix, StringComparison.Ordinal);
    }

    private string GenerateChildName()
    {
        var childName = AutoGenChildNamePrefix + AutoGenChildNamePostfix.ToString(CultureInfo.InvariantCulture);

        Interlocked.Increment(ref AutoGenChildNamePostfix);

        return childName;
    }


    private void ApplyAutoAliasRules()
    {
        // See also StyleHelper.ApplyAutoAliasRules, which performs this auto-aliasing
        // for non-FEF (Baml) templates.

        if (typeof(ContentPresenter).IsAssignableFrom(_type))
        {
            // ContentPresenter auto-aliases Content, ContentTemplate, and
            // ContentTemplateSelector to respective properties on the
            // styled parent.

            // The prefix is obtained from the ContentSource property.
            // If this is null, user is explicitly asking for no auto-aliasing.
            var o = GetValue(ContentPresenter.ContentSourceProperty);
            var prefix = o == DependencyProperty.UnsetValue ? "Content" : (string)o;

            // if Content is previously set, do nothing
            if (!string.IsNullOrEmpty(prefix) && !IsValueDefined(ContentPresenter.ContentProperty))
            {
                // find source properties, using prefix
                Debug.Assert(FrameworkTemplate != null,
                    "ContentPresenter is an FE and can only have a FrameworkTemplate");
                var targetType = FrameworkTemplate.TargetTypeInternal;

                var dpContent = DependencyProperty.FromName(prefix, targetType);
                var dpContentTemplate = DependencyProperty.FromName($"{prefix}Template", targetType);
                var dpContentTemplateSelector = DependencyProperty.FromName($"{prefix}TemplateSelector", targetType);
                var dpContentStringFormat = DependencyProperty.FromName($"{prefix}StringFormat", targetType);

                // if desired source for Content doesn't exist, report an error
                if (dpContent == null && o != DependencyProperty.UnsetValue)
                    throw new InvalidOperationException(SR.Format(SR.MissingContentSource, prefix, targetType));

                // auto-alias the Content property
                if (dpContent != null)
                    SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(dpContent));

                // auto-alias the remaining properties if none of them are previously set
                if (!IsValueDefined(ContentPresenter.ContentTemplateProperty) &&
                    !IsValueDefined(ContentPresenter.ContentTemplateSelectorProperty) &&
                    !IsValueDefined(ContentPresenter.ContentStringFormatProperty))
                {
                    if (dpContentTemplate != null)
                        SetValue(ContentPresenter.ContentTemplateProperty,
                            new TemplateBindingExtension(dpContentTemplate));
                    if (dpContentTemplateSelector != null)
                        SetValue(ContentPresenter.ContentTemplateSelectorProperty,
                            new TemplateBindingExtension(dpContentTemplateSelector));
                    if (dpContentStringFormat != null)
                        SetValue(ContentPresenter.ContentStringFormatProperty,
                            new TemplateBindingExtension(dpContentStringFormat));
                }
            }
        }
        else if (typeof(GridViewRowPresenter).IsAssignableFrom(_type))
        {
            // GridViewRowPresenter auto-aliases Content and Columns to Content
            // property GridView.ColumnCollection property on the templated parent.

            // if Content is previously set, do nothing
            if (!IsValueDefined(GridViewRowPresenter.ContentProperty))
            {
                // find source property
                Debug.Assert(FrameworkTemplate != null,
                    "GridViewRowPresenter is an FE and can only have a FrameworkTemplate");
                var targetType = FrameworkTemplate.TargetTypeInternal;

                var dpContent = DependencyProperty.FromName("Content", targetType);

                // auto-alias the Content property
                if (dpContent != null)
                    SetValue(GridViewRowPresenter.ContentProperty, new TemplateBindingExtension(dpContent));
            }

            // if Columns is previously set, do nothing
            if (!IsValueDefined(GridViewRowPresenter.ColumnsProperty))
                // auto-alias the Columns property
                SetValue(GridViewRowPresenter.ColumnsProperty,
                    new TemplateBindingExtension(GridView.ColumnCollectionProperty));
        }
    }


    private bool IsValueDefined(DependencyProperty dp)
    {
        for (var i = 0; i < PropertyValues.Count; i++)
        {
            var propertyValue = PropertyValues[i];
            if (propertyValue.Property == dp &&
                (propertyValue.ValueType == PropertyValueType.Set ||
                 propertyValue.ValueType == PropertyValueType.Resource ||
                 propertyValue.ValueType == PropertyValueType.TemplateBinding))
                return true;
        }

        return false;
    }
}