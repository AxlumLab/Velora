// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//  Contents:  Text properties and state at the point where text is broken 
//             by the line breaking process, which may need to be carried over 
//             when formatting the next line.

using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

public sealed class TextLineBreak : IDisposable
{
    internal TextLineBreak(
        TextModifierScope currentScope,
        IntPtr breakRecord
    )
    {
        TextModifierScope = currentScope;
        BreakRecord = breakRecord;

        if (breakRecord == IntPtr.Zero)
            // this object does not hold unmanaged resource,
            // remove it from the finalizer queue.
            GC.SuppressFinalize(this);
    }


    internal TextModifierScope TextModifierScope { get; }


    internal IntPtr BreakRecord { get; private set; }


    public void Dispose()
    {
        DisposeInternal(false);
        GC.SuppressFinalize(this);
    }


    ~TextLineBreak()
    {
        DisposeInternal(true);
    }


    public TextLineBreak Clone()
    {
        var pbreakrec = IntPtr.Zero;

        if (BreakRecord != IntPtr.Zero)
        {
            var lserr = UnsafeNativeMethods.LoCloneBreakRecord(BreakRecord, out pbreakrec);

            if (lserr != LsErr.None)
                TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.CloneBreakRecordFailure, lserr), lserr);
        }

        return new TextLineBreak(TextModifierScope, pbreakrec);
    }


    private void DisposeInternal(bool finalizing)
    {
        if (BreakRecord != IntPtr.Zero)
        {
            UnsafeNativeMethods.LoDisposeBreakRecord(BreakRecord, finalizing);

            BreakRecord = IntPtr.Zero;
            GC.KeepAlive(this);
        }
    }
}