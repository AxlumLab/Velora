// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Interop;

namespace System.Windows;

public sealed class MessageBox
{
#if NEVER
    class WindowWin32Window : IWin32Window
    {
        Window window;
        internal WindowWin32Window(Window window)
        {
            this.window = window;
        }
        IntPtr IWin32Window.Handle { get { return window.SourceWindow.Handle; } }
        IntPtr IWin32Window.Parent
        {
            get
            {
                return ((IWin32Window)window).Parent;
            }
            set
            {
                ((IWin32Window)window).Parent = value;
            }
        }
    }
#endif
    private const int IDOK = 1;
    private const int IDCANCEL = 2;
    private const int IDABORT = 3;
    private const int IDRETRY = 4;
    private const int IDIGNORE = 5;
    private const int IDYES = 6;
    private const int IDNO = 7;
    private const int IDTRYAGAIN = 10;
    private const int IDCONTINUE = 11;
    private const int DEFAULT_BUTTON1 = 0x00000000;
    private const int DEFAULT_BUTTON2 = 0x00000100;
    private const int DEFAULT_BUTTON3 = 0x00000200;

    private MessageBox()
    {
    }

    private static MessageBoxResult Win32ToMessageBoxResult(int value)
    {
        return value switch
        {
            IDOK => MessageBoxResult.OK,
            IDCANCEL => MessageBoxResult.Cancel,
            IDABORT => MessageBoxResult.Abort,
            IDRETRY => MessageBoxResult.Retry,
            IDIGNORE => MessageBoxResult.Ignore,
            IDYES => MessageBoxResult.Yes,
            IDNO => MessageBoxResult.No,
            IDTRYAGAIN => MessageBoxResult.TryAgain,
            IDCONTINUE => MessageBoxResult.Continue,
            _ => MessageBoxResult.No
        };
    }

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        MessageBoxOptions options)
    {
        return ShowCore(IntPtr.Zero, messageBoxText, caption, button, icon, defaultResult, options);
    }

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult)
    {
        return ShowCore(IntPtr.Zero, messageBoxText, caption, button, icon, defaultResult, 0);
    }

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon)
    {
        return ShowCore(IntPtr.Zero, messageBoxText, caption, button, icon, 0, 0);
    }

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button)
    {
        return ShowCore(IntPtr.Zero, messageBoxText, caption, button, MessageBoxImage.None, 0, 0);
    }

    public static MessageBoxResult Show(string messageBoxText, string caption)
    {
        return ShowCore(IntPtr.Zero, messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None, 0, 0);
    }

    public static MessageBoxResult Show(string messageBoxText)
    {
        return ShowCore(IntPtr.Zero, messageBoxText, string.Empty, MessageBoxButton.OK, MessageBoxImage.None, 0, 0);
    }

