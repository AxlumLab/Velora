// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if !DONOTREFPRINTINGASMMETA


using System.Printing;
using System.Printing.Interop;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace MS.Internal.Printing;

internal partial class Win32PrintDialog
{
    private
        const char RightToLeftMark = '\u200F';


    public
        Win32PrintDialog()
    {
        PrintTicket = null;
        PrintQueue = null;
        MinPage = 1;
        MaxPage = 9999;
        PageRangeSelection = PageRangeSelection.AllPages;
    }


    internal PrintTicket PrintTicket { get; set; }

    internal PrintQueue PrintQueue { get; set; }

    internal uint MinPage { get; set; }

    internal uint MaxPage { get; set; }

    internal PageRangeSelection PageRangeSelection { get; set; }

    internal PageRange PageRange { get; set; }

    internal bool PageRangeEnabled { get; set; }

    internal bool SelectedPagesEnabled { get; set; }

    internal bool CurrentPageEnabled { get; set; }


    internal
        uint
        ShowDialog()
    {
        var result = NativeMethods.PD_RESULT_CANCEL;

        //
        // Get the process main window handle
        //
        var owner = IntPtr.Zero;

        if (Application.Current != null &&
            Application.Current.MainWindow != null)
        {
            WindowInteropHelper helper =
                new(Application.Current.MainWindow);
            owner = helper.Handle;
        }

        try
        {
            if (PrintQueue == null || PrintTicket == null)
                // Normally printDlgEx.SyncToStruct() probes the printer if both the print queue and print
                // ticket are not null.
                // If either is null we probe the printer ourselves
                // If we dont end users will get notified that printing is disabled *after*
                // the print dialog has been displayed.
                ProbeForPrintingSupport();

            //
            // Create a PrintDlgEx instance to invoke the Win32 Print Dialog
            //
            using PrintDlgExMarshaler printDlgEx = new(owner, this);
            printDlgEx.SyncToStruct();

            //
            // Display the Win32 print dialog
            //
            var hr = UnsafeNativeMethods.PrintDlgEx(printDlgEx.UnmanagedPrintDlgEx);
            if (hr == Win32.NativeMethods.S_OK) result = printDlgEx.SyncFromStruct();
        }
        //
        // NOTE:
        // This code was previously catch(PrintingNotSupportedException), but that created a circular dependency
        // between ReachFramework.dll and PresentationFramework.dll. Instead, we now catch Exception, check its full type name
        // and rethrow if it doesn't match. Not perfect, but better than having a circular dependency.
        //
        catch (Exception e)
        {
            if (string.Equals(e.GetType().FullName, "System.Printing.PrintingNotSupportedException",
                    StringComparison.Ordinal))
            {
                var message = System.Windows.SR.PrintDialogInstallPrintSupportMessageBox;
                var caption = System.Windows.SR.PrintDialogInstallPrintSupportCaption;

                var isRtlCaption = caption != null && caption.Length > 0 && caption[0] == RightToLeftMark;
                var mbOptions = isRtlCaption ? MessageBoxOptions.RtlReading : MessageBoxOptions.None;

                var type =
                    (int)MessageBoxButton.OK
                    | (int)MessageBoxImage.Information
                    | (int)mbOptions;

                if (owner == IntPtr.Zero) owner = Win32.UnsafeNativeMethods.GetActiveWindow();

                if (0 != Win32.UnsafeNativeMethods.MessageBox(new HandleRef(null, owner), message, caption, type))
                    result = NativeMethods.PD_RESULT_CANCEL;
            }
            else
            {
                // Not a PrintingNotSupportedException, rethrow
                throw;
            }
        }

        return result;
    }


    private void ProbeForPrintingSupport()
    {
        // Without a print queue object we have to make up a name for the printer.
        // We will just swallow the print queue exception it generates later.
        // We could avoid the exception if we had access to
        // MS.Internal.Printing.Configuration.NativeMethods.BindPTProviderThunk

        var printerName = PrintQueue != null ? PrintQueue.FullName : string.Empty;

        try
        {
            // If printer support is not installed this should throw a PrintingNotSupportedException
            using IDisposable converter = new PrintTicketConverter(printerName, 1);
        }
        catch (PrintQueueException)
        {
            // We can swallow print queue exceptions because they imply that printing
            // support is installed
        }
    }
}
#endif