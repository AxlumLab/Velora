// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Printing;
using System.Windows.Media;

#if !DONOTREFPRINTINGASMMETA
//
// Description: Plug-in document serializers implement this abstract class
//
//              See spec at <Need to post existing spec>
//
namespace System.Windows.Documents.Serialization;

public abstract class SerializerWriter
{
    public abstract void Write(Visual visual);

    public abstract void Write(Visual visual, PrintTicket printTicket);

    public abstract void WriteAsync(Visual visual);

    public abstract void WriteAsync(Visual visual, object userState);


    public abstract void WriteAsync(Visual visual, PrintTicket printTicket);


    public abstract void WriteAsync(Visual visual, PrintTicket printTicket, object userState);

    public abstract void Write(DocumentPaginator documentPaginator);

    public abstract void Write(DocumentPaginator documentPaginator, PrintTicket printTicket);

    public abstract void WriteAsync(DocumentPaginator documentPaginator);

    public abstract void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket);

    public abstract void WriteAsync(DocumentPaginator documentPaginator, object userState);

    public abstract void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState);

    public abstract void Write(FixedPage fixedPage);

    public abstract void Write(FixedPage fixedPage, PrintTicket printTicket);

    public abstract void WriteAsync(FixedPage fixedPage);

    public abstract void WriteAsync(FixedPage fixedPage, PrintTicket printTicket);

    public abstract void WriteAsync(FixedPage fixedPage, object userState);

    public abstract void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userState);


    public abstract void Write(FixedDocument fixedDocument);

    public abstract void Write(FixedDocument fixedDocument, PrintTicket printTicket);

    public abstract void WriteAsync(FixedDocument fixedDocument);

    public abstract void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket);

    public abstract void WriteAsync(FixedDocument fixedDocument, object userState);

    public abstract void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState);

    public abstract void Write(FixedDocumentSequence fixedDocumentSequence);

    public abstract void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket);

    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence);

    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket);

    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState);

    public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket,
        object userState);

    public abstract void CancelAsync();

    public abstract SerializerWriterCollator CreateVisualsCollator();

    public abstract SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT,
        PrintTicket documentPT);

    public abstract event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired;

    public abstract event WritingProgressChangedEventHandler WritingProgressChanged;

    public abstract event WritingCompletedEventHandler WritingCompleted;

    public abstract event WritingCancelledEventHandler WritingCancelled;
}
#endif