// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   A generic class that allow instantiation of a tree of Framework[Content]Elements.
//
//

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Baml2006;
using System.Windows.Data;
using System.Windows.Diagnostics;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Threading;
using System.Xaml;
using MS.Internal;
using MS.Internal.Xaml.Context;
using MS.Utility;
using XamlNodeType = System.Xaml.XamlNodeType;
using XamlParseException = System.Windows.Markup.XamlParseException;
using XamlReader = System.Xaml.XamlReader;
// Helper
// ChildValueLookupList
// DesignerSerializationVisibility, DefaultValueAttribute
// Hashtable
// HybridDictionary
// ConditionalWeakTable
// XamlTemplateSerializer, ContentPropertyAttribute
// DispatcherObject


namespace System.Windows;

// The ContentProperty really isn't VisualTree in WPF4 and later.  Right now, we continue to lie for compat with Cider.
[ContentProperty("VisualTree")]
[Localizability(LocalizationCategory.NeverLocalize)] // All properties on template are not localizable
public abstract class FrameworkTemplate : DispatcherObject, INameScope, ISealable, IHaveResources, IQueryAmbient
{
    protected FrameworkTemplate()
    {
#if DEBUG
        _debugInstanceCounter = ++_globalDebugInstanceCounter;
#endif
    }


