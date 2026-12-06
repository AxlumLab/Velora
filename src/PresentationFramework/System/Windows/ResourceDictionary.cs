// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Dictionary that holds Resources for Framework components.
*
*
\***************************************************************************/

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Baml2006;
using System.Windows.Diagnostics;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xaml;
using MS.Internal;
using MS.Internal.AppModel;
using XamlNodeType = System.Xaml.XamlNodeType;
using XamlReader = System.Xaml.XamlReader;
using MS.Internal.Utility;

namespace System.Windows;

[Localizability(LocalizationCategory.Ignore)]
[Ambient]
[UsableDuringInitialization(true)]
public class ResourceDictionary : IDictionary, ISupportInitialize, IUriContext, INameScope
{
    public ResourceDictionary()
    {
        _baseDictionary = new Hashtable();
        IsThemeDictionary = SystemResources.IsSystemResourcesParsing;
    }

    static ResourceDictionary()
    {
        DummyInheritanceContext.DetachFromDispatcher();
    }


    public void CopyTo(DictionaryEntry[] array, int arrayIndex)
    {
        if (CanBeAccessedAcrossThreads)
            lock (((ICollection)this).SyncRoot)
            {
                CopyToWithoutLock(array, arrayIndex);
            }
        else
            CopyToWithoutLock(array, arrayIndex);
    }

    private void CopyToWithoutLock(DictionaryEntry[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);

        _baseDictionary.CopyTo(array, arrayIndex);

        var length = arrayIndex + Count;
        for (var i = arrayIndex; i < length; i++)
        {
            var entry = array[i];
            var value = entry.Value;
            OnGettingValuePrivate(entry.Key, ref value, out var canCache);
            entry.Value = value; // refresh the entry value in case it was changed in the previous call
        }
    }

    // This is set when the RD is loaded from unsafe xps doc. This will be checked while creating reader for RD source.
    internal bool IsUnsafe { get; set; }

