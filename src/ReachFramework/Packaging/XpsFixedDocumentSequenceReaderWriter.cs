// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++



    Abstract:
        This file contains the definition for IXpsFixedDocumentSequenceReader
        and IXpsFixedDocumentSequenceWriter interfaces as well as definition
        and implementation of XpsFixedDocumentSequenceReaderWriter.  These
        interfaces and class are used for writing document sequence
        parts to a Xps package.


--*/
using System.IO;
using System.Collections.ObjectModel;
using System.IO.Packaging;
using System.Xml;
using System.Printing;

using MS.Internal.IO.Packaging.Extensions;
using PackUriHelper = System.IO.Packaging.PackUriHelper;

namespace System.Windows.Xps.Packaging
{
    #region IXpsFixedDocumentSequenceReader interface definition

    public interface IXpsFixedDocumentSequenceReader
    {
        #region Public methods

        IXpsFixedDocumentReader
        GetFixedDocument(
            Uri         documentSource
            );

        #endregion Public methods

        #region Public properties

        PrintTicket PrintTicket { get; }

        Uri Uri { get; }

        ReadOnlyCollection<IXpsFixedDocumentReader>  FixedDocuments { get; }
        XpsThumbnail
        Thumbnail{ get; }

        #endregion Public properties
    }

    #endregion IXpsFixedDocumentSequenceReader interface definition

    #region IXpsFixedDocumentSequenceWriter interface definition

    public interface IXpsFixedDocumentSequenceWriter
    {
        #region Public methods

        IXpsFixedDocumentWriter
        AddFixedDocument(
            );

        XpsThumbnail
        AddThumbnail(
            XpsImageType  imageType
            );

        void
        Commit(
            );

        #endregion Public methods

        #region Public properties

        PrintTicket PrintTicket { set; }

        Uri Uri { get; }

        #endregion Public properties
    }

    #endregion IXpsFixedDocumentSequenceWriter interface definition

