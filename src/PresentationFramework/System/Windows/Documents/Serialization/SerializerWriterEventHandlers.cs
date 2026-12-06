// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
    Module Name:

        XPSEventHandlers.hpp

    Abstract:

        EventHandlers used with the XpsDocumentWriter and XPSEmitter classes.
--*/

using System.ComponentModel;
using System.Windows.Xps.Serialization;
#if !DONOTREFPRINTINGASMMETA
using System.Printing;
#endif

namespace System.Windows.Documents.Serialization;

public enum WritingProgressChangeLevel
{
    None = 0,
    FixedDocumentSequenceWritingProgress = 1,
    FixedDocumentWritingProgress = 2,
    FixedPageWritingProgress = 3
}

//
// The following are the event args giving the caller more information 
// about the previously describes events
//

public class WritingPrintTicketRequiredEventArgs : EventArgs
{
#if !DONOTREFPRINTINGASMMETA
    public WritingPrintTicketRequiredEventArgs(
        PrintTicketLevel printTicketLevel,
        int sequence
    )
    {
        CurrentPrintTicketLevel = printTicketLevel;
        Sequence = sequence;
    }


    public
        PrintTicketLevel
        CurrentPrintTicketLevel { get; }

    public
        int
        Sequence { get; }

    public
        PrintTicket
        CurrentPrintTicket { get; set; }


#endif
}

public class WritingCompletedEventArgs : AsyncCompletedEventArgs
{
    public
        WritingCompletedEventArgs(
            bool cancelled,
            object state,
            Exception exception) : base(exception, cancelled, state)
    {
    }
}

public class WritingProgressChangedEventArgs : ProgressChangedEventArgs
{
    public
        WritingProgressChangedEventArgs(
            WritingProgressChangeLevel writingLevel,
            int number,
            int progressPercentage,
            object state) : base(progressPercentage, state)
    {
        Number = number;
        WritingLevel = writingLevel;
    }

    public
        int
        Number { get; }

    public
        WritingProgressChangeLevel
        WritingLevel { get; }
}

public class WritingCancelledEventArgs : EventArgs
{
    public
        WritingCancelledEventArgs(
            Exception exception
        )
    {
        Error = exception;
    }

    public
        Exception
        Error { get; }
}

//
// The following are the delegates used to represent the following 3 events
// - Getting the PrintTicket from the calling code
// - Informing the calling code that the write operation has completed
// - Informing the calling code of the progress in the write operation
// - Informing the caller code that the oepration was cancelled
//
public
    delegate
    void
    WritingPrintTicketRequiredEventHandler(
        object sender,
        WritingPrintTicketRequiredEventArgs e
    );

public
    delegate
    void
    WritingProgressChangedEventHandler(
        object sender,
        WritingProgressChangedEventArgs e
    );

public
    delegate
    void
    WritingCompletedEventHandler(
        object sender,
        WritingCompletedEventArgs e
    );

public
    delegate
    void
    WritingCancelledEventHandler(
        object sender,
        WritingCancelledEventArgs e
    );