    public Collection<ResourceDictionary> MergedDictionaries
    {
        get
        {
            if (_mergedDictionaries == null)
            {
                _mergedDictionaries = new ResourceDictionaryCollection(this);
                _mergedDictionaries.CollectionChanged += OnMergedDictionariesChanged;
            }

            return _mergedDictionaries;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Uri Source
    {
        get => _source;
        set
        {
            if (value == null || string.IsNullOrEmpty(value.OriginalString))
                throw new ArgumentException(SR.Format(SR.ResourceDictionaryLoadFromFailure,
                    value == null ? "''" : value.ToString()));

            ResourceDictionaryDiagnostics.RemoveResourceDictionaryForUri(_source, this);

            var uriWrapper = value as ResourceDictionarySourceUriWrapper;

            Uri sourceUri;

            // If the Uri we received is a ResourceDictionarySourceUriWrapper it means
            // that it is being passed down by the Baml parsing code, and it is trying to give us more
            // information to avoid possible ambiguities in assembly resolving. Use the VersionedUri
            // to resolve, and the set _source to the OriginalUri so we don't change the return of Source property.
            // The versioned Uri is not stored, if the version info is needed while debugging, once this method
            // returns _reader should be set, from there BamlSchemaContext.LocalAssembly contains the version info.
            if (uriWrapper == null)
            {
                _source = value;
                sourceUri = _source;
            }
            else
            {
                _source = uriWrapper.OriginalUri;
                sourceUri = uriWrapper.VersionedUri;
            }

            Clear();


            var uri = BindUriHelper.GetResolvedUri(_baseUri, sourceUri);

            // Package-boundary guard. When inside an XPS package, reject
            // any Source URI that escapes the package boundary.
            XpsLoadingContext.EnforcePackageRelativeUri(_baseUri, uri);

            var request = WpfWebRequestHelper.CreateRequest(uri);
            WpfWebRequestHelper.ConfigCachePolicy(request, false);
            ContentType contentType = null;
            Stream s = null;

            try
            {
                s = WpfWebRequestHelper.GetResponseStream(request, out contentType);
            }
            catch (IOException)
            {
                if (IsSourcedFromThemeDictionary)
                {
                    switch (_fallbackState)
                    {
                        case FallbackState.Classic:
                        {
                            _fallbackState = FallbackState.Generic;
                            var classicResourceUri =
                                ThemeDictionaryExtension.GenerateFallbackUri(this, SystemResources.ClassicResourceName);
                            Debug.Assert(classicResourceUri != null);

                            Source = classicResourceUri;
                            // After this recursive call has returned we are sure
                            // that we have tried all fallback paths and so now
                            // reset the _fallbackState
                            _fallbackState = FallbackState.Classic;
                        }
                            break;
                        case FallbackState.Generic:
                        {
                            _fallbackState = FallbackState.None;
                            var genericResourceUri =
                                ThemeDictionaryExtension.GenerateFallbackUri(this, SystemResources.GenericResourceName);

                            Debug.Assert(genericResourceUri != null);
                            Source = genericResourceUri;
                        }
                            break;
                    }

                    return;
                }

                throw;
            }

            // MimeObjectFactory.GetObjectAndCloseStream will try to find the object converter basing on the mime type.
            // It can be a sync/async converter. It's the converter's responsiblity to close the stream.
            // If it fails to find a convert, this call will return null.

            if (MimeObjectFactory.GetObjectAndCloseStreamCore(s, contentType, uri, false, false, false /*allowAsync*/,
                    false /*isJournalNavigation*/, out var asyncObjectConverter,
                    IsUnsafe) is not ResourceDictionary loadedRD)
                throw new InvalidOperationException(SR.Format(SR.ResourceDictionaryLoadFromFailure,
                    _source.ToString()));

            // ReferenceCopy all the key-value pairs in the _baseDictionary
            _baseDictionary = loadedRD._baseDictionary;

            // ReferenceCopy all the entries in the MergedDictionaries collection
            _mergedDictionaries = loadedRD._mergedDictionaries;

            // ReferenceCopy all of the deferred content state
            CopyDeferredContentFrom(loadedRD);

            // Take over the deferred resource references
            MoveDeferredResourceReferencesFrom(loadedRD);

            // Copy over the HasImplicitStyles flag
            HasImplicitStyles = loadedRD.HasImplicitStyles;

            // Copy over the HasImplicitDataTemplates flag
            HasImplicitDataTemplates = loadedRD.HasImplicitDataTemplates;

            // Copy over the InvalidatesImplicitDataTemplateResources flag
            InvalidatesImplicitDataTemplateResources = loadedRD.InvalidatesImplicitDataTemplateResources;

            // Set inheritance context on the copied values
            if (InheritanceContext != null) AddInheritanceContextToValues();

            // Propagate parent owners to each of the acquired merged dictionaries
            if (_mergedDictionaries != null)
                for (var i = 0; i < _mergedDictionaries.Count; i++)
                    PropagateParentOwners(_mergedDictionaries[i]);

            ResourceDictionaryDiagnostics.AddResourceDictionaryForUri(uri, this);

            if (!IsInitializePending)
                // Fire Invalidations for the changes made by asigning a new Source
                NotifyOwners(new ResourcesChangeInfo(null, this));
        }
    }

    public void RegisterName(string name, object scopedElement)
    {
        throw new NotSupportedException(SR.NamesNotSupportedInsideResourceDictionary);
    }

    public void UnregisterName(string name)
    {
        // Do Nothing as Names cannot be registered on ResourceDictionary
    }

    public object FindName(string name)
    {
        return null;
    }


    Uri IUriContext.BaseUri
    {
        get => _baseUri;
        set => _baseUri = value;
    }


    public bool IsFixedSize => _baseDictionary.IsFixedSize;

    public bool IsReadOnly
    {
        get => ReadPrivateFlag(PrivateFlags.IsReadOnly);
        internal set
        {
            WritePrivateFlag(PrivateFlags.IsReadOnly, value);

            if (value)
                // Seal all the styles and templates in this dictionary
                SealValues();

            // Set all the merged resource dictionaries as ReadOnly
            if (_mergedDictionaries != null)
                for (var i = 0; i < _mergedDictionaries.Count; i++)
                    _mergedDictionaries[i].IsReadOnly = value;
        }
    }

    [DefaultValue(false)]
    public bool InvalidatesImplicitDataTemplateResources
    {
        get => ReadPrivateFlag(PrivateFlags.InvalidatesImplicitDataTemplateResources);
        set => WritePrivateFlag(PrivateFlags.InvalidatesImplicitDataTemplateResources, value);
    }

    public object this[object key]
    {
        get => GetValue(key, out var canCache);

        set
        {
            // Seal styles and templates within App and Theme dictionary
            SealValue(value);

            if (CanBeAccessedAcrossThreads)
                lock (((ICollection)this).SyncRoot)
                {
                    SetValueWithoutLock(key, value);
                }
            else
                SetValueWithoutLock(key, value);
        }
    }

    // This should only be called in the deferred BAML loading scenario.  We
    // cache all the data that we need away and then get rid of the actual object.
    // No one needs to actually get this property so we're returning null.  This
    // property has to be public since the XAML parser cannot set this internal
    // property in this scenario.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DeferrableContent DeferrableContent
    {
        get => null;
        set => SetDeferrableContent(value);
    }

    private void SetValueWithoutLock(object key, object value)
    {
        if (IsReadOnly) throw new InvalidOperationException(SR.ResourceDictionaryIsReadOnly);

        var oldValue = _baseDictionary[key];

        if (oldValue != value)
        {
            // We need to validate all the deferred references that refer
            // to the old resource before we overwrite it.
            ValidateDeferredResourceReferences(key);

            if (TraceResourceDictionary.IsEnabled)
                TraceResourceDictionary.Trace(TraceEventType.Start,
                    TraceResourceDictionary.AddResource,
                    this,
                    key,
                    value);


            _baseDictionary[key] = value;

            // Update the HasImplicitStyles flag
            UpdateHasImplicitStyles(key);

            // Update the HasImplicitDataTemplates flag
            UpdateHasImplicitDataTemplates(key);

            // Notify owners of the change and fire invalidate if already initialized
            NotifyOwners(new ResourcesChangeInfo(key));

            if (TraceResourceDictionary.IsEnabled)
                TraceResourceDictionary.Trace(
                    TraceEventType.Stop,
                    TraceResourceDictionary.AddResource,
                    this,
                    key,
                    value);
        }
    }

    internal object GetValue(object key, out bool canCache)
    {
        if (CanBeAccessedAcrossThreads)
            lock (((ICollection)this).SyncRoot)
            {
                return GetValueWithoutLock(key, out canCache);
            }

        return GetValueWithoutLock(key, out canCache);
    }

    private object GetValueWithoutLock(object key, out bool canCache)
    {
        var value = _baseDictionary[key];
        if (value != null)
        {
            OnGettingValuePrivate(key, ref value, out canCache);
        }
        else
        {
            canCache = true;

            //Search for the value in the Merged Dictionaries
            if (_mergedDictionaries != null)
                for (var i = MergedDictionaries.Count - 1; i > -1; i--)
                {
                    // Note that MergedDictionaries collection can also contain null values
                    var mergedDictionary = MergedDictionaries[i];
                    if (mergedDictionary != null)
                    {
                        value = mergedDictionary.GetValue(key, out canCache);
                        if (value != null) break;
                    }
                }
        }

        return value;
    }

    // Gets the type of the value stored at the given key
    internal Type GetValueType(object key, out bool found)
    {
        found = false;
        Type valueType = null;

        var value = _baseDictionary[key];
        if (value != null)
        {
            found = true;

            if (value is KeyRecord keyRecord)
            {
                Debug.Assert(_numDefer > 0, "The stream was closed before all deferred content was loaded.");
                valueType = GetTypeOfFirstObject(keyRecord);
            }
            else
            {
                valueType = value.GetType();
            }
        }
        else
        {
            // Search for the value in the Merged Dictionaries
            if (_mergedDictionaries != null)
                for (var i = MergedDictionaries.Count - 1; i > -1; i--)
                {
                    // Note that MergedDictionaries collection can also contain null values
                    var mergedDictionary = MergedDictionaries[i];
                    if (mergedDictionary != null)
                    {
                        valueType = mergedDictionary.GetValueType(key, out found);
                        if (found) break;
                    }
                }
        }

        return valueType;
    }

    public ICollection Keys
    {
        get
        {
            var keysCollection = new object[Count];
            _baseDictionary.Keys.CopyTo(keysCollection, 0);
            return keysCollection;
        }
    }

    public ICollection Values => new ResourceValuesCollection(this);

    public void Add(object key, object value)
    {
        // Seal styles and templates within App and Theme dictionary
        SealValue(value);

        if (CanBeAccessedAcrossThreads)
            lock (((ICollection)this).SyncRoot)
            {
                AddWithoutLock(key, value);
            }
        else
            AddWithoutLock(key, value);
    }

    private void AddWithoutLock(object key, object value)
    {
        if (IsReadOnly) throw new InvalidOperationException(SR.ResourceDictionaryIsReadOnly);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(InheritanceContext);

        if (TraceResourceDictionary.IsEnabled)
            TraceResourceDictionary.Trace(TraceEventType.Start,
                TraceResourceDictionary.AddResource,
                this,
                key,
                value);


        _baseDictionary.Add(key, value);

        // Update the HasImplicitKey flag
        UpdateHasImplicitStyles(key);

        // Update the HasImplicitDataTemplates flag
        UpdateHasImplicitDataTemplates(key);

        // Notify owners of the change and fire invalidate if already initialized
        NotifyOwners(new ResourcesChangeInfo(key));

        if (TraceResourceDictionary.IsEnabled)
            TraceResourceDictionary.Trace(TraceEventType.Stop,
                TraceResourceDictionary.AddResource,
                this,
                key,
                value);
    }

    public void Clear()
    {
        if (CanBeAccessedAcrossThreads)
            lock (((ICollection)this).SyncRoot)
            {
                ClearWithoutLock();
            }
        else
            ClearWithoutLock();
    }

    private void ClearWithoutLock()
    {
        if (IsReadOnly) throw new InvalidOperationException(SR.ResourceDictionaryIsReadOnly);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(InheritanceContext);

        if (Count > 0)
        {
            // We need to validate all the deferred references that refer
            // to the old resource before we clear it.
            ValidateDeferredResourceReferences(null);

            _weakDeferredResourceReferencesMap?.Clear();

            // remove inheritance context from all values that got it from
            // this dictionary
            RemoveInheritanceContextFromValues();

            _baseDictionary.Clear();

            // Notify owners of the change and fire invalidate if already initialized
            NotifyOwners(ResourcesChangeInfo.CatastrophicDictionaryChangeInfo);
        }
    }

    // optimized contains method used in FetchResource
    private void Contains(object key, bool mustReturnDeferredResourceReference, out bool contains,
        out bool containsBamlObjectFactory)
    {
        contains = false;
        containsBamlObjectFactory = false;

        var result = _baseDictionary.Contains(key);

        if (result)
        {
            var keyRecord = _baseDictionary[key] as KeyRecord;
            if (keyRecord != null && _deferredLocationList.Contains(keyRecord))
                contains = false;
            else
                contains = true;

            if (mustReturnDeferredResourceReference
                && contains)
                return;

            containsBamlObjectFactory = keyRecord is not null;

            if (containsBamlObjectFactory) return;
        }

        //Search for the value in the Merged Dictionaries
        if (_mergedDictionaries != null)
            for (var i = MergedDictionaries.Count - 1; i > -1; i--)
            {
                // Note that MergedDictionaries collection can also contain null values
                var mergedDictionary = MergedDictionaries[i];
                if (mergedDictionary != null)
                {
                    mergedDictionary.Contains(key, mustReturnDeferredResourceReference, out contains,
                        out containsBamlObjectFactory);

                    if (containsBamlObjectFactory
                        || (mustReturnDeferredResourceReference && contains))
                        return;
                }
            }
    }

    public bool Contains(object key)
    {
        var result = _baseDictionary.Contains(key);

        if (result)
            if (_baseDictionary[key] is KeyRecord keyRecord && _deferredLocationList.Contains(keyRecord))
                return false;

        //Search for the value in the Merged Dictionaries
        if (_mergedDictionaries != null)
            for (var i = MergedDictionaries.Count - 1; i > -1 && !result; i--)
            {
                // Note that MergedDictionaries collection can also contain null values
                var mergedDictionary = MergedDictionaries[i];
                if (mergedDictionary != null) result = mergedDictionary.Contains(key);
            }

        return result;
    }

    private bool ContainsBamlObjectFactory(object key)
    {
        return GetBamlObjectFactory(key) != null;
    }

    private KeyRecord GetBamlObjectFactory(object key)
    {
        if (_baseDictionary.Contains(key)) return _baseDictionary[key] as KeyRecord;

        //Search for the value in the Merged Dictionaries
        if (_mergedDictionaries != null)
            for (var i = MergedDictionaries.Count - 1; i > -1; i--)
            {
                // Note that MergedDictionaries collection can also contain null values
                var mergedDictionary = MergedDictionaries[i];
                if (mergedDictionary != null)
                {
                    var keyRecord = mergedDictionary.GetBamlObjectFactory(key);
                    if (keyRecord != null) return keyRecord;
                }
            }

        return null;
    }

    public IDictionaryEnumerator GetEnumerator()
    {
        return new ResourceDictionaryEnumerator(this);
    }

    public void Remove(object key)
    {
        if (CanBeAccessedAcrossThreads)
            lock (((ICollection)this).SyncRoot)
            {
                RemoveWithoutLock(key);
            }
        else
            RemoveWithoutLock(key);
    }

    private void RemoveWithoutLock(object key)
    {
        if (IsReadOnly) throw new InvalidOperationException(SR.ResourceDictionaryIsReadOnly);

        // invalid during a VisualTreeChanged event
        VisualDiagnostics.VerifyVisualTreeChange(InheritanceContext);

        // We need to validate all the deferred references that refer
        // to the old resource before we remove it.
        ValidateDeferredResourceReferences(key);

        // remove the inheritance context from the value, if it came from
        // this dictionary
        RemoveInheritanceContext(_baseDictionary[key]);

        _baseDictionary.Remove(key);

        // Notify owners of the change and fire invalidate if already initialized
        NotifyOwners(new ResourcesChangeInfo(key));
    }


    public int Count => _baseDictionary.Count;

    bool ICollection.IsSynchronized => _baseDictionary.IsSynchronized;

    object ICollection.SyncRoot
    {
        get
        {
            if (CanBeAccessedAcrossThreads)
                // Notice that we are acquiring the ThemeDictionaryLock. This
                // is because the _parserContext used for template expansion
                // shares data-structures such as the BamlMapTable and
                // XamlTypeMapper with the parent ParserContext that was used
                // to build the template in the first place. So if this template
                // is from the App.Resources then the ParserContext that is used for
                // loading deferred content in the app dictionary and the
                // _parserContext used to load template content share the same
                // instances of BamlMapTable and XamlTypeMapper. Hence we need to
                // make sure that we lock on the same object inorder to serialize
                // access to these data-structures in multi-threaded scenarios.
                // Look at comment in Frameworktemplate.LoadContent to understand
                // why we use the ThemeDictionaryLock for template expansion.
                return SystemResources.ThemeDictionaryLock;

            return _baseDictionary.SyncRoot;
        }
    }

    void ICollection.CopyTo(Array array, int arrayIndex)
    {
        CopyTo(array as DictionaryEntry[], arrayIndex);
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IDictionary)this).GetEnumerator();
    }


