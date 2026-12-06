// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      The ChannelManager is a helper structure internal to MediaContext
//      that abstracts out channel creation, storage and destruction.
//

using System.Windows.Media.Composition;
using MS.Internal;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods.MilCoreApi;

namespace System.Windows.Media;

internal partial class MediaContext
{
    private struct ChannelManager
    {
        internal void CreateChannels()
        {
            Invariant.Assert(Channel == null);
            Invariant.Assert(OutOfBandChannel == null);

            // Create a channel into the async composition device.
            // Pass in a reference to the global mediasystem channel so that it uses
            // the same partition.
            Channel = new DUCE.Channel(
                MediaSystem.ServiceChannel,
                false, // not out of band
                MediaSystem.Connection,
                false // sync transport
            );

            OutOfBandChannel = new DUCE.Channel(
                MediaSystem.ServiceChannel,
                true, // out of band
                MediaSystem.Connection,
                false // sync transport
            );
        }

        internal void RemoveSyncChannels()
        {
            //
            // Close the synchronous channels.
            //

            if (_freeSyncChannels != null)
            {
                while (_freeSyncChannels.Count > 0) _freeSyncChannels.Dequeue().Close();
                _freeSyncChannels = null;
            }

            _syncServiceChannel?.Close();

            _syncServiceChannel = null;
        }

        internal void RemoveChannels()
        {
            Channel?.Close();
            Channel = null;
            OutOfBandChannel?.Close();
            OutOfBandChannel = null;

            RemoveSyncChannels();

            if (_pSyncConnection != IntPtr.Zero)
            {
                HRESULT.Check(UnsafeNativeMethods.WgxConnection_Disconnect(_pSyncConnection));
                _pSyncConnection = IntPtr.Zero;
            }
        }

        internal DUCE.Channel AllocateSyncChannel()
        {
            DUCE.Channel syncChannel;

            if (_pSyncConnection == IntPtr.Zero)
                HRESULT.Check(UnsafeNativeMethods.WgxConnection_Create(
                    true, // true means synchronous transport
                    out _pSyncConnection));

            //
            // Ensure the free sync channels queue...
            //

            _freeSyncChannels ??= new Queue<DUCE.Channel>(3);

            if (_freeSyncChannels.Count > 0)
                //
                // If there is a free sync channel in the queue, we're done:
                //
                return _freeSyncChannels.Dequeue();
            //
            // Otherwise, create a new channel. We will try to cache it
            // when the ReleaseSyncChannel call is made. Also ensure the
            // synchronous service channel and glyph cache.
            //

            _syncServiceChannel ??= new DUCE.Channel(
                null,
                false, // not out of band
                _pSyncConnection,
                true // synchronous
            );

            syncChannel = new DUCE.Channel(
                _syncServiceChannel,
                false, // not out of band
                _pSyncConnection,
                true // synchronous
            );

            return syncChannel;
        }

        internal void ReleaseSyncChannel(DUCE.Channel channel)
        {
            Invariant.Assert(_freeSyncChannels != null);

            //
            // A decision needs to be made whether or not we're interested
            // in re-using this channel later. For now, store up to three
            // synchronous channel in the queue.
            //

            if (_freeSyncChannels.Count <= 3)
                _freeSyncChannels.Enqueue(channel);
            else
                channel.Close();
        }

        internal DUCE.Channel Channel { get; private set; }

        internal DUCE.Channel OutOfBandChannel { get; private set; }


        private Queue<DUCE.Channel> _freeSyncChannels;

        private DUCE.Channel _syncServiceChannel;

        private IntPtr _pSyncConnection;
    }
}