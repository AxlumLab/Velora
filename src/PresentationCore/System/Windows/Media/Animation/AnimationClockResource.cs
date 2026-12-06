// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of AnimationClockResource.
//              An AnimationClockResource is used to tie together an AnimationClock
//              and a base value as a DUCE resource.  This base class provides
//              Changed Events.
//
//

using System.Windows.Media.Composition;
using System.Windows.Threading;

namespace System.Windows.Media.Animation;

internal abstract class AnimationClockResource : DUCE.IResource
{
    // This AnimationClock is the animation associated with this resource.
    // It is provided via the constructor.
    protected AnimationClock _animationClock;


    // DUCE resource
    // It is provided via the constructor.
    private DUCE.MultiChannelResource _duceResource;

    // This bool keeps track of whether or not this resource is valid
    // on its channel.

    protected AnimationClockResource(AnimationClock animationClock)
    {
        _animationClock = animationClock;
        _animationClock?.CurrentTimeInvalidated += OnChanged;
    }


    public AnimationClock AnimationClock => _animationClock;


    protected bool IsResourceInvalid { get; set; }

    //
    // Method which returns the DUCE type of this class.
    // The base class needs this type when calling CreateOrAddRefOnChannel.
    // By providing this via a virtual, we avoid a per-instance storage cost.
    //
    protected abstract DUCE.ResourceType ResourceType { get; }

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            if (_duceResource.CreateOrAddRefOnChannel(this, channel, ResourceType))
                UpdateResource(_duceResource.GetHandle(channel),
                    channel);

            return _duceResource.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_duceResource.IsOnChannel(channel));

            _duceResource.ReleaseOnChannel(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle handle;

        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            // This method is a short cut and must only be called while the ref count
            // of this resource on this channel is non-zero.  Thus we assert that this
            // resource is already on this channel.
            Debug.Assert(_duceResource.IsOnChannel(channel));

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


    protected void OnChanged(object sender, EventArgs args)
    {
        Debug.Assert(sender as DispatcherObject != null);
        Debug.Assert(((DispatcherObject)sender).Dispatcher != null);
        Debug.Assert(_animationClock != null);

        var dispatcher = ((DispatcherObject)sender).Dispatcher;

        var mediaContext = MediaContext.From(dispatcher);

        var channel = mediaContext.Channel;

        // Only register for an update if this resource is currently on channel and
        // isn't already registered.
        if (!IsResourceInvalid && _duceResource.IsOnAnyChannel)
        {
            // Add this handler to this event means that the handler will be
            // called on the next UIThread render for this Dispatcher.
            mediaContext.ResourcesUpdated += UpdateResourceFromMediaContext;
            IsResourceInvalid = true;
        }
    }

    internal virtual void PropagateChangedHandlersCore(EventHandler handler, bool adding)
    {
        // Nothing to do if the clock is null.
        if (_animationClock != null)
        {
            if (adding)
                _animationClock.CurrentTimeInvalidated += handler;
            else
                _animationClock.CurrentTimeInvalidated -= handler;
        }
    }


    private void UpdateResourceFromMediaContext(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        // Check to see if we're on the channel and if we're invalid.
        // Only perform the update if this resource is currently on channel.
        if (IsResourceInvalid && (skipOnChannelCheck || _duceResource.IsOnChannel(channel)))
        {
            UpdateResource(_duceResource.GetHandle(channel),
                channel);

            // This resource is now valid.
            IsResourceInvalid = false;
        }
    }

    protected abstract void UpdateResource(DUCE.ResourceHandle handle,
        DUCE.Channel channel);
}