    protected virtual void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
        Debug.Assert(templatedParent != null,
            "Must have a non-null FE TemplatedParent.");
    }


    public bool IsSealed
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _sealed;
        }
    }

    public FrameworkElementFactory VisualTree
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return _templateRoot;
        }
        set
        {
            // Verify Context Access
            VerifyAccess();

            CheckSealed();
            ValidateVisualTree(value);

            _templateRoot = value;
        }
    }


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeVisualTree()
    {
        // Verify Context Access
        VerifyAccess();

        return HasContent || VisualTree != null;
    }


    /*

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public FrameworkElement Content
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            if( HasContent )
            {
                return LoadTemplateContent() as FrameworkElement;
            }
            else
            {
                return null;
            }
        }
    }


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeContent()
    {
        // Verify Context Access
        VerifyAccess();

        return HasContent || VisualTree != null;
    }


    [EditorBrowsable(EditorBrowsableState.Never)]
    public void ResetContent()
    {
        // Verify Context Access
        VerifyAccess();

        _templateRoot = null;
    }

    */


    [Ambient]
    [DefaultValue(null)]
    public TemplateContent Template
    {
        get => _templateHolder;
        set
        {
            CheckSealed();

            if (!HasXamlNodeContent)
            {
                value.OwnerTemplate = this;
                value.ParseXaml();
                _templateHolder = value;
                HasXamlNodeContent = true;
            }
            else
            {
                throw new XamlParseException(SR.TemplateContentSetTwice);
            }
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Ambient]
    public ResourceDictionary Resources
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            _resources ??= new ResourceDictionary
            {
                // A Template ResourceDictionary can be accessed across threads
                CanBeAccessedAcrossThreads = true
            };

            if (IsSealed) _resources.IsReadOnly = true;

            return _resources;
        }
        set
        {
            // Verify Context Access
            VerifyAccess();

            if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Template"));

            _resources = value;

            // A Template ResourceDictionary can be accessed across threads
            _resources?.CanBeAccessedAcrossThreads = true;
        }
    }

    ResourceDictionary IHaveResources.Resources
    {
        get => Resources;
        set => Resources = value;
    }

    internal object FindResource(object resourceKey, bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference)
    {
        if (_resources != null && _resources.Contains(resourceKey))
            return _resources.FetchResource(resourceKey, allowDeferredResourceReference,
                mustReturnDeferredResourceReference, out var canCache);
        return DependencyProperty.UnsetValue;
    }

    bool IQueryAmbient.IsAmbientPropertyAvailable(string propertyName)
    {
        // We want to make sure that StaticResource resolution checks the .Resources
        // Ie.  The Ambient search should look at Resources if it is set.
        // Even if it wasn't set from XAML (eg. the Ctor (or derived Ctor) added stuff)
        if (propertyName == "Resources" && _resources == null) return false;

        if (propertyName == "Template" && !HasXamlNodeContent) return false;

        return true;
    }

    public object FindName(string name, FrameworkElement templatedParent)
    {
        // Verify Context Access
        VerifyAccess();

        ArgumentNullException.ThrowIfNull(templatedParent);

        if (this != templatedParent.TemplateInternal)
            throw new InvalidOperationException(SR.TemplateFindNameInInvalidElement);

        return StyleHelper.FindNameInTemplateContent(templatedParent, name, this);
    }


    public void RegisterName(string name, object scopedElement)
    {
        // Verify Context Access
        VerifyAccess();

        _nameScope.RegisterName(name, scopedElement);
    }

    public void UnregisterName(string name)
    {
        // Verify Context Access
        VerifyAccess();

        _nameScope.UnregisterName(name);
    }

    object INameScope.FindName(string name)
    {
        // Verify Context Access
        VerifyAccess();

        return _nameScope.FindName(name);
    }

    private readonly NameScope _nameScope = new();


    // Validate against the following rules
    // 1. The VisualTree's root must be a FrameworkElement.
    private void ValidateVisualTree(FrameworkElementFactory templateRoot)
    {
        // The VisualTree's root must be a FrameworkElement.
        if (templateRoot != null &&
            typeof(FrameworkContentElement).IsAssignableFrom(templateRoot.Type))
            throw new ArgumentException(SR.Format(SR.VisualTreeRootIsFrameworkElement, nameof(FrameworkElement),
                templateRoot.Type.Name));
    }


    internal virtual void ProcessTemplateBeforeSeal()
    {
    }


    public void Seal()
    {
        // Verify Context Access
        VerifyAccess();

        StyleHelper.SealTemplate(
            this,
            ref _sealed,
            _templateRoot,
            TriggersInternal,
            _resources,
            ChildIndexFromChildName,
            ref ChildRecordFromChildIndex,
            ref TriggerSourceRecordFromChildIndex,
            ref ContainerDependents,
            ref ResourceDependents,
            ref EventDependents,
            ref _triggerActions,
            ref _dataTriggerRecordFromBinding,
            ref _hasInstanceValues,
            ref _eventHandlersStore);

        //Let go of the TemplateContent object to reduce survived allocations.
        //Need to keep while parsing due to ambient lookup of DependencyPropertyConverter.
        _templateHolder?.ResetTemplateLoadData();
    }

    // Subclasses need to call this method before any changes to their state.
    internal void CheckSealed()
    {
        if (_sealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "Template"));
    }

    // compute and cache the flags for ResourceReferences
    internal void SetResourceReferenceState()
    {
        Debug.Assert(!_sealed, "call this method before template is sealed");

        StyleHelper.SortResourceDependents(ref ResourceDependents);

        for (var i = 0; i < ResourceDependents.Count; ++i)
            if (ResourceDependents[i].ChildIndex == 0)
                WriteInternalFlag(InternalFlags.HasContainerResourceReferences, true);
            else
                WriteInternalFlag(InternalFlags.HasChildResourceReferences, true);
    }


    //
    //  This method
    //  Creates the VisualTree
    //
    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    internal bool ApplyTemplateContent(
        UncommonField<HybridDictionary[]> templateDataField,
        FrameworkElement container)
    {
#if STYLE_TRACE
        _timer.Begin();
#endif

        if (TraceDependencyProperty.IsEnabled)
            TraceDependencyProperty.Trace(
                TraceEventType.Start,
                TraceDependencyProperty.ApplyTemplateContent,
                container,
                this);


        ValidateTemplatedParent(container);

        var visualsCreated = StyleHelper.ApplyTemplateContent(templateDataField, container,
            _templateRoot, LastChildIndex,
            ChildIndexFromChildName, this);

        if (TraceDependencyProperty.IsEnabled)
            TraceDependencyProperty.Trace(
                TraceEventType.Stop,
                TraceDependencyProperty.ApplyTemplateContent,
                container,
                this);


#if STYLE_TRACE
        _timer.End();
        if (visualsCreated)
        {
            string label = container.ID;
            if (label == null || label.Length == 0)
                label = container.GetHashCode().ToString();
            Console.WriteLine("  Style.VT created for {0} {1} in {2:f2} msec",
                container.GetType().Name, label, _timer.TimeOfLastPeriod);
        }
#endif

        return visualsCreated;
    }


    //+------------------------------------------------------------------------------------------------------
    //
    //  LoadContent
    //
    //  Load the content of a template, returning the root element of the content.  The second version
    //  loads the template content for use on an FE (i.e. under FrameworkElement.ApplyTemplate).  The
    //  first version is used by the Content property for serialization, no optimization is
    //  performed, and TemplateBinding's show up as TemplateBindingExpression's.  So it's just a normal
    //  tree.
    //
    //+------------------------------------------------------------------------------------------------------

    public DependencyObject LoadContent()
    {
        // Verify Context Access
        VerifyAccess();

        if (VisualTree != null)
        {
            var frameworkObject = VisualTree.InstantiateUnoptimizedTree();
            return frameworkObject.DO;
        }

        return LoadContent(null, null);
    }


    internal DependencyObject LoadContent(
        DependencyObject container,
        List<DependencyObject> affectedChildren)
    {
        if (!HasContent) return null;

        // We can't let multiple threads in simultaneously since SchemaContext
        // is not totally thread safe right now.
        lock (SystemResources.ThemeDictionaryLock)
        {
            return LoadOptimizedTemplateContent(container, null, StyleConnector, affectedChildren, null);
        }
    }

    // The v3 main parser didn't treat ResourceDictionary as a NameScope, so
    // GetXamlType(typeof(ResourceDictionary).IsNameScope returns false. However,
    // the v3 template parser did treat RD as a NameScope. So we need to special-case it.
    internal static bool IsNameScope(XamlType type)
    {
        if (typeof(ResourceDictionary).IsAssignableFrom(type.UnderlyingType)) return true;
        return type.IsNameScope;
    }


    public bool HasContent
    {
        get
        {
            // Verify Context Access
            VerifyAccess();

            return HasXamlNodeContent;
        }
    }


    //
    //  This method
    //  1. Is an alternative approach to building a visual tree from a FEF
    //  2. Is used by ContentPresenter and Hyperlink to host their content
    //
    internal virtual bool BuildVisualTree(FrameworkElement container)
    {
        return false;
    }

    //
    //  This property
    //  1. Says if this Template is meant to use BuildVisualTree mechanism
    //     to generate a visual tree.
    //  2. Is used in the following scenario.
    //     We need to preserve the treeState cache on a container node
    //     even after all its logical children have been added. This is so that
    //     construction of the style visual tree nodes can consume the cache.
    //     This method helps us know whether we should retain the cache for
    //     special scenarios when the visual tree is being built via BuildVisualTree
    //
    internal bool CanBuildVisualTree
    {
        get => ReadInternalFlag(InternalFlags.CanBuildVisualTree);
        set => WriteInternalFlag(InternalFlags.CanBuildVisualTree, value);
    }


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeResources(XamlDesignerSerializationManager manager)
    {
        // Verify Context Access
        VerifyAccess();

        var shouldSerialize = true;

        if (manager != null) shouldSerialize = manager.XmlWriter == null;

        return shouldSerialize;
    }

    // Extracts the required flag and returns
    // bool to indicate if it is set or unset
    private bool ReadInternalFlag(InternalFlags reqFlag)
    {
        return (_flags & reqFlag) != 0;
    }

    // Sets or Unsets the required flag based on
    // the bool argument
    private void WriteInternalFlag(InternalFlags reqFlag, bool set)
    {
        if (set)
            _flags |= reqFlag;
        else
            _flags &= ~reqFlag;
    }


    private class Frame : XamlFrame
    {
        public XamlType Type { get; set; }
        public XamlMember Property { get; set; }
        public bool InsideNameScope { get; set; }
        public object Instance { get; set; }

        public override void Reset()
        {
            Type = null;
            Property = null;
            Instance = null;

            if (InsideNameScope) InsideNameScope = false;
        }
    }

    private XamlContextStack<Frame> Names;

    private bool ReceivePropertySet(object targetObject, XamlMember member,
        object value, DependencyObject templatedParent)
    {
        DependencyProperty dependencyProperty;
        var wpfMember = member as WpfXamlMember;
        if (wpfMember != null)
            dependencyProperty = wpfMember.DependencyProperty;
        else
            // All DP backed XamlMembers must be wrapped by the WpfXamlMember.  If it isn't wrapped, then it's not a DP
            return false;

        //If we're not dealing with a DO or a DP, we cannot set an EffectiveValueEntry
        if (dependencyProperty == null || targetObject is not DependencyObject dependencyObject) return false;

        FrameworkObject fo = new(dependencyObject);

        // If this isn't an FE that we're optimizing, defer to base.
        //
        // Similarly, if we don't have a templated parent, we're not optimizing, and defer to base
        // (This happens when FrameworkTemplate.LoadContent() is called.)

        if (fo.TemplatedParent == null || templatedParent == null) return false;

        // For template content, we skip the automatic BaseUriProperty and the UidProperty
        // (Implementation note:  Doing this here because this is what we did with FEFs,
        // and because automation gets confused if the Uid isn't unique in the whole tree).

        if (dependencyProperty == BaseUriHelper.BaseUriProperty)
        {
            // We only skip the automatic BaseUri property.  If it's set explicitely,
            // that's passed through.

            if (!fo.IsInitialized) return true;
        }

        else if (dependencyProperty == UIElement.UidProperty)
        {
            return true;
        }

        Debug.Assert(fo.TemplatedParent == templatedParent);

        // Set the value onto the FE/FCE.
        HybridDictionary parentTemplateValues;
        if (!fo.StoresParentTemplateValues)
        {
            parentTemplateValues = new HybridDictionary();
            StyleHelper.ParentTemplateValuesField.SetValue(dependencyObject, parentTemplateValues);
            fo.StoresParentTemplateValues = true;
        }
        else
        {
            parentTemplateValues = StyleHelper.ParentTemplateValuesField.GetValue(dependencyObject);
        }

        // Check if it is an expression

        var childIndex = fo.TemplateChildIndex;


        if (value is Expression expr)
        {
            if (expr is BindingExpressionBase bindingExpr)
            {
                // If this is a BindingExpression then we need to store the corresponding
                // MarkupExtension into the per instance store for the unshared DP value.

                // Allocate a slot for this unshared DP value in the per-instance store for MarkupExtensions

                var instanceValues = StyleHelper.EnsureInstanceData(StyleHelper.TemplateDataField, templatedParent,
                    InstanceStyleData.InstanceValues);
                StyleHelper.ProcessInstanceValue(dependencyObject, childIndex, instanceValues, dependencyProperty,
                    StyleHelper.UnsharedTemplateContentPropertyIndex, true /*apply*/);

                value = bindingExpr.ParentBindingBase;
            }
            else if (expr is TemplateBindingExpression templateBindingExpr)
            {
                // If this is a TemplateBindingExpression then we create an equivalent Binding
                // MarkupExtension and store that in the per instance store for the unshared DP
                // value. We use Binding here because it has all the wiring in place to handle
                // change notifications through DependencySource and such.

                var templateBindingExtension = templateBindingExpr.TemplateBindingExtension;

                // Allocate a slot for this unshared DP value in the per-instance store for MarkupExtensions

                var instanceValues = StyleHelper.EnsureInstanceData(StyleHelper.TemplateDataField, templatedParent,
                    InstanceStyleData.InstanceValues);
                StyleHelper.ProcessInstanceValue(dependencyObject, childIndex, instanceValues, dependencyProperty,
                    StyleHelper.UnsharedTemplateContentPropertyIndex, true /*apply*/);

                // Create a Binding equivalent to the TemplateBindingExtension

                Binding binding = new()
                {
                    Mode = BindingMode.OneWay,
                    RelativeSource = RelativeSource.TemplatedParent,
                    Path = new PropertyPath(templateBindingExtension.Property),
                    Converter = templateBindingExtension.Converter,
                    ConverterParameter = templateBindingExtension.ConverterParameter
                };

                value = binding;
            }
            else
            {
                Debug.Fail("We do not have support for DynamicResource within unshared template content");
            }
        }

        var isMarkupExtension = value is MarkupExtension;
        // Value needs to be valid for the DP, or Binding/MultiBinding/PriorityBinding/TemplateBinding.
        if (!dependencyProperty.IsValidValue(value))
            if (!isMarkupExtension && value is not DeferredReference)
                throw new ArgumentException(SR.Format(SR.InvalidPropertyValue, value, dependencyProperty.Name));

        parentTemplateValues[dependencyProperty] = value;

        dependencyObject.ProvideSelfAsInheritanceContext(value, dependencyProperty);

        EffectiveValueEntry entry = new(dependencyProperty)
        {
            BaseValueSourceInternal = BaseValueSourceInternal.ParentTemplate,
            Value = value
        };

        if (isMarkupExtension)
            // entry will be updated to hold the value
            StyleHelper.GetInstanceValue(
                StyleHelper.TemplateDataField,
                templatedParent,
                fo.FE,
                fo.FCE,
                childIndex,
                dependencyProperty,
                StyleHelper.UnsharedTemplateContentPropertyIndex,
                ref entry);

        dependencyObject.UpdateEffectiveValue(
            dependencyObject.LookupEntry(dependencyProperty.GlobalIndex),
            dependencyProperty,
            dependencyProperty.GetMetadata(dependencyObject.DependencyObjectType),
            new EffectiveValueEntry() /* oldEntry */,
            ref entry,
            false /* coerceWithDeferredReference */,
            false /* coerceWithCurrentValue */,
            OperationType.Unknown);

        return true;
    }

    // The ordering of how things are created and which methods are called are ABSOLUTELY critical
    // Getting this order slightly off will result in several issues that are very hard to debug.
    //
    // The order must be:
    //      Register name to the TemplateNameScope (Either the real name specified by x:Name or
    //              RuntimeNameProperty or a fake name that we have to generate to call
    //              RegisterName.  This is CRUCIAL since RegisterName sets the TemplatedParent
    //              and the TemplateChildIndex on the object
    //      If we're dealing with the root, wire the object to the parent (via FE.TemplateChild
    //          if we're dealing with an FE as the container or using FEF if it's not an FE)
    //      Invalidate properties on the object
    private DependencyObject LoadOptimizedTemplateContent(DependencyObject container,
        IComponentConnector componentConnector,
        IStyleConnector styleConnector, List<DependencyObject> affectedChildren,
        UncommonField<Hashtable> templatedNonFeChildrenField)
    {
        Names ??= new XamlContextStack<Frame>(() => new Frame());
        DependencyObject rootObject = null;

        if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Start, TraceMarkup.Load);

        var feContainer = container as FrameworkElement;
        var isTemplatedParentAnFE = feContainer != null;

        TemplateNameScope nameScope = new(container, affectedChildren, this);
        var settings = Markup.XamlReader.CreateObjectWriterSettings(_templateHolder.ObjectWriterParentSettings);
        settings.ExternalNameScope = nameScope;
        settings.RegisterNamesOnExternalNamescope = true;

        IEnumerator<string> nameEnumerator = ChildNames.GetEnumerator();

        // Delegate for AfterBeginInit event
        settings.AfterBeginInitHandler =
            delegate(object sender, XamlObjectEventArgs args)
            {
                HandleAfterBeginInit(args.Instance, ref rootObject, container, feContainer, nameScope, nameEnumerator);
                if (XamlSourceInfoHelper.IsXamlSourceInfoEnabled)
                    XamlSourceInfoHelper.SetXamlSourceInfo(args.Instance, args, null);
            };
        // Delegate for BeforeProperties event
        settings.BeforePropertiesHandler =
            delegate(object sender, XamlObjectEventArgs args)
            {
                HandleBeforeProperties(args.Instance, ref rootObject, container, feContainer, nameScope);
            };
        // Delegate for XamlSetValue event
        settings.XamlSetValueHandler =
            delegate(object sender, XamlSetValueEventArgs setArgs)
            {
                setArgs.Handled = ReceivePropertySet(sender, setArgs.Member, setArgs.Value, container);
            };

        var objectWriter = _templateHolder.ObjectWriterFactory.GetXamlObjectWriter(settings);

        try
        {
            LoadTemplateXaml(objectWriter);
        }
        finally
        {
            if (TraceMarkup.IsEnabled) TraceMarkup.Trace(TraceEventType.Stop, TraceMarkup.Load, rootObject);
        }

        return rootObject;
    }

    private void LoadTemplateXaml(XamlObjectWriter objectWriter)
    {
        var templateReader = _templateHolder.PlayXaml();
        Debug.Assert(templateReader != null, "PlayXaml returned null");
        LoadTemplateXaml(templateReader, objectWriter);
    }

    private void LoadTemplateXaml(XamlReader templateReader, XamlObjectWriter currentWriter)
    {
        try
        {
            var nestedTemplateDepth = 0;

            // Prepare to provide source info if needed
            IXamlLineInfoConsumer lineInfoConsumer = null;
            IXamlLineInfo lineInfo = null;
            if (XamlSourceInfoHelper.IsXamlSourceInfoEnabled)
            {
                lineInfo = templateReader as IXamlLineInfo;
                if (lineInfo != null) lineInfoConsumer = currentWriter;
            }

            while (templateReader.Read())
            {
                lineInfoConsumer?.SetLineInfo(lineInfo.LineNumber, lineInfo.LinePosition);

                // We need to call the ObjectWriter first because x:Name & RNPA needs to be registered
                // before we call InvalidateProperties.
                currentWriter.WriteNode(templateReader);

                switch (templateReader.NodeType)
                {
                    case XamlNodeType.None:
                    case XamlNodeType.NamespaceDeclaration:
                        break;
                    case XamlNodeType.StartObject:
                    {
                        // If parent is a namescope or was inside a nested namescope, make the new frame inside a nested namescope
                        // See usage in HandleAfterBeginInit()
                        var isInsideNameScope = Names.Depth > 0 &&
                                                (IsNameScope(Names.CurrentFrame.Type) ||
                                                 Names.CurrentFrame.InsideNameScope);
                        Names.PushScope();
                        Names.CurrentFrame.Type = templateReader.Type;
                        if (isInsideNameScope) Names.CurrentFrame.InsideNameScope = true;
                    }
                        break;

                    case XamlNodeType.GetObject:
                    {
                        // If parent is a namescope or was inside a nested namescope, make the new frame inside a nested namescope
                        var isInsideNameScope =
                            IsNameScope(Names.CurrentFrame.Type) || Names.CurrentFrame.InsideNameScope;
                        Names.PushScope();
                        Names.CurrentFrame.Type = Names.PreviousFrame.Property.Type;
                        if (isInsideNameScope) Names.CurrentFrame.InsideNameScope = true;
                    }
                        break;

                    case XamlNodeType.StartMember:
                        Names.CurrentFrame.Property = templateReader.Member;
                        if (templateReader.Member.DeferringLoader != null) nestedTemplateDepth += 1;
                        break;

                    case XamlNodeType.EndMember:
                        if (Names.CurrentFrame.Property.DeferringLoader != null) nestedTemplateDepth -= 1;
                        Names.CurrentFrame.Property = null;
                        break;

                    case XamlNodeType.EndObject:
                        Names.PopScope();
                        break;

                    case XamlNodeType.Value:
                        if (nestedTemplateDepth == 0)
                            if (Names.CurrentFrame.Property == XamlLanguage.ConnectionId)
                                StyleConnector?.Connect((int)templateReader.Value, Names.CurrentFrame.Instance);

                        break;

                    default:
                        Debug.Fail("Unknown enum value");
                        break;
                }
            }
        }
        catch (Exception e)
        {
            if (CriticalExceptions.IsCriticalException(e) || e is XamlParseException) throw;
            Markup.XamlReader.RewrapException(e, null);
        }
    }

    internal static bool IsNameProperty(XamlMember member, XamlType owner)
    {
        if (member == owner.GetAliasedProperty(XamlLanguage.Name)
            || XamlLanguage.Name == member)
            return true;
        return false;
    }

    private void HandleAfterBeginInit(object createdObject,
        ref DependencyObject rootObject,
        DependencyObject container,
        FrameworkElement feContainer,
        TemplateNameScope nameScope,
        IEnumerator<string> nameEnumerator)
    {
        // We need to wire names for all FEs and FCEs.  We do this as soon as the object is
        // initalized since it needs to happen before we assign any properties or wire to the parent
        if (!Names.CurrentFrame.InsideNameScope &&
            (createdObject is FrameworkElement || createdObject is FrameworkContentElement))
        {
            nameEnumerator.MoveNext();
            nameScope.RegisterNameInternal(nameEnumerator.Current, createdObject);
        }

        Names.CurrentFrame.Instance = createdObject;
    }

    private void HandleBeforeProperties(object createdObject,
        ref DependencyObject rootObject,
        DependencyObject container,
        FrameworkElement feContainer,
        INameScope nameScope)
    {
        if (createdObject is FrameworkElement or FrameworkContentElement)
        {
            // We want to set TemplateChild on the parent if we are dealing with the root
            // We MUST wait until the object is wired into the Template vis TemplateNameScope.RegisterName
            rootObject ??= WireRootObjectToParent(createdObject, rootObject, container, feContainer, nameScope);

            InvalidatePropertiesOnTemplate(container, createdObject);
        }
    }

    private static DependencyObject WireRootObjectToParent(object createdObject, DependencyObject rootObject,
        DependencyObject container, FrameworkElement feContainer, INameScope nameScope)
    {
        rootObject = createdObject as DependencyObject;
        if (rootObject != null)
        {
            // Add the root to the appropriate tree.
            if (feContainer != null)
            {
                // Put the root object into FE.Templatechild (must be a UIElement).
                if (rootObject is not UIElement rootElement)
                    throw new InvalidOperationException(SR.Format(SR.TemplateMustBeFE,
                        [rootObject.GetType().FullName]));
                feContainer.TemplateChild = rootElement;

                Debug.Assert(rootElement is not FrameworkElement ||
                             ((FrameworkElement)rootElement).TemplateChildIndex != -1);
            }
            // If we have a container that is not a FE, add to the logical tree of the FEF
            else if (container != null)
            {
                Helper.DowncastToFEorFCE(rootObject, out var feResult, out var fceResult, true);
                FrameworkElementFactory.AddNodeToLogicalTree((FrameworkContentElement)container,
                    rootObject.GetType(), feResult != null, feResult, fceResult);
            }


            // Set the TemplateNameScope on the root
            if (NameScope.GetNameScope(rootObject) == null) NameScope.SetNameScope(rootObject, nameScope);
        }

        return rootObject;
    }

    private void InvalidatePropertiesOnTemplate(DependencyObject container, object currentObject)
    {
        if (container != null)
            if (currentObject is DependencyObject dObject)
            {
                FrameworkObject child = new(dObject);
                if (child.IsValid)
                {
                    var templateChildIndex = child.TemplateChildIndex;

                    // the template may have resource references for this child
                    if (StyleHelper.HasResourceDependentsForChild(templateChildIndex, ref ResourceDependents))
                        child.HasResourceReference = true;

                    // Invalidate properties on the element that come from the template.
                    StyleHelper.InvalidatePropertiesOnTemplateNode(container,
                        child, templateChildIndex, ref ChildRecordFromChildIndex, false, VisualTree);
                }
            }
    }

    //+----------------------------------------------------------------------------------------------------------------
    //
    //  SetTemplateParentValues
    //
    //  This method takes the "template parent values" (those that look like local values in the template), which
    //  are ordinarily shared, and sets them as local values on the FE/FCE that was just created.  This is used
    //  during serialization.
    //
    //+----------------------------------------------------------------------------------------------------------------

    internal static void SetTemplateParentValues(
        string name,
        object element,
        FrameworkTemplate frameworkTemplate,
        ref ProvideValueServiceProvider provideValueServiceProvider)
    {
        int childIndex;

        // Loop through the shared values, and set them onto the element.

        FrugalStructList<ChildRecord> childRecordFromChildIndex;
        HybridDictionary childIndexFromChildName;

        // Seal the template, and get the name->index and index->ChildRecord mappings

        if (!frameworkTemplate.IsSealed) frameworkTemplate.Seal();

        childIndexFromChildName = frameworkTemplate.ChildIndexFromChildName;
        childRecordFromChildIndex = frameworkTemplate.ChildRecordFromChildIndex;


        // Calculate the child index

        childIndex = StyleHelper.QueryChildIndexFromChildName(name, childIndexFromChildName);

        // Do we have a ChildRecord for this index (i.e., there's some property set on it)?

        if (childIndex < childRecordFromChildIndex.Count)
        {
            // Yes, get the record.

            var child = childRecordFromChildIndex[childIndex];

            // Loop through the properties which are in some way set on this child

            for (var i = 0; i < child.ValueLookupListFromProperty.Count; i++)
                // And for each of those properties, loop through the potential values specified in the template
                // for that property on that child.
            for (var j = 0; j < child.ValueLookupListFromProperty.Entries[i].Value.Count; j++)
            {
                // Get this value (in valueLookup)
                ChildValueLookup valueLookup;
                valueLookup = child.ValueLookupListFromProperty.Entries[i].Value.List[j];

                // See if this value is one that is considered to be locally set on the child element
                if (valueLookup.LookupType is ValueLookupType.Simple
                    or
                    ValueLookupType.Resource
                    or
                    ValueLookupType.TemplateBinding)
                {
                    // This shared value is for this element, so we'll set it.
                    var value = valueLookup.Value;

                    // If this is a TemplateBinding, put on an expression for it, so that it can
                    // be represented correctly (e.g. for serialization).  Otherwise, keep it as an ME.
                    if (valueLookup.LookupType == ValueLookupType.TemplateBinding)
                        value = new TemplateBindingExpression(value as TemplateBindingExtension);

                    // Dynamic resources need to be converted to an expression also.
                    else if (valueLookup.LookupType == ValueLookupType.Resource)
                        value = new ResourceReferenceExpression(value);


                    // Bindings are handled as just an ME
                    // Set the value directly onto the element.
                    if (value is MarkupExtension me)
                    {
                        // This is provided for completeness, but really there's only a few
                        // MEs that survive TemplateBamlRecordReader.  E.g. NullExtension would
                        // have been converted to a null by now.  There's only a few MEs that
                        // are preserved, e.g. Binding and DynamicResource.  Other MEs, such as
                        // StaticResource, wouldn't be able to ProvideValue here, because we don't
                        // have a ParserContext.
                        provideValueServiceProvider ??= new ProvideValueServiceProvider();

                        provideValueServiceProvider.SetData(element, valueLookup.Property);
                        value = me.ProvideValue(provideValueServiceProvider);
                        provideValueServiceProvider.ClearData();
                    }

                    (element as DependencyObject).SetValue(valueLookup.Property, value); //sharedDp.Dp, value );
                }
            }
        }
    }


    //
    //  TargetType for ControlTemplate
    //
    internal virtual Type TargetTypeInternal => null;

    // Subclasses must provide a way for the parser to directly set the
    // target type.
    internal abstract void SetTargetTypeInternal(Type targetType);

    //
    //  DataType for DataTemplate
    //
    internal virtual object DataTypeInternal => null;


    bool ISealable.CanSeal => true;

    bool ISealable.IsSealed => IsSealed;

    void ISealable.Seal()
    {
        Seal();
    }


    //
    //  Collection of Triggers for a ControlTemplate
    //
    internal virtual TriggerCollection TriggersInternal => null;

    //
    //  Says if this template contains any resource references
    //
    internal bool HasResourceReferences => ResourceDependents.Count > 0;

    //
    //  Says if this template contains any resource references for properties on the container
    //
    internal bool HasContainerResourceReferences => ReadInternalFlag(InternalFlags.HasContainerResourceReferences);

    //
    //  Says if this template contains any resource references for properties on children
    //
    internal bool HasChildResourceReferences => ReadInternalFlag(InternalFlags.HasChildResourceReferences);

    //
    //  Says if this template contains any event handlers
    //
    internal bool HasEventDependents => EventDependents.Count > 0;

    //
    //  Says if this template contains any per-instance values
    //
    internal bool HasInstanceValues => _hasInstanceValues;

    //
    // Says if we have anything listening for the Loaded or Unloaded
    // event (used for an optimization in FrameworkElement).
    //
    internal bool HasLoadedChangeHandler
    {
        get => ReadInternalFlag(InternalFlags.HasLoadedChangeHandler);
        set => WriteInternalFlag(InternalFlags.HasLoadedChangeHandler, value);
    }


    //
    // Give the template its own copy of the parser context.  It needs a copy, because it's
    // going to use it later on every application.
    //
    internal void CopyParserContext(ParserContext parserContext)
    {
        ParserContext = parserContext.ScopedCopy(false /*copyNameScopeStack*/);

        // We need to clear the Journal bit, because we know we won't be able to honor it correctly.
        // Journaling journals the properties in the logical tree, so doesn't journal properties in the
        // Template/Resources.  This shouldn't be hard-coded here, but is an internal solution for V1.
        ParserContext.SkipJournaledProperties = false;
    }

    //
    // ParserContext cached with this template.
    //
    internal ParserContext ParserContext { get; private set; }


    //
    //  Store all the event handlers for this Style TargetType
    //
    internal EventHandlersStore EventHandlersStore => _eventHandlersStore;

    //
    // Style and component connectors used during template
    // application.
    //
    internal IStyleConnector StyleConnector { get; set; }

    internal IComponentConnector ComponentConnector { get; set; }


    //
    // Prefetched values for static resources
    //
    internal object[] StaticResourceValues { get; set; }

    internal bool HasXamlNodeContent { get; private set; }

    internal HybridDictionary ChildIndexFromChildName { get; } = new();

    internal Dictionary<int, Type> ChildTypeFromChildIndex { get; } = new();

    internal int LastChildIndex { get; set; } = 1;

    internal List<string> ChildNames { get; } = new();


    private InternalFlags _flags;
    private bool _sealed; // passed by ref, so cannot use flags
    internal bool _hasInstanceValues; // passed by ref, so cannot use flags

    // If we're a FEF-based template, we'll have a _templateRoot.

    private FrameworkElementFactory _templateRoot;
    private TemplateContent _templateHolder;

    //
    //  Used to generate childIndex for each TemplateNode
    //

    //
    // Resource dictionary associated with this template.
    //
    internal ResourceDictionary _resources;

    //
    //  Used by EventTrigger: Maps a RoutedEventID to a set of TriggerAction objects
    //  to be performed.
    //
    internal HybridDictionary _triggerActions;

    //
    // Shared tables used during GetValue
    //
    internal FrugalStructList<ChildRecord> ChildRecordFromChildIndex; // Indexed by Child.ChildIndex

    //
    // Shared tables used during OnTriggerSourcePropertyInvalidated
    //
    internal FrugalStructList<ItemStructMap<TriggerSourceRecord>> TriggerSourceRecordFromChildIndex;

    // Dictionary of property triggers that have TriggerActions, keyed via DP.GlobalIndex affecting those triggers.
    //  Each trigger can be listed multiple times, if they are dependent on multiple properties.
    internal FrugalMap PropertyTriggersWithActions;

    //
    // Shared tables used during OnStyleInvalidated/OnTemplateInvalidated/InvalidateTree
    //

    // Properties driven on the container (by the Style) that should be
    // invalidated when the style gets applied/unapplied. These properties
    // could have been set via Style.SetValue or VisualTrigger.SetValue
    internal FrugalStructList<ContainerDependent> ContainerDependents;

    // Properties driven by a resource that should be invalidated
    // when a resource dictionary changes or when the tree changes
    // or when a Style is Invalidated
    internal FrugalStructList<ChildPropertyDependent> ResourceDependents;

    // Data trigger information.  An entry for each Binding that appears in a
    // condition of a data trigger.
    // Synchronized: Covered by Style instance
    internal HybridDictionary _dataTriggerRecordFromBinding;

    // An entry for each Binding that appears in a DataTrigger with EnterAction or ExitAction
    //  This overlaps but should not be the same as _dataTriggerRecordFromBinding above:
    //   A DataTrigger can have Setters but no EnterAction/ExitAction.  (The reverse can also be true.)
    internal HybridDictionary DataTriggersWithActions = null;

    // It is possible for trigger events to occur before template expansion has
    //  taken place.  In these cases, we cannot resolve the appropriate target name
    //  at that time.  We defer invoking these actions until template expansion
    //  is complete.
    // The key to the dictionary are the individual object instances that this
    //  template applies to.  (We might be holding deferred actions for multiple
    //  objects.)
    // The value of the dictionary is the trigger object and one of its action
    //  lists stored in the struct DeferredAction.
    internal ConditionalWeakTable<DependencyObject, List<DeferredAction>> DeferredActions = null;


    // Keep track of the template children elements for which the template has a Loaded
    // or Unloaded listener.

    internal class TemplateChildLoadedFlags
    {
        public bool HasLoadedChangedHandler;
        public bool HasUnloadedChangedHandler;
    }

    internal HybridDictionary _TemplateChildLoadedDictionary = new();


    //
    // Shared tables used during Event Routing
    //

    // Events driven by a this style. An entry for every childIndex that has associated events.
    // childIndex '0' is used to represent events set ont he style's TargetType. This data-structure
    // will be frequently looked up during event routing.
    internal ItemStructList<ChildEventDependent> EventDependents = new(1);

    // Used to store a private delegate that called back during event
    // routing so we can process EventTriggers
    private EventHandlersStore _eventHandlersStore;

    // Prefetched values for StaticResources

#if STYLE_TRACE
    // Time that is used only when style tracing is enabled
    private MS.Internal.Utility.HFTimer _timer = new MS.Internal.Utility.HFTimer();
#endif

#if DEBUG
    // Debug counter for intelligent breakpoints.
    private static int _globalDebugInstanceCounter;
    private int _debugInstanceCounter;
#endif

    [Flags]
    private enum InternalFlags : uint
    {
        //Sealed                          = 0x00000001,
        //HasInstanceValues               = 0x00000002,
        CanBuildVisualTree = 0x00000004,
        HasLoadedChangeHandler = 0x00000008,
        HasContainerResourceReferences = 0x00000010,
        HasChildResourceReferences = 0x00000020
    }
}