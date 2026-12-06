// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Imports from unmanaged UiaCore DLL

using System;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

internal static class UiaCoreProviderApi
{
    //
    // Provider-side methods...
    //

    private const int UIA_E_ELEMENTNOTAVAILABLE = unchecked((int)0x80040201);

    internal static IntPtr UiaReturnRawElementProvider(IntPtr hwnd, IntPtr wParam, IntPtr lParam,
        IRawElementProviderSimple el)
    {
#if WPF_XPLAT
        return IntPtr.Zero;
#else
        return RawUiaReturnRawElementProvider( hwnd, wParam, lParam, el );
#endif
    }

    internal static IRawElementProviderSimple UiaHostProviderFromHwnd(IntPtr hwnd)
    {
#if WPF_XPLAT
        return null;
#else
        IRawElementProviderSimple provider;
        CheckError(RawUiaHostProviderFromHwnd(hwnd, out provider));
        return provider;
#endif
    }

    //
    // Event methods (client and provider)
    //

    internal static void UiaRaiseAutomationPropertyChangedEvent(IRawElementProviderSimple provider, int propertyId,
        object oldValue, object newValue)
    {
#if !WPF_XPLAT
        CheckError(RawUiaRaiseAutomationPropertyChangedEvent(provider, propertyId, oldValue, newValue));
#endif
    }

    internal static void UiaRaiseAutomationEvent(IRawElementProviderSimple provider, int eventId)
    {
#if !WPF_XPLAT
        CheckError(RawUiaRaiseAutomationEvent(provider, eventId));
#endif
    }

    internal static void UiaRaiseStructureChangedEvent(IRawElementProviderSimple provider,
        StructureChangeType structureChangeType, int[] runtimeId)
    {
#if !WPF_XPLAT
        CheckError(RawUiaRaiseStructureChangedEvent(provider, structureChangeType, runtimeId, runtimeId == null ? 0 : runtimeId.Length));
#endif
    }

    internal static void UiaRaiseAsyncContentLoadedEvent(IRawElementProviderSimple provider,
        AsyncContentLoadedState asyncContentLoadedState, double PercentComplete)
    {
#if !WPF_XPLAT
        CheckError(RawUiaRaiseAsyncContentLoadedEvent(provider, asyncContentLoadedState, PercentComplete));
#endif
    }

    internal static void UiaRaiseNotificationEvent(IRawElementProviderSimple provider,
        AutomationNotificationKind notificationKind, AutomationNotificationProcessing notificationProcessing,
        string displayString, string activityId)
    {
#if !WPF_XPLAT
        CheckError(RawUiaRaiseNotificationEvent(provider, notificationKind, notificationProcessing, displayString, activityId));
#endif
    }

    internal static void UiaRaiseActiveTextPositionChangedEvent(IRawElementProviderSimple provider,
        ITextRangeProvider textRange)
    {
#if !WPF_XPLAT
        CheckError(RawUiaRaiseActiveTextPositionChangedEvent(provider, textRange));
#endif
    }

    internal static bool UiaClientsAreListening()
    {
#if WPF_XPLAT
        return false;
#else
        return RawUiaClientsAreListening();
#endif
    }


    private static void CheckError(int hr)
    {
        if (hr is >= 0 or UIA_E_ELEMENTNOTAVAILABLE) return;

        Marshal.ThrowExceptionForHR(hr, -1);
    }


    //
    // Provider-side methods...
    //

#if !WPF_XPLAT
    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaReturnRawElementProvider", CharSet = CharSet.Unicode)]
    private static extern IntPtr RawUiaReturnRawElementProvider(IntPtr hwnd, IntPtr wParam, IntPtr lParam, IRawElementProviderSimple el);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaHostProviderFromHwnd", CharSet = CharSet.Unicode)]
    private static extern int RawUiaHostProviderFromHwnd(IntPtr hwnd, [MarshalAs(UnmanagedType.Interface)] out IRawElementProviderSimple provider);

    // Event APIs...

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaRaiseAutomationPropertyChangedEvent", CharSet =
 CharSet.Unicode)]
    private static extern int RawUiaRaiseAutomationPropertyChangedEvent(IRawElementProviderSimple provider, int id, object oldValue, object newValue);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaRaiseAutomationEvent", CharSet = CharSet.Unicode)]
    private static extern int RawUiaRaiseAutomationEvent(IRawElementProviderSimple provider, int id);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaRaiseStructureChangedEvent", CharSet = CharSet.Unicode)]
    private static extern int RawUiaRaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangeType structureChangeType, int[] runtimeId, int runtimeIdLen);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaRaiseAsyncContentLoadedEvent", CharSet = CharSet.Unicode)]
    private static extern int RawUiaRaiseAsyncContentLoadedEvent(IRawElementProviderSimple provider, AsyncContentLoadedState asyncContentLoadedState, double PercentComplete);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaRaiseNotificationEvent", CharSet = CharSet.Unicode)]
    private static extern int RawUiaRaiseNotificationEvent(IRawElementProviderSimple provider,
        AutomationNotificationKind notificationKind, AutomationNotificationProcessing notificationProcessing, string displayString, string activityId);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaRaiseActiveTextPositionChangedEvent", CharSet =
 CharSet.Unicode)]
    private static extern int RawUiaRaiseActiveTextPositionChangedEvent(IRawElementProviderSimple provider, ITextRangeProvider textRange);

    [DllImport(DllImport.UIAutomationCore, EntryPoint = "UiaClientsAreListening", CharSet = CharSet.Unicode)]
    private static extern bool RawUiaClientsAreListening();
#endif
}