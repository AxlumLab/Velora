// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: InputScopeAttribute is an image object that links IOleDataObject.
//

using System.Runtime.InteropServices;
using System.Windows.Input;
using MS.Win32;

namespace System.Windows.Documents;

//
// InputScopeAttribute is Image object that links IOleDataObject, which 
// is insterted by ITextStoreACP::InsertEmbedded().
//
internal class InputScopeAttribute : UnsafeNativeMethods.ITfInputScope
{
    // InputScope value for this instance for ITfInputScope.
    private readonly InputScope _inputScope;


    // Creates a new InputScopeAttribute instance.
    internal InputScopeAttribute(InputScope inputscope)
    {
        _inputScope = inputscope;
    }


    // A method of ITfInputScope.
    // This returns InputScopes in the array that is allocated by CoTaskMemAlloc.
    public void GetInputScopes(out IntPtr ppinputscopes, out int count)
    {
        if (_inputScope != null)
        {
            var offset = 0;
            count = _inputScope.Names.Count;
            try
            {
                ppinputscopes = Marshal.AllocCoTaskMem(sizeof(int) * count);
            }
            catch (OutOfMemoryException)
            {
                throw new COMException(SR.InputScopeAttribute_E_OUTOFMEMORY, NativeMethods.E_OUTOFMEMORY);
            }

            for (var i = 0; i < count; i++)
            {
                Marshal.WriteInt32(ppinputscopes, offset, (int)((InputScopeName)_inputScope.Names[i]).NameValue);
                offset += sizeof(int);
            }
        }
        else
        {
            ppinputscopes = Marshal.AllocCoTaskMem(sizeof(int) * 1);
            Marshal.WriteInt32(ppinputscopes, (int)InputScopeNameValue.Default);
            count = 1;
        }
    }

    // A method of ITfInputScope.
    // This returns BSTRs in the array that is allocated by CoTaskMemAlloc.
    public int GetPhrase(out IntPtr ppbstrPhrases, out int count)
    {
        count = _inputScope == null ? 0 : _inputScope.PhraseList.Count;
        try
        {
            ppbstrPhrases = Marshal.AllocCoTaskMem(IntPtr.Size * count);
        }
        catch (OutOfMemoryException)
        {
            throw new COMException(SR.InputScopeAttribute_E_OUTOFMEMORY, NativeMethods.E_OUTOFMEMORY);
        }

        var offset = 0;
        for (var i = 0; i < count; i++)
        {
            IntPtr pbstr;
            try
            {
                pbstr = Marshal.StringToBSTR(((InputScopePhrase)_inputScope.PhraseList[i]).Name);
            }
            catch (OutOfMemoryException)
            {
                offset = 0;
                for (var j = 0; j < i; j++)
                {
                    Marshal.FreeBSTR(Marshal.ReadIntPtr(ppbstrPhrases, offset));
                    offset += IntPtr.Size;
                }

                throw new COMException(SR.InputScopeAttribute_E_OUTOFMEMORY, NativeMethods.E_OUTOFMEMORY);
            }

            Marshal.WriteIntPtr(ppbstrPhrases, offset, pbstr);
            offset += IntPtr.Size;
        }

        return count > 0 ? NativeMethods.S_OK : NativeMethods.S_FALSE;
    }

    // A method of ITfInputScope.
    public int GetRegularExpression(out string desc)
    {
        desc = null;

        if (_inputScope != null) desc = _inputScope.RegularExpression;
        return desc != null ? NativeMethods.S_OK : NativeMethods.S_FALSE;
    }

    // A method of ITfInputScope.
    public int GetSRGC(out string desc)
    {
        desc = null;

        if (_inputScope != null) desc = _inputScope.SrgsMarkup;
        return desc != null ? NativeMethods.S_OK : NativeMethods.S_FALSE;
    }

    // A method of ITfInputScope.
    public int GetXML(out string desc)
    {
        desc = null;
        return NativeMethods.S_FALSE;
    }
}