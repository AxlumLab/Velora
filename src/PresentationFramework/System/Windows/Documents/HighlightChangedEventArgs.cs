// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: HighlightLayer.Changed event argument.
//

namespace System.Windows.Documents;

internal abstract class HighlightChangedEventArgs
{
    internal abstract IList<TextSegment> Ranges { get; }

    internal abstract Type OwnerType { get; }
}