#if WIN32_OWNER_WINDOW
    public static MessageBoxResult Show(IWin32Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon,
        MessageBoxResult defaultResult, MessageBoxOptions options)
    {
        return ShowCore(owner, messageBoxText, caption, button, icon, defaultResult, options);
    }

    public static MessageBoxResult Show(IWin32Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon,
        MessageBoxResult defaultResult)
    {
        return ShowCore(owner, messageBoxText, caption, button, icon, defaultResult, 0);
    }

    public static MessageBoxResult Show(IWin32Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
    {
        return ShowCore(owner, messageBoxText, caption, button, icon, 0, 0);
    }

    public static MessageBoxResult Show(IWin32Window owner, string messageBoxText, string caption, MessageBoxButton button)
    {
        return ShowCore(owner, messageBoxText, caption, button, MessageBoxImage.None, 0, 0);
    }

    public static MessageBoxResult Show(IWin32Window owner, string messageBoxText, string caption)
    {
        return ShowCore(owner, messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None, 0, 0);
    }

    public static MessageBoxResult Show(IWin32Window owner, string messageBoxText)
    {
        return ShowCore(owner, messageBoxText, String.Empty, MessageBoxButton.OK, MessageBoxImage.None, 0, 0);
    }
#endif
    public static MessageBoxResult Show(
        Window owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon, MessageBoxResult defaultResult,
        MessageBoxOptions options)
    {
        return ShowCore(new WindowInteropHelper(owner).Handle, messageBoxText, caption, button, icon, defaultResult,
            options);
    }

    public static MessageBoxResult Show(
        Window owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult)
    {
        return ShowCore(new WindowInteropHelper(owner).Handle, messageBoxText, caption, button, icon, defaultResult, 0);
    }

    public static MessageBoxResult Show(
        Window owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon)
    {
        return ShowCore(new WindowInteropHelper(owner).Handle, messageBoxText, caption, button, icon, 0, 0);
    }

    public static MessageBoxResult Show(
        Window owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button)
    {
        return ShowCore(new WindowInteropHelper(owner).Handle, messageBoxText, caption, button, MessageBoxImage.None, 0,
            0);
    }

    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption)
    {
        return ShowCore(new WindowInteropHelper(owner).Handle, messageBoxText, caption, MessageBoxButton.OK,
            MessageBoxImage.None, 0, 0);
    }

    public static MessageBoxResult Show(Window owner, string messageBoxText)
    {
        return ShowCore(new WindowInteropHelper(owner).Handle, messageBoxText, string.Empty, MessageBoxButton.OK,
            MessageBoxImage.None, 0, 0);
    }

    private static int DefaultResultToButtonNumber(MessageBoxResult result, MessageBoxButton button)
    {
        if (result == 0) return DEFAULT_BUTTON1;

        switch (button)
        {
            case MessageBoxButton.OK:
                return DEFAULT_BUTTON1;
            case MessageBoxButton.OKCancel:
                if (result == MessageBoxResult.Cancel) return DEFAULT_BUTTON2;
                return DEFAULT_BUTTON1;
            case MessageBoxButton.YesNo:
                if (result == MessageBoxResult.No) return DEFAULT_BUTTON2;
                return DEFAULT_BUTTON1;
            case MessageBoxButton.YesNoCancel:
                if (result == MessageBoxResult.No) return DEFAULT_BUTTON2;
                if (result == MessageBoxResult.Cancel) return DEFAULT_BUTTON3;
                return DEFAULT_BUTTON1;
            case MessageBoxButton.RetryCancel:
                if (result == MessageBoxResult.Cancel) return DEFAULT_BUTTON2;
                return DEFAULT_BUTTON1;
            case MessageBoxButton.AbortRetryIgnore:
                if (result == MessageBoxResult.Retry) return DEFAULT_BUTTON2;
                if (result == MessageBoxResult.Ignore) return DEFAULT_BUTTON3;
                return DEFAULT_BUTTON1;
            case MessageBoxButton.CancelTryContinue:
                if (result == MessageBoxResult.TryAgain) return DEFAULT_BUTTON2;
                if (result == MessageBoxResult.Continue) return DEFAULT_BUTTON3;
                return DEFAULT_BUTTON1;
            default:
                return DEFAULT_BUTTON1;
        }
    }

    internal static MessageBoxResult ShowCore(
        IntPtr owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        MessageBoxOptions options)
    {
        if (!IsValidMessageBoxButton(button))
            throw new InvalidEnumArgumentException("button", (int)button, typeof(MessageBoxButton));
        if (!IsValidMessageBoxImage(icon))
            throw new InvalidEnumArgumentException("icon", (int)icon, typeof(MessageBoxImage));
        if (!IsValidMessageBoxResult(defaultResult))
            throw new InvalidEnumArgumentException("defaultResult", (int)defaultResult, typeof(MessageBoxResult));
        if (!IsValidMessageBoxOptions(options))
            throw new InvalidEnumArgumentException("options", (int)options, typeof(MessageBoxOptions));

        // UserInteractive??
        //
        /*if (!SystemInformation.UserInteractive && (options & (MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly)) == 0) {
            throw new InvalidOperationException("UNDONE: SR.GetString(SR.CantShowModalOnNonInteractive)");
        }*/

#if WPF_XPLAT
        return defaultResult != MessageBoxResult.None ? defaultResult : MessageBoxResult.OK;
#else
        if ( (options & (MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly)) != 0)
        {
            if (owner != IntPtr.Zero)
            {
                throw new ArgumentException(SR.CantShowMBServiceWithOwner);
            }
        }
        else
        {
            if (owner == IntPtr.Zero)
            {
                owner = UnsafeNativeMethods.GetActiveWindow();
            }
        }

        int style =
 (int) button | (int) icon | (int) DefaultResultToButtonNumber(defaultResult, button) | (int) options;

        // modal dialog notification?
        //
        //Application.BeginModalMessageLoop();
        //MessageBoxResult result = Win32ToMessageBoxResult(SafeNativeMethods.MessageBox(new HandleRef(owner, handle), messageBoxText, caption, style));
        MessageBoxResult result =
 Win32ToMessageBoxResult (UnsafeNativeMethods.MessageBox (new HandleRef (null, owner), messageBoxText, caption, style));
        // modal dialog notification?
        //
        //Application.EndModalMessageLoop();

        return result;
#endif
    }

    private static bool IsValidMessageBoxButton(MessageBoxButton value)
    {
        return value is MessageBoxButton.OK
            or MessageBoxButton.OKCancel
            or MessageBoxButton.AbortRetryIgnore
            or MessageBoxButton.YesNo
            or MessageBoxButton.YesNoCancel
            or MessageBoxButton.RetryCancel
            or MessageBoxButton.CancelTryContinue;
    }

    private static bool IsValidMessageBoxImage(MessageBoxImage value)
    {
        return value is MessageBoxImage.Asterisk
            or MessageBoxImage.Error
            or MessageBoxImage.Exclamation
            or MessageBoxImage.Hand
            or MessageBoxImage.Information
            or MessageBoxImage.None
            or MessageBoxImage.Question
            or MessageBoxImage.Stop
            or MessageBoxImage.Warning;
    }

    private static bool IsValidMessageBoxResult(MessageBoxResult value)
    {
        return value is MessageBoxResult.Cancel
            or MessageBoxResult.No
            or MessageBoxResult.None
            or MessageBoxResult.OK
            or MessageBoxResult.Yes
            or MessageBoxResult.Abort
            or MessageBoxResult.Retry
            or MessageBoxResult.Ignore
            or MessageBoxResult.TryAgain
            or MessageBoxResult.Continue;
    }

    private static bool IsValidMessageBoxOptions(MessageBoxOptions value)
    {
        var mask = ~((int)MessageBoxOptions.ServiceNotification |
                     (int)MessageBoxOptions.DefaultDesktopOnly |
                     (int)MessageBoxOptions.RightAlign |
                     (int)MessageBoxOptions.RtlReading);

        if (((int)value & mask) == 0)
            return true;
        return false;
    }
}

