// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows;

namespace MS.Internal.ComponentModel;

internal sealed class DependencyObjectProvider : TypeDescriptionProvider
{
    private static readonly UncommonField<IDictionary> _cacheSlot = new(null);

    // Synchronized by "_propertyMap"
    private static readonly Dictionary<PropertyKey, DependencyObjectPropertyDescriptor> _propertyMap = new();

    // Synchronized by "_propertyKindMap"
    private static readonly Dictionary<PropertyKey, DependencyPropertyKind> _propertyKindMap = new();

    // Synchronized by "_attachInfoMap"
    private static readonly Hashtable _attachInfoMap = new();


    public DependencyObjectProvider() : base(TypeDescriptor.GetProvider(typeof(DependencyObject)))
    {
        // We keep a lot of caches around.  When TypeDescriptor gets a refresh
        // we clear our caches.  We only need to do this if the refresh
        // contains type information, because we only keep static per-type
        // caches.

        TypeDescriptor.Refreshed += delegate(RefreshEventArgs args)
        {
            if (args.TypeChanged != null && typeof(DependencyObject).IsAssignableFrom(args.TypeChanged))
            {
                ClearCache();
                DependencyObjectPropertyDescriptor.ClearCache();
                DPCustomTypeDescriptor.ClearCache();
                DependencyPropertyDescriptor.ClearCache();
            }
        };
    }


    public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance)
    {
        return new DPCustomTypeDescriptor(base.GetTypeDescriptor(objectType, instance),
            objectType, instance);
    }

    public override ICustomTypeDescriptor GetExtendedTypeDescriptor(object instance)
    {
        var descriptor = base.GetExtendedTypeDescriptor(instance);

        // It is possible that a Type object worked its way in here as an instance.
        // If it did, we don't need our own descriptor because we don't support
        // attached properties on type instances.

        if (instance is not null and not Type) descriptor = new APCustomTypeDescriptor(descriptor, instance);

        return descriptor;
    }

    public override IDictionary GetCache(object instance)
    {
        // This should never happen because we are bound only
        // to dependency object types.  However, in case it
        // does, simply invoke the base and get out.

        if (instance is not DependencyObject d) return base.GetCache(instance);

        // The cache we return is used by TypeDescriptor to
        // store cached metadata information.  We demand create
        // it here.
        // If the DependencyObject is Sealed we cannot store
        // the cache on it - if no cache exists already we
        // will return null.

        var cache = _cacheSlot.GetValue(d);
        if (cache == null && !d.IsSealed)
        {
            cache = new Hashtable();
            _cacheSlot.SetValue(d, cache);
        }

        return cache;
    }


    private static void ClearCache()
    {
        lock (_propertyMap)
        {
            _propertyMap.Clear();
        }

        lock (_propertyKindMap)
        {
            _propertyKindMap.Clear();
        }

        lock (_attachInfoMap)
        {
            _attachInfoMap.Clear();
        }
    }

    internal static AttachInfo GetAttachInfo(DependencyProperty dp)
    {
        // Have we already seen this DP?
        var info = (AttachInfo)_attachInfoMap[dp];

        if (info == null)
        {
            info = new AttachInfo(dp);

            lock (_attachInfoMap)
            {
                _attachInfoMap[dp] = info;
            }
        }

        return info;
    }


    internal static DependencyObjectPropertyDescriptor GetAttachedPropertyDescriptor(DependencyProperty dp,
        Type targetType)
    {
        DependencyObjectPropertyDescriptor dpProp;
        PropertyKey key = new(targetType, dp);

        lock (_propertyMap)
        {
            if (!_propertyMap.TryGetValue(key, out dpProp))
            {
                dpProp = new DependencyObjectPropertyDescriptor(dp, targetType);
                _propertyMap[key] = dpProp;
            }
        }

        return dpProp;
    }

    internal static DependencyPropertyKind GetDependencyPropertyKind(DependencyProperty dp, Type targetType)
    {
        DependencyPropertyKind kind;
        PropertyKey key = new(targetType, dp);

        lock (_propertyKindMap)
        {
            if (!_propertyKindMap.TryGetValue(key, out kind))
            {
                kind = new DependencyPropertyKind(dp, targetType);
                _propertyKindMap[key] = kind;
            }
        }

        return kind;
    }
}