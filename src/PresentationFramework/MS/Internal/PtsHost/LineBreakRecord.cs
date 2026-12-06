// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: LineBreakRecord is unmanaged resouce handle to TextLineBreak
//


using System.Windows.Media.TextFormatting;

namespace MS.Internal.PtsHost;

internal sealed class LineBreakRecord : UnmanagedHandle
{
    internal LineBreakRecord(PtsContext ptsContext, TextLineBreak textLineBreak) : base(ptsContext)
    {
        TextLineBreak = textLineBreak;
    }

    internal TextLineBreak TextLineBreak { get; }

    public override void Dispose()
    {
        TextLineBreak?.Dispose();

        base.Dispose();
    }


    internal LineBreakRecord Clone()
    {
        return new LineBreakRecord(PtsContext, TextLineBreak.Clone());
    }
}