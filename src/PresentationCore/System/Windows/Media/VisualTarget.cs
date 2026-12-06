// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public class VisualTarget : CompositionTarget
{
    private readonly HostVisual _hostVisual;

    // Flag indicating whether VisualTarget-HostVisual connection exists.
    private bool _connected;


    public VisualTarget(HostVisual hostVisual)
    {
        ArgumentNullException.ThrowIfNull(hostVisual);

        _hostVisual = hostVisual;
        _connected = false;
        MediaContext.RegisterICompositionTarget(Dispatcher, this);
    }


    public override Matrix TransformToDevice
    {
        get
        {
            VerifyAPIReadOnly();
            var m = WorldTransform;
            m.Invert();
            return m;
        }
    }

    public override Matrix TransformFromDevice
    {
        get
        {
            VerifyAPIReadOnly();
            return WorldTransform;
        }
    }


    internal DUCE.Channel OutOfBandChannel { get; private set; }

    private void BeginHosting()
    {
        Debug.Assert(!_connected);
        try
        {
            //
            // Initiate hosting by the specified host visual.
            //
            _hostVisual.BeginHosting(this);
            _connected = true;
        }
        catch
        {
            //
            // If exception has occurred after we have registered with
            // MediaContext, we need to unregister to properly release
            // allocated resources.
            // NOTE: We need to properly unregister in a disconnected state
            //
            MediaContext.UnregisterICompositionTarget(Dispatcher, this);
            throw;
        }
    }


    internal override void CreateUCEResources(DUCE.Channel channel, DUCE.Channel outOfBandChannel)
    {
        Debug.Assert(channel != null);
        Debug.Assert(outOfBandChannel != null);

        OutOfBandChannel = outOfBandChannel;

        // create visual target resources
        base.CreateUCEResources(channel, outOfBandChannel);

        // Update state to propagate flags as necessary
        StateChangedCallback(
            new object[]
            {
                HostStateFlags.None
            });

        //
        // Addref content node on the channel. We need extra reference
        // on that node so that it does not get immediately released
        // when Dispose is called. Actual release of the node needs
        // to be synchronized with node disconnect by the host.
        //

        bool resourceCreated = _contentRoot.CreateOrAddRefOnChannel(this, outOfBandChannel, s_contentRootType);
        Debug.Assert(!resourceCreated);
        _contentRoot.CreateOrAddRefOnChannel(this, channel, s_contentRootType);

        BeginHosting();
    }


    public override void Dispose()
    {
        try
        {
            VerifyAccess();

            if (!IsDisposed)
                if (_hostVisual != null && _connected)
                {
                    RootVisual = null;

                    //
                    // Unregister this CompositionTarget from the MediaSystem.
                    //
                    // we need to properly unregister in a disconnected state
                    MediaContext.UnregisterICompositionTarget(Dispatcher, this);
                }
        }
        finally
        {
            base.Dispose();
        }
    }

    private void EndHosting()
    {
        Debug.Assert(_connected);
        _hostVisual.EndHosting();
        _connected = false;
    }

    internal override void ReleaseUCEResources(DUCE.Channel channel, DUCE.Channel outOfBandChannel)
    {
        EndHosting();

        _contentRoot.ReleaseOnChannel(channel);

        if (_contentRoot.IsOnChannel(outOfBandChannel)) _contentRoot.ReleaseOnChannel(outOfBandChannel);

        base.ReleaseUCEResources(channel, outOfBandChannel);
    }
}