    public void BeginInit()
    {
        // Nested BeginInits on the same instance aren't permitted
        if (IsInitializePending) throw new InvalidOperationException(SR.NestedBeginInitNotSupported);

        IsInitializePending = true;
        IsInitialized = false;
    }

    public void EndInit()
    {
        // EndInit without a BeginInit isn't permitted
        if (!IsInitializePending) throw new InvalidOperationException(SR.EndInitWithoutBeginInitNotSupported);
        Debug.Assert(!IsInitialized, "Dictionary should not be initialized when EndInit is called");

        IsInitializePending = false;
        IsInitialized = true;

        // Fire Invalidations collectively for all changes made during the Init Phase
        NotifyOwners(new ResourcesChangeInfo(null, this));
    }


    private bool CanCache(KeyRecord keyRecord, object value)
    {
        if (keyRecord.SharedSet) return keyRecord.Shared;

        return true;
    }

    private void OnGettingValuePrivate(object key, ref object value, out bool canCache)
    {
        // diagnostic agent may want to know when a StaticResource reference
        // resolves.  Do this before calling out to OnGettingValue, as that
        // can inflate deferred content and cause nested requests
        ResourceDictionaryDiagnostics.RecordLookupResult(key, this);

        OnGettingValue(key, ref value, out canCache);

        if (key != null && canCache)
            if (!Equals(_baseDictionary[key], value))
            {
                // cache the revised value, after setting its InheritanceContext
                if (InheritanceContext != null) AddInheritanceContext(InheritanceContext, value);

                _baseDictionary[key] = value;
            }
    }

    protected virtual void OnGettingValue(object key, ref object value, out bool canCache)
    {
        // If the value is not a key record then
        // it has already been realized, is not deferred and is a "ready to go" value.
        if (value is not KeyRecord keyRecord)
        {
            canCache = true;
            return; /* Not deferred content */
        }

        Debug.Assert(_numDefer > 0, "The stream was closed before all deferred content was loaded.");

        // We want to return null if a resource asks for itself. It should return null
        //  <Style x:Key={x:Type Button} BasedOn={StaticResource {x:Type Button}}/> should not find itself
        if (_deferredLocationList.Contains(keyRecord))
        {
            canCache = false;
            value = null;
            return; /* Not defered content */
        }

        _deferredLocationList.Add(keyRecord);

        try
        {
            if (TraceResourceDictionary.IsEnabled)
                TraceResourceDictionary.Trace(
                    TraceEventType.Start,
                    TraceResourceDictionary.RealizeDeferContent,
                    this,
                    key,
                    value);

            value = CreateObject(keyRecord);
        }
        finally
        {
            if (TraceResourceDictionary.IsEnabled)
                TraceResourceDictionary.Trace(
                    TraceEventType.Stop,
                    TraceResourceDictionary.RealizeDeferContent,
                    this,
                    key,
                    value);
        }

        _deferredLocationList.Remove(keyRecord);

        if (key != null)
        {
            canCache = CanCache(keyRecord, value);
            if (canCache)
            {
                // Seal styles and templates within App and Theme dictionary
                SealValue(value);

                _numDefer--;

                if (_numDefer == 0) CloseReader();
            }
        }
        else
        {
            canCache = true;
        }
    }