    internal sealed class XpsFixedDocumentSequenceReaderWriter : XpsPartBase,
                        IXpsFixedDocumentSequenceReader,
                        IXpsFixedDocumentSequenceWriter,
                        INode,
                        IDisposable
    {
        #region Constructors

        internal
        XpsFixedDocumentSequenceReaderWriter(
            XpsManager    xpsManager,
            INode           parent,
            PackagePart     part
            )
            : base(xpsManager)
        {
            ArgumentNullException.ThrowIfNull(part);

            this.Uri = part.Uri;
            _metroPart = part;
            _partEditor = new XmlPartEditor(_metroPart);
            _documentCache = new List<IXpsFixedDocumentReader>();
            _documentsWritten = 0;
            _parentNode = parent;
            _hasParsedDocuments = false;
        }

        #endregion Constructors

        #region Public properties

        public PrintTicket PrintTicket
        {
            get
            {
                if( _printTicket == null )
                {
                    _printTicket = CurrentXpsManager.EnsurePrintTicket(Uri);
                }
                return _printTicket;
            }
            set
            {
                if(value != null)
                {
                    if (_isPrintTicketCommitted)
                    {
                        throw new XpsPackagingException(SR.ReachPackaging_PrintTicketAlreadyCommitted);
                    }
                    if (!value.GetType().Equals(typeof(PrintTicket)))
                    {
                        throw new XpsPackagingException(SR.ReachPackaging_NotAPrintTicket);
                    }
                    _printTicket = value.Clone();
                }
                else
                {
                    _printTicket = null;
                }
            }
        }

        public ReadOnlyCollection<IXpsFixedDocumentReader> FixedDocuments
        {
            get
            {
                UpdateDocumentCache();
                return new ReadOnlyCollection<IXpsFixedDocumentReader>(_documentCache);
            }
        }

        public
        XpsThumbnail
        Thumbnail
        {
            get
            {
                EnsureThumbnail();
                return _thumbnail;
            }
        }
        #endregion Public properties

        #region Public methods

        public
        IXpsFixedDocumentWriter
        AddFixedDocument(
            )
        {
            //
            // Create the part and coresponding writer
            //
            PackagePart metroPart = CurrentXpsManager.GenerateUniquePart(XpsS0Markup.FixedDocumentContentType);
            XpsFixedDocumentReaderWriter fixedDocument = new XpsFixedDocumentReaderWriter(CurrentXpsManager, this, metroPart,_documentsWritten + 1);


            //Here we used to add the fixed document to _documentCache, but _documentCache is never accessed if this object was created as an IXpsFixedDocumentSequenceWriter.
            //So instead keep a separate documentsWritten count and forget about the cache when using this method.
            _documentsWritten++;

            //
            // Write out FixedDocument markup
            //
            AddDocumentToSequence(fixedDocument.Uri);


            return fixedDocument;
        }

        public
        XpsThumbnail
        AddThumbnail(
            XpsImageType  imageType
            )
        {
            _thumbnail = CurrentXpsManager.AddThumbnail( imageType, this, Thumbnail );
            _metroPart.CreateRelationship( _thumbnail.Uri,
                                             TargetMode.Internal,
                                             XpsS0Markup.ThumbnailRelationshipName
                                           );
            return _thumbnail;
        }

        public
        IXpsFixedDocumentReader
        GetFixedDocument(
            Uri         documentUri
            )
        {
            UpdateDocumentCache();
            IXpsFixedDocumentReader fixedDocument  = null;
            //
            // Check the cache for the requested document
            //
            foreach (IXpsFixedDocumentReader reader in _documentCache)
            {
                if( documentUri == reader.Uri )
                {
                    fixedDocument = reader;                }
            }

            return fixedDocument;
        }

        public
        void
        Commit(
            )
        {
            CommitInternal();
        }

        internal
        override
        void
        CommitInternal(
            )
        {
            CommitPrintTicket();
            if (null != _partEditor)
            {
                ((INode)this).Flush();
                _partEditor.Close();


                _partEditor     = null;
                _metroPart      = null;

                _documentCache  = null;

                _documentsWritten = 0;

                _thumbnail      = null;

                _parentNode     = null;
                _hasParsedDocuments = false;
           }
        }



        internal
        void
        CollectSelfAndDependents(
            Dictionary<Uri,Uri>                     dependentList,
            List<PackageRelationshipSelector>       selectorList,
            XpsDigSigPartAlteringRestrictions       restrictions
            )
        {
            //
            // Add my self
            //
            dependentList[Uri] = Uri;

            //
            //  Add my dependents
            //
            CollectDependents( dependentList, selectorList,  restrictions);
}

        internal
        void
        CollectXmlPartsAndDepenedents(
            List<PackagePart>                       xmlPartList
            )
        {
            //
            // Add my self to be tested for V&E Markup
            //
            xmlPartList.Add(_metroPart);
            UpdateDocumentCache();
            // Add all documents
            foreach (IXpsFixedDocumentReader reader in _documentCache)
            {
                (reader as XpsFixedDocumentReaderWriter).CollectXmlPartsAndDepenedents(xmlPartList);
            }
        }

        #endregion Public methods

        #region Private methods

        private
        void
        AddDocumentToSequence(
            Uri         partUri
            )
        {
            _partEditor.PrepareXmlWriter(XpsS0Markup.FixedDocumentSequence, XpsS0Markup.DocumentSequenceNamespace);
            XmlTextWriter xmlWriter = _partEditor.XmlWriter;
            //
            // Write <Item Target="partUri"/>
            //
            String relativePath = XpsManager.MakeRelativePath(Uri, partUri);

            xmlWriter.WriteStartElement(XpsS0Markup.DocumentReference);
            xmlWriter.WriteAttributeString(XmlTags.Source, relativePath);
            xmlWriter.WriteEndElement();
        }

        private
        void
        CommitPrintTicket(
            )
        {
            //
            // Flush the PrintTicket if needed
            //
            if (!_isPrintTicketCommitted )
            {
                if(null != _printTicket)
                {
                    CurrentXpsManager.WritePrintTicket(this, _metroPart, _printTicket);
                }
                else
                {
                    CurrentXpsManager.WriteEmptyPrintTicket(this, _metroPart);
                }
                _isPrintTicketCommitted = true;
            }
        }

        private
        void
        UpdateDocumentCache()
        {
           if( !_hasParsedDocuments )
            {
                ParseDocuments();
                _hasParsedDocuments = true;
            }
        }

        private
        void
        ParseDocuments()
        {
            using (Stream stream = _metroPart.GetStream(FileMode.Open))
            {
                //
                // If the stream is empty there are no documents to parse
                //
                if (stream.Length > 0)
                {
                    XmlTextReader reader = new XmlTextReader(stream);

                    while (reader.Read())
                    {
                        if ((!MS.Internal.ReachAppContextSwitches.OptOutOfXpsPageSignatureCoverageEnforcement &&
                             reader.NodeType == XmlNodeType.Element &&
                             reader.LocalName == XpsS0Markup.DocumentReference &&
                             reader.NamespaceURI == XpsS0Markup.DocumentSequenceNamespace) ||
                            (MS.Internal.ReachAppContextSwitches.OptOutOfXpsPageSignatureCoverageEnforcement &&
                             reader.NodeType == XmlNodeType.Element && reader.Name == XpsS0Markup.DocumentReference))
                        {
                            string attribute = reader.GetAttribute(XmlTags.Source);
                            if (attribute != null)
                            {
                                Uri relativeUri = new Uri(attribute, UriKind.Relative);
                                //This routine properly adds DocumentReaderWriter to the _documentCache
                                AddDocumentToCache(PackUriHelper.ResolvePartUri(Uri, relativeUri));
                            }
                        }
                    }
                }
            }

        }

        private
        void
        CollectDependents(
            Dictionary<Uri,Uri>                     dependents,
            List<PackageRelationshipSelector>       selectorList,
            XpsDigSigPartAlteringRestrictions       restrictions
            )
        {
            UpdateDocumentCache();
            // Add all documents
            foreach( IXpsFixedDocumentReader reader in _documentCache)
            {
                (reader as XpsFixedDocumentReaderWriter).
                    CollectSelfAndDependents(
                        dependents,
                        selectorList,
                        restrictions);
            }
        }

        private
        void
        EnsureThumbnail()
        {
            if( _thumbnail == null )
            {
                _thumbnail = CurrentXpsManager.EnsureThumbnail( this, _metroPart );
            }
        }

        private
        IXpsFixedDocumentReader
        AddDocumentToCache(Uri documentUri)
        {
            //
            // Retrieve the requested part from the package
            //
            PackagePart documentPart = CurrentXpsManager.GetPart(documentUri);
            if (documentPart == null)
            {
                 throw new XpsPackagingException(SR.ReachPackaging_PartNotFound);
            }

            //
            // If the part is not a fixed document then throw an exception
            //
            if (!documentPart.ValidatedContentType().AreTypeAndSubTypeEqual(XpsS0Markup.FixedDocumentContentType))
            {
                throw new XpsPackagingException(SR.ReachPackaging_NotAFixedDocument);
            }

            //
            // Create the reader/writer for the part
            //
            IXpsFixedDocumentReader  fixedDocument = new XpsFixedDocumentReaderWriter(CurrentXpsManager, null, documentPart, _documentCache.Count+1);

            //
            // Cache the new reader/writer for later
            //
            _documentCache.Add( fixedDocument );
            return fixedDocument;
        }


        #endregion Private methods

        #region Private data

        private PackagePart _metroPart;
        private PrintTicket _printTicket;

        private XmlPartEditor _partEditor;

        private List<IXpsFixedDocumentReader>_documentCache;

        //
        // This variable is used to keep a count of pages written via AddFixedDocument
        //
        private int _documentsWritten = 0;

        //
        // This variable flags whether the PrintTicket property is
        // committed.  A writer can only commit this property once.
        //
        private bool _isPrintTicketCommitted;

        //
        // These variables are used to keep track of the parent
        // and current child of this node for walking up and
        // down the current tree.  This is used be the flushing
        // policy to do interleave flushing of parts correctly.
        //
        private INode _parentNode;

        //
        // This variable flags wehter the documentCashe
        // has been populated by parsing the part for dependent documents
        private bool _hasParsedDocuments;

        private XpsThumbnail _thumbnail;

        #endregion Private data

        #region Internal properties

        internal System.Xml.XmlWriter XmlWriter
        {
            get
            {
                _partEditor.DoesWriteStartEndTags = false;
                return _partEditor.XmlWriter;
            }
        }

        #endregion Internal properties

        #region INode implementation

        void
        INode.Flush(
            )
        {
            //
            // Commit the PrintTicket (if necessary)
            //
            CommitPrintTicket();

            //
            // Create the relationship between the package and the tumbnail
            //
            if( _thumbnail != null )
            {
                _thumbnail = null;
            }
}

        void
        INode.CommitInternal(
            )
        {
            CommitInternal();
        }

        PackagePart
        INode.GetPart(
            )
        {
            return _metroPart;
        }

        #endregion INode implementation

        #region IDisposable implementation

        void
        IDisposable.Dispose(
            )
        {
            CommitInternal();
        }

        #endregion IDisposable implementation
    }
}
