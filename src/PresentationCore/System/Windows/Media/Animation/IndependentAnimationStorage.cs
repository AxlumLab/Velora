// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media.Composition;

namespace System.Windows.Media.Animation;

internal abstract class IndependentAnimationStorage : AnimationStorage, DUCE.IResource
{
    protected DUCE.MultiChannelResource _duceResource;
    private bool _isValid = true;
    protected MediaContext.ResourcesUpdatedHandler _updateResourceHandler;

    //
    // Method which returns the DUCE type of this class.
    // The base class needs this type when calling CreateOrAddRefOnChannel.
    // By providing this via a virtual, we avoid a per-instance storage cost.
    //
    protected abstract DUCE.ResourceType ResourceType { get; }


    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        // reconsider the need for this lock
        using (CompositionEngineLock.Acquire())
        {
#if DEBUG
            // We assume that a multi-channel resource can only be multi-channel
            // if it is Frozen and does not have animated properties. In this case we know
            // the target resource has at least one animated property so we expect that this
            // independently animated property resource will only be added to the channel
            // associated with the MediaContext associated with the target object's Dispatcher.

            var d = (DependencyObject)_dependencyObject.Target;

            // I'm not sure how our target animated DependencyObject would get garbage
            // collected before we call AddRefOnChannel on one of its animated property
            // resources, but if it happens it will be a bad thing.
            Debug.Assert(d != null);

            // Any animated DependencyObject must be associated with a Dispatcher because the
            // AnimationClocks doing the animating must be associated with a Dispatcher.
            Debug.Assert(d.Dispatcher != null);

            // Make sure the target belongs to this thread
            Debug.Assert(d.CheckAccess());
#endif

            if (_duceResource.CreateOrAddRefOnChannel(this, channel, ResourceType))
            {
                _updateResourceHandler = UpdateResource;

                UpdateResourceCore(channel);
            }

            return _duceResource.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        // reconsider the need for this lock
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_duceResource.IsOnChannel(channel));

            //release from this channel
            _duceResource.ReleaseOnChannel(channel);

            if (!_duceResource.IsOnAnyChannel)
            {
                // If this was the last reference on the channel then clear up our state.
                // Again, we assume here that if the target DependencyObject is animated that
                // it will be associated with a Dispatcher and that this animation resource
                // will also be associated with that Dispatcher's channel.

                var d = (DependencyObject)_dependencyObject.Target;

                // DependencyObject shouldn't have been garbage collected before we've
                // released all of its property animation resources.
                Debug.Assert(d != null);

                // The target DependencyObject should be associated with a Dispatcher.
                Debug.Assert(d.Dispatcher != null);

                // Make sure the target belongs to this thread
                Debug.Assert(d.CheckAccess());

                // If we're invalid, that means we've added our _updateResourceHandler to the
                // MediaContext's ResourcesUpdated event. Since we've been entirely released
                // from the channel we can cancel this update by removing the handler.
                if (!_isValid)
                {
                    var mediaContext = MediaContext.From(d.Dispatcher);
                    mediaContext.ResourcesUpdated -= _updateResourceHandler;
                    _isValid = true;
                }

                _updateResourceHandler = null;
            }
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle handle;

        using (CompositionEngineLock.Acquire())
        {
            handle = _duceResource.GetHandle(channel);
        }

        return handle;
    }

    int DUCE.IResource.GetChannelCount()
    {
        return _duceResource.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return _duceResource.GetChannel(index);
    }

    void DUCE.IResource.RemoveChildFromParent(DUCE.IResource parent, DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    DUCE.ResourceHandle DUCE.IResource.Get3DHandle(DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }


    protected abstract void UpdateResourceCore(DUCE.Channel channel);


    private void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            UpdateResourceCore(channel);

            _isValid = true;
        }
    }


    internal void InvalidateResource()
    {
        // If _isValid is false we've already added the event handler for the next frame.
        // If _updateResourceHandler is null we haven't been added to our channel yet so
        //     there's no need to update anything.
        if (_isValid
            && _updateResourceHandler != null)
        {
            var d = (DependencyObject)_dependencyObject.Target;

            // If d is null it means the resource that we're animating has been garbage
            // collected and had not fully been released it from its channel. This is
            // highly unlikely and if it occurs something has gone horribly wrong.
            Debug.Assert(d != null);

            // Just make sure that this resource has been added to the channel associated
            // with the MediaContext associated with the target object's Dispatcher.
            Debug.Assert(_duceResource.IsOnAnyChannel);

            // Set this flag so that we won't add the event handler to the MediaContext's
            // ResourcesUpdated event again before the next frame is rendered.
            _isValid = false;

            MediaContext.CurrentMediaContext.ResourcesUpdated += _updateResourceHandler;
        }
    }


    internal static DUCE.ResourceHandle GetResourceHandle(DependencyObject d, DependencyProperty dp,
        DUCE.Channel channel)
    {
        Debug.Assert(d != null);
        Debug.Assert(dp != null);
        Debug.Assert(d is Animatable ? ((Animatable)d).HasAnimatedProperties : true);


        if (GetStorage(d, dp) is not IndependentAnimationStorage storage) return DUCE.ResourceHandle.Null;

        Debug.Assert(storage._duceResource.IsOnChannel(channel));

        return ((DUCE.IResource)storage).GetHandle(channel);
    }
}