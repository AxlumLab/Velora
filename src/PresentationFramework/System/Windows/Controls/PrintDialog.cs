// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if !DONOTREFPRINTINGASMMETA
/*
    Abstract:
        This file contains the implementation of the PrintDialog class
        and its supporting enums.
*/

using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps;
using System.Windows.Xps.Serialization;
using MS.Internal.Printing;

// WritingCompletedEventArgs

namespace System.Windows.Controls;

public class PrintDialog
{
    private
        bool _isPrintableAreaHeightUpdated;

    private
        bool _isPrintableAreaWidthUpdated;

    private
        uint _maxPage;

    private
        uint _minPage;

    private
        PageRange _pageRange;

    private
        PrintQueue _printQueue;


    private
        PrintTicket _printTicket;

    private
        double _printableAreaHeight;

    private
        double _printableAreaWidth;

    public
        PrintDialog(
        )
    {
        _printQueue = null;
        _printTicket = null;

        _isPrintableAreaWidthUpdated = false;
        _isPrintableAreaHeightUpdated = false;

        PageRangeSelection = PageRangeSelection.AllPages;
        _minPage = 1;
        _maxPage = 9999;
        UserPageRangeEnabled = false;
    }


    public PageRangeSelection PageRangeSelection { get; set; }

    public PageRange PageRange
    {
        get => _pageRange;
        set
        {
            if (value.PageTo <= 0 || value.PageFrom <= 0)
                throw new ArgumentException(SR.PrintDialogInvalidPageRange, "PageRange");

            _pageRange = value;

            if (_pageRange.PageFrom > _pageRange.PageTo)
            {
                var temp = _pageRange.PageFrom;
                _pageRange.PageFrom = _pageRange.PageTo;
                _pageRange.PageTo = temp;
            }
        }
    }

    public bool UserPageRangeEnabled { get; set; }

    public bool SelectedPagesEnabled { get; set; }

    public bool CurrentPageEnabled { get; set; }

    public PrintQueue PrintQueue
    {
        get
        {
            _printQueue ??= AcquireDefaultPrintQueue();

            return _printQueue;
        }
        set => _printQueue = value;
    }

    public PrintTicket PrintTicket
    {
        get
        {
            _printTicket ??= AcquireDefaultPrintTicket(PrintQueue);

            return _printTicket;
        }
        set => _printTicket = value;
    }

    public
        double
        PrintableAreaWidth
    {
        get
        {
            if ((!_isPrintableAreaWidthUpdated && !_isPrintableAreaHeightUpdated) ||
                (_isPrintableAreaWidthUpdated && !_isPrintableAreaHeightUpdated))
            {
                _isPrintableAreaWidthUpdated = true;
                _isPrintableAreaHeightUpdated = false;

                UpdatePrintableAreaSize();
            }

            return _printableAreaWidth;
        }
    }

    public
        double
        PrintableAreaHeight
    {
        get
        {
            if ((!_isPrintableAreaWidthUpdated && !_isPrintableAreaHeightUpdated) ||
                (!_isPrintableAreaWidthUpdated && _isPrintableAreaHeightUpdated))
            {
                _isPrintableAreaWidthUpdated = false;
                _isPrintableAreaHeightUpdated = true;

                UpdatePrintableAreaSize();
            }

            return _printableAreaHeight;
        }
    }


    public
        bool?
        ShowDialog()
    {
        Win32PrintDialog dlg = new()
        {
            //
            // Setup the old values if any exist.
            //
            PrintTicket = _printTicket,
            PrintQueue = _printQueue,
            MinPage = Math.Max(1, Math.Min(_minPage, _maxPage))
        };
        dlg.MaxPage = Math.Max(dlg.MinPage, Math.Max(_minPage, _maxPage));
        dlg.PageRangeEnabled = UserPageRangeEnabled;
        dlg.SelectedPagesEnabled = SelectedPagesEnabled;
        dlg.CurrentPageEnabled = CurrentPageEnabled;

        dlg.PageRange = new PageRange(
            Math.Max((int)dlg.MinPage, _pageRange.PageFrom),
            Math.Min((int)dlg.MaxPage, _pageRange.PageTo));
        dlg.PageRangeSelection = PageRangeSelection;

        //
        // Invoke the Win32 dialog
        //
        var dialogResult = dlg.ShowDialog();

        if (dialogResult is NativeMethods.PD_RESULT_APPLY or
            NativeMethods.PD_RESULT_PRINT)
        {
            _printTicket = dlg.PrintTicket;
            _printQueue = dlg.PrintQueue;
            _pageRange = dlg.PageRange;
            PageRangeSelection = dlg.PageRangeSelection;
        }

        return dialogResult == NativeMethods.PD_RESULT_PRINT;
    }

    public
        void
        PrintVisual(
            Visual visual,
            string description
        )
    {
        ArgumentNullException.ThrowIfNull(visual);

        var writer = CreateWriter(description);

        writer.Write(visual, _printTicket);

        _printableAreaWidth = 0;
        _printableAreaHeight = 0;
        _isPrintableAreaWidthUpdated = false;
        _isPrintableAreaHeightUpdated = false;
    }


    public
        void
        PrintDocument(
            DocumentPaginator documentPaginator,
            string description
        )
    {
        ArgumentNullException.ThrowIfNull(documentPaginator);

        var writer = CreateWriter(description);

        writer.Write(documentPaginator, _printTicket);

        _printableAreaWidth = 0;
        _printableAreaHeight = 0;
        _isPrintableAreaWidthUpdated = false;
        _isPrintableAreaHeightUpdated = false;
    }


