// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


    Abstract:
        This file contains the definition for IXpsFixedPageReader
        and IXpsFixedPageWriter interfaces as well as definition
        and implementation of XpsFixedPageReaderWriter.  These
        interfaces and class are used for writing fixed page
        parts to a Xps package.


--*/
using System.IO;
using System.IO.Packaging;
using System.Xml;
using System.Printing;

using System.Windows.Xps.Serialization;

using MS.Internal;
using MS.Utility;

using MS.Internal.IO.Packaging.Extensions;
using PackageRelationship = System.IO.Packaging.PackageRelationship;
using PackUriHelper = System.IO.Packaging.PackUriHelper;

namespace System.Windows.Xps.Packaging
{
    #region IXpsFixedPageReader interface definition

    public  interface IXpsFixedPageReader:
                      IStoryFragmentProvider
    {
        #region Public methods

        XpsResource
        GetResource(
            Uri         resourceUri
            );

        XpsFont
        GetFont(
            Uri         uri
            );

        XpsColorContext
        GetColorContext(
            Uri         uri
            );

        XpsResourceDictionary
        GetResourceDictionary(
            Uri         uri
            );

        XpsImage
        GetImage(
            Uri         uri
            );

        #endregion Public methods

        #region Public properties

        PrintTicket PrintTicket { get; }

        Uri Uri { get; }

        XmlReader XmlReader { get; }

        int PageNumber { get; }

        ICollection<XpsFont>
        Fonts{ get; }

        ICollection<XpsColorContext>
        ColorContexts{ get; }

        ICollection<XpsResourceDictionary>
        ResourceDictionaries{ get; }

        ICollection<XpsImage>
        Images{ get; }

        XpsThumbnail
        Thumbnail{ get; }

        XpsStructure
        StoryFragment{ get; }
        #endregion Public properties
    }

    #endregion IXpsFixedPageReader interface definition

    #region IXpsFixedPageWriter interface definition

    public interface IXpsFixedPageWriter:
                     IStoryFragmentProvider
    {
        #region Public methods

        XpsResource
        AddResource(
            Type        resourceType,
            Uri         resourceUri
            );

        XpsFont
        AddFont(
            );

        XpsFont
        AddFont(
            bool        obfuscate
            );

        XpsFont
        AddFont(
            bool        obfuscate,
            bool        addRestrictedRelationship
            );
        XpsColorContext
        AddColorContext(
            );

        XpsResourceDictionary
        AddResourceDictionary(
            );

        XpsImage
        AddImage(
            string      mimeType
            );

        XpsImage
        AddImage(
            XpsImageType      imageType
            );

        XpsThumbnail
        AddThumbnail(
            XpsImageType  imageType
            );


        void
        Commit();

        #endregion Public methods

        #region Public properties

        PrintTicket PrintTicket { set; }

        Uri Uri { get; }

        XmlWriter XmlWriter { get; }

        int PageNumber { get; }

        IList<String> LinkTargetStream { get; }

        #endregion Public properties
    }

    #endregion IXpsFixedPageWriter interface definition

