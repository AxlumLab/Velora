namespace System.Windows.Xps
{
    public partial class XpsDocumentWriter : System.Windows.Documents.Serialization.SerializerWriter
    {
        internal XpsDocumentWriter(System.Windows.Xps.Packaging.XpsDocument document)
        {
            throw new System.PlatformNotSupportedException("Velora XPS document writer is not implemented.");
        }

        public XpsDocumentWriter()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override event System.Windows.Documents.Serialization.WritingCancelledEventHandler WritingCancelled
        {
            add
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            remove
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override event System.Windows.Documents.Serialization.WritingCompletedEventHandler WritingCompleted
        {
            add
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            remove
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override event System.Windows.Documents.Serialization.WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired
        {
            add
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            remove
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override event System.Windows.Documents.Serialization.WritingProgressChangedEventHandler WritingProgressChanged
        {
            add
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            remove
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override void CancelAsync()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override System.Windows.Documents.Serialization.SerializerWriterCollator CreateVisualsCollator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override System.Windows.Documents.Serialization.SerializerWriterCollator CreateVisualsCollator(System.Printing.PrintTicket documentSequencePrintTicket, System.Printing.PrintTicket documentPrintTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void raise_WritingCancelled(object sender, System.Windows.Documents.Serialization.WritingCancelledEventArgs args)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void raise_WritingCompleted(object sender, System.Windows.Documents.Serialization.WritingCompletedEventArgs e)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void raise_WritingPrintTicketRequired(object sender, System.Windows.Documents.Serialization.WritingPrintTicketRequiredEventArgs e)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void raise_WritingProgressChanged(object sender, System.Windows.Documents.Serialization.WritingProgressChangedEventArgs e)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Write(string documentPath)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Write(string documentPath, System.Windows.Xps.XpsDocumentNotificationLevel notificationLevel)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.DocumentPaginator documentPaginator)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.DocumentPaginator documentPaginator, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.FixedDocument fixedDocument)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.FixedDocument fixedDocument, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.FixedDocumentSequence fixedDocumentSequence)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.FixedDocumentSequence fixedDocumentSequence, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.FixedPage fixedPage)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Documents.FixedPage fixedPage, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Media.Visual visual)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(System.Windows.Media.Visual visual, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void WriteAsync(string documentPath)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void WriteAsync(string documentPath, System.Windows.Xps.XpsDocumentNotificationLevel notificationLevel)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.DocumentPaginator documentPaginator)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.DocumentPaginator documentPaginator, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.DocumentPaginator documentPaginator, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.DocumentPaginator documentPaginator, System.Printing.PrintTicket printTicket, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocument fixedDocument)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocument fixedDocument, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocument fixedDocument, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocument fixedDocument, System.Printing.PrintTicket printTicket, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocumentSequence fixedDocumentSequence)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocumentSequence fixedDocumentSequence, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocumentSequence fixedDocumentSequence, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedDocumentSequence fixedDocumentSequence, System.Printing.PrintTicket printTicket, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedPage fixedPage)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedPage fixedPage, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedPage fixedPage, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Documents.FixedPage fixedPage, System.Printing.PrintTicket printTicket, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Media.Visual visual)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Media.Visual visual, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Media.Visual visual, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void WriteAsync(System.Windows.Media.Visual visual, System.Printing.PrintTicket printTicket, object userSuppliedState)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public partial class XpsWriterException : System.Exception
    {
        public XpsWriterException()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected XpsWriterException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public XpsWriterException(string message)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public XpsWriterException(string message, System.Exception innerException)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}