    private
        PrintQueue
        AcquireDefaultPrintQueue()
    {
        PrintQueue printQueue = null;

        try
        {
            LocalPrintServer server = new();
            printQueue = server.DefaultPrintQueue;
        }
        catch (PrintSystemException)
        {
            //
            // It is entirely possible for there to be no "default" printer.  In this case,
            // the printing system throws an exception.  We do not want this to propagate
            // up.  Instead, returning null is fine.
            //
            printQueue = null;
        }

        return printQueue;
    }

    private
        PrintTicket
        AcquireDefaultPrintTicket(
            PrintQueue printQueue
        )
    {
        PrintTicket printTicket = null;

        try
        {
            if (printQueue != null)
            {
                printTicket = printQueue.UserPrintTicket;
                printTicket ??= printQueue.DefaultPrintTicket;
            }
        }
        catch (PrintSystemException)
        {
            //
            // The printing subsystem can throw an exception in certain cases when
            // the print ticket is unavailable.  If it does we will handle this
            // below.  There is no real need to bubble this up to the application.
            //
            printTicket = null;
        }

        //
        // If the printing subsystem could not give us a print ticket either due to
        // a failure or because a user/system default was not available, then just
        // create a blank/empty one.
        //
        printTicket ??= new PrintTicket();

        return printTicket;
    }

    private
        void
        UpdatePrintableAreaSize(
        )
    {
        PrintQueue printQueue = null;
        PrintTicket printTicket = null;

        PickCorrectPrintingEnvironment(ref printQueue, ref printTicket);

        PrintCapabilities printCap = null;
        if (printQueue != null) printCap = printQueue.GetPrintCapabilities(printTicket);

        // PrintCapabilities OrientedPageMediaWidth/Height are Nullable
        if (printCap != null &&
            printCap.OrientedPageMediaWidth != null &&
            printCap.OrientedPageMediaHeight != null)
        {
            _printableAreaWidth = (double)printCap.OrientedPageMediaWidth;
            _printableAreaHeight = (double)printCap.OrientedPageMediaHeight;
        }
        else
        {
            // Initialize page size to portrait Letter size.
            // This is our fallback if PrintTicket doesn't specify the page size.
            _printableAreaWidth = 816;
            _printableAreaHeight = 1056;

            // PrintTicket's PageMediaSize could be null and PageMediaSize Width/Height are Nullable

            if (printTicket.PageMediaSize != null &&
                printTicket.PageMediaSize.Width != null &&
                printTicket.PageMediaSize.Height != null)
            {
                _printableAreaWidth = (double)printTicket.PageMediaSize.Width;
                _printableAreaHeight = (double)printTicket.PageMediaSize.Height;
            }

            // If we are using PrintTicket's PageMediaSize dimensions to populate the widht/height values,
            // we need to adjust them based on current orientation. PrintTicket's PageOrientation is Nullable.
            if (printTicket.PageOrientation != null)
            {
                var orientation = (PageOrientation)printTicket.PageOrientation;

                // need to swap width/height in landscape orientation
                if (orientation is PageOrientation.Landscape or
                    PageOrientation.ReverseLandscape)
                {
                    var t = _printableAreaWidth;
                    _printableAreaWidth = _printableAreaHeight;
                    _printableAreaHeight = t;
                }
            }
        }
    }

    private
        XpsDocumentWriter
        CreateWriter(
            string description
        )
    {
        PrintQueue printQueue = null;
        PrintTicket printTicket = null;
        XpsDocumentWriter writer = null;

        PickCorrectPrintingEnvironment(ref printQueue, ref printTicket);

        printQueue?.CurrentJobSettings.Description = description;

        writer = PrintQueue.CreateXpsDocumentWriter(printQueue);

        PrintDlgPrintTicketEventHandler eventHandler = new(printTicket);

        writer.WritingPrintTicketRequired +=
            eventHandler.SetPrintTicket;

        return writer;
    }

    private
        void
        PickCorrectPrintingEnvironment(
            ref PrintQueue printQueue,
            ref PrintTicket printTicket
        )
    {
        //
        // If the default print queue and print ticket have not already
        // been selected then update them now since we need them.
        //
        // NOTE:  If this code gets called then we know the dialog has never
        //        been invoked but the above demand was satisfied.  In this
        //        case we want to just pickup the user defaults.
        //
        _printQueue ??= AcquireDefaultPrintQueue();
        _printTicket ??= AcquireDefaultPrintTicket(_printQueue);

        //
        // We should have valid print queue and print ticket objects to
        // return now.  As a note, a null PrintQueue is valid for this
        // since the dialog will automatically pick up the user default
        // printer for us.
        //
        printQueue = _printQueue;
        printTicket = _printTicket;
    }


    internal class PrintDlgPrintTicketEventHandler
    {
        private readonly PrintTicket _printTicket;

        public
            PrintDlgPrintTicketEventHandler(
                PrintTicket printTicket
            )
        {
            _printTicket = printTicket;
        }


        public
            void
            SetPrintTicket(
                object sender,
                WritingPrintTicketRequiredEventArgs args
            )
        {
            if (args.CurrentPrintTicketLevel == PrintTicketLevel.FixedDocumentSequencePrintTicket)
                args.CurrentPrintTicket = _printTicket;
        }
    }

    // the following two properties return non CLS-compliant type UInt32 (bug 1788246)
#pragma warning disable 3003

    public uint MinPage
    {
        get => _minPage;
        set
        {
            if (_minPage <= 0) throw new ArgumentException(SR.Format(SR.PrintDialogZeroNotAllowed, "MinPage"));

            _minPage = value;
        }
    }

    public uint MaxPage
    {
        get => _maxPage;
        set
        {
            if (_maxPage <= 0) throw new ArgumentException(SR.Format(SR.PrintDialogZeroNotAllowed, "MaxPage"));

            _maxPage = value;
        }
    }

#pragma warning restore 3003
}
#endif