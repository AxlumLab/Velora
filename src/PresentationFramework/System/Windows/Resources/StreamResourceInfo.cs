// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//      Class definition for StreamResourceInfo, it will keep the 
//      information for a given stream resource, such as .jpg, .ico
//      etc.
//
// Spec:  "Resource Loading Spec.doc"
//              
//

using System.IO;

namespace System.Windows.Resources;

public class StreamResourceInfo
{
    public StreamResourceInfo()
    {
    }

    public StreamResourceInfo(Stream stream, string contentType)
    {
        Stream = stream;
        ContentType = contentType;
    }


    public string ContentType { get; }

    public Stream Stream { get; }
}

public sealed class ContentTypes
{
    public const string XamlContentType = "applicaton/xaml+xml";
}