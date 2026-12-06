// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace System.Windows.Interop;

[SuppressMessage("Microsoft.Design", "CA1045:DoNotPassTypesByReference")]
public delegate void ThreadMessageEventHandler(ref MSG msg, ref bool handled);

public static class ComponentDispatcher
{
    // member data
    private static readonly LocalDataStoreSlot _threadSlot;

    static ComponentDispatcher()
    {
        _threadSlot = Thread.AllocateDataSlot();
    }

    private static ComponentDispatcherThread CurrentThreadData
    {
        get
        {
            ComponentDispatcherThread data;
            var obj = Thread.GetData(_threadSlot);
            if (null == obj)
            {
                data = new ComponentDispatcherThread();
                Thread.SetData(_threadSlot, data);
            }
            else
            {
                data = (ComponentDispatcherThread)obj;
            }

            return data;
        }
    }

    // Properties

    public static bool IsThreadModal
    {
        get
        {
            var data = CurrentThreadData;
            return data.IsThreadModal;
        }
    }

    public static MSG CurrentKeyboardMessage => CurrentThreadData.CurrentKeyboardMessage;

    internal static MSG UnsecureCurrentKeyboardMessage
    {
        get => CurrentThreadData.CurrentKeyboardMessage;

        set => CurrentThreadData.CurrentKeyboardMessage = value;
    }

    // Methods

    public static void PushModal()
    {
        CriticalPushModal();
    }

    internal static void CriticalPushModal()
    {
        var data = CurrentThreadData;
        data.PushModal();
    }

    public static void PopModal()
    {
        CriticalPopModal();
    }

    internal static void CriticalPopModal()
    {
        var data = CurrentThreadData;
        data.PopModal();
    }

    [SuppressMessage("Microsoft.Design", "CA1030:UseEventsWhereAppropriate")]
    public static void RaiseIdle()
    {
        var data = CurrentThreadData;
        data.RaiseIdle();
    }

    [SuppressMessage("Microsoft.Design", "CA1030:UseEventsWhereAppropriate")]
    [SuppressMessage("Microsoft.Design", "CA1045:DoNotPassTypesByReference")]
    public static bool RaiseThreadMessage(ref MSG msg)
    {
        var data = CurrentThreadData;
        return data.RaiseThreadMessage(ref msg);
    }

    // Events

    public static event EventHandler ThreadIdle
    {
        add => CurrentThreadData.ThreadIdle += value;
        remove => CurrentThreadData.ThreadIdle -= value;
    }

    public static event ThreadMessageEventHandler ThreadFilterMessage
    {
        add => CurrentThreadData.ThreadFilterMessage += value;
        remove => CurrentThreadData.ThreadFilterMessage -= value;
    }

    public static event ThreadMessageEventHandler ThreadPreprocessMessage
    {
        add => CurrentThreadData.ThreadPreprocessMessage += value;
        remove => CurrentThreadData.ThreadPreprocessMessage -= value;
    }

    internal static void CriticalAddThreadPreprocessMessageHandlerFirst(ThreadMessageEventHandler handler)
    {
        CurrentThreadData.AddThreadPreprocessMessageHandlerFirst(handler);
    }

    internal static void CriticalRemoveThreadPreprocessMessageHandlerFirst(ThreadMessageEventHandler handler)
    {
        CurrentThreadData.RemoveThreadPreprocessMessageHandlerFirst(handler);
    }

    public static event EventHandler EnterThreadModal
    {
        add => CurrentThreadData.EnterThreadModal += value;
        remove => CurrentThreadData.EnterThreadModal -= value;
    }

    public static event EventHandler LeaveThreadModal
    {
        add => CurrentThreadData.LeaveThreadModal += value;
        remove => CurrentThreadData.LeaveThreadModal -= value;
    }
}