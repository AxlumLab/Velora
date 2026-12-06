// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A block of text stored in a TextContainer.
//

namespace System.Windows.Documents;

public enum TextPointerContext
{
    None,
    Text,
    EmbeddedElement,
    ElementStart,
    ElementEnd
}