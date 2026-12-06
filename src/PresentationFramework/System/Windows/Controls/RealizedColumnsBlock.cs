// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Controls;

internal struct RealizedColumnsBlock
{
    public RealizedColumnsBlock(int startIndex, int endIndex, int startIndexOffset) : this()
    {
        StartIndex = startIndex;
        EndIndex = endIndex;
        StartIndexOffset = startIndexOffset;
    }

    public int StartIndex { get; private set; }

    public int EndIndex { get; private set; }

    public int StartIndexOffset { get; private set; }
}