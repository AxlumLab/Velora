// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Packaging;

//
//
//
// Description: XpsSerializerWriter is a concrete implementation for a plug-in SerializerWriter. It punts everything to XpsDocumentWriter
//
//
//

namespace System.Windows.Xps.Serialization
{
    internal class XpsSerializerWriter : SerializerWriter
    {
        #region Constructors

        private XpsSerializerWriter()
        {
        }

        public XpsSerializerWriter(Stream stream)
            : base()
        {
            _package = Package.Open(stream,FileMode.Create,FileAccess.ReadWrite);

            _xpsDocument = new XpsDocument(_package);
            _xpsDocumentWriter = XpsDocument.CreateXpsDocumentWriter(_xpsDocument);
            _xpsDocumentWriter.WritingPrintTicketRequired += new WritingPrintTicketRequiredEventHandler(xsw_WritingPrintTicketRequired);
            _xpsDocumentWriter.WritingProgressChanged += new WritingProgressChangedEventHandler(xsw_WritingProgressChanged);
            _xpsDocumentWriter.WritingCompleted += new WritingCompletedEventHandler(xsw_WritingCompleted);
            _xpsDocumentWriter.WritingCancelled += new WritingCancelledEventHandler(xsw_WritingCancelled);
        }

        #endregion

        #region Public Methods

        public override void Write(Visual visual)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(visual);

            FinalizeWriter();
        }

        public override void Write(Visual visual, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(visual, printTicket);

            FinalizeWriter();
        }

        public override void WriteAsync(Visual visual)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(visual);
        }

        public override void WriteAsync(Visual visual, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(visual, printTicket);
        }

        public override void WriteAsync(Visual visual, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(visual, userState);
        }

        public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(visual, printTicket, userState);
        }

        public override void Write(DocumentPaginator paginator)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(paginator);

            FinalizeWriter();
        }

        public override void Write(DocumentPaginator paginator, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(paginator, printTicket);

            FinalizeWriter();
        }

        public override void WriteAsync(DocumentPaginator paginator)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(paginator);
        }

        public override void WriteAsync(DocumentPaginator paginator, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(paginator, printTicket);
        }

        public override void WriteAsync(DocumentPaginator paginator, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(paginator, userState);
        }

        public override void WriteAsync(DocumentPaginator paginator, PrintTicket printTicket, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(paginator, printTicket, userState);
        }

        public override void Write(FixedPage fixedPage)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(fixedPage);

            FinalizeWriter();
        }

        public override void Write(FixedPage fixedPage, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(fixedPage, printTicket);

            FinalizeWriter();
        }

        public override void WriteAsync(FixedPage fixedPage)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedPage);
        }

        public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedPage, printTicket);
        }

        public override void WriteAsync(FixedPage fixedPage, object Async)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedPage, Async);
        }

        public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object Async)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedPage, printTicket, Async);
        }

        public override void Write(FixedDocument fixedDocument)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(fixedDocument);

            FinalizeWriter();
        }

        public override void Write(FixedDocument fixedDocument, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(fixedDocument, printTicket);

            FinalizeWriter();
        }

        public override void WriteAsync(FixedDocument fixedDocument)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocument);
        }

        public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocument, printTicket);
        }

        public override void WriteAsync(FixedDocument fixedDocument, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocument, userState);
        }

        public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocument, printTicket, userState);
        }

        public override void Write(FixedDocumentSequence fixedDocumentSequence)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(fixedDocumentSequence);

            FinalizeWriter();
        }

        public override void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.Write(fixedDocumentSequence, printTicket);

            FinalizeWriter();
        }

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocumentSequence);
        }

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocumentSequence, printTicket);
        }

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocumentSequence, userState);
        }

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket, object userState)
        {
            CheckDisposed();

            _xpsDocumentWriter.WriteAsync(fixedDocumentSequence, printTicket, userState);
        }

        public override void CancelAsync()
        {
            CheckDisposed();

            _xpsDocumentWriter.CancelAsync();
        }

        public override SerializerWriterCollator CreateVisualsCollator()
        {
            CheckDisposed();

            SerializerWriterCollator collator = _xpsDocumentWriter.CreateVisualsCollator();

            // swc will close these
            _xpsDocument = null;
            _xpsDocumentWriter = null;
            _package = null;

            return collator;
        }

        public override SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT, PrintTicket documentPT)
        {
            CheckDisposed();

            SerializerWriterCollator collator = _xpsDocumentWriter.CreateVisualsCollator(documentSequencePT, documentPT);

            // swc will close these
            _xpsDocument = null;
            _xpsDocumentWriter = null;
            _package = null;

            return collator;
        }

        public override event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired;

        public override event WritingProgressChangedEventHandler WritingProgressChanged;

        public override event WritingCompletedEventHandler WritingCompleted;

        public override event WritingCancelledEventHandler WritingCancelled;

        #endregion

        #region Private Methods

        private void xsw_WritingPrintTicketRequired(object sender, WritingPrintTicketRequiredEventArgs e)
        {
            WritingPrintTicketRequired?.Invoke(sender, e);
        }

        private void xsw_WritingProgressChanged(object sender, WritingProgressChangedEventArgs e)
        {
            WritingProgressChanged?.Invoke(sender, e);
        }

        private void xsw_WritingCompleted(object sender, WritingCompletedEventArgs e)
        {
            if ( WritingCompleted != null)
            {
                FinalizeWriter();
                WritingCompleted.Invoke(sender, e);
            }
        }

        private void xsw_WritingCancelled(object sender, WritingCancelledEventArgs e)
        {
            if ( WritingCancelled != null)
            {
                FinalizeWriter();
                WritingCancelled.Invoke(sender, e);
            }
        }

        private void CheckDisposed()
        {
            if (_xpsDocumentWriter == null)
            {
                throw new XpsSerializationException(SR.XpsSerializerFactory_WriterIsClosed);
            }
        }

        private void FinalizeWriter()
        {
            _xpsDocument.Close();
            _package.Close();
            _xpsDocument = null;
            _xpsDocumentWriter = null;
            _package = null;
        }

        #endregion

        #region Data

        private Package             _package;
        private XpsDocument         _xpsDocument;
        private XpsDocumentWriter   _xpsDocumentWriter;

        #endregion
    }
}
