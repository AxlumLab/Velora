// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Threading;
using System.Windows.Media.Composition;
using System.Windows.Threading;

namespace System.Windows.Media;

public class HostVisual : ContainerVisual
{
    private static DisconnectData _disconnectData;

    private readonly Dictionary<DUCE.Channel, Dispatcher> _connectedChannels = new();


    private VisualTarget _target;

    protected override HitTestResult HitTestCore(
        PointHitTestParameters hitTestParameters)
    {
        //
        // HostVisual never reports itself as being hit. To change this
        // behavior clients should derive from HostVisual and override
        // HitTestCore methods.
        //
        return null;
    }

    protected override GeometryHitTestResult HitTestCore(
        GeometryHitTestParameters hitTestParameters)
    {
        //
        // HostVisual never reports itself as being hit. To change this
        // behavior clients should derive from HostVisual and override
        // HitTestCore methods.
        //
        return null;
    }


    internal override Rect GetContentBounds()
    {
        return Rect.Empty;
    }

    internal override void RenderContent(RenderContext ctx, bool isOnChannel)
    {
        //
        // Make sure that the visual target is properly hosted.
        //

        EnsureHostedVisualConnected(ctx.Channel);
    }

    internal override void FreeContent(DUCE.Channel channel)
    {
        //
        // Disconnect hosted visual from this channel.
        //

        using (CompositionEngineLock.Acquire())
        {
            // if there's a pending disconnect, do it now preemptively;
            // otherwise do the disconnect the normal way.
            // This ensures we do the disconnect before calling base,
            // as required.
            if (!DoPendingDisconnect(channel))
                DisconnectHostedVisual(
                    channel,
                    true);
        }

        base.FreeContent(channel);
    }

