// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if !DONOTREFPRINTINGASMMETA

using System.Printing;
using System.Printing.Interop;
using System.Runtime.InteropServices;
using System.Windows.Controls;

namespace MS.Internal.Printing;

internal partial class Win32PrintDialog
{
    private sealed class PrintDlgExMarshaler : IDisposable
    {
        private readonly Win32PrintDialog _dialog;

        private
            IntPtr _ownerHandle;

        internal
            PrintDlgExMarshaler(
                IntPtr owner,
                Win32PrintDialog dialog
            )
        {
            _ownerHandle = owner;
            _dialog = dialog;
            UnmanagedPrintDlgEx = IntPtr.Zero;
        }


        internal IntPtr UnmanagedPrintDlgEx { get; private set; }


        public
            void
            Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }


        ~PrintDlgExMarshaler()
        {
            Dispose(true);
        }


        internal
            uint
            SyncFromStruct()
        {
            if (UnmanagedPrintDlgEx == IntPtr.Zero) return NativeMethods.PD_RESULT_CANCEL;

            var dialogResult = AcquireResultFromPrintDlgExStruct(UnmanagedPrintDlgEx);

            if (dialogResult is NativeMethods.PD_RESULT_PRINT or
                NativeMethods.PD_RESULT_APPLY)
            {
                ExtractPrintDataAndDevMode(
                    UnmanagedPrintDlgEx,
                    out var printerName,
                    out var flags,
                    out var pageRange,
                    out var devModeHandle);

                _dialog.PrintQueue = AcquirePrintQueue(printerName);
                _dialog.PrintTicket = AcquirePrintTicket(devModeHandle, printerName);

                if ((flags & NativeMethods.PD_PAGENUMS) == NativeMethods.PD_PAGENUMS)
                {
                    if (pageRange.PageFrom > pageRange.PageTo)
                    {
                        var temp = pageRange.PageTo;
                        pageRange.PageTo = pageRange.PageFrom;
                        pageRange.PageFrom = temp;
                    }

                    _dialog.PageRangeSelection = PageRangeSelection.UserPages;
                    _dialog.PageRange = pageRange;
                }
                else if ((flags & NativeMethods.PD_SELECTION) == NativeMethods.PD_SELECTION)
                {
                    _dialog.PageRangeSelection = PageRangeSelection.SelectedPages;
                }
                else if ((flags & NativeMethods.PD_CURRENTPAGE) == NativeMethods.PD_CURRENTPAGE)
                {
                    _dialog.PageRangeSelection = PageRangeSelection.CurrentPage;
                }
                else
                {
                    _dialog.PageRangeSelection = PageRangeSelection.AllPages;
                }
            }

            return dialogResult;
        }

        internal
            void
            SyncToStruct()
        {
            if (UnmanagedPrintDlgEx != IntPtr.Zero) FreeUnmanagedPrintDlgExStruct(UnmanagedPrintDlgEx);

            //
            // If parent is not valid then get the desktop window handle.
            //
            if (_ownerHandle == IntPtr.Zero) _ownerHandle = Win32.UnsafeNativeMethods.GetDesktopWindow();

            //
            // Allocate an unmanaged PRINTDLGEX structure with our current internal settings.
            //
            UnmanagedPrintDlgEx = AllocateUnmanagedPrintDlgExStruct();
        }


        private
            void
            Dispose(
                bool disposing
            )
        {
            if (disposing)
                if (UnmanagedPrintDlgEx != IntPtr.Zero)
                {
                    FreeUnmanagedPrintDlgExStruct(UnmanagedPrintDlgEx);
                    UnmanagedPrintDlgEx = IntPtr.Zero;
                }
        }

