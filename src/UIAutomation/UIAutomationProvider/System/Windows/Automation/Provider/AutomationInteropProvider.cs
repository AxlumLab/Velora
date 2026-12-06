// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Provides functionality that Win32/Avalon servers need (non-Avalon specific)

using MS.Internal.Automation;

namespace System.Windows.Automation.Provider;

#if INTERNAL_COMPILE
internal static class AutomationInteropProvider
#else
public static class AutomationInteropProvider
#endif
{
    public const int RootObjectId = -25;

    public const int InvalidateLimit = 20;

    public const int AppendRuntimeId = 3;

    public const int ItemsInvalidateLimit = 5;

    public static bool ClientsAreListening => UiaCoreProviderApi.UiaClientsAreListening();


    public static IRawElementProviderSimple HostProviderFromHandle(IntPtr hwnd)
    {
        ValidateArgument(hwnd != IntPtr.Zero, nameof(SR.HwndMustBeNonNULL));
        return UiaCoreProviderApi.UiaHostProviderFromHwnd(hwnd);
    }

    public static IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wParam, IntPtr lParam,
        IRawElementProviderSimple el)
    {
        ValidateArgument(hwnd != IntPtr.Zero, nameof(SR.HwndMustBeNonNULL));
        ArgumentNullException.ThrowIfNull(el);

        return UiaCoreProviderApi.UiaReturnRawElementProvider(hwnd, wParam, lParam, el);
    }

    public static void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element,
        AutomationPropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(e);

        UiaCoreProviderApi.UiaRaiseAutomationPropertyChangedEvent(element, e.Property.Id, e.OldValue, e.NewValue);
    }

    public static void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider,
        AutomationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(eventId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(e);

        if (e.EventId == AutomationElementIdentifiers.AsyncContentLoadedEvent)
        {
            var asyncArgs = e as AsyncContentLoadedEventArgs;
            if (asyncArgs == null)
                ThrowInvalidArgument("e");

            UiaCoreProviderApi.UiaRaiseAsyncContentLoadedEvent(provider, asyncArgs.AsyncContentLoadedState,
                asyncArgs.PercentComplete);
            return;
        }

        if (e.EventId == AutomationElementIdentifiers.NotificationEvent)
        {
            var notificationArgs = e as NotificationEventArgs;
            if (notificationArgs == null)
                ThrowInvalidArgument("e");

            UiaCoreProviderApi.UiaRaiseNotificationEvent(provider,
                notificationArgs.NotificationKind,
                notificationArgs.NotificationProcessing,
                notificationArgs.DisplayString,
                notificationArgs.ActivityId);
            return;
        }

        if (e.EventId == AutomationElementIdentifiers.ActiveTextPositionChangedEvent)
        {
            var activeTextPositionChangedArgs = e as ActiveTextPositionChangedEventArgs;
            if (activeTextPositionChangedArgs == null)
                ThrowInvalidArgument("e");

            UiaCoreProviderApi.UiaRaiseActiveTextPositionChangedEvent(provider,
                activeTextPositionChangedArgs.TextRange);
            return;
        }

        if (e.EventId == WindowPatternIdentifiers.WindowClosedEvent && e is not WindowClosedEventArgs)
            ThrowInvalidArgument("e");

        // fire to all clients
        UiaCoreProviderApi.UiaRaiseAutomationEvent(provider, eventId.Id);
    }

    public static void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(e);

        UiaCoreProviderApi.UiaRaiseStructureChangedEvent(provider, e.StructureChangeType, e.GetRuntimeId());
    }


    // Throw an argument Exception with a generic error
    private static void ThrowInvalidArgument(string argName)
    {
        throw new ArgumentException(SR.Format(SR.GenericInvalidArgument, argName));
    }

    // Check that specified condition is true; if not, throw exception
    private static void ValidateArgument(bool cond, string reason)
    {
        if (!cond) throw new ArgumentException(SR.GetResourceString(reason, null));
    }
}