// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using MS.Internal.WindowsRuntime.Windows.UI.ViewManagement;

namespace MS.Internal.Interop;

internal static class TipTsfHelper
{
    private static bool s_PlatformSupported = true;

    [ThreadStatic] private static DispatcherOperation s_KbOperation;

    private static bool CheckAndDispatchKbOperation(Action<DependencyObject> kbCall, DependencyObject focusedObject)
    {
        // Abort the current operation if we reach another call and it is
        // still pending.
        if (s_KbOperation?.Status == DispatcherOperationStatus.Pending) s_KbOperation.Abort();

        s_KbOperation = null;

        // Don't call any KB operations under disabled processing as a COM wait could
        // cause re-entrancy and an InvalidOperationException.
        if (Dispatcher.CurrentDispatcher._disableProcessingCount > 0)
        {
            // Retry when processing resumes
            s_KbOperation =
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Input,
                    new Action(() =>
                    {
                        // Since this action is happening sometime later, the focus 
                        // may have already changed.
                        if (Keyboard.FocusedElement == focusedObject) kbCall(focusedObject);
                    }));

            return true;
        }

        return false;
    }

    internal static void Show(DependencyObject focusedObject)
    {
        // We need to only show if applicable to this focused object
        // so guard the calls to TryShow here.           
        // If the touch stack is disabled or the WM_POINTER touch stack 
        // is enabled, we get touch KB support for free.  So don't 
        // attempt any calls into InputPane for these scenarios. 
        // Don't show if implicit invocation is turned off.
        if (s_PlatformSupported
            && !CoreAppContextSwitches.DisableImplicitTouchKeyboardInvocation
            && StylusLogic.IsStylusAndTouchSupportEnabled
            && !StylusLogic.IsPointerStackEnabled
            && !CheckAndDispatchKbOperation(Show, focusedObject)
            && ShouldShow(focusedObject))
        {
            InputPane ip;

            try
            {
                using (ip = InputPane.GetForWindow(GetHwndSource(focusedObject)))
                {
                    ip?.TryShow();
                }
            }
            catch (PlatformNotSupportedException)
            {
                s_PlatformSupported = false;
            }
        }
    }

    internal static void Hide(DependencyObject focusedObject)
    {
        // If the touch stack is disabled or the WM_POINTER touch stack 
        // is enabled, we get touch KB support for free.  So don't 
        // attempt any calls into InputPane for these scenarios. 
        if (s_PlatformSupported
            && StylusLogic.IsStylusAndTouchSupportEnabled
            && !StylusLogic.IsPointerStackEnabled
            && !CheckAndDispatchKbOperation(Hide, focusedObject))
        {
            InputPane ip;

            try
            {
                using (ip = InputPane.GetForWindow(GetHwndSource(focusedObject)))
                {
                    ip?.TryHide();
                }
            }
            catch (PlatformNotSupportedException)
            {
                s_PlatformSupported = false;
            }
        }
    }

    private static bool ShouldShow(DependencyObject focusedObject)
    {
        AutomationPeer peer = null;

        if (focusedObject is UIElement uiElement)
            peer = uiElement.GetAutomationPeer();
        else if (focusedObject is UIElement3D uiElement3D)
            peer = uiElement3D.GetAutomationPeer();
        else if (focusedObject is ContentElement contentElement) peer = contentElement.GetAutomationPeer();

        return peer?.GetPattern(PatternInterface.Text) != null;
    }

    private static HwndSource GetHwndSource(DependencyObject focusedObject)
    {
        return PresentationSource.CriticalFromVisual(focusedObject) as HwndSource;
    }
}