        private
            void
            ExtractPrintDataAndDevMode(
                IntPtr unmanagedBuffer,
                out string printerName,
                out uint flags,
                out PageRange pageRange,
                out IntPtr devModeHandle
            )
        {
            var devNamesHandle = IntPtr.Zero;
            var pageRangePtr = IntPtr.Zero;

            //
            // Extract the devmode and devnames handles from the appropriate PRINTDLGEX structure
            //
            if (!Is64Bit())
            {
                var pdex = Marshal.PtrToStructure<NativeMethods.PRINTDLGEX32>(unmanagedBuffer);
                devModeHandle = pdex.hDevMode;
                devNamesHandle = pdex.hDevNames;
                flags = pdex.Flags;
                pageRangePtr = pdex.lpPageRanges;
            }
            else
            {
                var pdex = Marshal.PtrToStructure<NativeMethods.PRINTDLGEX64>(unmanagedBuffer);
                devModeHandle = pdex.hDevMode;
                devNamesHandle = pdex.hDevNames;
                flags = pdex.Flags;
                pageRangePtr = pdex.lpPageRanges;
            }

            //
            // Get a managed copy of the page ranges.  This only matters if the PD_PAGENUMS bit is
            // set in the flags.
            //
            if ((flags & NativeMethods.PD_PAGENUMS) == NativeMethods.PD_PAGENUMS &&
                pageRangePtr != IntPtr.Zero)
            {
                var pageRangeStruct = Marshal.PtrToStructure<NativeMethods.PRINTPAGERANGE>(pageRangePtr);

                pageRange = new PageRange((int)pageRangeStruct.nFromPage, (int)pageRangeStruct.nToPage);
            }
            else
            {
                pageRange = new PageRange(1);
            }

            //
            // Get a managed copy of the device name
            //
            if (devNamesHandle != IntPtr.Zero)
            {
                var pDevNames = IntPtr.Zero;
                try
                {
                    pDevNames = UnsafeNativeMethods.GlobalLock(devNamesHandle);

                    var devNames = Marshal.PtrToStructure<NativeMethods.DEVNAMES>(pDevNames);
                    var devNamesOffset = checked(devNames.wDeviceOffset * Marshal.SystemDefaultCharSize);
                    printerName = Marshal.PtrToStringAuto(pDevNames + devNamesOffset);
                }
                finally
                {
                    if (pDevNames != IntPtr.Zero) UnsafeNativeMethods.GlobalUnlock(devNamesHandle);
                }
            }
            else
            {
                printerName = string.Empty;
            }
        }

        private
            PrintQueue
            AcquirePrintQueue(
                string printerName
            )
        {
            PrintQueue printQueue = null;

            EnumeratedPrintQueueTypes[] types =
            [
                EnumeratedPrintQueueTypes.Local,
                EnumeratedPrintQueueTypes.Connections
            ];

            //
            // This forces us to acquire the cached version of the print queues.
            // This theoretically should prevent crashing in the printing system
            // since all it is doing is reading the registry.
            //
            PrintQueueIndexedProperty[] props =
            [
                PrintQueueIndexedProperty.Name,
                PrintQueueIndexedProperty.QueueAttributes
            ];

            //
            // Get the PrintQueue instance for the printer
            //
            using (LocalPrintServer server = new())
            {
                foreach (var queue in server.GetPrintQueues(props, types))
                    if (printerName.Equals(queue.FullName, StringComparison.OrdinalIgnoreCase))
                    {
                        printQueue = queue;
                        break;
                    }
            }

            printQueue?.InPartialTrust = true;

            return printQueue;
        }

        private
            PrintTicket
            AcquirePrintTicket(
                IntPtr devModeHandle,
                string printQueueName
            )
        {
            PrintTicket printTicket = null;
            byte[] devModeData = null;

            //
            // Copy the devmode into a byte array
            //
            var pDevMode = IntPtr.Zero;
            try
            {
                pDevMode = UnsafeNativeMethods.GlobalLock(devModeHandle);

                var devMode = Marshal.PtrToStructure<NativeMethods.DEVMODE>(pDevMode);
                devModeData = new byte[devMode.dmSize + devMode.dmDriverExtra];
                Marshal.Copy(pDevMode, devModeData, 0, devModeData.Length);
            }
            finally
            {
                if (pDevMode != IntPtr.Zero) UnsafeNativeMethods.GlobalUnlock(devModeHandle);
            }

            //
            // Convert the devmode data to a PrintTicket object
            //
            using (PrintTicketConverter ptConverter = new(
                       printQueueName,
                       PrintTicketConverter.MaxPrintSchemaVersion))
            {
                printTicket = ptConverter.ConvertDevModeToPrintTicket(devModeData);
            }

            return printTicket;
        }

