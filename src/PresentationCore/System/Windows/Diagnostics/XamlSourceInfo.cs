// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      Defines XAML source info.
//

namespace System.Windows.Diagnostics;

[DebuggerDisplay("{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}")]
public class XamlSourceInfo
{
    public XamlSourceInfo(Uri sourceUri, int lineNumber, int linePosition)
    {
        SourceUri = sourceUri;
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }

    public Uri SourceUri { get; }

    public int LineNumber { get; private set; }

    public int LinePosition { get; }
}