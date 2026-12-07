// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Implementation of TextLexicalService abstract class used by TextFormatter for
//   document layout. This implementation is based on the hyphenation service in
//   NaturalLanguage6.dll - the component owned by the Natural Language Team.
//

using System.Globalization;
using System.Windows.Media.TextFormatting;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Documents;

internal class NaturalLanguageHyphenator : TextLexicalService, IDisposable
{
    private bool _disposed;
    private IntPtr _hyphenatorResource;


    internal NaturalLanguageHyphenator()
    {
        try
        {
            _hyphenatorResource = UnsafeNativeMethods.NlCreateHyphenator();
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }
    }


    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
        CleanupInternal(false);
    }


    ~NaturalLanguageHyphenator()
    {
        CleanupInternal(true);
    }


    private void CleanupInternal(bool finalizing)
    {
        if (!_disposed && _hyphenatorResource != IntPtr.Zero)
        {
            UnsafeNativeMethods.NlDestroyHyphenator(ref _hyphenatorResource);
            _disposed = true;
        }
    }


    public override bool IsCultureSupported(CultureInfo culture)
    {
        // Accept all cultures for the time being. Ideally NL6 should provide a way for the client
        // to test supported culture.
        return true;
    }


    public override TextLexicalBreaks AnalyzeText(
        char[] characterSource,
        int length,
        CultureInfo textCulture
    )
    {
        Invariant.Assert(
            characterSource != null
            && characterSource.Length > 0
            && length > 0
            && length <= characterSource.Length
        );

        if (_hyphenatorResource == IntPtr.Zero)
            // No hyphenator available, no service delivered
            return null;

        if (_disposed) throw new ObjectDisposedException(SR.HyphenatorDisposed);

        var isHyphenPositions = new byte[(length + 7) / 8];

        UnsafeNativeMethods.NlHyphenate(
            _hyphenatorResource,
            characterSource,
            length,
            textCulture != null && textCulture != CultureInfo.InvariantCulture ? textCulture.LCID : 0,
            isHyphenPositions,
            isHyphenPositions.Length
        );

        return new HyphenBreaks(isHyphenPositions, length);
    }

    private class HyphenBreaks : TextLexicalBreaks
    {
        private readonly byte[] _isHyphenPositions;
        private readonly int _numPositions;


        internal HyphenBreaks(byte[] isHyphenPositions, int numPositions)
        {
            _isHyphenPositions = isHyphenPositions;
            _numPositions = numPositions;
        }


        private bool this[int index] => (_isHyphenPositions[index / 8] & (1 << (index % 8))) != 0;


        public override int Length => _numPositions;


        public override int GetNextBreak(int currentIndex)
        {
            if (_isHyphenPositions != null && currentIndex >= 0)
            {
                var ich = currentIndex + 1;
                while (ich < _numPositions && !this[ich])
                    ich++;

                if (ich < _numPositions)
                    return ich;
            }

            // return negative value when break is not found.
            return -1;
        }


        public override int GetPreviousBreak(int currentIndex)
        {
            if (_isHyphenPositions != null && currentIndex < _numPositions)
            {
                var ich = currentIndex;
                while (ich > 0 && !this[ich])
                    ich--;

                if (ich > 0)
                    return ich;
            }

            // return negative value when break is not found.
            return -1;
        }
    }


    private static class UnsafeNativeMethods
    {
#if WPF_XPLAT
        internal static IntPtr NlCreateHyphenator()
        {
            VeloraWin32Trace.LogUnimplemented("presentationnative!NlCreateHyphenator");
            return default;
        }
#else
        [DllImport(DllImport.PresentationNative, PreserveSig = false)]
        internal static extern IntPtr NlCreateHyphenator();
#endif

#if WPF_XPLAT
        internal static void NlDestroyHyphenator(ref IntPtr hyphenator)
        {
            VeloraWin32Trace.LogUnimplemented("presentationnative!NlDestroyHyphenator");
        }
#else
        [DllImport(DllImport.PresentationNative, PreserveSig = true)]
        internal static extern void NlDestroyHyphenator(ref IntPtr hyphenator);
#endif

#if WPF_XPLAT
        internal static void NlHyphenate(IntPtr hyphenator, char[] inputText, int textLength, int localeID,
            byte[] hyphenBreaks, int numPositions)
        {
            VeloraWin32Trace.LogUnimplemented("presentationnative!NlHyphenate");
        }
#else
        [DllImport(DllImport.PresentationNative, PreserveSig = false)]
        internal static extern void NlHyphenate(
            IntPtr          hyphenator,
            [In, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U2, SizeParamIndex = 2)]
            char[]          inputText,
            int             textLength,
            int             localeID,
            [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 5)]
            byte[]          hyphenBreaks,
            int             numPositions
            );
#endif
    }
}