    private void SetDeferrableContent(DeferrableContent deferrableContent)
    {
        Debug.Assert(deferrableContent.Stream != null);
        Debug.Assert(deferrableContent.SchemaContext != null);
        Debug.Assert(deferrableContent.ObjectWriterFactory != null);
        Debug.Assert(deferrableContent.ServiceProvider != null);
        Debug.Assert(deferrableContent.RootObject != null);

        Baml2006ReaderSettings settings = new(deferrableContent.SchemaContext.Settings)
        {
            IsBamlFragment = true,
            OwnsStream = true,
            BaseUri = null // Base URI can only be set on the root object, not on deferred content.
        };

        Baml2006Reader reader = new(deferrableContent.Stream,
            deferrableContent.SchemaContext, settings);
        _objectWriterFactory = deferrableContent.ObjectWriterFactory;
        _objectWriterSettings = deferrableContent.ObjectWriterParentSettings;
        _deferredLocationList = new List<KeyRecord>();
        _rootElement = deferrableContent.RootObject;

        IList<KeyRecord> keys = reader.ReadKeys();

        // If we already have the Source set then we can ignore
        // this deferable content section
        if (_source == null)
        {
            if (_reader == null)
            {
                _reader = reader;
                SetKeys(keys, deferrableContent.ServiceProvider);
            }
            else
            {
                throw new InvalidOperationException(SR.ResourceDictionaryDuplicateDeferredContent);
            }
        }
        else if (keys.Count > 0)
        {
            throw new InvalidOperationException(SR.ResourceDictionaryDeferredContentFailure);
        }
    }

    private object GetKeyValue(KeyRecord key, IServiceProvider serviceProvider)
    {
        if (key.KeyString != null) return key.KeyString;

        if (key.KeyType != null) return key.KeyType;

        var reader = key.KeyNodeList.GetReader();
        var value = EvaluateMarkupExtensionNodeList(reader, serviceProvider);
        return value;
    }

    private object EvaluateMarkupExtensionNodeList(XamlReader reader, IServiceProvider serviceProvider)
    {
        var writer = _objectWriterFactory.GetXamlObjectWriter(null);

        XamlServices.Transform(reader, writer);

        var value = writer.Result;
        if (value is MarkupExtension me) value = me.ProvideValue(serviceProvider);
        return value;
    }

    private object GetStaticResourceKeyValue(StaticResource staticResource, IServiceProvider serviceProvider)
    {
        var reader = staticResource.ResourceNodeList.GetReader();
        var xamlTypeStaticResourceExtension = reader.SchemaContext.GetXamlType(typeof(StaticResourceExtension));
        var xamlMemberResourceKey = xamlTypeStaticResourceExtension.GetMember("ResourceKey");
        reader.Read();
        if (reader.NodeType == XamlNodeType.StartObject && reader.Type == xamlTypeStaticResourceExtension)
        {
            reader.Read();
            // Skip Members that aren't _PositionalParameters or ResourceKey
            while (reader.NodeType == XamlNodeType.StartMember &&
                   reader.Member != XamlLanguage.PositionalParameters && reader.Member != xamlMemberResourceKey)
                reader.Skip();

            // Process the Member Value of _PositionParameters or ResourceKey
            if (reader.NodeType == XamlNodeType.StartMember)
            {
                object value = null;
                reader.Read();
                if (reader.NodeType == XamlNodeType.StartObject)
                {
                    var subReader = reader.ReadSubtree();

                    value = EvaluateMarkupExtensionNodeList(subReader, serviceProvider);
                }
                else if (reader.NodeType == XamlNodeType.Value)
                {
                    value = reader.Value;
                }

                return value;
            }
        }

        return null;
    }

    private void SetKeys(IList<KeyRecord> keyCollection, IServiceProvider serviceProvider)
    {
        _numDefer = keyCollection.Count;

        // Allocate one StaticResourceExtension object to use as a "worker".
        StaticResourceExtension staticResourceWorker = new();

        // Use the array Count property to avoid range checking inside the loop
        for (var i = 0; i < keyCollection.Count; i++)
        {
            var keyRecord = keyCollection[i];
            if (keyRecord != null)
            {
                var value = GetKeyValue(keyRecord, serviceProvider);

                // Update the HasImplicitStyles flag
                UpdateHasImplicitStyles(value);

                // Update the HasImplicitDataTemplates flag
                UpdateHasImplicitDataTemplates(value);

                if (keyRecord != null && keyRecord.HasStaticResources)
                    SetOptimizedStaticResources(keyRecord.StaticResources, serviceProvider, staticResourceWorker);

                _baseDictionary.Add(value, keyRecord);

                if (TraceResourceDictionary.IsEnabled)
                    TraceResourceDictionary.TraceActivityItem(
                        TraceResourceDictionary.SetKey,
                        this,
                        value);
            }
            else
            {
                throw new ArgumentException(SR.KeyCollectionHasInvalidKey);
            }
        }

        // Notify owners of the HasImplicitStyles flag value
        // but there is not need to fire an invalidation.
        NotifyOwners(new ResourcesChangeInfo(null, this));
    }


    // As a memory optimization this method is passed a staticResourceExtension instance to use as
    // a worker when calling TryProvideValueInternal, which saves us having to allocate on every call.
    private void SetOptimizedStaticResources(IList<object> staticResources, IServiceProvider serviceProvider,
        StaticResourceExtension staticResourceWorker)
    {
        Debug.Assert(staticResources != null && staticResources.Count > 0);
        for (var i = 0; i < staticResources.Count; i++)
        {
            object keyValue = null;

            // Process OptimizedStaticResource
            if (staticResources[i] is OptimizedStaticResource optimizedStaticResource)
            {
                keyValue = optimizedStaticResource.KeyValue;
            }
            else
            {
                // Process StaticResource  (it holds the NodeList of the StaticResourceExtension)
                if (staticResources[i] is StaticResource staticResource)
                {
                    // find and evaluate the Key value of the SR in the SR's node stream.
                    keyValue = GetStaticResourceKeyValue(staticResource, serviceProvider);
                    Debug.Assert(keyValue != null,
                        "Didn't find the ResourceKey property or x:PositionalParameters directive");
                }
                else
                {
                    Debug.Fail("StaticResources[] entry is not a StaticResource not OptimizedStaticResource");
                    continue; // other types of entries are not processed.
                }
            }

            // Lookup the Key in the current context.  [And return a Deferred Reference Holding SR to it]
            // The current context is the Key table at the top of the Compiled Dictionary.
            // We will look at keys above us in this dictionary and in the dictionaries in objects above
            // us on the parse stack.  And then look in the App and System Themems.
            // This isn't always good enough.  The Static Resource referenced inside the entry may refer
            // to a entry in a sub-dictionary inside the deferred entry.   There is other code, later
            // when evaluating StaticResourceHolders, that does an search of the part that is missed here.
            staticResourceWorker.ResourceKey = keyValue;
            var obj = staticResourceWorker.TryProvideValueInternal(serviceProvider, true /*allowDeferredReference*/,
                true /* mustReturnDeferredResourceReference */);

            Debug.Assert(obj is DeferredResourceReference);
            staticResources[i] = new StaticResourceHolder(keyValue, obj as DeferredResourceReference);
        }
    }

#if false
    // need to call this (and do similar for Template) to cache RDs.

