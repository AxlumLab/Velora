// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Runtime.InteropServices;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

internal struct BitmapMetadataEnumerator : IEnumerator<string>, IEnumerator
{
    object IEnumerator.Current => Current;


    public bool MoveNext()
    {
        if (_fStarted && _current == null) return false;

        _fStarted = true;

        var ppStr = IntPtr.Zero;
        var celtFetched = 0;

        try
        {
            var hr = UnsafeNativeMethods.EnumString.Next(
                _enumeratorHandle,
                1,
                ref ppStr,
                ref celtFetched);

            if (HRESULT.IsWindowsCodecError(hr))
            {
                _current = null;
                return false;
            }

            HRESULT.Check(hr);

            if (celtFetched == 0)
            {
                _current = null;
                return false;
            }
            else
            {
                _current = Marshal.PtrToStringUni(ppStr);
            }
        }
        finally
        {
            if (ppStr != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(ppStr);
                ppStr = IntPtr.Zero;
            }
        }

        return true;
    }

    public void Reset()
    {
        HRESULT.Check(UnsafeNativeMethods.EnumString.Reset(_enumeratorHandle));

        _current = null;
        _fStarted = false;
    }


    public string Current
    {
        get
        {
            if (_current == null)
            {
                if (!_fStarted) throw new InvalidOperationException(SR.Enumerator_NotStarted);

                throw new InvalidOperationException(SR.Enumerator_ReachedEnd);
            }

            return _current;
        }
    }

    void IDisposable.Dispose()
    {
        // Do nothing - Required by the IEnumerable contract.
    }


    internal BitmapMetadataEnumerator(SafeMILHandle metadataHandle)
    {
        Debug.Assert(metadataHandle != null && !metadataHandle.IsInvalid);

        HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryReader.GetEnumerator(
            metadataHandle,
            out _enumeratorHandle));

        _current = null;
        _fStarted = false;
    }


    private readonly SafeMILHandle _enumeratorHandle;

    private string _current;
    private bool _fStarted;
}