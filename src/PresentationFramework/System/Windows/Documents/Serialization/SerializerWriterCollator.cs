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

public abstract class SerializerWriterCollator
{
    public abstract void BeginBatchWrite();

    public abstract void EndBatchWrite();

    public abstract void Write(Visual visual);

    public abstract void Write(Visual visual, PrintTicket printTicket);

    public abstract void WriteAsync(Visual visual);

    public abstract void WriteAsync(Visual visual, object userState);

    public abstract void WriteAsync(Visual visual, PrintTicket printTicket);

    public abstract void WriteAsync(Visual visual, PrintTicket printTicket, object userState);


    public abstract void CancelAsync();

    public abstract void Cancel();
}
#endif