// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;

#if !DONOTREFPRINTINGASMMETA
// 
//
// Description: Plug-in document serializers implement this interface
//
//              See spec at <Need to post existing spec>
// 
namespace System.Windows.Documents.Serialization;

public interface ISerializerFactory
{
    string DisplayName { get; }

    string ManufacturerName { get; }

    Uri ManufacturerWebsite { get; }

    string DefaultFileExtension { get; }

    SerializerWriter CreateSerializerWriter(Stream stream);
}
#endif