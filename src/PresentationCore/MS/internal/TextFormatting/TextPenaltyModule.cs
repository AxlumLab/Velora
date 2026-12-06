// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.TextFormatting;

namespace MS.Internal.TextFormatting;

internal sealed class TextPenaltyModule : IDisposable
{
    private bool _isDisposed;
    private IntPtr _ploPenaltyModule; // Pointer to LS penalty module


    internal TextPenaltyModule(IntPtr ploc)
    {
        var lserr = UnsafeNativeMethods.LoAcquirePenaltyModule(ploc, out var ploPenaltyModule);
        if (lserr != LsErr.None)
            TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.AcquirePenaltyModuleFailure, lserr), lserr);

        _ploPenaltyModule = ploPenaltyModule;
    }


    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }


    ~TextPenaltyModule()
    {
        Dispose(false);
    }


    private void Dispose(bool disposing)
    {
        if (_ploPenaltyModule != IntPtr.Zero)
        {
            UnsafeNativeMethods.LoDisposePenaltyModule(_ploPenaltyModule);
            _ploPenaltyModule = IntPtr.Zero;
            _isDisposed = true;
            GC.KeepAlive(this);
        }
    }


    internal IntPtr DangerousGetHandle()
    {
        if (_isDisposed) throw new ObjectDisposedException(SR.TextPenaltyModuleHasBeenDisposed);

        var lserr = UnsafeNativeMethods.LoGetPenaltyModuleInternalHandle(_ploPenaltyModule,
            out var penaltyModuleInternalHandle);

        if (lserr != LsErr.None)
            TextFormatterContext.ThrowExceptionFromLsError(SR.Format(SR.GetPenaltyModuleHandleFailure, lserr), lserr);

        GC.KeepAlive(this);
        return penaltyModuleInternalHandle;
    }
}