    private void SetStaticResources(object[] staticResourceValues, ParserContext context)
    {
        if (staticResourceValues != null && staticResourceValues.Length > 0)
        {
            bool inDeferredSection = context.InDeferredSection;

            for (int i = 0; i<staticResourceValues.Length; i++)
            {
                // If this dictionary is a top level deferred section then we lookup the parser stack
                // and then look in the app and theme dictionaries to resolve the current static resource.

                if (!inDeferredSection)
                {
                    staticResourceValues[i] = context.BamlReader.FindResourceInParentChain(
                        ((StaticResourceExtension)staticResourceValues[i]).ResourceKey,
                        true /*allowDeferredResourceReference*/,
                        true /*mustReturnDeferredResourceReference*/);
                }
                else
                {
                    // If this dictionary is nested within another deferred section then we try to
                    // resolve the current staticresource against the parser stack and if not
                    // able to resolve then we fallback to the pre-fetched value from the outer
                    // deferred section.

                    StaticResourceHolder srHolder = (StaticResourceHolder)staticResourceValues[i];

                    object value = context.BamlReader.FindResourceInParserStack(
                        srHolder.ResourceKey,
                        true /*allowDeferredResourceReference*/,
                        true /*mustReturnDeferredResourceReference*/);

                    if (value == DependencyProperty.UnsetValue)
                    {
                        // If value wan't found the fallback
                        // to the prefetched value

                        value = srHolder.PrefetchedValue;
                    }

                    staticResourceValues[i] = value;
                }
            }
        }
    }
#endif
    private Type GetTypeOfFirstObject(KeyRecord keyRecord)
    {
        var rootType = _reader.GetTypeOfFirstStartObject(keyRecord);
        return rootType ?? typeof(string);
    }

    private object CreateObject(KeyRecord key)
    {
        var xamlReader = _reader.ReadObject(key);
        // v3 Markup Compiler will occasionally produce deferred
        // content with keys but no values.  We need to allow returning
        // null in this scenario to match v3 compat and not throw an
        // error.
        if (xamlReader == null)
            return null;

        var baseUri = _rootElement is IUriContext ? ((IUriContext)_rootElement).BaseUri : _baseUri;
        return WpfXamlLoader.LoadDeferredContent(
            xamlReader, _objectWriterFactory, false /*skipJournaledProperites*/,
            _rootElement, _objectWriterSettings, baseUri);
    }

    // Moved "Lookup()" from 3.5 BamlRecordReader to 4.0 ResourceDictionary
    internal object Lookup(object key, bool allowDeferredResourceReference, bool mustReturnDeferredResourceReference,
        bool canCacheAsThemeResource)
    {
        if (allowDeferredResourceReference)
            // Attempt to delay load resources from ResourceDictionaries
            return FetchResource(key, allowDeferredResourceReference, mustReturnDeferredResourceReference,
                canCacheAsThemeResource, out var canCache);

        if (!mustReturnDeferredResourceReference) return this[key];

        return new DeferredResourceReferenceHolder(key, this[key]);
    }


    // Add an owner for this dictionary
    internal void AddOwner(DispatcherObject owner)
    {
        if (_inheritanceContext == null)
        {
            // the first owner gets to be the InheritanceContext for
            // all the values in the dictionary that want one.

            if (owner is DependencyObject inheritanceContext)
            {
                _inheritanceContext = new WeakReference(inheritanceContext);

                // set InheritanceContext for the existing values
                AddInheritanceContextToValues();
            }
            else
            {
                // if the first owner is ineligible, use a dummy
                _inheritanceContext = new WeakReference(DummyInheritanceContext);

                // do not call AddInheritanceContextToValues -
                // the owner is an Application, and we'll be
                // calling SealValues soon, which takes care
                // of InheritanceContext as well
            }
        }

        if (owner is FrameworkElement fe)
        {
            if (FrameworkElementOwners == null)
                FrameworkElementOwners = new WeakReferenceList(1);
            else if (FrameworkElementOwners.Contains(fe) && ContainsCycle(this))
                throw new InvalidOperationException(SR.ResourceDictionaryInvalidMergedDictionary);

            // Propagate the HasImplicitStyles flag to the new owner
            if (HasImplicitStyles) fe.ShouldLookupImplicitStyles = true;

            FrameworkElementOwners.Add(fe);
        }
        else
        {
            if (owner is FrameworkContentElement fce)
            {
                if (FrameworkContentElementOwners == null)
                    FrameworkContentElementOwners = new WeakReferenceList(1);
                else if (FrameworkContentElementOwners.Contains(fce) && ContainsCycle(this))
                    throw new InvalidOperationException(SR.ResourceDictionaryInvalidMergedDictionary);

                // Propagate the HasImplicitStyles flag to the new owner
                if (HasImplicitStyles) fce.ShouldLookupImplicitStyles = true;

                FrameworkContentElementOwners.Add(fce);
            }
            else
            {
                if (owner is Application app)
                {
                    if (ApplicationOwners == null)
                        ApplicationOwners = new WeakReferenceList(1);
                    else if (ApplicationOwners.Contains(app) && ContainsCycle(this))
                        throw new InvalidOperationException(SR.ResourceDictionaryInvalidMergedDictionary);

                    // Propagate the HasImplicitStyles flag to the new owner
                    if (HasImplicitStyles) app.HasImplicitStylesInResources = true;

                    ApplicationOwners.Add(app);

                    // An Application ResourceDictionary can be accessed across threads
                    CanBeAccessedAcrossThreads = true;

                    // Seal all the styles and templates in this app dictionary
                    SealValues();
                }
            }
        }

        AddOwnerToAllMergedDictionaries(owner);

        // This dictionary will be marked initialized if no one has called BeginInit on it.
        // This is done now because having an owner is like a parenting operation for the dictionary.
        TryInitialize();
    }

    // Remove an owner for this dictionary
    internal void RemoveOwner(DispatcherObject owner)
    {
        if (owner is FrameworkElement fe)
        {
            if (FrameworkElementOwners != null)
            {
                FrameworkElementOwners.Remove(fe);

                if (FrameworkElementOwners.Count == 0) FrameworkElementOwners = null;
            }
        }
        else
        {
            if (owner is FrameworkContentElement fce)
            {
                if (FrameworkContentElementOwners != null)
                {
                    FrameworkContentElementOwners.Remove(fce);

                    if (FrameworkContentElementOwners.Count == 0) FrameworkContentElementOwners = null;
                }
            }
            else
            {
                if (owner is Application app)
                    if (ApplicationOwners != null)
                    {
                        ApplicationOwners.Remove(app);

                        if (ApplicationOwners.Count == 0) ApplicationOwners = null;
                    }
            }
        }

        if (owner == InheritanceContext)
        {
            RemoveInheritanceContextFromValues();
            _inheritanceContext = null;
        }

        RemoveOwnerFromAllMergedDictionaries(owner);
    }

    // Check if the given is an owner to this dictionary
    internal bool ContainsOwner(DispatcherObject owner)
    {
        if (owner is FrameworkElement fe) return FrameworkElementOwners != null && FrameworkElementOwners.Contains(fe);

        if (owner is FrameworkContentElement fce)
            return FrameworkContentElementOwners != null && FrameworkContentElementOwners.Contains(fce);

        if (owner is Application app) return ApplicationOwners != null && ApplicationOwners.Contains(app);

        return false;
    }

    // Helper method that tries to set IsInitialized to true if BeginInit hasn't been called before this.
    // This method is called on AddOwner
    private void TryInitialize()
    {
        if (!IsInitializePending &&
            !IsInitialized)
            IsInitialized = true;
    }

