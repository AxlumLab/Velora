// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Threading;
using MS.Internal;
using MS.Utility;

// for DispatcherObject

namespace System.Windows;

public class PropertyMetadata
{
    private static readonly FreezeValueCallback _defaultFreezeValueCallback = DefaultFreezeValueCallback;

    // We use this uncommon field to stash values created by our default value factory
    // in the owner's _localStore.
    private static readonly UncommonField<FrugalMapBase> _defaultValueFactoryCache = new();
    private static readonly FrugalMapIterationCallback _removalCallback = DefaultValueCacheRemovalCallback;
    private static readonly FrugalMapIterationCallback _promotionCallback = DefaultValueCachePromotionCallback;
    private CoerceValueCallback _coerceValueCallback;

    private object _defaultValue;


    // PropertyMetadata, UIPropertyMetadata, and FrameworkPropertyMetadata.
    internal MetadataFlags _flags;
    private FreezeValueCallback _freezeValueCallback;
    private PropertyChangedCallback _propertyChangedCallback;

    public PropertyMetadata()
    {
    }

    public PropertyMetadata(object defaultValue)
    {
        DefaultValue = defaultValue;
    }

    public PropertyMetadata(PropertyChangedCallback propertyChangedCallback)
    {
        PropertyChangedCallback = propertyChangedCallback;
    }

    public PropertyMetadata(object defaultValue,
        PropertyChangedCallback propertyChangedCallback)
    {
        DefaultValue = defaultValue;
        PropertyChangedCallback = propertyChangedCallback;
    }

    public PropertyMetadata(object defaultValue,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback)
    {
        DefaultValue = defaultValue;
        PropertyChangedCallback = propertyChangedCallback;
        CoerceValueCallback = coerceValueCallback;
    }

    public object DefaultValue
    {
        get
        {
            if (_defaultValue is not DefaultValueFactory defaultFactory) return _defaultValue;

            return defaultFactory.DefaultValue;
        }

        set
        {
            if (Sealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            if (value == DependencyProperty.UnsetValue) throw new ArgumentException(SR.DefaultValueMayNotBeUnset);

            _defaultValue = value;

            SetModified(MetadataFlags.DefaultValueModifiedID);
        }
    }


    internal bool UsingDefaultValueFactory => _defaultValue is DefaultValueFactory;

