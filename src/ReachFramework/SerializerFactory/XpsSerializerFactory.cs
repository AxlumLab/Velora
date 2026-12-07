// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Windows.Documents.Serialization;

//
//
//
// Description: Implements a Plug-in document serializer factory for the XpsDocumentWriter
//
//
//

namespace System.Windows.Xps.Serialization
{
    public sealed class XpsSerializerFactory : ISerializerFactory
    {
        #region Constructors
        public XpsSerializerFactory()
        {
        }

        #endregion

        #region ISerializerFactory Implementation
        public SerializerWriter CreateSerializerWriter(Stream stream)
        {
            return new XpsSerializerWriter(stream);
        }
        public string DisplayName
        {
            get
            {
                return SR.XpsSerializerFactory_DisplayName;
            }
        }
        public string ManufacturerName
        {
            get
            {
                return SR.XpsSerializerFactory_ManufacturerName;
            }
        }
        public Uri ManufacturerWebsite
        {
            get
            {
                return new Uri(SR.XpsSerializerFactory_ManufacturerWebsite);
            }
        }
        public string DefaultFileExtension
        {
            get
            {
                return ".xps";
            }
        }
        #endregion
    }
}
