// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Xps.Packaging;
using System.Printing;

namespace System.Windows.Xps.Serialization
{
    internal enum XpsDocumentEventType
    {
        None  = 0,
        AddFixedDocumentSequencePre = 1,
        AddFixedDocumentSequencePost = 13,
        AddFixedDocumentPre = 2,
        AddFixedDocumentPost = 5,
        AddFixedPagePre = 3,
        AddFixedPagePost = 4,
        AddFixedDocumentSequencePrintTicketPre = 7,
        AddFixedDocumentSequencePrintTicketPost = 12,
        AddFixedDocumentPrintTicketPre = 8,
        AddFixedDocumentPrintTicketPost = 11,
        AddFixedPagePrintTicketPre = 9,
        AddFixedPagePrintTicketPost = 10,
        XpsDocumentCancel = 6,

    };

    internal class XpsDriverDocEventManager
    {
        #region Constructor
        public
        XpsDriverDocEventManager(
            XpsSerializationManager     manager
            )
        {
            this._manager = manager;

            _documentEvent = XpsDocumentEventType.None;
            _currentCount  = 0;
            _currentPage   = 0;
            _currentDocSequence = 0;
            _currentFixedDocument = 0;
            _printTicket = null;
            _printTicketLevel = PrintTicketLevel.None;
        }
        #endregion Constructor

        internal
        void
        ForwardPackagingProgressEvent(
            Object                     sender,
            PackagingProgressEventArgs e
            )
        {
            switch (e.Action)
            {
                case PackagingAction.AddingDocumentSequence:
                {
                    _currentDocSequence = 1;
                    _currentFixedDocument = 0;
                    _currentPage = 0;

                    _currentCount = _currentDocSequence;
                    _documentEvent = XpsDocumentEventType.AddFixedDocumentSequencePre;

                    OnXpsDriverDocEvent();
                    break;
                }
                case PackagingAction.DocumentSequenceCompleted:
                {
                    _currentCount = _currentDocSequence;
                    _documentEvent = XpsDocumentEventType.AddFixedDocumentSequencePost;

                    OnXpsDriverDocEvent();
                    break;
                }
                case PackagingAction.AddingFixedDocument:
                {
                    _currentFixedDocument++;
                    _currentPage = 0;

                    _currentCount = _currentFixedDocument;
                    _documentEvent = XpsDocumentEventType.AddFixedDocumentPre;

                    OnXpsDriverDocEvent();
                    break;
                }
                case PackagingAction.FixedDocumentCompleted:
                {
                    _currentCount = _currentFixedDocument;
                    _documentEvent = XpsDocumentEventType.AddFixedDocumentPost;

                    OnXpsDriverDocEvent();
                    break;
                }
                case PackagingAction.AddingFixedPage:
                {
                    _currentPage++;

                    _currentCount = _currentPage;
                    _documentEvent = XpsDocumentEventType.AddFixedPagePre;

                    OnXpsDriverDocEvent();
                    break;
                }
                case PackagingAction.FixedPageCompleted:
                {
                    _documentEvent = XpsDocumentEventType.AddFixedPagePost;
                    for (int i = e.NumberCompleted; i > 0; i--)
                    {
                        _currentCount = _currentPage - i + 1;
                        OnXpsDriverDocEvent();
                    }
                    break;
                }
                default:
                {
                    break;
                }
            }
        }

        internal
        void
        ForwardUserPrintTicket(
            Object                                          sender,
            XpsSerializationPrintTicketRequiredEventArgs    e
        )
        {
            Boolean mustCallXpsDriverDocEvent = true;

            _printTicket = e.PrintTicket;
            _printTicketLevel = e.PrintTicketLevel;

            switch (_printTicketLevel)
            {
                case PrintTicketLevel.FixedDocumentSequencePrintTicket:
                {
                    _currentCount = _currentDocSequence;
                    _documentEvent = XpsDocumentEventType.AddFixedDocumentSequencePrintTicketPre;
                    break;
                }
                case PrintTicketLevel.FixedDocumentPrintTicket:
                {
                    _currentCount = _currentFixedDocument;
                    _documentEvent = XpsDocumentEventType.AddFixedDocumentPrintTicketPre;
                    break;
                }
                case PrintTicketLevel.FixedPagePrintTicket:
                {
                    _currentCount = _currentPage + 1;
                    _documentEvent = XpsDocumentEventType.AddFixedPagePrintTicketPre;
                    break;
                }
                default:
                {
                    mustCallXpsDriverDocEvent = false;
                    break;
                }
            }

            if (mustCallXpsDriverDocEvent)
            {
                XpsSerializationXpsDriverDocEventArgs xpsEventArgs = OnXpsDriverDocEvent();

                if (xpsEventArgs.Modified)
                {
                    e.PrintTicket = xpsEventArgs.PrintTicket;
                }
            }
        }

        internal
        void
        ForwardSerializationCompleted(
            object                              sender,
            XpsSerializationCompletedEventArgs e
            )
        {
            if (e.Cancelled)
            {
                _documentEvent = XpsDocumentEventType.XpsDocumentCancel;

                OnXpsDriverDocEvent();
            }
        }

        private XpsSerializationXpsDriverDocEventArgs OnXpsDriverDocEvent()
        {
            XpsSerializationXpsDriverDocEventArgs e = new XpsSerializationXpsDriverDocEventArgs(_documentEvent,
                                                                                                _currentCount,
                                                                                                _printTicket);
            _manager.OnXpsDriverDocEvent(e);

            return e;
        }

        private
        XpsSerializationManager         _manager;

        private
        XpsDocumentEventType            _documentEvent;

        private
        int                             _currentCount;

        private
        int                             _currentPage;

        private
        int                             _currentDocSequence;

        private
        int                             _currentFixedDocument;

        private
        PrintTicket                     _printTicket;

        private
        PrintTicketLevel                _printTicketLevel;

    };

    internal
    delegate
    void
    XpsSerializationXpsDriverDocEventHandler(
        object sender,
        XpsSerializationXpsDriverDocEventArgs e
        );

    internal class XpsSerializationXpsDriverDocEventArgs :
                   EventArgs
    {
        public
        XpsSerializationXpsDriverDocEventArgs(
            XpsDocumentEventType    documentEvent,
            int                     currentCount,
            PrintTicket             printTicket
            )
        {
            _currentCount = currentCount;
            _documentEvent = documentEvent;
            _printTicket = printTicket;
            _modified = false;
        }

        public
        int
        CurrentCount
        {
            get
            {
                return _currentCount;
            }
        }

        public
        PrintTicket
        PrintTicket
        {
            set
            {
                _printTicket = value;
                _modified = true;
            }

            get
            {
                return _printTicket;
            }
        }

        public
        XpsDocumentEventType
        DocumentEvent
        {
            get
            {
                return _documentEvent;
            }
        }

        internal
        bool
        Modified
        {
            get
            {
                return _modified;
            }
        }

        private
        XpsDocumentEventType _documentEvent;

        private
        int                 _currentCount;

        private
        PrintTicket         _printTicket;

        private
        bool                _modified;

    };
}
