// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  A specialized text line representing state of line up to the 
//             point where line break may occur
//
//  Spec:      Text Formatting API.doc
//
//


using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

#if OPTIMALBREAK_API
public abstract class TextBreakpoint : ITextMetrics, IDisposable
#else
internal abstract class TextBreakpoint : ITextMetrics, IDisposable
#endif
{
    public abstract bool IsTruncated { get; }


    public abstract double TextHeight { get; }


    public abstract double TextBaseline { get; }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }


    public abstract int Length { get; }


    public abstract int DependentLength { get; }


    public abstract int NewlineLength { get; }


    public abstract double Start { get; }


    public abstract double Width { get; }


    public abstract double WidthIncludingTrailingWhitespace { get; }


    public abstract double Height { get; }


    public abstract double Baseline { get; }


    public abstract double MarkerBaseline { get; }


    public abstract double MarkerHeight { get; }


    protected virtual void Dispose(bool disposing)
    {
    }


    public abstract TextLineBreak GetTextLineBreak();


    internal abstract IntPtr GetTextPenaltyResource();
}