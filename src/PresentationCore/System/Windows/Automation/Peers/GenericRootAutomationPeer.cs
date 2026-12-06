// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using MS.Win32;

namespace System.Windows.Automation.Peers;

public class GenericRootAutomationPeer : UIElementAutomationPeer
{
    public GenericRootAutomationPeer(UIElement owner) : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return "Pane";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Pane;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();

        if (name == string.Empty)
        {
            var hwnd = Hwnd;
            if (hwnd != IntPtr.Zero)
            {
                try
                {
                    StringBuilder sb = new(512);

                    //This method elevates via SuppressUnmanadegCodeSecurity and throws Win32Exception on GetLastError
                    UnsafeNativeMethods.GetWindowText(new HandleRef(null, hwnd), sb, sb.Capacity);

                    name = sb.ToString();
                }
                catch (Win32Exception)
                {
                }

                name ??= string.Empty;
            }
        }

        return name;
    }

    protected override Rect GetBoundingRectangleCore()
    {
        Rect bounds = new(0, 0, 0, 0);

        var hwnd = Hwnd;
        if (hwnd != IntPtr.Zero)
        {
            NativeMethods.RECT rc = new(0, 0, 0, 0);
            try
            {
                //This method elevates via SuppressUnmanadegCodeSecurity and throws Win32Exception on GetLastError
                SafeNativeMethods.GetWindowRect(new HandleRef(null, hwnd), ref rc);
            }
            catch (Win32Exception)
            {
            }

            bounds = new Rect(rc.left, rc.top, rc.right - rc.left, rc.bottom - rc.top);
        }

        return bounds;
    }
}