    internal void BeginHosting(VisualTarget target)
    {
        //
        // This method is executed on the visual target thread.
        //

        Debug.Assert(target != null);
        Debug.Assert(target.Dispatcher.Thread == Thread.CurrentThread);

        using (CompositionEngineLock.Acquire())
        {
            //
            // Check if another target is already hosted by this
            // visual and throw exception if this is the case.
            //
            if (_target != null)
                throw new InvalidOperationException(
                    SR.VisualTarget_AnotherTargetAlreadyConnected
                );

            _target = target;

            //
            // If HostVisual and VisualTarget on same thread, then call Invalidate
            // directly. Otherwise post invalidate message to the host visual thread
            // indicating that content update is required.
            //
            if (CheckAccess())
                Invalidate();
            else
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Normal,
                    (DispatcherOperationCallback)delegate(object args)
                    {
                        ((HostVisual)args).Invalidate();
                        return null;
                    },
                    this
                );
        }
    }

    internal void EndHosting()
    {
        //
        // This method is executed on the visual target thread.
        //

        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_target != null);
            Debug.Assert(_target.Dispatcher.Thread == Thread.CurrentThread);

            DisconnectHostedVisualOnAllChannels();

            _target = null;
        }
    }

    internal object DoHandleDuplication(object channel)
    {
        var targetsHandle = DUCE.ResourceHandle.Null;

        using (CompositionEngineLock.Acquire())
        {
            targetsHandle = _target._contentRoot.DuplicateHandle(_target.OutOfBandChannel, (DUCE.Channel)channel);

            Debug.Assert(!targetsHandle.IsNull);

            _target.OutOfBandChannel.CloseBatch();
            _target.OutOfBandChannel.Commit();
        }

        return targetsHandle;
    }


    private void EnsureHostedVisualConnected(DUCE.Channel channel)
    {
        //
        // Conditions for connecting VisualTarget to Host Visual:-
        // 1. The channel on which we are rendering should not be synchronous. This
        //    scenario is not supported currently.
        // 2. VisualTarget should not be null.
        // 3. They should not be already connected.
        //
        if (!channel.IsSynchronous
            && _target != null
            && !_connectedChannels.ContainsKey(channel))
        {
            Debug.Assert(IsOnChannel(channel));

            var targetsHandle = DUCE.ResourceHandle.Null;

            var doDuplication = true;

            //
            // If HostVisual and VisualTarget are on same thread, then we just addref
            // VisualTarget. Otherwise, if on different threads, then we duplicate
            // VisualTarget onto Hostvisual's channel.
            //
            if (_target.CheckAccess())
            {
                Debug.Assert(_target._contentRoot.IsOnChannel(channel));
                Debug.Assert(_target.OutOfBandChannel == MediaContext.CurrentMediaContext.OutOfBandChannel);
                bool created =
                    _target._contentRoot.CreateOrAddRefOnChannel(this, channel, VisualTarget.s_contentRootType);
                Debug.Assert(!created);
                targetsHandle = _target._contentRoot.GetHandle(channel);
            }
            else
            {
                //
                // Duplicate the target's handle onto our channel.
                //
                // We must wait synchronously for the _targets Dispatcher to call
                // back and do handle duplication. We can't do handle duplication
                // on this thread because access to the _target CompositionNode
                // is not synchronized. If we duplicated here, we could potentially
                // corrupt the _target OutOfBandChannel or the CompositionNode
                // MultiChannelResource. We have to wait synchronously because
                // we need the resulting duplicated handle to hook up as a child
                // to this HostVisual.
                //

                var returnValue = _target.Dispatcher.Invoke(
                    DispatcherPriority.Normal,
                    TimeSpan.FromMilliseconds(1000),
                    new DispatcherOperationCallback(DoHandleDuplication),
                    channel
                );

                //
                // Duplication and flush is complete, we can resume processing
                // Only if the Invoke succeeded will we have a handle returned.
                //
                if (returnValue != null)
                    targetsHandle = (DUCE.ResourceHandle)returnValue;
                else
                    // The Invoke didn't complete
                    doDuplication = false;
            }

            if (doDuplication)
            {
                if (!targetsHandle.IsNull)
                {
                    using (CompositionEngineLock.Acquire())
                    {
                        DUCE.CompositionNode.InsertChildAt(
                            _proxy.GetHandle(channel),
                            targetsHandle,
                            0,
                            channel);
                    }

                    // remember what channel we connected to, and which thread
                    // did the connection, so that we can disconnect on the
                    // same thread.  Earlier comments imply this is the HostVisual's
                    // dispatcher thread, which we assert here.  Even if it's not,
                    // the code downstream should work, or at least not crash
                    // (even if channelDispatcher is set to null).
                    var channelDispatcher = Dispatcher.FromThread(Thread.CurrentThread);
                    Debug.Assert(channelDispatcher == Dispatcher, "HostVisual connecting on a second thread");
                    _connectedChannels.Add(channel, channelDispatcher);

                    //
                    // Indicate that that content composition root has been
                    // connected, this needs to be taken into account to
                    // properly manage children of this visual.
                    //

                    SetFlags(channel, true, VisualProxyFlags.IsContentNodeConnected);
                }
            }
            else
            {
                //
                // We didn't get a handle, because _target belongs to a
                // different thread, and the Invoke operation failed. We can't do
                // anything except try again in the next render pass. We can't
                // call Invalidate during the render pass because it pushes up
                // flags that are being modified within the render pass, so get
                // the local Dispatcher to do it for us later.
                //
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Normal,
                    (DispatcherOperationCallback)delegate(object args)
                    {
                        ((HostVisual)args).Invalidate();
                        return null;
                    },
                    this
                );
            }
        }
    }


    private void DisconnectHostedVisualOnAllChannels()
    {
        var ide = _connectedChannels.GetEnumerator() as IDictionaryEnumerator;
        while (ide.MoveNext())
            DisconnectHostedVisual(
                (DUCE.Channel)ide.Key,
                false);

        _connectedChannels.Clear();
    }


    private void DisconnectHostedVisual(
        DUCE.Channel channel,
        bool removeChannelFromCollection)
    {
        if (_target != null && _connectedChannels.TryGetValue(channel, out var channelDispatcher))
        {
            // Adding commands to a channel is not thread-safe,
            // we must do the actual work on the same dispatcher thread
            // where the connection happened.
            if (channelDispatcher != null && channelDispatcher.CheckAccess())
            {
                Disconnect(channel,
                    channelDispatcher,
                    _proxy.GetHandle(channel),
                    _target._contentRoot.GetHandle(channel),
                    _target._contentRoot);
            }
            else
            {
                // marshal to the right thread
                if (channelDispatcher != null)
                {
                    var op = channelDispatcher.BeginInvoke(
                        DispatcherPriority.Normal,
                        new DispatcherOperationCallback(DoDisconnectHostedVisual),
                        channel);

                    _disconnectData = new DisconnectData(
                        op,
                        channel,
                        channelDispatcher,
                        this,
                        _proxy.GetHandle(channel),
                        _target._contentRoot.GetHandle(channel),
                        _target._contentRoot,
                        _disconnectData);
                }
            }

            if (removeChannelFromCollection) _connectedChannels.Remove(channel);
        }
    }

    private object DoDisconnectHostedVisual(object arg)
    {
        using (CompositionEngineLock.Acquire())
        {
            DoPendingDisconnect((DUCE.Channel)arg);
        }

        return null;
    }

    private bool DoPendingDisconnect(DUCE.Channel channel)
    {
        var disconnectData = _disconnectData;
        DisconnectData previous = null;

        // search the list for an entry matching the given channel
        while (disconnectData != null && (disconnectData.HostVisual != this || disconnectData.Channel != channel))
        {
            previous = disconnectData;
            disconnectData = disconnectData.Next;
        }

        // if no match found, do nothing
        if (disconnectData == null) return false;

        // remove the matching entry from the list
        if (previous == null)
            _disconnectData = disconnectData.Next;
        else
            previous.Next = disconnectData.Next;

        // cancel the dispatcher callback, (if we're already in it,
        // this call is a no-op)
        disconnectData.DispatcherOperation.Abort();

        // do the actual disconnect
        Disconnect(disconnectData.Channel,
            disconnectData.ChannelDispatcher,
            disconnectData.HostHandle,
            disconnectData.TargetHandle,
            disconnectData.ContentRoot);

        return true;
    }

    private void Disconnect(DUCE.Channel channel,
        Dispatcher channelDispatcher,
        DUCE.ResourceHandle hostHandle,
        DUCE.ResourceHandle targetHandle,
        DUCE.MultiChannelResource contentRoot)
    {
        channelDispatcher.VerifyAccess();

        DUCE.CompositionNode.RemoveChild(
            hostHandle,
            targetHandle,
            channel
        );

        //
        // Release the targets handle. If we had duplicated the handle,
        // then this removes the duplicated handle, otherwise just decrease
        // the ref count for VisualTarget.
        //

        contentRoot.ReleaseOnChannel(channel);

        SetFlags(channel, false, VisualProxyFlags.IsContentNodeConnected);
    }

    private void Invalidate()
    {
        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        PropagateChangedFlags();
    }

    private class DisconnectData
    {
        public DisconnectData(DispatcherOperation op,
            DUCE.Channel channel,
            Dispatcher dispatcher,
            HostVisual hostVisual,
            DUCE.ResourceHandle hostHandle,
            DUCE.ResourceHandle targetHandle,
            DUCE.MultiChannelResource contentRoot,
            DisconnectData next)
        {
            DispatcherOperation = op;
            Channel = channel;
            ChannelDispatcher = dispatcher;
            HostVisual = hostVisual;
            HostHandle = hostHandle;
            TargetHandle = targetHandle;
            ContentRoot = contentRoot;
            Next = next;
        }

        public DispatcherOperation DispatcherOperation { get; }
        public DUCE.Channel Channel { get; }
        public Dispatcher ChannelDispatcher { get; }
        public HostVisual HostVisual { get; }
        public DUCE.ResourceHandle HostHandle { get; }
        public DUCE.ResourceHandle TargetHandle { get; }
        public DUCE.MultiChannelResource ContentRoot { get; }
        public DisconnectData Next { get; set; }
    }
}