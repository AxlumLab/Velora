// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: OptimalBreakSession is unmanaged resouce handle to TextParagraphCache
//

using System.Windows.Media.TextFormatting;

namespace MS.Internal.PtsHost;

internal sealed class OptimalBreakSession : UnmanagedHandle
{
    internal OptimalBreakSession(TextParagraph textParagraph, TextParaClient textParaClient,
        TextParagraphCache TextParagraphCache, OptimalTextSource optimalTextSource) : base(textParagraph.PtsContext)
    {
        TextParagraph = textParagraph;
        TextParaClient = textParaClient;
        this.TextParagraphCache = TextParagraphCache;
        OptimalTextSource = optimalTextSource;
    }


    internal TextParagraphCache TextParagraphCache { get; private set; }

    internal TextParagraph TextParagraph { get; }

    internal TextParaClient TextParaClient { get; }

    internal OptimalTextSource OptimalTextSource { get; private set; }

    public override void Dispose()
    {
        try
        {
            TextParagraphCache?.Dispose();

            OptimalTextSource?.Dispose();
        }
        finally
        {
            TextParagraphCache = null;
            OptimalTextSource = null;
        }

        base.Dispose();
    }
}

internal sealed class LineBreakpoint : UnmanagedHandle
{
    private readonly TextBreakpoint _textBreakpoint;

    internal LineBreakpoint(OptimalBreakSession optimalBreakSession, TextBreakpoint textBreakpoint) : base(
        optimalBreakSession.PtsContext)
    {
        _textBreakpoint = textBreakpoint;
        OptimalBreakSession = optimalBreakSession;
    }


    internal OptimalBreakSession OptimalBreakSession { get; }

    public override void Dispose()
    {
        _textBreakpoint?.Dispose();

        base.Dispose();
    }
}