    // Call FrameworkElement.InvalidateTree with the right data
    private void NotifyOwners(ResourcesChangeInfo info)
    {
        var shouldInvalidate = IsInitialized;
        var hasImplicitStyles = info.IsResourceAddOperation && HasImplicitStyles;

        if (shouldInvalidate && InvalidatesImplicitDataTemplateResources) info.SetIsImplicitDataTemplateChange();

        if (shouldInvalidate || hasImplicitStyles)
        {
            // Invalidate all FE owners
            if (FrameworkElementOwners != null)
                foreach (var o in FrameworkElementOwners)
                    if (o is FrameworkElement fe)
                    {
                        // Set the HasImplicitStyles flag on the owner
                        if (hasImplicitStyles)
                            fe.ShouldLookupImplicitStyles = true;

                        // If this dictionary has been initialized fire an invalidation
                        // to let the tree know of this change.
                        if (shouldInvalidate)
                            TreeWalkHelper.InvalidateOnResourcesChange(fe, null, info);
                    }

            // Invalidate all FCE owners
            if (FrameworkContentElementOwners != null)
                foreach (var o in FrameworkContentElementOwners)
                    if (o is FrameworkContentElement fce)
                    {
                        // Set the HasImplicitStyles flag on the owner
                        if (hasImplicitStyles)
                            fce.ShouldLookupImplicitStyles = true;

                        // If this dictionary has been initialized fire an invalidation
                        // to let the tree know of this change.
                        if (shouldInvalidate)
                            TreeWalkHelper.InvalidateOnResourcesChange(null, fce, info);
                    }

            // Invalidate all App owners
            if (ApplicationOwners != null)
                foreach (var o in ApplicationOwners)
                    if (o is Application app)
                    {
                        // Set the HasImplicitStyles flag on the owner
                        if (hasImplicitStyles)
                            app.HasImplicitStylesInResources = true;

                        // If this dictionary has been initialized fire an invalidation
                        // to let the tree know of this change.
                        if (shouldInvalidate)
                            app.InvalidateResourceReferences(info);
                    }
        }
    }

    internal object FetchResource(
        object resourceKey,
        bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference,
        out bool canCache)
    {
        return FetchResource(
            resourceKey,
            allowDeferredResourceReference,
            mustReturnDeferredResourceReference,
            true /*canCacheAsThemeResource*/,
            out canCache);
    }

    private object FetchResource(
        object resourceKey,
        bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference,
        bool canCacheAsThemeResource,
        out bool canCache)
    {
        Debug.Assert(resourceKey != null, "ResourceKey cannot be null");

        if (allowDeferredResourceReference)
        {
            Contains(resourceKey, mustReturnDeferredResourceReference, out var contains,
                out var containsBamlObjectFactory);

            if (containsBamlObjectFactory
                || (mustReturnDeferredResourceReference && contains))
            {
                canCache = false;

                DeferredResourceReference deferredResourceReference;
                if (!IsThemeDictionary)
                {
                    // Cache the deferredResourceReference so that it can be validated
                    // in case of a dictionary change prior to its inflation
                    deferredResourceReference = ApplicationOwners is not null
                        ? new DeferredAppResourceReference(this, resourceKey)
                        : new DeferredResourceReference(this, resourceKey);
                    GetOrCreateWeakReferenceList(resourceKey).Add(deferredResourceReference, true /*SkipFind*/);
                }
                else
                {
                    deferredResourceReference =
                        new DeferredThemeResourceReference(this, resourceKey, canCacheAsThemeResource);
                }

                ResourceDictionaryDiagnostics.RecordLookupResult(resourceKey, this);

                return deferredResourceReference;
            }
        }

        return GetValue(resourceKey, out canCache);
    }

    private WeakReferenceList GetOrCreateWeakReferenceList(object resourceKey)
    {
        _weakDeferredResourceReferencesMap ??= new Dictionary<object, WeakReferenceList>();

        if (!_weakDeferredResourceReferencesMap.TryGetValue(resourceKey, out var weakDeferredResourceReferences))
        {
            weakDeferredResourceReferences = new WeakReferenceList();
            _weakDeferredResourceReferencesMap[resourceKey] = weakDeferredResourceReferences;
        }

        return weakDeferredResourceReferences;
    }

    internal void RemoveDeferredResourceReference(DeferredResourceReference deferredResourceReference)
    {
        if (_weakDeferredResourceReferencesMap?.TryGetValue(deferredResourceReference.Key,
                out var weakDeferredResourceReferences) is true)
            weakDeferredResourceReferences.Remove(deferredResourceReference);
    }

    private void ValidateDeferredResourceReferences(object resourceKey)
    {
        if (_weakDeferredResourceReferencesMap is null) return;

        if (resourceKey is null)
        {
            foreach (var weakDeferredResourceReferences in _weakDeferredResourceReferencesMap.Values)
            foreach (var weakResourceReference in weakDeferredResourceReferences)
            {
                var deferredResourceReference = weakResourceReference as DeferredResourceReference;

                Inflate(deferredResourceReference);
            }
        }
        else
        {
            if (_weakDeferredResourceReferencesMap.TryGetValue(resourceKey, out var weakDeferredResourceReferences))
                foreach (var weakResourceReference in weakDeferredResourceReferences)
                {
                    var deferredResourceReference = weakResourceReference as DeferredResourceReference;

                    Inflate(deferredResourceReference);
                }
        }

        return;

        void Inflate(DeferredResourceReference deferredResourceReference)
        {
            // This will inflate the deferred reference, causing it
            // to be removed from the list.  The list may also be
            // purged of dead references.
            deferredResourceReference?.GetValue(BaseValueSourceInternal.Unknown);
        }
    }

    private void OnMergedDictionariesChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        List<ResourceDictionary> oldDictionaries = null;
        List<ResourceDictionary> newDictionaries = null;
        ResourceDictionary mergedDictionary;
        ResourcesChangeInfo info;

        if (e.Action != NotifyCollectionChangedAction.Reset)
        {
            Invariant.Assert(
                (e.NewItems != null && e.NewItems.Count > 0) ||
                (e.OldItems != null && e.OldItems.Count > 0),
                "The NotifyCollectionChanged event fired when no dictionaries were added or removed");


            // If one or more resource dictionaries were removed we
            // need to remove the owners they were given by their
            // parent ResourceDictionary.

            if (e.Action is NotifyCollectionChangedAction.Remove
                or NotifyCollectionChangedAction.Replace)
            {
                oldDictionaries = new List<ResourceDictionary>(e.OldItems.Count);

                for (var i = 0; i < e.OldItems.Count; i++)
                {
                    mergedDictionary = (ResourceDictionary)e.OldItems[i];
                    oldDictionaries.Add(mergedDictionary);

                    RemoveParentOwners(mergedDictionary);
                }
            }

            // If one or more resource dictionaries were added to the merged
            // dictionaries collection we need to send down the parent
            // ResourceDictionary's owners.

            if (e.Action is NotifyCollectionChangedAction.Add
                or NotifyCollectionChangedAction.Replace)
            {
                newDictionaries = new List<ResourceDictionary>(e.NewItems.Count);

                for (var i = 0; i < e.NewItems.Count; i++)
                {
                    mergedDictionary = (ResourceDictionary)e.NewItems[i];
                    newDictionaries.Add(mergedDictionary);

                    // If the merged dictionary HasImplicitStyle mark the outer dictionary the same.
                    if (!HasImplicitStyles && mergedDictionary.HasImplicitStyles) HasImplicitStyles = true;

                    // If the merged dictionary HasImplicitDataTemplates mark the outer dictionary the same.
                    if (!HasImplicitDataTemplates && mergedDictionary.HasImplicitDataTemplates)
                        HasImplicitDataTemplates = true;

                    // If the parent dictionary is a theme dictionary mark the merged dictionary the same.
                    if (IsThemeDictionary) mergedDictionary.IsThemeDictionary = true;

                    PropagateParentOwners(mergedDictionary);
                }
            }

            info = new ResourcesChangeInfo(oldDictionaries, newDictionaries, false, false, null);
        }
        else
        {
            // Case when MergedDictionary collection is cleared
            info = ResourcesChangeInfo.CatastrophicDictionaryChangeInfo;
        }

        // Notify the owners of the change and fire
        // invalidation if already initialized