    internal sealed class XpsFixedPageReaderWriter :
                          XpsPartBase,
                          IXpsFixedPageReader,
                          IXpsFixedPageWriter,
                          INode,
                          IDisposable
    {
        #region Constructor

        internal
        XpsFixedPageReaderWriter(
            XpsManager                   xpsManager,
            XpsFixedDocumentReaderWriter parent,
            PackagePart                  part,
            IList<String>                linkTargetStream,
            int                          pageNumber
            )
            : base(xpsManager)
        {
            ArgumentNullException.ThrowIfNull(part);

            this.Uri = part.Uri;
            _metroPart = part;
            _partEditor = new XmlPartEditor(_metroPart);
            _linkTargetStream = linkTargetStream;
            _pageNumber = pageNumber;

#if !(RESOURCESTREAM_USING_PART)
            //
            // Setup the xml writers
            //
            _resourceStream = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            _resourceXmlWriter = new XmlTextWriter(_resourceStream);
            _resourceDictionaryStream = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            _resourceDictionaryXmlWriter = new XmlTextWriter(_resourceDictionaryStream);

            _pageStream = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            _pageXmlWriter = new XmlTextWriter(_pageStream);

#endif
            _fontCache = new Dictionary<Uri, XpsFont>(MS.Internal.UriComparer.Default);
            _colorContextCache = new Dictionary<Uri, XpsColorContext>();
            _resourceDictionaryCache = new Dictionary<Uri, XpsResourceDictionary>();
            _imageCache = new Dictionary<Uri, XpsImage>();
            _resourceCache = new Dictionary<Uri, XpsResource>();
            _parentNode = parent;
            _currentChildren = new List<INode>();
        }

        #endregion Constructor

        #region Public properties

        public PrintTicket PrintTicket
        {
            get
            {
                if( _printTicket == null )
                {
                    _printTicket = CurrentXpsManager.EnsurePrintTicket( Uri );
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

        public XmlWriter XmlWriter
        {
            get
            {
                _partEditor.DoesWriteStartEndTags = false;
                return _partEditor.XmlWriter;
            }
        }

        public XmlReader XmlReader
        {
            get
            {
                return _partEditor.XmlReader;
            }
        }

        public IList<String> LinkTargetStream
        {
            get
            {
                return _linkTargetStream;
            }
        }

       public int PageNumber
        {
            get
            {
                return _pageNumber;
            }
        }

        public XmlWriter ResourceDictionaryXmlWriter
        {
            get
            {
#if RESOURCESTREAM_USING_PART
                System.Xml.XmlWriter xmlWriter = null;

                if (null == m_metroResourcePart)
                {
                    m_metroResourcePart = CurrentXpsManager.GenerateUniquePart(XpsManager.ResourceDictionaryContentType);
                    if (null != m_metroResourcePart)
                    {
                        m_resourcePartEditor = new XmlPartEditor(m_metroResourcePart);
                        if (null != m_resourcePartEditor)
                        {
                            m_resourcePartEditor.DoesWriteStartEndTags = false;
                        }
                    }
                }

                if (null != m_resourcePartEditor)
                {
                    xmlWriter = m_resourcePartEditor.XmlWriter;
                }

                return xmlWriter;
#else
                return _resourceXmlWriter;
#endif
            }
        }

#if RESOURCESTREAM_USING_PART
        public Uri ResourceDictionaryUri
        {
            get
            {
                Uri uri = null;

                if (null != m_metroResourcePart)
                {
                    uri = m_metroResourcePart.Uri;
                }

                return uri;
            }
        }
#endif

        public ICollection<XpsFont>
        Fonts
        {
            get
            {
                UpdateResourceCache();
                return _fontCache.Values;
            }
        }

        public ICollection<XpsColorContext>
        ColorContexts
        {
            get
            {
                UpdateResourceCache();
                return _colorContextCache.Values;
            }
        }


        public ICollection<XpsResourceDictionary>
        ResourceDictionaries
        {
            get
            {
                UpdateResourceCache();
                return _resourceDictionaryCache.Values;
            }
        }


        public ICollection<XpsImage>
        Images
        {
            get
            {
                UpdateResourceCache();
                return _imageCache.Values;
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

        public
        XpsStructure
        StoryFragment
        {
            get
            {
                UpdateResourceCache();
                return _storyFragment;
            }
        }

        #endregion Public properties

        #region Public methods

        public
        void
        AddRelationship(
            Uri         targetUri,
            string      relationshipName
            )
        {
            //
            // Add the relationship using a relative path to this page.
            //
            string relativePath = XpsManager.MakeRelativePath(this.Uri, targetUri);

            //
            // We can not read from the file to do validation
            // when streaming
            //
            if (!CurrentXpsManager.Streaming)
            {
                foreach (PackageRelationship rel in _metroPart.GetRelationships())
                {
                    if (rel.TargetUri.Equals(relativePath))
                    {
                        //
                        // Relationship already exists
                        //
                        return;
                    }
                }
            }

            _metroPart.CreateRelationship(new Uri(relativePath, UriKind.Relative),
                                               TargetMode.Internal,
                                               relationshipName);
        }

        public
        XpsResource
        AddResource(
            Type        resourceType,
            Uri         resourceUri
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }

            //
            // Create the part and writer
            //
            PackagePart metroPart = null;
            if( resourceUri != null )
            {
                metroPart = this.CurrentXpsManager.GetPart(resourceUri);
                if (metroPart == null)
                {
                    metroPart = GeneratePartForResourceType(resourceType, resourceUri);
                }
            }

            XpsResource xpsResource;
            if( resourceType == typeof( XpsImage ) )
            {
                xpsResource = AddImage(metroPart);
            }
            else if( resourceType == typeof( XpsFont ) )
            {
                xpsResource = AddFont(metroPart);
            }
            else if( resourceType == typeof( XpsColorContext ) )
            {
                xpsResource = AddColorContext(metroPart);
            }
            else if( resourceType == typeof( XpsResourceDictionary ) )
            {
                xpsResource = AddResourceDictionary(metroPart);
             }
            else
            {
                if (metroPart == null)
                {
                    if( resourceUri == null )
                    {
                        metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.ResourceContentType);
                    }
                }
                xpsResource = new XpsResource(CurrentXpsManager, this, metroPart);
                _resourceCache[xpsResource.Uri] = xpsResource;

                 //
                // Add the relationship
                //
                string resourcePath = XpsManager.MakeRelativePath(this.Uri, metroPart.Uri);
                //
                // Keep a reference to the child around
                //
                _currentChildren.Add(xpsResource);

                _metroPart.CreateRelationship(new Uri(resourcePath, UriKind.Relative),
                                           TargetMode.Internal,
                                           XpsS0Markup.ResourceRelationshipName);
}

            return xpsResource;
        }

        public
        XpsStructure
        AddStoryFragment(
            )
        {
            if (this.StoryFragment != null)
            {
                // StoryFragments already available for this FixedPage
                throw new XpsPackagingException(SR.ReachPackaging_MoreThanOneStoryFragment);
            }

            Uri pageUri = this.CurrentXpsManager.CreateFragmentUri(PageNumber);
            //
            // Create the part and writer
            //
            PackagePart metroPart = this.CurrentXpsManager.GeneratePart(
                        XpsS0Markup.StoryFragmentsContentType,
                        pageUri);

            _storyFragment = new XpsStructure(CurrentXpsManager, this, metroPart);

            //
            // Create the relationship between the document and the document-structure
            // Not in INode.Flush because IXpsFixedPageReader has no commit.
            //
            string storyFragmentPath = XpsManager.MakeRelativePath(this.Uri, _storyFragment.Uri);

            _metroPart.CreateRelationship(new Uri(storyFragmentPath, UriKind.Relative),
                                             TargetMode.Internal,
                                             XpsS0Markup.StoryFragmentsRelationshipName
                                           );

            return _storyFragment;
        }


        public
        XpsResource
        GetResource(
            Uri         resourceUri
            )
        {
            UpdateResourceCache();
            XpsResource xpsResource = null;
            if (_imageCache.ContainsKey(resourceUri))
            {
                xpsResource =  (XpsResource)_imageCache[resourceUri];
            }
            else if(_fontCache.ContainsKey(resourceUri))
            {
                xpsResource =  (XpsResource)_fontCache[resourceUri];
            }
            else if(_colorContextCache.ContainsKey(resourceUri))
            {
                xpsResource =  (XpsResource)_colorContextCache[resourceUri];
            }
            else if(_resourceDictionaryCache.ContainsKey(resourceUri))
            {
                xpsResource =  (XpsResource)_resourceDictionaryCache[resourceUri];
            }
            else if(_resourceCache.ContainsKey(resourceUri) )
            {
                xpsResource =  (XpsResource)_resourceCache[resourceUri];
            }


            return xpsResource;
        }

        public
        XpsFont
        AddFont(
            )
        {
            XpsFont xpsFont = AddFont(true);

            return xpsFont;
        }

        public
        XpsFont
        AddFont(
            bool        obfuscate
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }

            PackagePart metroPart = null;

            //
            // Create the part and writer
            //
            if( obfuscate )
            {
                metroPart = this.CurrentXpsManager.GenerateObfuscatedFontPart();
            }
            else
            {
                metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.FontContentType);
            }

            return AddFont(metroPart);
}


        public
        XpsFont
        AddFont(
            bool        obfuscate,
            bool        addRestrictedRelationship
            )
        {
            XpsFont xpsFont = AddFont( obfuscate );
            if( addRestrictedRelationship )
            {
                _parentNode.AddRelationship(xpsFont.Uri, XpsS0Markup.RestrictedFontRelationshipType);
                xpsFont.IsRestricted = true;
            }
            return xpsFont;
        }



        public
        XpsColorContext
        AddColorContext(
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }

            //
            // Create the part and writer
            //
            PackagePart metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.ColorContextContentType);

            return AddColorContext(metroPart);
        }