        private
            uint
            AcquireResultFromPrintDlgExStruct(
                IntPtr unmanagedBuffer
            )
        {
            uint result = 0;

            //
            // Extract the devmode and devnames handles from the appropriate PRINTDLGEX structure
            //
            if (!Is64Bit())
            {
                var pdex = Marshal.PtrToStructure<NativeMethods.PRINTDLGEX32>(unmanagedBuffer);
                result = pdex.dwResultAction;
            }
            else
            {
                var pdex = Marshal.PtrToStructure<NativeMethods.PRINTDLGEX64>(unmanagedBuffer);
                result = pdex.dwResultAction;
            }

            return result;
        }

        private
            IntPtr
            AllocateUnmanagedPrintDlgExStruct()
        {
            var unmanagedBuffer = IntPtr.Zero;

            NativeMethods.PRINTPAGERANGE range;
            range.nToPage = (uint)_dialog.PageRange.PageTo;
            range.nFromPage = (uint)_dialog.PageRange.PageFrom;

            var defaultFlags =
                NativeMethods.PD_ALLPAGES |
                NativeMethods.PD_USEDEVMODECOPIESANDCOLLATE |
                NativeMethods.PD_DISABLEPRINTTOFILE |
                NativeMethods.PD_HIDEPRINTTOFILE;
            try
            {
                if (!Is64Bit())
                {
                    NativeMethods.PRINTDLGEX32 pdex = new()
                    {
                        hwndOwner = _ownerHandle,
                        nMinPage = _dialog.MinPage,
                        nMaxPage = _dialog.MaxPage,
                        Flags = defaultFlags
                    };

                    if (_dialog.SelectedPagesEnabled)
                    {
                        if (_dialog.PageRangeSelection == PageRangeSelection.SelectedPages)
                            pdex.Flags |= NativeMethods.PD_SELECTION;
                    }
                    else
                    {
                        pdex.Flags |= NativeMethods.PD_NOSELECTION;
                    }

                    if (_dialog.CurrentPageEnabled)
                    {
                        if (_dialog.PageRangeSelection == PageRangeSelection.CurrentPage)
                            pdex.Flags |= NativeMethods.PD_CURRENTPAGE;
                    }
                    else
                    {
                        pdex.Flags |= NativeMethods.PD_NOCURRENTPAGE;
                    }

                    if (_dialog.PageRangeEnabled)
                    {
                        pdex.lpPageRanges = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeMethods.PRINTPAGERANGE)));
                        pdex.nMaxPageRanges = 1;

                        if (_dialog.PageRangeSelection == PageRangeSelection.UserPages)
                        {
                            pdex.nPageRanges = 1;
                            Marshal.StructureToPtr(range, pdex.lpPageRanges, false);
                            pdex.Flags |= NativeMethods.PD_PAGENUMS;
                        }
                        else
                        {
                            pdex.nPageRanges = 0;
                        }
                    }
                    else
                    {
                        pdex.lpPageRanges = IntPtr.Zero;
                        pdex.nMaxPageRanges = 0;
                        pdex.Flags |= NativeMethods.PD_NOPAGENUMS;
                    }

                    //
                    // If we know a print queue and print ticket, then we need to try to select
                    // the printer in the dialog and use the print ticket.  We allocate and setup
                    // a DEVNAMES structure for this as well as convert the PrintTicket to a
                    // DEVMODE.
                    //
                    if (_dialog.PrintQueue != null)
                    {
                        pdex.hDevNames = AllocateAndInitializeDevNames(_dialog.PrintQueue.FullName);

                        if (_dialog.PrintTicket != null)
                            pdex.hDevMode = AllocateAndInitializeDevMode(
                                _dialog.PrintQueue.FullName,
                                _dialog.PrintTicket);
                    }

