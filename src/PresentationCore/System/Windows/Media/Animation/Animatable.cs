// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media.Animation;

public abstract partial class Animatable : Freezable, IAnimatable, DUCE.IResource
{
    private static readonly UncommonField<WeakReference> StoredWeakReferenceField
        = new();


    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        // Just return null instead of throwing an exception, since some
        // derived classes like BitmapEffect do their own addref/release.
        return DUCE.ResourceHandle.Null;
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        // Just return instead of throwing an exception, since some
        // derived classes like BitmapEffect do their own addref/release.        
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        // Just return null instead of throwing an exception, since some
        // derived classes like BitmapEffect do their own addref/release.        
        return DUCE.ResourceHandle.Null;
    }

    int DUCE.IResource.GetChannelCount()
    {
        return 0;
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return null;
    }

    DUCE.ResourceHandle DUCE.IResource.Get3DHandle(DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    void DUCE.IResource.RemoveChildFromParent(DUCE.IResource parent, DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    public new Animatable Clone()
    {
        return (Animatable)base.Clone();
    }

    internal void PropertyChanged(DependencyProperty dp)
    {
        var animationStorage = AnimationStorage.GetStorage(this, dp);

        // If this property is independently animated and currently has
        // animations all we need to do is update the animation resource
        // that represents this property value. Otherwise we need to invalidate
        // and and eventually update this whole object.
        if (animationStorage is IndependentAnimationStorage independentAnimationStorage)
            independentAnimationStorage.InvalidateResource();
        else
            RegisterForAsyncUpdateResource();
    }

    internal virtual void AddRefOnChannelAnimations(DUCE.Channel channel)
    {
        if (IAnimatable_HasAnimatedProperties)
        {
            var animatedPropertiesMap = AnimationStorage.GetAnimatedPropertiesMap(this);

            Debug.Assert(animatedPropertiesMap.Count > 0);

            for (var i = 0; i < animatedPropertiesMap.Count; i++)
            {
                animatedPropertiesMap.GetKeyValuePair(i, out var dpGlobalIndex, out var storageObject);

                var storage = storageObject as DUCE.IResource;

                storage?.AddRefOnChannel(channel);
            }
        }
    }

    internal virtual void ReleaseOnChannelAnimations(DUCE.Channel channel)
    {
        if (IAnimatable_HasAnimatedProperties)
        {
            var animatedPropertiesMap = AnimationStorage.GetAnimatedPropertiesMap(this);

            Debug.Assert(animatedPropertiesMap.Count > 0);

            for (var i = 0; i < animatedPropertiesMap.Count; i++)
            {
                animatedPropertiesMap.GetKeyValuePair(i, out var dpGlobalIndex, out var storageObject);

                var storage = storageObject as DUCE.IResource;

                storage?.ReleaseOnChannel(channel);
            }
        }
    }


    internal static DependencyProperty RegisterProperty(
        string name,
        Type propertyType,
        Type ownerType,
        object defaultValue,
        PropertyChangedCallback changed,
        ValidateValueCallback validate,
        bool isIndependentlyAnimated,
        CoerceValueCallback coerced)
    {
        // Override metadata for this particular object type. This defines
        // the methods that will be called when property actions (setting,
        // getting, invalidating) are taken for this specific object type.

        UIPropertyMetadata propertyMetadata;

        // If this property is animated using a property resource, we create
        // AnimatablePropertyMetadata instead of UIPropertyMetadata.

        if (isIndependentlyAnimated)
            propertyMetadata = new IndependentlyAnimatedPropertyMetadata(defaultValue);
        else
            propertyMetadata = new UIPropertyMetadata(defaultValue);

        propertyMetadata.PropertyChangedCallback = changed;

        if (coerced != null) propertyMetadata.CoerceValueCallback = coerced;

        // Register property with passed in default metadata.  The type of
        // defaultMetadata will determine whether this property is animatable.
        var dp = DependencyProperty.Register(
            name,
            propertyType,
            ownerType,
            propertyMetadata,
            validate);

        return dp;
    }

    // Helpers for addref and release of local properties.  Subclasses can provide
    // overloads.
    internal void AddRefResource(DUCE.IResource resource, DUCE.Channel channel)
    {
        resource?.AddRefOnChannel(channel);
    }

    internal void ReleaseResource(DUCE.IResource resource, DUCE.Channel channel)
    {
        resource?.ReleaseOnChannel(channel);
    }


    protected override bool FreezeCore(bool isChecking)
    {
        if (IAnimatable_HasAnimatedProperties)
        {
            if (TraceFreezable.IsEnabled)
                TraceFreezable.Trace(
                    TraceEventType.Warning,
                    TraceFreezable.UnableToFreezeAnimatedProperties,
                    this);

            return false;
        }

        return base.FreezeCore(isChecking);
    }


    internal DUCE.ResourceHandle GetAnimationResourceHandle(DependencyProperty dp, DUCE.Channel channel)
    {
        if (channel != null && IAnimatable_HasAnimatedProperties)
            return IndependentAnimationStorage.GetResourceHandle(this, dp, channel);

        return DUCE.ResourceHandle.Null;
    }

    internal WeakReference GetWeakReference()
    {
        object reference = StoredWeakReferenceField.GetValue(this);

        if (reference == null)
        {
            reference = new WeakReference(this);

            StoredWeakReferenceField.SetValue(this, (WeakReference)reference);
        }

        Debug.Assert(reference is WeakReference);

        return (WeakReference)reference;
    }

    internal bool IsBaseValueDefault(DependencyProperty dp)
    {
        return ReadLocalValue(dp) == DependencyProperty.UnsetValue;
    }

    internal void RegisterForAsyncUpdateResource()
    {
        if (this is DUCE.IResource resource)
            if (Dispatcher != null && Animatable_IsResourceInvalidationNecessary)
            {
                var mediaContext = MediaContext.From(Dispatcher);

                //
                // Only register for a deferred resource update if this
                // is actually on the channel.
                //
                if (!resource.GetHandle(mediaContext.Channel).IsNull)
                {
                    // Add this handler to this event means that the handler will be
                    // called on the next UIThread render for this Dispatcher.
                    mediaContext.ResourcesUpdated += UpdateResource;
                    Animatable_IsResourceInvalidationNecessary = false;
                }
            }
    }

    internal virtual void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        Animatable_IsResourceInvalidationNecessary = true;
    }

    internal void InternalWritePreamble()
    {
        WritePreamble();
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool ShouldSerializeStoredWeakReference(DependencyObject target)
    {
        return false;
    }
}