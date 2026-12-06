// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Automation.Peers;

public class WindowAutomationPeer : FrameworkElementAutomationPeer
{
    public WindowAutomationPeer(Window owner) : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return "Window";
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();

        if (name.Length == 0)
        {
            var window = (Window)Owner;

            if (!window.IsSourceWindowNull)
            {
                try
                {
                    StringBuilder sb = new(512);
                    UnsafeNativeMethods.GetWindowText(new HandleRef(null, window.Handle), sb, sb.Capacity);
                    name = sb.ToString();
                }
                catch (Win32Exception)
                {
                    name = window.Title;
                }

                name ??= "";
            }
        }

        return name;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Window;
    }


    protected override Rect GetBoundingRectangleCore()
    {
        var window = (Window)Owner;
        Rect bounds = new(0, 0, 0, 0);

        if (!window.IsSourceWindowNull)
        {
            NativeMethods.RECT rc = new(0, 0, 0, 0);
            var windowHandle = window.Handle;
            if (windowHandle != IntPtr.Zero) //it is Zero on a window that was just closed
                try
                {
                    SafeNativeMethods.GetWindowRect(new HandleRef(null, windowHandle), ref rc);
                }
                catch (Win32Exception)
                {
                }

            bounds = new Rect(rc.left, rc.top, rc.right - rc.left, rc.bottom - rc.top);
        }

        return bounds;
    }

    protected override bool IsDialogCore()
    {
        var window = (Window)Owner;
        if (Helper.IsDefaultValue(AutomationProperties.IsDialogProperty, window)) return window.IsShowingAsDialog;

        return AutomationProperties.GetIsDialog(window);
    }
}