        NotifyOwners(info);
    }

    private void AddOwnerToAllMergedDictionaries(DispatcherObject owner)
    {
        if (_mergedDictionaries != null)
            for (var i = 0; i < _mergedDictionaries.Count; i++)
                _mergedDictionaries[i].AddOwner(owner);
    }

    private void RemoveOwnerFromAllMergedDictionaries(DispatcherObject owner)
    {
        if (_mergedDictionaries != null)
            for (var i = 0; i < _mergedDictionaries.Count; i++)
                _mergedDictionaries[i].RemoveOwner(owner);
    }

    private void PropagateParentOwners(ResourceDictionary mergedDictionary)
    {
        if (FrameworkElementOwners != null)
        {
            Invariant.Assert(FrameworkElementOwners.Count > 0);

            mergedDictionary.FrameworkElementOwners ??= new WeakReferenceList(FrameworkElementOwners.Count);

            foreach (var o in FrameworkElementOwners)
                if (o is FrameworkElement fe)
                    mergedDictionary.AddOwner(fe);
        }

        if (FrameworkContentElementOwners != null)
        {
            Invariant.Assert(FrameworkContentElementOwners.Count > 0);

            mergedDictionary.FrameworkContentElementOwners ??=
                new WeakReferenceList(FrameworkContentElementOwners.Count);

            foreach (var o in FrameworkContentElementOwners)
                if (o is FrameworkContentElement fce)
                    mergedDictionary.AddOwner(fce);
        }

        if (ApplicationOwners != null)
        {
            Invariant.Assert(ApplicationOwners.Count > 0);

            mergedDictionary.ApplicationOwners ??= new WeakReferenceList(ApplicationOwners.Count);

            foreach (var o in ApplicationOwners)
                if (o is Application app)
                    mergedDictionary.AddOwner(app);
        }
    }


    internal void RemoveParentOwners(ResourceDictionary mergedDictionary)
    {
        if (FrameworkElementOwners != null)
            foreach (var o in FrameworkElementOwners)
            {
                var fe = o as FrameworkElement;
                mergedDictionary.RemoveOwner(fe);
            }

        if (FrameworkContentElementOwners != null)
        {
            Invariant.Assert(FrameworkContentElementOwners.Count > 0);

            foreach (var o in FrameworkContentElementOwners)
            {
                var fec = o as FrameworkContentElement;
                mergedDictionary.RemoveOwner(fec);
            }
        }

        if (ApplicationOwners != null)
        {
            Invariant.Assert(ApplicationOwners.Count > 0);

            foreach (var o in ApplicationOwners)
            {
                var app = o as Application;
                mergedDictionary.RemoveOwner(app);
            }
        }
    }

    private bool ContainsCycle(ResourceDictionary origin)
    {
        for (var i = 0; i < MergedDictionaries.Count; i++)
        {
            var mergedDictionary = MergedDictionaries[i];
            if (mergedDictionary == origin || mergedDictionary.ContainsCycle(origin)) return true;
        }

        return false;
    }

    // three properties used by ResourceDictionaryDiagnostics

    internal WeakReferenceList FrameworkElementOwners { get; private set; }

    internal WeakReferenceList FrameworkContentElementOwners { get; private set; }

    internal WeakReferenceList ApplicationOwners { get; private set; }


    private class ResourceDictionaryEnumerator : IDictionaryEnumerator
    {
        private readonly IEnumerator _keysEnumerator;


        private readonly ResourceDictionary _owner;

        internal ResourceDictionaryEnumerator(ResourceDictionary owner)
        {
            _owner = owner;
            _keysEnumerator = _owner.Keys.GetEnumerator();
        }


        object IEnumerator.Current => ((IDictionaryEnumerator)this).Entry;

        bool IEnumerator.MoveNext()
        {
            return _keysEnumerator.MoveNext();
        }

        void IEnumerator.Reset()
        {
            _keysEnumerator.Reset();
        }


        DictionaryEntry IDictionaryEnumerator.Entry
        {
            get
            {
                var key = _keysEnumerator.Current;
                var value = _owner[key];
                return new DictionaryEntry(key, value);
            }
        }

        object IDictionaryEnumerator.Key => _keysEnumerator.Current;

        object IDictionaryEnumerator.Value => _owner[_keysEnumerator.Current];
    }

    private class ResourceValuesEnumerator : IEnumerator
    {
        private readonly IEnumerator _keysEnumerator;


        private readonly ResourceDictionary _owner;

        internal ResourceValuesEnumerator(ResourceDictionary owner)
        {
            _owner = owner;
            _keysEnumerator = _owner.Keys.GetEnumerator();
        }


        object IEnumerator.Current => _owner[_keysEnumerator.Current];

        bool IEnumerator.MoveNext()
        {
            return _keysEnumerator.MoveNext();
        }

        void IEnumerator.Reset()
        {
            _keysEnumerator.Reset();
        }
    }

    private class ResourceValuesCollection : ICollection
    {
        private readonly ResourceDictionary _owner;

        internal ResourceValuesCollection(ResourceDictionary owner)
        {
            _owner = owner;
        }


        int ICollection.Count => _owner.Count;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        void ICollection.CopyTo(Array array, int index)
        {
            foreach (var key in _owner.Keys) array.SetValue(_owner[key], index++);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return new ResourceValuesEnumerator(_owner);
        }
    }


    //
    //  This method
    //  1. Seals all the freezables/styles/templates that belong to this App/Theme/Style/Template ResourceDictionary
    //
    private void SealValues()
    {
        Debug.Assert(IsThemeDictionary || ApplicationOwners != null || IsReadOnly,
            "This must be an App/Theme/Style/Template ResourceDictionary");

        // sealing can cause DeferredResourceReferences to be replaced by the
        // inflated values.  This changes the Values collection,
        // so we can't iterate it directly.  Instead, iterate over a copy.
        var count = _baseDictionary.Count;
        if (count > 0)
        {
            var values = new object[count];
            _baseDictionary.Values.CopyTo(values, 0);

            foreach (var value in values) SealValue(value);
        }
    }

    //
    //  This method
    //  1. Sets the InheritanceContext of the value to the dictionary's principal owner
    //  2. Seals the freezable/style/template that is to be placed in an App/Theme/Style/Template ResourceDictionary
    //
    private void SealValue(object value)
    {
        var inheritanceContext = InheritanceContext;
        if (inheritanceContext != null) AddInheritanceContext(inheritanceContext, value);

        if (IsThemeDictionary || ApplicationOwners != null || IsReadOnly)
            // If the value is a ISealable then seal it
            StyleHelper.SealIfSealable(value);
    }

    // add inheritance context to a value
    private void AddInheritanceContext(DependencyObject inheritanceContext, object value)
    {
        // The VisualBrush.Visual property is the "friendliest", i.e. the
        // most likely to be accepted by the resource as FEs need to accept
        // being rooted by a VisualBrush.
        //
        // NOTE:  Freezable.Debug_VerifyContextIsValid() contains a special
        //        case to allow this with the VisualBrush.Visual property.
        //        Changes made here will require updates in Freezable.cs
        if (inheritanceContext.ProvideSelfAsInheritanceContext(value, VisualBrush.VisualProperty))
        {
            // if the assignment was successful, seal the value's InheritanceContext.
            // This makes sure the resource always gets inheritance-related information
            // from its point of definition, not from its point of use.
            var doValue = value as DependencyObject;
            doValue?.IsInheritanceContextSealed = true;
        }
    }

    // add inheritance context to all values that came from this dictionary
    private void AddInheritanceContextToValues()
    {
        var inheritanceContext = InheritanceContext;

        // setting InheritanceContext can cause values to be replaced.
        // This changes the Values collection, so we can't iterate it directly.
        // Instead, iterate over a copy.
        var count = _baseDictionary.Count;
        if (count > 0)
        {
            var values = new object[count];
            _baseDictionary.Values.CopyTo(values, 0);

            foreach (var value in values) AddInheritanceContext(inheritanceContext, value);
        }
    }

    // remove inheritance context from a value, if it came from this dictionary
    private void RemoveInheritanceContext(object value)
    {
        var inheritanceContext = InheritanceContext;

        if (value is DependencyObject doValue && inheritanceContext != null &&
            doValue.IsInheritanceContextSealed &&
            doValue.InheritanceContext == inheritanceContext)
        {
            doValue.IsInheritanceContextSealed = false;
            inheritanceContext.RemoveSelfAsInheritanceContext(doValue, VisualBrush.VisualProperty);
        }
    }

    // remove inheritance context from all values that came from this dictionary
    private void RemoveInheritanceContextFromValues()
    {
        foreach (var value in _baseDictionary.Values) RemoveInheritanceContext(value);
    }


    // Sets the HasImplicitStyles flag if the given key is of type Type.
    private void UpdateHasImplicitStyles(object key)
    {
        // Update the HasImplicitStyles flag
        if (!HasImplicitStyles) HasImplicitStyles = key as Type != null;
    }

    // Sets the HasImplicitDataTemplates flag if the given key is of type DataTemplateKey.
    private void UpdateHasImplicitDataTemplates(object key)
    {
        // Update the HasImplicitDataTemplates flag
        if (!HasImplicitDataTemplates) HasImplicitDataTemplates = key is DataTemplateKey;
    }

    private DependencyObject InheritanceContext =>
        _inheritanceContext != null
            ? (DependencyObject)_inheritanceContext.Target
            : null;

    private bool IsInitialized
    {
        get => ReadPrivateFlag(PrivateFlags.IsInitialized);
        set => WritePrivateFlag(PrivateFlags.IsInitialized, value);
    }

    private bool IsInitializePending
    {
        get => ReadPrivateFlag(PrivateFlags.IsInitializePending);
        set => WritePrivateFlag(PrivateFlags.IsInitializePending, value);
    }

    private bool IsThemeDictionary
    {
        get => ReadPrivateFlag(PrivateFlags.IsThemeDictionary);
        set
        {
            if (IsThemeDictionary != value)
            {
                WritePrivateFlag(PrivateFlags.IsThemeDictionary, value);
                if (value) SealValues();
                if (_mergedDictionaries != null)
                    for (var i = 0; i < _mergedDictionaries.Count; i++)
                        _mergedDictionaries[i].IsThemeDictionary = value;
            }
        }
    }

    internal bool HasImplicitStyles
    {
        get => ReadPrivateFlag(PrivateFlags.HasImplicitStyles);
        set => WritePrivateFlag(PrivateFlags.HasImplicitStyles, value);
    }

    internal bool HasImplicitDataTemplates
    {
        get => ReadPrivateFlag(PrivateFlags.HasImplicitDataTemplates);
        set => WritePrivateFlag(PrivateFlags.HasImplicitDataTemplates, value);
    }

    internal bool CanBeAccessedAcrossThreads
    {
        get => ReadPrivateFlag(PrivateFlags.CanBeAccessedAcrossThreads);
        set => WritePrivateFlag(PrivateFlags.CanBeAccessedAcrossThreads, value);
    }

    private void WritePrivateFlag(PrivateFlags bit, bool value)
    {
        if (value)
            _flags |= bit;
        else
            _flags &= ~bit;
    }

    private bool ReadPrivateFlag(PrivateFlags bit)
    {
        return (_flags & bit) != 0;
    }

    private void CloseReader()
    {
        _reader.Close();
        _reader = null;
    }

    private void CopyDeferredContentFrom(ResourceDictionary loadedRD)
    {
        _buffer = loadedRD._buffer;
        _bamlStream = loadedRD._bamlStream;
        _startPosition = loadedRD._startPosition;
        _contentSize = loadedRD._contentSize;
        _objectWriterFactory = loadedRD._objectWriterFactory;
        _objectWriterSettings = loadedRD._objectWriterSettings;
        _rootElement = loadedRD._rootElement;
        _reader = loadedRD._reader;
        _numDefer = loadedRD._numDefer;
        _deferredLocationList = loadedRD._deferredLocationList;
        IsUnsafe = loadedRD.IsUnsafe;
    }

    private void MoveDeferredResourceReferencesFrom(ResourceDictionary loadedRD)
    {
        // move the map and thus the lists
        _weakDeferredResourceReferencesMap = loadedRD._weakDeferredResourceReferencesMap;

        if (_weakDeferredResourceReferencesMap is not null)
            // redirect each entry toward its new owner
            foreach (var weakDeferredResourceReferences in _weakDeferredResourceReferencesMap.Values)
            foreach (DeferredResourceReference drr in weakDeferredResourceReferences)
                drr.Dictionary = this;
    }


    private enum PrivateFlags : byte
    {
        IsInitialized = 0x01,
        IsInitializePending = 0x02,
        IsReadOnly = 0x04,
        IsThemeDictionary = 0x08,
        HasImplicitStyles = 0x10,
        CanBeAccessedAcrossThreads = 0x20,
        InvalidatesImplicitDataTemplateResources = 0x40,
        HasImplicitDataTemplates = 0x80
    }

    internal class ResourceDictionarySourceUriWrapper : Uri
    {
        public ResourceDictionarySourceUriWrapper(Uri originalUri, Uri versionedUri) : base(originalUri.OriginalString,
            UriKind.RelativeOrAbsolute)
        {
            OriginalUri = originalUri;
            VersionedUri = versionedUri;
        }

        internal Uri OriginalUri { get; set; }

        internal Uri VersionedUri { get; set; }
    }


    // flag set by ThemeDictionaryExtension
    // to know that classic/generic Uri's should be used as fallbacks
    // when themed dictionary is not found
    internal bool IsSourcedFromThemeDictionary = false;
    private FallbackState _fallbackState = FallbackState.Classic;

    private enum FallbackState
    {
        Classic,
        Generic,
        None
    }


    private Hashtable _baseDictionary;
    private Dictionary<object, WeakReferenceList> _weakDeferredResourceReferencesMap;
    private ObservableCollection<ResourceDictionary> _mergedDictionaries;
    private Uri _source;
    private Uri _baseUri;
    private PrivateFlags _flags = 0;
    private List<KeyRecord> _deferredLocationList;

    // Buffer that contains deferable content.  This may be null if a stream was passed
    // instead of a buffer.  If a buffer was passed, then a memory stream is made on the buffer
    private byte[] _buffer;

    // Persistent Stream that contains values.
    private Stream _bamlStream;

    // Start position in the stream where the first value record is located.  All offsets for
    // the keys are relative to this position.
    private long _startPosition;

    // Size of the delay loaded content, which only includes the value section and not the keys.
    private int _contentSize;

    // The root element at the time the deferred content information was given to the dictionary.
    private object _rootElement;

    // The number of keys that correspond to deferred content. When this reaches 0,
    // the stream can be closed.
    private int _numDefer;

    // The object that becomes the InheritanceContext of all eligible
    // values in the dictionary - typically the principal owner of the dictionary.
    // We store a weak reference so that the dictionary does not leak the owner.
    private WeakReference _inheritanceContext;

    // a dummy DO, used as the InheritanceContext when the dictionary's owner is
    // not itself a DO
    private static readonly DependencyObject DummyInheritanceContext = new();
    private XamlObjectIds _contextXamlObjectIds = new();

    private IXamlObjectWriterFactory _objectWriterFactory;
    private XamlObjectWriterSettings _objectWriterSettings;

    private Baml2006Reader _reader;
}