        public
        XpsResourceDictionary
        AddResourceDictionary(
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }

            //
            // Create the part and writer
            //
            PackagePart metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.ResourceDictionaryContentType);
            return AddResourceDictionary(metroPart);
        }

        public
        XpsThumbnail
        AddThumbnail(
            XpsImageType imageType
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }
            _thumbnail = CurrentXpsManager.AddThumbnail( imageType, this, Thumbnail );
            _currentChildren.Add( _thumbnail );
            _metroPart.CreateRelationship( _thumbnail.Uri,
                                           TargetMode.Internal,
                                           XpsS0Markup.ThumbnailRelationshipName);
            return _thumbnail;
        }

        public
        XpsFont
        GetFont(
            Uri         uri
            )
        {
            UpdateResourceCache();
            XpsFont xpsFont = null;
            if (_fontCache.ContainsKey(uri))
            {
                xpsFont =  _fontCache[uri];
            }
            return xpsFont;
        }

        public
        XpsColorContext
        GetColorContext(
            Uri         uri
            )
        {
            UpdateResourceCache();
            XpsColorContext xpsColorContext = null;
            if (_colorContextCache.ContainsKey(uri))
            {
                xpsColorContext =  _colorContextCache[uri];
            }
            return xpsColorContext;
        }

        public
        XpsResourceDictionary
        GetResourceDictionary(
            Uri         uri
            )
        {
            UpdateResourceCache();
            XpsResourceDictionary xpsResourceDictionary = null;
            if (_resourceDictionaryCache.ContainsKey(uri))
            {
                xpsResourceDictionary =  _resourceDictionaryCache[uri];
            }
            return xpsResourceDictionary;
        }
        public
        XpsImage
        AddImage(
            XpsImageType      imageType
            )
        {
            return AddImage( XpsManager.ImageTypeToString(imageType) );
        }

        public
        XpsImage
        AddImage(
            string  mimeType
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }
            ArgumentNullException.ThrowIfNull(mimeType);
            if (0 == mimeType.Length)
            {
                throw new ArgumentException(SR.ReachPackaging_InvalidType);
            }

            return AddImage(new ContentType(mimeType));
        }


        internal
        XpsImage
        AddImage(
            ContentType mimeType
            )
        {
            if (null == _metroPart)
            {
                throw new ObjectDisposedException("FixedPageReader");
            }
            ArgumentNullException.ThrowIfNull(mimeType);
            if (ContentType.Empty.AreTypeAndSubTypeEqual(mimeType))
            {
                throw new ArgumentException(SR.Format(SR.ReachPackaging_InvalidContentType, mimeType.ToString()));
            }

            if (!XpsManager.SupportedImageType(mimeType))
            {
                throw new XpsPackagingException(SR.ReachPackaging_UnsupportedImageType);
            }

            //
            // Create the part and writer
            //
            PackagePart metroPart = this.CurrentXpsManager.GenerateUniquePart(mimeType);
            return AddImage(metroPart);
}


        public
        XpsImage
        GetImage(
            Uri         uri
            )
        {
            UpdateResourceCache();
            XpsImage xpsImage = null;
            if (_imageCache.ContainsKey(uri))
            {
                xpsImage =  _imageCache[uri];
            }

            return xpsImage;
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
            Toolbox.EmitEvent(EventTrace.Event.WClientDRXCommitPageBegin);

            CommitPrintTicket();
            if (_partEditor != null)
            {
                _parentNode.CurrentPageCommitted();
                ((INode)this).Flush();
                _partEditor.Close();


#if RESOURCESTREAM_USING_PART
                m_resourcePartEditor.Close();

                m_resourcePartEditor = null;
                m_metroResourcePart = null;
#endif

                _partEditor = null;
                _metroPart = null;

                _parentNode = null;
                _currentChildren = null;
            }
#if !RESOURCESTREAM_USING_PART
            _pageStream?.Close();
#endif
            Toolbox.EmitEvent(EventTrace.Event.WClientDRXCommitPageEnd);
        }



        internal
        void
        CollectSelfAndDependents(
            Dictionary<Uri,Uri>                 dependentList,
            List<PackageRelationshipSelector>   selectorList,
             XpsDigSigPartAlteringRestrictions   restrictions
            )
        {
            //
            // Add this Page
            //
            dependentList[Uri] = Uri;

            AddRelationshipTypes(selectorList);



            //
            // Collect this pages dependants
            //
            CollectDependents(dependentList );
}

        internal
        void
        CollectXmlPartsAndDepenedents(
            List<PackagePart> xmlPartList
            )
        {
            //
            // Add my self to be tested for V&E Markup
            //
            xmlPartList.Add(_metroPart);
            UpdateResourceCache();
            //
            // Add all XpsResourceDictionarys
            //
            foreach (XpsResourceDictionary resourceDictionary in _resourceDictionaryCache.Values)
            {
                xmlPartList.Add(((INode)resourceDictionary).GetPart());
            }
            if (_storyFragment != null)
            {
                xmlPartList.Add(((INode)_storyFragment).GetPart());
            }
        }

        internal
        void
        CollectDependents(
            Dictionary<Uri,Uri> dependents
             )
        {
            UpdateResourceCache();
            //
            // Add all XpsImages
            //
            foreach( Uri uri in _imageCache.Keys)
            {
                dependents[uri] =  uri;
            }
            //
            // Add all XpsFonts
            //
            foreach( Uri uri in _fontCache.Keys)
            {
                dependents[uri] = uri;
            }
            //
            // Add all XpsColorContexts
            //
            foreach( Uri uri in _colorContextCache.Keys)
            {
                dependents[uri] = uri;
            }
            //
            // Add all XpsResourceDictionarys
            //
            foreach( Uri uri in _resourceDictionaryCache.Keys)
            {
                dependents[uri] = uri;
            }

            //
            // Add any generic resources
            //
            foreach( Uri uri in _resourceCache.Keys)
            {
                dependents[uri] = uri;
            }

            if (_storyFragment != null)
            {
                dependents[_storyFragment.Uri] = _storyFragment.Uri;
             }


            //
            // Add thumbnail
            //
            EnsureThumbnail();
            if( _thumbnail != null )
            {
                dependents[_thumbnail.Uri] = _thumbnail.Uri;
            }
         }

        #endregion Public methods

        #region Private methods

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
        UpdateResourceCache()
        {
            if( !_hasParsedResources )
            {
                ParseResources();
                 _hasParsedResources = true;
           }
        }

        private
        void
        ParseResources()
        {
            //
            // Collect Restricted Fonts
            //
            PackagePart parentPart = ((INode)_parentNode).GetPart();
            Dictionary<Uri,PackageRelationship> restictedFontRels = new Dictionary<Uri,PackageRelationship>(MS.Internal.UriComparer.Default);
            foreach(  PackageRelationship rel in parentPart.GetRelationshipsByType(XpsS0Markup.RestrictedFontRelationshipType) )
            {
               Uri absUri = PackUriHelper.ResolvePartUri(parentPart.Uri, rel.TargetUri);
               restictedFontRels[absUri] = rel;
            }
            foreach(  PackageRelationship rel in _metroPart.GetRelationships() )
            {
                Uri absUri = PackUriHelper.ResolvePartUri(Uri, rel.TargetUri);
                PackagePart part = CurrentXpsManager.GetPart(absUri);
                //
                // if its an image
                //
                if(
                     XpsManager.SupportedImageType(part.ValidatedContentType())
                     && rel.RelationshipType == XpsS0Markup.ResourceRelationshipName
                   )

                {
                    XpsImage image = new XpsImage( CurrentXpsManager, this, part );
                    _imageCache[absUri] = image;
                }
                //
                // If its a font
                //
                else if((part.ValidatedContentType().AreTypeAndSubTypeEqual(XpsS0Markup.FontContentType) ||
                        part.ValidatedContentType().AreTypeAndSubTypeEqual(XpsS0Markup.FontObfuscatedContentType))
                        && rel.RelationshipType == XpsS0Markup.ResourceRelationshipName)
                {
                    XpsFont font = new XpsFont( CurrentXpsManager, this, part );
                    _fontCache[absUri] = font;
                    if( restictedFontRels.ContainsKey(absUri ) )
                    {
                        font.IsRestricted = true;
                    }
}
                //
                // If its a colorcontext
                //
                else if (part.ValidatedContentType().AreTypeAndSubTypeEqual(XpsS0Markup.ColorContextContentType)
                        && rel.RelationshipType == XpsS0Markup.ResourceRelationshipName)
                {
                    XpsColorContext colorContext = new XpsColorContext( CurrentXpsManager, this, part );
                    _colorContextCache[absUri] = colorContext;
                }
                //
                // If its a resourceDictionary
                //
                else if (part.ValidatedContentType().AreTypeAndSubTypeEqual(XpsS0Markup.ResourceDictionaryContentType)
                        && rel.RelationshipType == XpsS0Markup.ResourceRelationshipName)
                {
                    XpsResourceDictionary resourceDictionary = new XpsResourceDictionary( CurrentXpsManager, this, part );
                    _resourceDictionaryCache[absUri] = resourceDictionary;
                }
                //
                // If its a DocumentStructure
                //
                else if (part.ValidatedContentType().AreTypeAndSubTypeEqual(XpsS0Markup.StoryFragmentsContentType)
                        && rel.RelationshipType == XpsS0Markup.StoryFragmentsRelationshipName)
                {
                    if (_storyFragment != null)
                    {
                        throw new InvalidDataException(SR.ReachPackaging_MoreThanOneStoryFragment);
                    }
                    _storyFragment = new XpsStructure( CurrentXpsManager, this, part );
                }
                //
                // If its none of the above
                else
                if( rel.RelationshipType == XpsS0Markup.ResourceRelationshipName )
                {
                    XpsResource xpsResource = new XpsResource(CurrentXpsManager, this, part);
                    _resourceCache[absUri] = xpsResource;
                }
            }
        }

        private
        void
        EnsureThumbnail()
        {
            if( _thumbnail == null )
            {
                _thumbnail = CurrentXpsManager.EnsureThumbnail( this, _metroPart );
                if( _thumbnail != null )
                {
                      _currentChildren.Add( _thumbnail );
                }
            }
        }

        private
        XpsImage
        AddImage (
            PackagePart packagePart
            )
        {
            PackagePart metroPart;
            if (packagePart == null)
            {
                //default to png type
                metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.PngContentType);
            }
            else
            {
                metroPart = packagePart;
            }

            XpsImage xpsImage = new XpsImage(CurrentXpsManager, this, metroPart);

            //
            // Add the relationship
            //
            string resourcePath = XpsManager.MakeRelativePath(this.Uri, metroPart.Uri);
            _metroPart.CreateRelationship(new Uri(resourcePath, UriKind.Relative),
                                       TargetMode.Internal,
                                       XpsS0Markup.ResourceRelationshipName);

            //
            // Make sure the new resource makes it into the cached collection
            //
            _imageCache[xpsImage.Uri] = xpsImage;

            //
            // Keep a reference to the child around
            //
            _currentChildren.Add(xpsImage);


            return xpsImage;
        }

        private
        XpsFont
        AddFont(
            PackagePart packagePart
            )
       {
            PackagePart metroPart;
            if (packagePart == null)
            {
                //default to ObfuscatedFontPart
                metroPart = this.CurrentXpsManager.GenerateObfuscatedFontPart();
            }
            else
            {
                metroPart = packagePart;
            }

            XpsFont xpsFont = new XpsFont(CurrentXpsManager, this, metroPart);

            //
            // Add the relationship
            //
            string resourcePath = XpsManager.MakeRelativePath(this.Uri, metroPart.Uri);
            _metroPart.CreateRelationship(new Uri(resourcePath, UriKind.Relative),
                                       TargetMode.Internal,
                                       XpsS0Markup.ResourceRelationshipName);

            //
            // Make sure the new resource makes it into the cached collection
            //
            _fontCache[xpsFont.Uri] = xpsFont;

            //
            // Keep a reference to the child around
            //
            _currentChildren.Add(xpsFont);


            return xpsFont;
        }

        private
        void
        AddRelationshipTypes(List<PackageRelationshipSelector>   selectorList)
        {
            //
            // Add Required Resource relationship type
            //
            selectorList.Add( new PackageRelationshipSelector(
                                    Uri,
                                    PackageRelationshipSelectorType.Type,
                                    XpsS0Markup.ResourceRelationshipName
                                    )
                                 );
            //
            // Add Story Fragment relationship type
            //
            selectorList.Add( new PackageRelationshipSelector(
                                    Uri,
                                    PackageRelationshipSelectorType.Type,
                                    XpsS0Markup.StoryFragmentsRelationshipName
                                    )
                                 );
            //
            // Add thumnail relationship
            //
            selectorList.Add(new PackageRelationshipSelector(
                                    Uri,
                                    PackageRelationshipSelectorType.Type,
                                    XpsS0Markup.ThumbnailRelationshipName
                                    )
                                 );
        }

        private
        XpsColorContext
        AddColorContext(
            PackagePart packagePart
            )
        {
            PackagePart metroPart;
            if (packagePart == null)
            {
                metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.ColorContextContentType);
            }
            else
            {
                metroPart = packagePart;
            }
            XpsColorContext xpsColorContext = new XpsColorContext(CurrentXpsManager, this, metroPart);

            //
            // Add the relationship
            //
            string resourcePath = XpsManager.MakeRelativePath(this.Uri, metroPart.Uri);
            _metroPart.CreateRelationship(new Uri(resourcePath, UriKind.Relative),
                                       TargetMode.Internal,
                                       XpsS0Markup.ResourceRelationshipName);

            //
            // Make sure the new resource makes it into the cached collection
            //
            _colorContextCache[xpsColorContext.Uri] = xpsColorContext;

            //
            // Keep a reference to the child around
            //
            _currentChildren.Add(xpsColorContext);
            return xpsColorContext;
        }

        private
        XpsResourceDictionary
        AddResourceDictionary(
            PackagePart packagePart
            )
        {
            PackagePart metroPart;
            if (packagePart == null)
            {
                metroPart = this.CurrentXpsManager.GenerateUniquePart(XpsS0Markup.ResourceDictionaryContentType);
            }
            else
            {
                metroPart = packagePart;
            }

            XpsResourceDictionary xpsResourceDictionary = new XpsResourceDictionary(CurrentXpsManager, this, metroPart);

            //
            // Add the relationship
            //
            string resourcePath = XpsManager.MakeRelativePath(this.Uri, metroPart.Uri);
            _metroPart.CreateRelationship(new Uri(resourcePath, UriKind.Relative),
                                       TargetMode.Internal,
                                       XpsS0Markup.ResourceRelationshipName);

            //
            // Make sure the new resource makes it into the cached collection
            //
            _resourceDictionaryCache[xpsResourceDictionary.Uri] = xpsResourceDictionary;

            //
            // Keep a reference to the child around
            //
            _currentChildren.Add(xpsResourceDictionary);
            return xpsResourceDictionary;
        }

        private
        PackagePart
        GeneratePartForResourceType(
            Type     resourceType,
            Uri         resourceUri
            )
        {
            if (resourceUri == null)
            {
                return null;
            }

            ContentType contentType = null;
            if( resourceType == typeof( XpsImage ) )
            {
                contentType = LookupContentTypeForImageUri(resourceUri);
            }
            else if( resourceType == typeof( XpsFont ) )
            {
                contentType = LookupContentTypeForFontUri(resourceUri);
            }
            else if( resourceType == typeof( XpsColorContext ) )
            {
                contentType = XpsS0Markup.ColorContextContentType;
            }
            else if( resourceType == typeof( XpsResourceDictionary ) )
            {
                contentType = XpsS0Markup.ResourceDictionaryContentType;
             }
            else
            {
                contentType = XpsS0Markup.ResourceContentType;
            }
            return this.CurrentXpsManager.GeneratePart(contentType,resourceUri);
}

        private
        static
        ContentType
        LookupContentTypeForImageUri(
            Uri imageUri
            )
        {
            //Extract file extension without '.'
            ReadOnlySpan<char> path = imageUri.OriginalString.AsSpan();
            ReadOnlySpan<char> extension = Path.GetExtension(path).Slice(1);
            ContentType contentType;
            if (extension.Equals(XpsS0Markup.JpgExtension, StringComparison.OrdinalIgnoreCase))
            {
                contentType = XpsS0Markup.JpgContentType;
            }
            else if (extension.Equals(XpsS0Markup.PngExtension, StringComparison.OrdinalIgnoreCase))
            {
                contentType = XpsS0Markup.PngContentType;
            }
            else if (extension.Equals(XpsS0Markup.TifExtension, StringComparison.OrdinalIgnoreCase))
            {
                contentType = XpsS0Markup.TifContentType;
            }
            else if (extension.Equals(XpsS0Markup.WdpExtension, StringComparison.OrdinalIgnoreCase))
            {
                contentType = XpsS0Markup.WdpContentType;
            }
            else
            {
                //default to PNG
                contentType = XpsS0Markup.PngContentType;
            }
            return contentType;
        }


        private
        static
        ContentType
        LookupContentTypeForFontUri(
            Uri fontUri
            )
        {
            //Extract file extension
            String path = fontUri.OriginalString;
            String extension = Path.GetExtension(path);
            String fileName = Path.GetFileNameWithoutExtension(path);

            ContentType contentType = null;
            if (string.Equals(extension, XpsS0Markup.ObfuscatedFontExt, StringComparison.OrdinalIgnoreCase))
            {
                // Verify that the filename is a valid GUID string
                // Until Guid has a TryParse method we will have to depend on an exception being thrown
                try
                {
                    Guid guid = new Guid(fileName );
                }
                catch( FormatException )
                {
                    throw new XpsPackagingException(SR.ReachPackaging_ObfucatedFontNeedGuid);
                }

                contentType =  XpsS0Markup.FontObfuscatedContentType;
            }
            else
            {
                //default to PNG
                contentType = XpsS0Markup.FontContentType;
            }

            return contentType;
         }


        #endregion Private methods

        #region Private data

        private PackagePart _metroPart;
        private PrintTicket _printTicket;

        private XmlPartEditor _partEditor;

        private IList<String> _linkTargetStream;

        //
        // 0 based page numbeer with in document
        //
        private int  _pageNumber;
