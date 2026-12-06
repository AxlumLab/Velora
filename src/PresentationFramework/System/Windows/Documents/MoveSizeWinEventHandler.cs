// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: MoveSizeWinEventHandler implementation.
//

using System.Collections;
using System.Runtime.InteropServices;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Documents;

internal class MoveSizeWinEventHandler : WinEventHandler
{
    // list of the registered TextStores.
    private ArrayList _arTextStore;


    // ctor that takes a range of events
    internal MoveSizeWinEventHandler() : base(NativeMethods.EVENT_SYSTEM_MOVESIZEEND,
        NativeMethods.EVENT_SYSTEM_MOVESIZEEND)
    {
    }


    // Number of TextStores listening to this event.
    internal int TextStoreCount => _arTextStore.Count;


    // Register text store that will receive move/sice event.
    internal void RegisterTextStore(TextStore textstore)
    {
        _arTextStore ??= new ArrayList(1);

        _arTextStore.Add(textstore);
    }

    // Unregister text store.
    internal void UnregisterTextStore(TextStore textstore)
    {
        _arTextStore.Remove(textstore);
    }

    // The callback from WinEvent.
    internal override void WinEventProc(int eventId, IntPtr hwnd)
    {
        Invariant.Assert(eventId == NativeMethods.EVENT_SYSTEM_MOVESIZEEND);

        if (_arTextStore != null)
            for (var i = 0; i < _arTextStore.Count; i++)
            {
                var notified = false;
                var textstore = (TextStore)_arTextStore[i];

                var hwndTemp = textstore.CriticalSourceWnd;
                while (hwndTemp != IntPtr.Zero)
                {
                    if (hwnd == hwndTemp)
                    {
                        // Only when the parent window of the source of this TextStore is
                        // moved or resized, we notfiy to Cicero.
                        textstore.OnLayoutUpdated();
                        notified = true;
                        break;
                    }

                    hwndTemp = UnsafeNativeMethods.GetParent(new HandleRef(this, hwndTemp));
                }

                if (!notified)
                    textstore.MakeLayoutChangeOnGotFocus();
            }
    }
}