public enum MessageBoxResult
{
    None = 0,

    OK = 1,

    Cancel = 2,

    Abort = 3,

    Retry = 4,

    Ignore = 5,

    Yes = 6,

    No = 7,

    TryAgain = 10,

    Continue = 11

    // NOTE: if you add or remove any values in this enum, be sure to update MessageBox.IsValidMessageBoxResult()
}

[Flags]
public enum MessageBoxOptions
{
    None = 0x00000000,

    ServiceNotification = 0x00200000,

    DefaultDesktopOnly = 0x00020000,

    RightAlign = 0x00080000,

    RtlReading = 0x00100000
}

public enum MessageBoxImage
{
    None = 0,

    Hand = 0x00000010,

    Question = 0x00000020,

    Exclamation = 0x00000030,

    Asterisk = 0x00000040,

    Stop = Hand,

    Error = Hand,

    Warning = Exclamation,

    Information = Asterisk

    // NOTE: if you add or remove any values in this enum, be sure to update MessageBox.IsValidMessageBoxIcon()
}

public enum MessageBoxButton
{
    OK = 0x00000000,

    OKCancel = 0x00000001,

    AbortRetryIgnore = 0x00000002,

    YesNoCancel = 0x00000003,

    YesNo = 0x00000004,

    RetryCancel = 0x00000005,

    CancelTryContinue = 0x00000006

    // NOTE: if you add or remove any values in this enum, be sure to update MessageBox.IsValidMessageBoxButton()
}