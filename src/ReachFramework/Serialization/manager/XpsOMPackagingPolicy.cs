// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using MS.Internal;
using MS.Internal.PrintWin32Thunk;
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Printing;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security;
using System.Text;
using System.Windows.Xps.Serialization;
using System.Windows.Xps.Serialization.RCW;
using System.Xml;

namespace System.Windows.Xps.Packaging
{
    internal class XpsOMPackagingPolicy : BasePackagingPolicy
    {
        private const int INITIAL_FONTCACHE_CAPACITY = 11;
#region Constructor
        internal XpsOMPackagingPolicy(IXpsDocumentPackageTarget packageTarget)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

#endregion Constructor
#region internal XPSOM Methods
        internal void EnsureXpsOMPackageWriter()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        internal void CloseXpsOMPackageWriter()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        internal void StartNewDocument()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        internal void ReleaseXpsOMWriterForFixedDocument()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

#endregion
#region internal properties
        internal Size FixedPageSize
        {
            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        internal bool IsValid
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        internal object PrintQueueReference
        {
            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

#endregion
#region BasePackagingPolicy methods
        /// <summary>
        /// This method must be implemented from abstract class BasePackagingPolicy,
        /// Since we don't use XmlWriters in XpsOM printing for FixedDocumentSequence we should never
        /// be calling this method, if we do, then it is a mistake and we should get an exception
        /// </summary>
        public override XmlWriter AcquireXmlWriterForFixedDocumentSequence()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This method must be implemented from abstract class BasePackagingPolicy,
        /// Since we don't use XmlWriters in XpsOM printing for FixedDocumentSequence we should never
        /// be calling this method, if we do, then it is a mistake and we should get an exception
        /// </summary>
        public override void ReleaseXmlWriterForFixedDocumentSequence()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This method must be implemented from abstract class BasePackagingPolicy,
        /// Since we don't use XmlWriters in XpsOM printing for FixedDocument we should never
        /// be calling this method, if we do, then it is a mistake and we should get an exception
        /// </summary>
        public override XmlWriter AcquireXmlWriterForFixedDocument()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This method must be implemented from abstract class BasePackagingPolicy,
        /// Since we don't use XmlWriters in XpsOM printing for FixedDocument we should never
        /// be calling this method, if we do, then it is a mistake and we should get an exception
        /// </summary>
        public override void ReleaseXmlWriterForFixedDocument()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override XmlWriter AcquireXmlWriterForFixedPage()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void ReleaseXmlWriterForFixedPage()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// When creating a new resource a relationship must be created between the resource
        /// and the page that references it, XpsOM does this automatically for us when we reference
        /// the resource, the serialization engine will still try to call into us, so no-op
        /// </summary>
        public override void RelateResourceToCurrentPage(Uri targetUri, string relationshipName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// WPF has never had support for restricted fonts, XpsPackagingPolicy's implementation
        /// is essentially a no-op, so we'll do the same
        /// </summary>
        public override void RelateRestrictedFontToCurrentDocument(Uri targetUri)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override XmlWriter AcquireXmlWriterForPage()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override XmlWriter AcquireXmlWriterForResourceDictionary()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override IList<string> AcquireStreamForLinkTargets()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void PreCommitCurrentPage()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void PersistPrintTicket(PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This is never called during printing, but we must implement it from
        /// abstract class BasePackagingPolicy
        /// </summary>
        public override XpsResourceStream AcquireResourceStreamForXpsFont()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override XpsResourceStream AcquireResourceStreamForXpsFont(string resourceId)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This is never called during printing, but we must implement it from
        /// abstract class BasePackagingPolicy
        /// </summary>
        public override void ReleaseResourceStreamForXpsFont()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void ReleaseResourceStreamForXpsFont(string resourceId)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <SecurityNote>
        /// Critical: Calls into COM
        /// Safe: Does not expose critical resources to the caller
        /// </SecurityNote>
        [SecuritySafeCritical]
        private void ReleaseFontResource(Uri uri)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override XpsResourceStream AcquireResourceStreamForXpsImage(string resourceId)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void ReleaseResourceStreamForXpsImage()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override XpsResourceStream AcquireResourceStreamForXpsColorContext(string resourceId)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void ReleaseResourceStreamForXpsColorContext()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This is never called during printing, but we must implement it from
        /// abstract class BasePackagingPolicy
        /// </summary>
        public override XpsResourceStream AcquireResourceStreamForXpsResourceDictionary(string resourceId)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        /// <summary>
        /// This is never called during printing, but we must implement it from
        /// abstract class BasePackagingPolicy
        /// </summary>
        public override void ReleaseResourceStreamForXpsResourceDictionary()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override Uri CurrentFixedDocumentUri
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override Uri CurrentFixedPageUri
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

#endregion
#region private methods
        private void Initialize()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private void Invalidate()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private IOpcPartUri GenerateIOpcPartUri(ContentType contentType)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private IOpcPartUri GenerateIOpcPartUri(Uri uri)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private Uri GenerateUriForObfuscatedFont()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private IXpsOMPrintTicketResource GeneratePrintTicketResource(ContentType contentType, PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private XPS_IMAGE_TYPE GetXpsImageTypeFromContentType(ContentType contentType)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private void AddCurrentPageToPackageWriter()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private void SetHyperlinkTargetsForCurrentPage()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        private const int TRUE = 1;
        private const int FALSE = 0;
#endregion
    }
}