                    var cbBufferSize = Marshal.SizeOf(typeof(NativeMethods.PRINTDLGEX32));
                    unmanagedBuffer = Marshal.AllocHGlobal(cbBufferSize);
                    Marshal.StructureToPtr(pdex, unmanagedBuffer, false);
                }
                else
                {
                    NativeMethods.PRINTDLGEX64 pdex = new()
                    {
                        hwndOwner = _ownerHandle,
                        nMinPage = _dialog.MinPage,
                        nMaxPage = _dialog.MaxPage,
                        Flags = defaultFlags
                    };

                    if (_dialog.SelectedPagesEnabled)
                    {
                        if (_dialog.PageRangeSelection == PageRangeSelection.SelectedPages)
                            pdex.Flags |= NativeMethods.PD_SELECTION;
                    }
                    else
                    {
                        pdex.Flags |= NativeMethods.PD_NOSELECTION;
                    }

                    if (_dialog.CurrentPageEnabled)
                    {
                        if (_dialog.PageRangeSelection == PageRangeSelection.CurrentPage)
                            pdex.Flags |= NativeMethods.PD_CURRENTPAGE;
                    }
                    else
                    {
                        pdex.Flags |= NativeMethods.PD_NOCURRENTPAGE;
                    }

                    if (_dialog.PageRangeEnabled)
                    {
                        pdex.lpPageRanges = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeMethods.PRINTPAGERANGE)));
                        pdex.nMaxPageRanges = 1;

                        if (_dialog.PageRangeSelection == PageRangeSelection.UserPages)
                        {
                            pdex.nPageRanges = 1;
                            Marshal.StructureToPtr(range, pdex.lpPageRanges, false);
                            pdex.Flags |= NativeMethods.PD_PAGENUMS;
                        }
                        else
                        {
                            pdex.nPageRanges = 0;
                        }
                    }
                    else
                    {
                        pdex.lpPageRanges = IntPtr.Zero;
                        pdex.nMaxPageRanges = 0;
                        pdex.Flags |= NativeMethods.PD_NOPAGENUMS;
                    }

                    //
                    // If we know a print queue and print ticket, then we need to try to select
                    // the printer in the dialog and use the print ticket.  We allocate and setup
                    // a DEVNAMES structure for this as well as convert the PrintTicket to a
                    // DEVMODE.
                    //
                    if (_dialog.PrintQueue != null)
                    {
                        pdex.hDevNames = AllocateAndInitializeDevNames(_dialog.PrintQueue.FullName);

                        if (_dialog.PrintTicket != null)
                            pdex.hDevMode = AllocateAndInitializeDevMode(
                                _dialog.PrintQueue.FullName,
                                _dialog.PrintTicket);
                    }

                    var cbBufferSize = Marshal.SizeOf(typeof(NativeMethods.PRINTDLGEX64));
                    unmanagedBuffer = Marshal.AllocHGlobal(cbBufferSize);
                    Marshal.StructureToPtr(pdex, unmanagedBuffer, false);
                }
            }
            catch (Exception)
            {
                if (unmanagedBuffer != IntPtr.Zero)
                {
                    FreeUnmanagedPrintDlgExStruct(unmanagedBuffer);
                    unmanagedBuffer = IntPtr.Zero;
                }

                throw;
            }

            return unmanagedBuffer;
        }

        private
            void
            FreeUnmanagedPrintDlgExStruct(
                IntPtr unmanagedBuffer
            )
        {
            if (unmanagedBuffer == IntPtr.Zero) return;

            var devModeHandle = IntPtr.Zero;
            var devNamesHandle = IntPtr.Zero;
            var pageRangePtr = IntPtr.Zero;

            //
            // Extract the devmode and devnames handles from the appropriate PRINTDLGEX structure
            //
            if (!Is64Bit())
            {
                var pdex = Marshal.PtrToStructure<NativeMethods.PRINTDLGEX32>(unmanagedBuffer);
                devModeHandle = pdex.hDevMode;
                devNamesHandle = pdex.hDevNames;
                pageRangePtr = pdex.lpPageRanges;
            }
            else
            {
                var pdex = Marshal.PtrToStructure<NativeMethods.PRINTDLGEX64>(unmanagedBuffer);
                devModeHandle = pdex.hDevMode;
                devNamesHandle = pdex.hDevNames;
                pageRangePtr = pdex.lpPageRanges;
            }

            if (devModeHandle != IntPtr.Zero) UnsafeNativeMethods.GlobalFree(devModeHandle);

            if (devNamesHandle != IntPtr.Zero) UnsafeNativeMethods.GlobalFree(devNamesHandle);

            if (pageRangePtr != IntPtr.Zero) UnsafeNativeMethods.GlobalFree(pageRangePtr);

            Marshal.FreeHGlobal(unmanagedBuffer);
        }

        private
            bool
            Is64Bit()
        {
            return IntPtr.Size == sizeof(long);
        }

        private
            IntPtr
            AllocateAndInitializeDevNames(
                string printerName
            )
        {
            var hDevNames = IntPtr.Zero;
            var printer = printerName.ToCharArray();

            //
            // Enough memory for the printer name character array + 3 null characters
            // + the DEVNAMES structure.  The 3 null characters are for the end of the
            // printer name string, and 2 distinct empty strings.
            //
            var cbDevNames = checked((printer.Length + 3) * Marshal.SystemDefaultCharSize +
                                     Marshal.SizeOf(typeof(NativeMethods.DEVNAMES)));
            hDevNames = Marshal.AllocHGlobal(cbDevNames);

            var baseOffset = (ushort)Marshal.SizeOf(typeof(NativeMethods.DEVNAMES));

            //
            // The wDeviceOffset contains an offset in characters to the printer name
            // within the DEVNAMES structure.  The wDriverOffset and wOutputOffset
            // are offsets to two distinct empty strings that just happen to follow
            // the printer name string.  For more information on how this structure is
            // layed out, please review the MSDN documentation for DEVNAMES structure.
            //
            NativeMethods.DEVNAMES devNames;
            devNames.wDeviceOffset = (ushort)(baseOffset / Marshal.SystemDefaultCharSize);
            devNames.wDriverOffset = checked((ushort)(devNames.wDeviceOffset + printer.Length + 1));
            devNames.wOutputOffset = checked((ushort)(devNames.wDriverOffset + 1));
            devNames.wDefault = 0;
            Marshal.StructureToPtr(devNames, hDevNames, false);

            //
            // Calculate the position of the string containing the printer name
            //   - Printer name character array immediately follows the DEVNAMES structure
            //   - followed by 3 NULL characters
            //
            var offsetName =
                checked((IntPtr)(hDevNames + (long)baseOffset));
            var offsetNull =
                checked((IntPtr)((long)offsetName + printer.Length * Marshal.SystemDefaultCharSize));

            //
            // Write the printer name and 3 NULL characters.  The first NULL character
            // is to null terminate our printer name string.  The second and third null
            // characters are to create to distinct empty strings within the buffer.
            //
            // NOTE: The byte array contains the NULL characters in a form that we are
            // able to write them out.  There are 3 * char size bytes total.
            //
            var nulls = new byte[3 * Marshal.SystemDefaultCharSize];
            Array.Clear(nulls, 0, nulls.Length);
            Marshal.Copy(
                printer,
                0,
                offsetName,
                printer.Length);
            Marshal.Copy(
                nulls,
                0,
                offsetNull,
                nulls.Length);

            return hDevNames;
        }

        private
            IntPtr
            AllocateAndInitializeDevMode(
                string printerName,
                PrintTicket printTicket
            )
        {
            byte[] devModeData = null;

            //
            // Convert the PrintTicket object to a DEVMODE
            //
            using (PrintTicketConverter ptConverter = new(
                       printerName,
                       PrintTicketConverter.MaxPrintSchemaVersion))
            {
                devModeData = ptConverter.ConvertPrintTicketToDevMode(
                    printTicket,
                    BaseDevModeType.UserDefault);
            }

            //
            // Make the dev mode data a DEVMODE structure in global memory
            //
            var hDevMode = Marshal.AllocHGlobal(devModeData.Length);
            Marshal.Copy(devModeData, 0, hDevMode, devModeData.Length);

            return hDevMode;
        }
    }
}
#endif