#if RESOURCESTREAM_USING_PART
        //
        // Metro Resource Part and XML Part Editor for
        // resource dictionary.
        //
        private PackagePart _metroResourcePart;
        private XmlPartEditor _resourcePartEditor;
#else
        private StringWriter _pageStream;
        private StringWriter _resourceStream;
        private StringWriter _resourceDictionaryStream;
        private System.Xml.XmlWriter _pageXmlWriter;
        private System.Xml.XmlWriter _resourceXmlWriter;
        private System.Xml.XmlWriter _resourceDictionaryXmlWriter;
#endif

        //
        // A cache of the resources associated with this page
        // On an existing document this will be populated on query
        // Use UpdateResourceCache to ensure these are filled
        //
        private Dictionary<Uri,XpsImage>                _imageCache;
        private Dictionary<Uri,XpsFont>                 _fontCache;
        private Dictionary<Uri,XpsColorContext>         _colorContextCache;
        private Dictionary<Uri,XpsResourceDictionary>   _resourceDictionaryCache;
        private Dictionary<Uri,XpsResource>             _resourceCache;

        //
        // This variable flags whether the PrintTicket has been
        // committed.  A writer can only commit this property once.
        //
        private bool                                    _isPrintTicketCommitted;

        //
        // These variables are used to keep track of the parent
        // and current child of this node for walking up and
        // down the current tree.  This is used be the flushing
        // policy to do interleave flushing of parts correctly.
        //
        private XpsFixedDocumentReaderWriter            _parentNode;
        private List<INode>                             _currentChildren;

        // This variable flags wheter the _resourceCache
        // has been populated by parsing the relationships
        private bool                                    _hasParsedResources;

        private XpsThumbnail                            _thumbnail;
        private XpsStructure                            _storyFragment;
        #endregion Private data

        #region Internal properties

        internal
        XpsFixedDocumentReaderWriter
        Parent
        {
            get
            {
                return _parentNode;
            }
        }