    public PropertyChangedCallback PropertyChangedCallback
    {
        get => _propertyChangedCallback;
        set
        {
            if (Sealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            _propertyChangedCallback = value;
        }
    }

    public CoerceValueCallback CoerceValueCallback
    {
        get => _coerceValueCallback;
        set
        {
            if (Sealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            _coerceValueCallback = value;
        }
    }


    internal virtual GetReadOnlyValueCallback GetReadOnlyValueCallback => null;

    internal FreezeValueCallback FreezeValueCallback
    {
        get
        {
            if (_freezeValueCallback != null) return _freezeValueCallback;

            return _defaultFreezeValueCallback;
        }

        set
        {
            if (Sealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            _freezeValueCallback = value;
        }
    }


    protected bool IsSealed => Sealed;

    internal bool IsDefaultValueModified => IsModified(MetadataFlags.DefaultValueModifiedID);

    internal bool IsInherited
    {
        get => (MetadataFlags.Inherited & _flags) != 0;
        set
        {
            if (value)
                _flags |= MetadataFlags.Inherited;
            else
                _flags &= ~MetadataFlags.Inherited;
        }
    }

    internal bool Sealed
    {
        get => ReadFlag(MetadataFlags.SealedID);
        set => WriteFlag(MetadataFlags.SealedID, value);
    }


    internal object GetDefaultValue(DependencyObject owner, DependencyProperty property)
    {
        Debug.Assert(owner != null && property != null,
            "Caller must provide owner and property or this method will throw in the event of a cache miss.");

        // If we are not using a DefaultValueFactory (common case)
        // just return _defaultValue
        if (_defaultValue is not DefaultValueFactory defaultFactory) return _defaultValue;

        // If the owner is Sealed it must not have a cached Freezable default value,
        // regardless of whether or not the owner is a Freezable.  The reason
        // for this is that a default created using the FreezableDefaultValueFactory
        // will attempt to set itself as a local value if it is changed.  Since the owner
        // is Sealed this will throw an exception.
        //
        // The solution to this if the owner is a Freezable is to toss out all cached
        // default values when we Seal.  If the owner is not a Freezable we'll promote
        // the value to locally cached.  Either way no Sealed DO can have a cached
        // default value, so we'll return the frozen default value instead.
        if (owner.IsSealed) return defaultFactory.DefaultValue;

        // See if we already have a valid default value that was
        // created by a prior call to GetDefaultValue.
        var result = GetCachedDefaultValue(owner, property);

        if (result != DependencyProperty.UnsetValue)
        {
            // When sealing a DO we toss out all the cached values (see DependencyObject.Seal()).
            // We technically only need to throw out cached values created via the
            // FreezableDefaultValueFactory, but it's more consistent this way.
            Debug.Assert(!owner.IsSealed,
                "If the owner is Sealed we should not have a cached default value");

            return result;
        }

        // Otherwise we need to invoke the factory to create the DefaultValue
        // for this property.
        result = defaultFactory.CreateDefaultValue(owner, property);

        // Default value validation ensures that default values do not have
        // thread affinity. This is because a default value is typically 
        // stored in the shared property metadata and handed out to all
        // instances of the owning DependencyObject type.  
        //
        // DefaultValueFactory.CreateDefaultValue ensures that the default  
        // value has thread-affinity to the current thread.  We can thus 
        // skip that portion of the default value validation by calling
        // ValidateFactoryDefaultValue.

        Debug.Assert(result is not DispatcherObject || ((DispatcherObject)result).Dispatcher == owner.Dispatcher);

        property.ValidateFactoryDefaultValue(result);

        // Cache the created DefaultValue so that we can consistently hand
        // out the same default each time we are asked.
        SetCachedDefaultValue(owner, property, result);

        return result;
    }

    // Because the frugalmap is going to be stored in an uncommon field, it would get boxed
    // to avoid this boxing, skip the struct and go straight for the class contained by the
    // struct.  Given the simplicity of this scenario, we can get away with this.
    private object GetCachedDefaultValue(DependencyObject owner, DependencyProperty property)
    {
        var map = _defaultValueFactoryCache.GetValue(owner);

        if (map == null) return DependencyProperty.UnsetValue;

        return map.Search(property.GlobalIndex);
    }

    private void SetCachedDefaultValue(DependencyObject owner, DependencyProperty property, object value)
    {
        var map = _defaultValueFactoryCache.GetValue(owner);

        if (map == null)
        {
            map = new SingleObjectMap();
            _defaultValueFactoryCache.SetValue(owner, map);
        }
        else if (map is not HashObjectMap)
        {
            FrugalMapBase newMap = new HashObjectMap();
            map.Promote(newMap);
            map = newMap;
            _defaultValueFactoryCache.SetValue(owner, map);
        }

        map.InsertEntry(property.GlobalIndex, value);
    }

    internal void ClearCachedDefaultValue(DependencyObject owner, DependencyProperty property)
    {
        var map = _defaultValueFactoryCache.GetValue(owner);
        if (map.Count == 1)
            _defaultValueFactoryCache.ClearValue(owner);
        else
            map.RemoveEntry(property.GlobalIndex);
    }

    internal static void PromoteAllCachedDefaultValues(DependencyObject owner)
    {
        var map = _defaultValueFactoryCache.GetValue(owner);

        // Iterate through all the items in the map (each representing a DP)
        // and promote them to locally-set.
        map?.Iterate(null, _promotionCallback);
    }

    internal static void RemoveAllCachedDefaultValues(Freezable owner)
    {
        var map = _defaultValueFactoryCache.GetValue(owner);

        if (map != null)
        {
            // Iterate through all the items in the map (each representing a DP)
            // and remove the promotion handlers
            map.Iterate(null, _removalCallback);

            // Now that they're all clear remove the map.
            _defaultValueFactoryCache.ClearValue(owner);
        }
    }


    private static void DefaultValueCacheRemovalCallback(ArrayList list, int key, object value)
    {
        if (value is Freezable cachedDefault)
        {
            // Freeze fires the Changed event so we need to clear off the handlers before
            // calling it.  Otherwise the promoter would run and attempt to set the
            // cached default as a local value.
            cachedDefault.ClearContextAndHandlers();
            cachedDefault.Freeze();
        }
    }


    private static void DefaultValueCachePromotionCallback(ArrayList list, int key, object value)
    {
        if (value is Freezable cachedDefault)
            // The only way to promote a cached default is to fire its Changed event.
            cachedDefault.FireChanged();
    }


    internal bool DefaultValueWasSet()
    {
        return IsModified(MetadataFlags.DefaultValueModifiedID);
    }

    private static bool DefaultFreezeValueCallback(
        DependencyObject d,
        DependencyProperty dp,
        EntryIndex entryIndex,
        PropertyMetadata metadata,
        bool isChecking)
    {
        // The expression check only needs to be done when isChecking is true
        // because if we return false here the Freeze() call will fail.
        if (isChecking)
            if (d.HasExpression(entryIndex, dp))
            {
                if (TraceFreezable.IsEnabled)
                    TraceFreezable.Trace(
                        TraceEventType.Warning,
                        TraceFreezable.UnableToFreezeExpression,
                        d,
                        dp,
                        dp.OwnerType);

                return false;
            }

        if (!dp.IsValueType)
        {
            var value =
                d.GetValueEntry(
                    entryIndex,
                    dp,
                    metadata,
                    RequestFlags.FullyResolved).Value;

            if (value != null)
            {
                if (value is Freezable valueAsFreezable)
                {
                    if (!valueAsFreezable.Freeze(isChecking))
                    {
                        if (TraceFreezable.IsEnabled)
                            TraceFreezable.Trace(
                                TraceEventType.Warning,
                                TraceFreezable.UnableToFreezeFreezableSubProperty,
                                d,
                                dp,
                                dp.OwnerType);

                        return false;
                    }
                }
                else // not a Freezable
                {
                    if (value is DispatcherObject valueAsDispatcherObject)
                    {
                        if (valueAsDispatcherObject.Dispatcher == null)
                        {
                            // The property is a free-threaded DispatcherObject; since it's
                            // already free-threaded it doesn't prevent this Freezable from
                            // becoming free-threaded too.
                            // It is up to the creator of this type to ensure that the
                            // DispatcherObject is actually immutable
                        }
                        else
                        {
                            // The value of this property derives from DispatcherObject and
                            // has thread affinity; return false.

                            if (TraceFreezable.IsEnabled)
                                TraceFreezable.Trace(
                                    TraceEventType.Warning,
                                    TraceFreezable.UnableToFreezeDispatcherObjectWithThreadAffinity,
                                    d,
                                    dp,
                                    dp.OwnerType,
                                    valueAsDispatcherObject);

                            return false;
                        }
                    }

                    // The property isn't a DispatcherObject.  It may be immutable (such as a string)
                    // or the user may have made it thread-safe.  It's up to the creator of the type to
                    // do the right thing; we return true as an extensibility point.
                }
            }
        }

        return true;
    }

    internal virtual PropertyMetadata CreateInstance()
    {
        return new PropertyMetadata();
    }

    //
    // Returns a copy of this property metadata by calling CreateInstance
    // and then Merge
    //
    internal PropertyMetadata Copy(DependencyProperty dp)
    {
        var newMetadata = CreateInstance();
        newMetadata.InvokeMerge(this, dp);
        return newMetadata;
    }

    protected virtual void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(baseMetadata);

        if (Sealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

        // Merge source metadata into this

        // Take source default if this default was never set
        if (!IsModified(MetadataFlags.DefaultValueModifiedID)) _defaultValue = baseMetadata.DefaultValue;

        if (baseMetadata.PropertyChangedCallback != null)
        {
            // All delegates are MulticastDelegate.  Non-multicast "Delegate"
            //  was designed and is documented in MSDN.  But for all practical
            //  purposes, it was actually cut before v1.0 of the CLR shipped.

            // Build the handler list such that handlers added
            // via OverrideMetadata are called last (base invocation first)
            PropertyChangedCallback headHandler = null;
            foreach (var handler in Delegate.EnumerateInvocationList(baseMetadata.PropertyChangedCallback))
                if (headHandler is null)
                    headHandler = handler;
                else
                    headHandler += handler;

            if (headHandler is not null)
            {
                headHandler += _propertyChangedCallback;
                _propertyChangedCallback = headHandler;
            }
        }

        // make sure we don't need these to be combined --- seems like we may want it
        // CoerceValueCallback not combined
        _coerceValueCallback ??= baseMetadata.CoerceValueCallback;

        // FreezeValueCallback not combined
        _freezeValueCallback ??= baseMetadata.FreezeValueCallback;
    }

    internal void InvokeMerge(PropertyMetadata baseMetadata, DependencyProperty dp)
    {
        Merge(baseMetadata, dp);
    }


    protected virtual void OnApply(DependencyProperty dp, Type targetType)
    {
    }


    internal void Seal(DependencyProperty dp, Type targetType)
    {
        // CALLBACK
        OnApply(dp, targetType);

        Sealed = true;
    }

    private void SetModified(MetadataFlags id)
    {
        _flags |= id;
    }

    private bool IsModified(MetadataFlags id)
    {
        return (id & _flags) != 0;
    }

    internal void WriteFlag(MetadataFlags id, bool value)
    {
        if (value)
            _flags |= id;
        else
            _flags &= ~id;
    }

    internal bool ReadFlag(MetadataFlags id)
    {
        return (id & _flags) != 0;
    }

    // Enhancement idea: DefaultValueFactory bit
    //    If a bit opens up in MetadataFlags we should
    //    track the factory with a bit rather than casting
    //    every time.

    internal enum MetadataFlags : uint
    {
        DefaultValueModifiedID = 0x00000001,
        SealedID = 0x00000002,

        // Unused                                    = 0x00000004,
        // Unused                                    = 0x00000008,
        Inherited = 0x00000010,

        UI_IsAnimationProhibitedID =
            0x00000020, // True if peer refers to an owner's animation peer property; False if Peer refers to the animation peer's owner property

        FW_AffectsMeasureID = 0x00000040,
        FW_AffectsArrangeID = 0x00000080,
        FW_AffectsParentMeasureID = 0x00000100,
        FW_AffectsParentArrangeID = 0x00000200,
        FW_AffectsRenderID = 0x00000400,
        FW_OverridesInheritanceBehaviorID = 0x00000800,
        FW_IsNotDataBindableID = 0x00001000,
        FW_BindsTwoWayByDefaultID = 0x00002000,
        FW_ShouldBeJournaledID = 0x00004000,
        FW_SubPropertiesDoNotAffectRenderID = 0x00008000,
        FW_SubPropertiesDoNotAffectRenderModifiedID = 0x00010000,

        // Unused                                    = 0x00020000,
        // Unused                                    = 0x00040000,
        // Unused                                    = 0x00080000,
        FW_InheritsModifiedID = 0x00100000,
        FW_OverridesInheritanceBehaviorModifiedID = 0x00200000,

        // Unused                                    = 0x00400000,
        // Unused                                    = 0x00800000,
        FW_ShouldBeJournaledModifiedID = 0x01000000,
        FW_UpdatesSourceOnLostFocusByDefaultID = 0x02000000,
        FW_DefaultUpdateSourceTriggerModifiedID = 0x04000000,
        FW_ReadOnlyID = 0x08000000,

        // Unused                                    = 0x10000000,
        // Unused                                    = 0x20000000,
        FW_DefaultUpdateSourceTriggerEnumBit1 = 0x40000000, // Must match constants used in FrameworkPropertyMetadata
        FW_DefaultUpdateSourceTriggerEnumBit2 = 0x80000000 // Must match constants used in FrameworkPropertyMetadata
    }
}

internal delegate object GetReadOnlyValueCallback(DependencyObject d, out BaseValueSourceInternal source);