#if !RESOURCESTREAM_USING_PART
        internal XmlWriter PageXmlWriter
        {
            get
            {
                return _pageXmlWriter;
            }
        }
#endif

        #endregion Internal properties

        #region Internal methods

        internal
        void
        PrepareCommit(
            )
        {
            //
            // Flush the temp streams
            //
            _resourceXmlWriter.Flush();
            _pageXmlWriter.Flush();

            if(_resourceStream.ToString().Length > 0)
            {
                _resourceDictionaryXmlWriter.WriteStartElement(XpsS0Markup.PageResources);
                _resourceDictionaryXmlWriter.WriteStartElement(XpsS0Markup.ResourceDictionary);

                _resourceDictionaryXmlWriter.WriteRaw(_resourceStream.ToString());

                _resourceDictionaryXmlWriter.WriteEndElement();
                _resourceDictionaryXmlWriter.WriteEndElement();

                _resourceDictionaryXmlWriter.Flush();

                this.XmlWriter.WriteRaw(_resourceDictionaryStream.ToString());
            }
            //
            // Join resource and page stream into main stream
            //
            this.XmlWriter.WriteRaw(_pageStream.ToString());
        }

        #endregion Internal methods

        #region INode implementation

        void
        INode.Flush(
            )
        {
            //
            // Commit the PrintTicket (if necessary)
            //
            CommitPrintTicket();

            if ( _currentChildren!= null && _currentChildren.Count > 0)
            {
#if RESOURCESTREAM_USING_PART
                //
                // Flush the resource editor
                //
                _resourcePartEditor.Flush();
#endif
                _currentChildren.Clear();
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

    public
    enum
    XpsImageType
    {
        PngImageType,
        JpegImageType,
        TiffImageType,
        WdpImageType
    };
}
